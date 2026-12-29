// POST /api/report  (the phone form) -> files the GitHub issue
import { readBody, html, validId, expired, baseUrl } from "../lib/http.js";
import { getMeta, putMeta, getLog, keepSubmitted, RETENTION_DAYS } from "../lib/store.js";
import { formPage, donePage, messagePage } from "../lib/pages.js";
import { validate, issueTitle, issueBody } from "../lib/report.js";
import { redact } from "../lib/redact.js";
import { createIssue } from "../lib/github.js";

export default async function handler(req, res) {
  if (req.method !== "POST") return html(res, 405, messagePage("Not allowed", "Use the form."));
  let form;
  try {
    form = await readBody(req);
  } catch {
    return html(res, 400, messagePage("Something went wrong", "The form could not be read. Please try again."));
  }
  const id = String(form.id || "");
  const meta = validId(id) ? await getMeta(id) : null;
  if (!meta) return html(res, 404, messagePage("Report not found", "Press REPORT on your Stream Deck for a new code."));
  if (meta.status === "submitted") return html(res, 200, donePage({ issue: meta.issue }));
  if (expired(meta)) return html(res, 410, messagePage("This link has expired", "Press REPORT on your Stream Deck for a new code."));
  if (form.website) return html(res, 400, messagePage("Not sent", "Please try again."));  // only a robot fills this in
  const check = validate(form);
  if (!check.ok) return html(res, 422, formPage({ id, meta, values: check.values, errors: check.errors }));
  const values = Object.fromEntries(Object.entries(check.values).map(([k, v]) => [k, redact(v)]));
  const log = await getLog(id);
  try {
    const issue = await createIssue({
      title: issueTitle(values, meta),
      body: issueBody({ values, meta, log, logUrl: `${baseUrl(req)}/l/${id}`, retentionDays: RETENTION_DAYS }),
      labels: ["from-deck"],
    });
    Object.assign(meta, { status: "submitted", submitted: new Date().toISOString(), issue, retention_days: RETENTION_DAYS });
    await putMeta(id, meta, RETENTION_DAYS);
    await keepSubmitted(id);
    return html(res, 200, donePage({ issue }));
  } catch (err) {
    return html(res, err.status || 502, formPage({ id, meta, values: check.values, errors: { form: `${err.message} Your text is still here. Try again in a minute.` } }));
  }
}
