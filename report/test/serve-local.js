// Runs the site and a pretend GitHub here, for trying the plugin without the internet: node test/serve-local.js [port]
import fs from "node:fs";
import os from "node:os";
import path from "node:path";

process.env.STORE_DIR ||= fs.mkdtempSync(path.join(os.tmpdir(), "report-"));
process.env.GITHUB_REPO ||= "owner/repo";
process.env.GITHUB_TOKEN = "test-token";
const { start, fakeGitHub } = await import("./devserver.js");
const gh = await fakeGitHub();
process.env.GITHUB_API_URL = `http://127.0.0.1:${gh.server.address().port}`;
const site = await start(Number(process.argv[2] || 0));
console.log(`http://127.0.0.1:${site.address().port}`);
