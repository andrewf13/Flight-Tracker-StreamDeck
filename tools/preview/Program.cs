using FlightStreamDeck.Logics.Replays;
using FlightStreamDeck.Logics; using FlightStreamDeck.Logics.Phases; using FlightStreamDeck.Logics.Reports; using SixLabors.ImageSharp; using SixLabors.ImageSharp.PixelFormats; using SixLabors.ImageSharp.Processing;
using System.Text.Json;
var L = new ImageLogic();
Image Dec(string s)=>Image.Load(Convert.FromBase64String(s[(s.IndexOf(',')+1)..].Trim()));
void Sheet(string file,int cols,List<string> keys){ int rows=(keys.Count+cols-1)/cols; using var o=new Image<Rgba32>(cols*164+20,rows*164+20,Color.ParseHex("#2b2b2e"));
 for(int i=0;i<keys.Count;i++){ using var k=Dec(keys[i]); int x=20+i%cols*164,y=20+i/cols*164; o.Mutate(c=>c.DrawImage(k,new Point(x,y),1)); } o.SaveAsPng(file);}
if(args.Length==0){
 var raw=JsonDocument.Parse(new StreamReader(typeof(IconLibrary).Assembly.GetManifestResourceStream("icons.json")!).ReadToEnd()).RootElement.EnumerateObject().Select(p=>p.Name).ToList();
 Console.WriteLine($"icons {IconLibrary.Names.Count()}/{raw.Count}");
 Sheet("icons.png",10,raw.Select((n,i)=>L.GetImage(n.ToUpper(),i%3==1,icon:n)).ToList());
 Sheet("mix.png",6,new(){ L.GetImage("HDG",true,"275",icon:"heading"),L.GetImage("ALT",false,"12500",icon:"altitude"),L.GetImage("VS",true,"-1200",icon:"vs"),L.GetImage("YD",false),L.GetImage("GPS",true,"045"),L.GetImage("",false,"21:47:03Z",icon:"clock"),
  L.GetAdjustImage("HDG",true),L.GetAdjustImage("ALT",false),L.GetAdjustImage("",true),L.GetNumberImage(7),L.GetNavComImage("COM1",true,"118.700","126.250"),L.GetNavComImage("NAV2",false,"110.30","108.00"),
  L.GetNavComImage("XPDR",true,"1200","",true),L.GetNavComImage("COM1",true,"","126.2"),L.GetHorizonImage(-8,20),L.GetHorizonImage(-1000,0),L.GetHorizonImage(30,-60),L.GetWindImage(270,18,90,false),
  L.GetWindImage(5,7,90,true),L.GetGenericGaugeImage("TRQ",78,0,100,null,"F0"),L.GetGenericGaugeImage("ITT",862,0,840,null,"F0"),L.GetGenericGaugeImage("RPM",2310,0,2550,null,"F0"),L.GetGenericGaugeImage("ALT",12500,0,20000,null,"F0","29.92"),L.GetGenericGaugeImage("TRQ",50,0,100,null,"F2"),
  L.GetCustomGaugeImage("L","R",11.2,6.4,0,13,"F1",true,"12:red,24:yellow,64:green".Split(','),13,3,false,false,false),L.GetCustomGaugeImage("L","",3,0,0,30,"F2",false,"12:red,24:yellow,64:green".Split(','),13,3,false,false,false),L.GetCustomGaugeImage("T","B",2000,-2000,1,1,"F2",false,new[]{"100:green"},5,3,false,false,false),L.GetImage("PARK BRK",true,icon:"brake"),L.GetImage("IDENT",false,icon:"ident",hasState:false),L.GetImage("",false) });
}
Image<Rgba32> Img(string s)=>(Image<Rgba32>)Dec(s).CloneAs<Rgba32>();
Image<Rgba32> Tile(string label,string icon,bool folder){ var im=Img(L.GetImage(label,false,icon:icon,hasState:folder));
 if(folder) im.Mutate(c=>c.ProcessPixelRowsAsVector4((row,p)=>{ if(p.Y<120||p.Y>131) return; for(int x=44;x<100;x++){ var v=row[x]; if(v.Z>0.17f&&v.X>0.12f) row[x]=new System.Numerics.Vector4(.36f,.62f,1f,1f);} })); return im; }
