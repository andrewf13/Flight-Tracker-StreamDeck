using FlightStreamDeck.Logics;
using FlightStreamDeck.SimConnectFSX;
using Microsoft.Extensions.Logging;
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace FlightStreamDeck.AddOn;

/// <summary>
/// The hidden window that SimConnect posts its messages to, and the icon in the system tray that
/// shows whether the sim is connected. This is all the user interface the plugin has, so it talks to
/// Windows directly and leaves WPF out of the package.
/// </summary>
public sealed class PluginWindow(SimConnectFlightConnector flightConnector, IEventRegistrar eventRegistrar, ILogger<PluginWindow> logger, ThrottlingLogic throttlingLogic)
{
    private const int ReconnectMilliseconds = 5000;

    private readonly uint taskbarCreated = RegisterWindowMessage("TaskbarCreated");
    private WindowProc? windowProc;
    private IntPtr handle;
    private IntPtr icon;

    public void Run()
    {
        // The delegate is a field because Windows keeps calling it after this method has moved on
        windowProc = HandleMessage;
        var windowClass = new WindowClass { windowProc = Marshal.GetFunctionPointerForDelegate(windowProc), instance = GetModuleHandle(null), className = "FlightTrackerStreamDeck" };
        if (RegisterClass(ref windowClass) == 0) throw new Win32Exception();
        handle = CreateWindowEx(0, windowClass.className, "Flight Tracker Plugin", 0, 0, 0, 0, 0, IntPtr.Zero, IntPtr.Zero, windowClass.instance, IntPtr.Zero);
        if (handle == IntPtr.Zero) throw new Win32Exception();

        ShowIcon("Images/button@2x.ico", NIM_ADD);
        flightConnector.Closed += FlightConnector_Closed;
        _ = Task.Run(ConnectAsync);

        while (GetMessage(out var message, IntPtr.Zero, 0, 0) > 0)
        {
            DispatchMessage(ref message);
        }

        UpdateIcon(NIM_DELETE);
    }

    private IntPtr HandleMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam)
    {
        if (message == WM_DESTROY)
        {
            PostQuitMessage(0);
            return IntPtr.Zero;
        }
        if (message == taskbarCreated)
        {
            // Explorer restarted and lost every icon
            UpdateIcon(NIM_ADD);
            return IntPtr.Zero;
        }

        var isHandled = false;
        try
        {
            flightConnector.HandleSimConnectEvents((int)message, ref isHandled);
        }
        catch (Exception ex)
        {
            // An error must not escape into Windows, which would end the plugin
            logger.LogError(ex, "Cannot handle a message from the sim");
        }
        return isHandled ? IntPtr.Zero : DefWindowProc(window, message, wParam, lParam);
    }

    private async Task ConnectAsync()
    {
        ShowIcon("Images/button@2x.ico", NIM_MODIFY);
        var isWaiting = false;
        while (true)
        {
            try
            {
                flightConnector.Initialize(handle);
                eventRegistrar.ReInitializeEvents();
                ShowIcon("Images/button_active@2x.ico", NIM_MODIFY);
                flightConnector.Send("Connected to Stream Deck plugin");
                return;
            }
            catch (COMException)
            {
                if (!isWaiting) logger.LogInformation("Waiting for the sim to start");
                isWaiting = true;
                await Task.Delay(ReconnectMilliseconds);
            }
            catch (Exception ex) when (ex is BadImageFormatException or DllNotFoundException or System.IO.FileNotFoundException)
            {
                logger.LogError(ex, "Cannot load SimConnect");
                ShowMessage("SimConnect could not be loaded, so the plugin cannot talk to the sim.\nInstalling the plugin again puts the file back.");
                return;
            }
        }
    }

    private void FlightConnector_Closed(object? sender, EventArgs e) => _ = throttlingLogic.RunAsync(ConnectAsync);

    private void ShowIcon(string path, uint action)
    {
        var loaded = LoadImage(IntPtr.Zero, path, IMAGE_ICON, 0, 0, LR_LOADFROMFILE | LR_DEFAULTSIZE);
        if (loaded == IntPtr.Zero)
        {
            logger.LogWarning("Cannot load the tray icon {path}", path);
            return;
        }

        var previous = icon;
        icon = loaded;
        UpdateIcon(action);
        if (previous != IntPtr.Zero) DestroyIcon(previous);
    }

    private void UpdateIcon(uint action)
    {
        var data = new NotifyIconData
        {
            size = Marshal.SizeOf<NotifyIconData>(),
            window = handle,
            id = 1,
            flags = NIF_ICON | NIF_TIP,
            icon = icon,
            tip = "Flight Tracker Stream Deck"
        };
        Shell_NotifyIcon(action, ref data);
    }

    public static void ShowMessage(string text) => MessageBox(IntPtr.Zero, text, "Flight Tracker", MB_ICONERROR);

    #region Windows

    private const uint WM_DESTROY = 0x0002, NIM_ADD = 0, NIM_MODIFY = 1, NIM_DELETE = 2, NIF_ICON = 2, NIF_TIP = 4;
    private const uint IMAGE_ICON = 1, LR_LOADFROMFILE = 0x10, LR_DEFAULTSIZE = 0x40, MB_ICONERROR = 0x10;

    private delegate IntPtr WindowProc(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WindowClass
    {
        public uint style;
        public IntPtr windowProc;
        public int classExtra, windowExtra;
        public IntPtr instance, icon, cursor, background;
        public string? menuName;
        public string className;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Message
    {
        public IntPtr window;
        public uint message;
        public IntPtr wParam, lParam;
        public uint time;
        public int x, y;
        public uint extra;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NotifyIconData
    {
        public int size;
        public IntPtr window;
        public uint id, flags, callbackMessage;
        public IntPtr icon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string tip;
        public uint state, stateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string info;
        public uint version;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string infoTitle;
        public uint infoFlags;
        public Guid guid;
        public IntPtr balloonIcon;
    }

    [DllImport("kernel32", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandle(string? name);
    [DllImport("user32", CharSet = CharSet.Unicode)] private static extern uint RegisterWindowMessage(string name);
    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)] private static extern ushort RegisterClass(ref WindowClass windowClass);
    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)] private static extern IntPtr CreateWindowEx(uint exStyle, string className, string title, uint style, int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);
    [DllImport("user32", CharSet = CharSet.Unicode)] private static extern IntPtr DefWindowProc(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
    [DllImport("user32", CharSet = CharSet.Unicode)] private static extern int GetMessage(out Message message, IntPtr window, uint first, uint last);
    [DllImport("user32", CharSet = CharSet.Unicode)] private static extern IntPtr DispatchMessage(ref Message message);
    [DllImport("user32")] private static extern void PostQuitMessage(int code);
    [DllImport("user32", CharSet = CharSet.Unicode)] private static extern IntPtr LoadImage(IntPtr instance, string name, uint type, int width, int height, uint flags);
    [DllImport("user32")] private static extern bool DestroyIcon(IntPtr icon);
    [DllImport("user32", CharSet = CharSet.Unicode)] private static extern int MessageBox(IntPtr window, string text, string title, uint type);
    [DllImport("shell32", CharSet = CharSet.Unicode)] private static extern bool Shell_NotifyIcon(uint action, ref NotifyIconData data);

    #endregion
}
