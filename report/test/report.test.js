import { test, before, after } from "node:test";
import assert from "node:assert/strict";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import zlib from "node:zlib";

process.env.STORE_DIR = fs.mkdtempSync(path.join(os.tmpdir(), "report-"));
process.env.GITHUB_REPO = "owner/repo";
process.env.GITHUB_TOKEN = "test-token";
const { start, fakeGitHub } = await import("./devserver.js");
const { qrRows } = await import("../api/upload.js");
const { validate, issueTitle } = await import("../lib/report.js");
let site, gh, base;

before(async () => {
  gh = await fakeGitHub();
  process.env.GITHUB_API_URL = `http://127.0.0.1:${gh.server.address().port}`;
  site = await start();
  base = `http://127.0.0.1:${site.address().port}`;
});
after(() => { site.close(); gh.server.close(); });

const LOG = `===== last keys pressed =====
20:41:07 LANDING (LANDING_LIGHTS_TOGGLE)
===== log =====
2026-12-29 20:40:01.123 +08:00 [INF] Connected to Flight Simulator
2026-12-29 20:40:02.123 +08:00 [WRN] Event "NOT_A_THING" is invalid!
2026-12-29 20:40:03.123 +08:00 [WRN] Event "NOT_A_THING" is invalid!
2026-12-29 20:40:04.123 +08:00 [WRN] The sim does not have "LIGHT NOPE" in "Bool"
2026-12-29 20:40:05.123 +08:00 [ERR] Cannot open C:\\Users\\Sam Smith\\AppData\\x.png for sam@example.com at 192.168.1.20
System.IO.IOException: nope
   at Something.Load()`;
const META = { plugin: "0.58", aircraft: "Cessna 152", sim: "MSFS 2024 1.4", deck: "Stream Deck, 15 keys", windows: "Windows 11", secret: "not kept" };
const DESCRIPTION = "I pressed LANDING and nothing happened, ask @someone about it.";

const upload = async () => (await fetch(`${base}/api/upload`, { method: "POST", headers: { "Content-Type": "application/json" },
  body: JSON.stringify({ log: zlib.gzipSync(LOG).toString("base64"), meta: META }) })).json();
const submit = (fields) => fetch(`${base}/api/report`, { method: "POST", body: new URLSearchParams(fields) });

test("a report becomes an issue, once", async () => {
  const up = await upload();
  assert.match(await (await fetch(`${base}/R/${up.id.toUpperCase()}`)).text(), /Cessna 152/, "the link from the QR code is in capitals");
  assert.equal((await (await fetch(up.status_url)).json()).status, "pending");
  assert.equal((await fetch(`${base}/l/${up.id}`)).status, 404, "the log is private until the report is sent");

  const short = await submit({ id: up.id, kind: "nothing", description: "broken", key: "LANDING" });
  assert.equal(short.status, 422);
  assert.match(await short.text(), /value="LANDING"/, "what was typed is kept");

  assert.equal((await submit({ id: up.id, kind: "nothing", key: "LANDING", description: DESCRIPTION, name: "Sam" })).status, 200);
  const issue = gh.issues.at(-1);
  assert.equal(issue.title, "Cessna 152: A key does nothing: LANDING");
  assert.match(issue.body, /- `NOT_A_THING`\n- `LIGHT NOPE`/);
  assert.match(issue.body, /\(2 times\)/);
  assert.match(issue.body, /IOException: nope\n {3}at Something/);
  assert.match(issue.body, /20:41:07 LANDING \(LANDING_LIGHTS_TOGGLE\)/);
  assert.doesNotMatch(issue.body, /Sam Smith|sam@example|192\.168\.1\.20|not kept|@someone/);
  assert.deepEqual(await (await fetch(up.status_url)).json(), { status: "submitted", issue_number: issue.number, issue_url: issue.html_url });
  assert.match(await (await fetch(`${base}/l/${up.id}`)).text(), /<user>\\AppData/);

  const before = gh.issues.length;
  await submit({ id: up.id, kind: "nothing", description: DESCRIPTION });
  assert.equal(gh.issues.length, before);
});

test("robots, bad links and old links are turned away", async () => {
  const up = await upload();
  assert.equal((await submit({ id: up.id, kind: "other", description: DESCRIPTION, website: "spam" })).status, 400);
  for (const id of ["not-an-id", "abcdefghjkmn", "../../x"]) assert.equal((await fetch(`${base}/r/${encodeURIComponent(id)}`)).status, 404);
  const file = path.join(process.env.STORE_DIR, "reports", up.id, "meta.json");
  const meta = JSON.parse(fs.readFileSync(file, "utf8"));
  fs.writeFileSync(file, JSON.stringify({ ...meta, created: new Date(Date.now() - 49 * 3600e3).toISOString() }));
  assert.equal((await fetch(up.url)).status, 410);
  assert.equal((await (await fetch(up.status_url)).json()).status, "expired");
});

test("text survives GitHub being down", async () => {
  const up = await upload();
  process.env.GITHUB_TOKEN = "";
  const res = await submit({ id: up.id, kind: "other", description: DESCRIPTION });
  process.env.GITHUB_TOKEN = "test-token";
  assert.equal(res.status, 503);
  assert.match(await res.text(), /I pressed LANDING/);
  assert.equal((await submit({ id: up.id, kind: "other", description: DESCRIPTION })).status, 200);
});

test("too much log is refused, and unsent reports go after 3 days", async () => {
  const res = await fetch(`${base}/api/upload`, { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ log: zlib.gzipSync(Buffer.alloc(5 << 20, 65)).toString("base64") }) });
  assert.equal(res.status, 413);
  const up = await upload();
  const ttl = () => fs.readFileSync(path.join(process.env.STORE_DIR, "reports", up.id, "log.txt.gz.ttl"), "utf8");
  assert.equal(ttl(), "3");
  await submit({ id: up.id, kind: "other", description: DESCRIPTION });
  assert.equal(ttl(), "90");
});

test("the live link fits the smallest QR code a key can show well", () => {
  const rows = qrRows("https://deck-report.vercel.app/r/abcdefghjkmn");
  assert.equal(rows.length, 25);
  assert.ok(rows.every((r) => r.length === 25));
});

test("titles", () => {
  const { values } = validate({ kind: "idea", description: "Add a key for the yoke. It gets in the way." });
  assert.equal(issueTitle(values, {}), "Add a key for the yoke");
  assert.equal(validate({ kind: "constructor", description: DESCRIPTION }).values.kind, "other");
});