FlightStreamDeck.Logics.Runways.RunwayMap? perth=null;
FlightStreamDeck.Logics.Runways.RunwayView Final(double miles,double right,double height,double turn=-4,bool ground=false,double gs=95){ // on the way in to runway 21 at Perth
 perth??=FlightStreamDeck.Logics.Runways.RunwayMap.Load(); var tr=new FlightStreamDeck.Logics.Runways.RunwayTracker(()=>perth); var end=perth.Near(-31.94,115.96).First(o=>o.Airport=="YPPH"&&o.Name=="21");
 var (s,c)=Math.SinCos(end.Heading*Math.PI/180); var al=end.Displaced-miles*6076.12; var (n,e)=(al*c-right*s,al*s+right*c);
 tr.Update(new AircraftStatus{Latitude=end.Latitude+n/60/6076.12,Longitude=end.Longitude+e/60/6076.12/Math.Cos(end.Latitude*Math.PI/180),TrueHeading=end.Heading+turn,Altitude=height+(end.Elevation??0),AltitudeAboveGround=height,IsOnGround=ground,GroundSpeed=gs,WindDirection=240,WindVelocity=14}); return tr.View; }
double Max(JsonElement k,JsonElement s)=>k.TryGetProperty("demo_max",out var m)?m.GetDouble():double.Parse(S(s,"MaxValue"));
string S(JsonElement e,string n)=>e.TryGetProperty(n,out var v)?v.ToString():"";
string Icon(string t)=>t switch{"ApMaster"=>"ap","Heading"=>"heading","Nav"=>"nav","Altitude"=>"altitude","VerticalSpeed"=>"vs","FLC"=>"flc","Approach"=>"approach",_=>""};
string Head(string t)=>t switch{"ApMaster"=>"AP","Heading"=>"HDG","Nav"=>"NAV","Altitude"=>"ALT","VerticalSpeed"=>"VS","FLC"=>"FLC","Approach"=>"APR","VerticalSpeedAirSpeed"=>"VS/SPD","VOR1"=>"OBS1",_=>"?"};
if(args.Length==2){ // <pages.json> <out dir>
 var outd=args[1]; Directory.CreateDirectory(outd+"/tiles"); Directory.CreateDirectory(outd+"/pages");
 foreach(var pg in JsonDocument.Parse(File.ReadAllText(args[0])).RootElement.EnumerateObject()){
  var keys=pg.Value.GetProperty("keys").EnumerateArray().ToList();
  using var o=new Image<Rgba32>(5*160+48,3*160+48,Color.ParseHex("#1a1a1c"));
  for(int i=0;i<15;i++){ Image<Rgba32> im=new(144,144,Color.Black);
   if(i<keys.Count&&keys[i].ValueKind!=JsonValueKind.Null){ var k=keys[i]; var kind=S(k,"kind"); k.TryGetProperty("s",out var s); k.TryGetProperty("demo",out var d); var on=k.TryGetProperty("on",out var q)&&q.GetBoolean();
    double D(int n)=>d[n].GetDouble(); string dv=d.ValueKind==JsonValueKind.String?d.GetString()!:null!;
    im=kind switch{
     "folder" or "back"=>Tile(S(k,"label"),S(k,"icon"),kind=="folder"),
     "toggle"=>Img(L.GetImage(S(s,"Header"),on,dv,icon:S(s,"Icon")!=""?S(s,"Icon"):IconLibrary.Guess(S(s,"ToggleValue"),S(s,"FeedbackValue"),S(s,"DisplayValue"),S(s,"HoldValue")),hasState:S(s,"FeedbackValue")!="")),
     "preset"=>Img(L.GetImage(Head(S(s,"Type")),on,dv,icon:Icon(S(s,"Type")))),
     "adjust"=>Img(L.GetAdjustImage(Head(S(s,"Type")),S(k,"uuid").EndsWith("increase"))),
     "radio"=>Img(L.GetNavComImage(S(s,"Type"),true,d[0].GetString()!,d[1].GetString()!,S(s,"Type")=="XPDR")),
     "gauge"=>Img(L.GetGenericGaugeImage(S(s,"Header"),d.GetDouble(),double.Parse(S(s,"MinValue")),Max(k,s),null,"F"+S(s,"ValuePrecision"))),
     "tanks"=>Img(L.GetCustomGaugeImage("L","R",D(0),D(1),0,Max(k,s),"F"+S(s,"ValuePrecision"),true,S(s,"ChartSplitValue").Split(','),13,3,false,false,false)),
     "horizon"=>Img(L.GetHorizonImage(D(0),D(1))),"wind"=>Img(L.GetWindImage(D(0),D(1),0,false)),"runway"=>Img(L.GetRunwayImage(Final(D(0),D(1),D(2)),S(s,"Type"),0)),"report"=>Img(L.GetReportImage(ReportState.Ready)),"replay"=>Img(L.GetReplayImage(Enum.Parse<ReplayKey>(S(s,"Type")),new(S(s,"Header")is{Length:>0}?null:ReplayKind.Landing,true,31,60,1,true,3,3,true,true,-182),S(s,"Header"))),"plane"=>Img(L.GetPlaneImage(dv,dv!=null)),"hotkey"=>Img(L.GetImage(S(k,"label"),false,icon:S(k,"icon"),hasState:false)),"phase"=>Img(L.GetPhaseImage(Enum.Parse<FlightPhase>(S(k,"phase")),false)),_=>throw new Exception(kind)};
    if(S(k,"tile")!="") im.SaveAsPng($"{outd}/tiles/{S(k,"tile")}.png"); }
   o.Mutate(c=>c.DrawImage(im,new Point(32+i%5*160,32+i/5*160),1)); }
  o.SaveAsPng($"{outd}/pages/{pg.Name}.png"); }
}
if(args.Length==3){ // assets <images dir> : the static pictures the plugin ships
 var d=args[1]; void Two(string n,Image<Rgba32> im){ im.SaveAsPng($"{d}/{n}@2x.png"); im.Mutate(c=>c.Resize(72,72)); im.SaveAsPng($"{d}/{n}.png"); }
 Two("button",Img(L.GetImage("",false,hasState:false))); Two("button_active",Img(L.GetImage("",true))); Two("plus",Img(L.GetAdjustImage("",true))); Two("minus",Img(L.GetAdjustImage("",false)));
 Two("key_enter",Img(L.GetImage("",true,hasState:false))); Two("key_transfer",Img(L.GetImage("",false,hasState:false)));
 var red=Img(L.GetImage("",true,icon:"brake",hasState:false)); red.Mutate(c=>c.ProcessPixelRowsAsVector4(r=>{for(int x=0;x<r.Length;x++){var v=r[x]; r[x]=new(v.X,v.Y*.35f,v.Z*1.2f,v.W);}})); Two("key_cancel",red);
}
if(args.Length==1&&args[0]=="runway"){ // every stage of a landing
 var all=new List<string>(); void Stage(double miles,double right,double height,double turn,bool ground,double gs){ var v=Final(miles,right,height,turn,ground,gs);
  foreach(var t in new[]{"Runway","Distance","Height","Time","Wind"}) all.Add(L.GetRunwayImage(v,t,0)); for(int i=0;i<5;i++) all.Add(L.GetRunwayImage(v,"",i)); }
 Stage(8,2200,2600,-20,false,110); Stage(3.4,0,1140,-4,false,95); Stage(.4,-40,90,-3,false,85); Stage(-.7,10,0,0,true,60); Stage(-1.6,0,0,0,true,15); Stage(5,0,1500,180,false,100); Sheet("runway.png",10,all); }
if(args.Length==1&&args[0]=="report"){ // each stage of a report
 var code=Enumerable.Range(0,25).Select(y=>string.Concat(Enumerable.Range(0,25).Select(x=>(x*7+y*13+x*y)%3==0?'1':'0'))).ToArray(); if(File.Exists("code.txt")) code=File.ReadAllLines("code.txt");
 Sheet("report.png",5,new(){ L.GetReportImage(ReportState.Ready),L.GetReportImage(new(ReportStage.Sending)),L.GetReportImage(new(ReportStage.Waiting,"x",code)),L.GetReportImage(new(ReportStage.Sent,Number:12)),L.GetReportImage(new(ReportStage.Failed)) }); }
