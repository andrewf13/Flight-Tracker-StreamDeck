// GET /r/<id>  -> the phone form (rewritten to /api/form?id=<id>)
import { html, query, validId, expired } from "../lib/http.js";
import { getMeta } from "../lib/store.js";
import { formPage, donePage, messagePage } from "../lib/pages.js";

export default async function handler(req, res) {
  const id = String(query(req).id || "").toLowerCase();   // the QR code is in capitals
  const meta = validId(id) ? await getMeta(id) : null;
  if (!meta) return html(res, 404, messagePage("Report not found", "Press REPORT on your Stream Deck for a new code."));
  if (meta.status === "submitted") return html(res, 200, donePage({ issue: meta.issue }));
  if (expired(meta)) return html(res, 410, messagePage("This link has expired", "Links last 48 hours. Press REPORT on your Stream Deck for a new code."));
  return html(res, 200, formPage({ id, meta }));
}
