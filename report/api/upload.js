// POST /api/upload  (from the plugin)
// { log: base64(gzip(text)) | null, meta: {plugin, sim, aircraft, windows, deck, app} }
// -> { id, url, qr: ["1110…", …], status_url, expires_in }
import zlib from "node:zlib";
import QRCode from "qrcode";
import { readBody, json, newId, baseUrl, EXPIRY_MS } from "../lib/http.js";
import { redact } from "../lib/redact.js";
import { putLog, putMeta, PENDING_TTL_DAYS } from "../lib/store.js";

const MAX_LOG = 4 * 1024 * 1024; // after decompression
export const META_KEYS = ["plugin", "sim", "aircraft", "windows", "deck", "app"];

// In capitals a QR code can use its short alphabet, which makes the squares bigger. A key is only 72 pixels wide.
export function qrRows(url) {
  const { size, data } = QRCode.create(url.toUpperCase(), { errorCorrectionLevel: "L" }).modules;
  return Array.from({ length: size }, (_, y) => Array.from(data.slice(y * size, (y + 1) * size), (v) => (v ? "1" : "0")).join(""));
}

export default async function handler(req, res) {
  if (req.method !== "POST") return json(res, 405, { error: "POST only" });
  try {
    const body = await readBody(req);
    if (!body || typeof body !== "object") return json(res, 400, { error: "JSON body expected" });
    let log = "";
    if (body.log) log = redact(zlib.gunzipSync(Buffer.from(String(body.log), "base64"), { maxOutputLength: MAX_LOG }).toString("utf8"));
    const meta = {};
    for (const k of META_KEYS) if (body.meta?.[k]) meta[k] = redact(String(body.meta[k]).slice(0, 120));
    const id = newId();
    if (log) await putLog(id, log, PENDING_TTL_DAYS);
    await putMeta(id, { id, status: "pending", created: new Date().toISOString(), log_bytes: log.length, meta }, PENDING_TTL_DAYS);
    const base = baseUrl(req);
    return json(res, 201, { id, url: `${base}/r/${id}`, qr: qrRows(`${base}/r/${id}`), status_url: `${base}/api/status?id=${id}`, expires_in: Math.round(EXPIRY_MS / 1000) });
  } catch (err) {
    const status = err.status || (err.code === "ERR_BUFFER_TOO_LARGE" ? 413 : 400);
    return json(res, status, { error: status === 413 ? "Log too large" : `Upload failed: ${err.message}` });
  }
}
