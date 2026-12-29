// Turns the form and the stored log into a GitHub issue.

export const LIMITS = { descriptionMin: 20, descriptionMax: 6000, keyMax: 60, nameMax: 60 };
export const KINDS = { nothing: "A key does nothing", wrong: "A key shows the wrong thing", stopped: "Keys stopped or went blank", other: "Something else", idea: "An idea" };

const MEANINGLESS = /^(.)\1+$|^(test|testing|asdf|na|n\/a|none|nothing|help|bug|issue|error|broken|doesn'?t work|not working)[.!\s]*$/i;

export function validate(form) {
  const errors = {};
  const text = (k) => String(form[k] || "").trim();
  const values = { kind: Object.hasOwn(KINDS, text("kind")) ? text("kind") : "other", key: text("key").replace(/\s+/g, " "), description: text("description"), name: text("name").replace(/\s+/g, " ") };
  if (values.description.length < LIMITS.descriptionMin || MEANINGLESS.test(values.description)) errors.description = "Tell us a little more: what you pressed, and what happened.";
  else if (values.description.length > LIMITS.descriptionMax) errors.description = `Please keep it under ${LIMITS.descriptionMax} characters.`;
  if (values.key.length > LIMITS.keyMax) errors.key = "That's too long. Just the words on the key.";
  if (values.name.length > LIMITS.nameMax) errors.name = "That name is too long.";
  return { ok: Object.keys(errors).length === 0, errors, values };
}

export function issueTitle({ kind, key, description }, meta) {
  const what = kind === "other" || kind === "idea" ? description.split(/[\n.!?]/)[0].trim() : KINDS[kind] + (key ? `: ${key}` : "");
  const title = [meta.meta?.aircraft, what].filter(Boolean).join(": ");
  return title.length > 100 ? title.slice(0, 97) + "..." : title;
}

// The plugin's log: "2026-12-29 20:40:01.123 +08:00 [WRN] text", where a stack trace carries on over the next lines.
function entries(log) {
  const out = [];
  for (const line of String(log || "").split(/\r?\n/)) {
    const m = line.match(/^\d{4}-\d\d-\d\d (\d\d:\d\d:\d\d)\.\d+ \S+ \[(\w{3})\] (.*)$/);
    if (m) out.push({ time: m[1], level: m[2], text: m[3] });
    else if (out.length && line.trim() && !line.startsWith("=====")) out.at(-1).text += "\n" + line;
  }
  return out;
}

/** The last keys pressed. The plugin puts them first in the log, under a heading. */
export function presses(log) {
  const m = String(log || "").match(/^===== last keys pressed =====\n([\s\S]*?)(?=\n=====|$)/);
  return m ? m[1].trim() : "";
}

/** Names the sim didn't know. A wrong name is the usual reason why a key does nothing. */
export function refused(log) {
  const names = new Set();
  for (const { text } of entries(log)) {
    const m = text.match(/^Event "?([^"]+?)"? (?:is invalid|cannot be triggered)/) || text.match(/^The sim does not have "?([^"]+?)"? in /) || text.match(/^Cannot (?:read|switch|write) "?([^".]+?)"?(?:\.| because|$)/m);
    if (m) names.add(m[1]);
  }
  return [...names];
}

/** Every different warning and error once, then the last lines of all. */
export function excerpt(log, last = 40, maxChars = 30000) {
  const all = entries(log);
  const seen = new Map();
  for (const e of all) {
    if (!["WRN", "ERR", "FTL"].includes(e.level)) continue;
    const known = seen.get(e.text);
    if (known) known.count++;
    else seen.set(e.text, { ...e, count: 1 });
  }
  const line = (e) => `${e.time} [${e.level}] ${e.text}${e.count > 1 ? `  (${e.count} times)` : ""}`;
  const text = [...[...seen.values()].map(line), "", "Last lines:", ...all.slice(-last).map(line)].join("\n").trim();
  return all.length === 0 ? "" : text.length > maxChars ? text.slice(0, maxChars) + "\n[cut short]" : text;
}

function block(summary, text) {
  // A fence longer than any run of backticks in the text
  const fence = "`".repeat(Math.max(2, ...(text.match(/`+/g) || [""]).map((s) => s.length)) + 1);
  return `<details><summary>${summary}</summary>\n\n${fence}\n${text}\n${fence}\n\n</details>`;
}

// Words typed into the form must not notify people on GitHub
const quiet = (s) => String(s).replace(/@(?=\w)/g, "@\u200b");
const cell = (s) => quiet(s).replace(/[|<>`[\]]/g, " ").replace(/\s+/g, " ").trim();

export function issueBody({ values, meta, log, logUrl, retentionDays }) {
  const m = meta.meta || {};
  const names = refused(log);
  const rows = [["Aircraft", m.aircraft], ["Key", values.key], ["Plugin", m.plugin], ["Simulator", m.sim], ["Stream Deck", m.deck], ["Stream Deck app", m.app], ["Windows", m.windows]]
    .filter(([, v]) => v).map(([k, v]) => `| ${k} | ${cell(v)} |`);
  if (log) rows.push(`| Log | [${Math.max(1, Math.round(log.length / 1024))} KB](${logUrl}), kept ${retentionDays} days |`);
  const parts = [`**${KINDS[values.kind]}**`, quiet(values.description), "| | |\n|---|---|\n" + rows.join("\n")];
  if (names.length) parts.push("**Names the sim refused**\n\n" + names.slice(0, 40).map((n) => `- \`${n.replace(/`/g, "")}\``).join("\n"));
  if (presses(log)) parts.push(block("Last keys pressed", presses(log)));
  if (excerpt(log)) parts.push(block("Log", excerpt(log)));
  parts.push(`---\n_Sent with the REPORT key${values.name ? ` by ${cell(values.name).replace(/[*_]/g, "")}` : ""}. Report \`${meta.id}\`._`);
  return parts.join("\n\n");
}
