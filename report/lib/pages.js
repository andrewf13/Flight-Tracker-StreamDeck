// The phone pages. Plain HTML with no scripts. Dark, because people report from a dark cockpit.
import { escapeHtml as e } from "./http.js";
import { LIMITS, KINDS } from "./report.js";

const STYLE = `
:root{color-scheme:dark;--ink:#F2F6FA;--soft:#9DB0C2;--line:#33414F;--key:linear-gradient(#1E2731,#10161D);--blue:#5C9DFF;--green:#4BE38F;--red:#FF7A73}
*{box-sizing:border-box}
body{margin:0;background:#0A0E12;color:var(--ink);font:17px/1.5 system-ui,-apple-system,"Segoe UI",Roboto,sans-serif}
main{max-width:560px;margin:0 auto;padding:22px 18px 56px}
h1{font-size:1.6rem;line-height:1.2;margin:0 0 6px}
p{margin:0 0 14px}
.soft{color:var(--soft)}
form{margin-top:22px}
fieldset{border:0;margin:0;padding:0}
legend,.label{display:block;font-weight:650;margin:22px 0 8px;padding:0}
.kinds label{display:flex;align-items:center;gap:12px;min-height:50px;padding:8px 14px;margin-bottom:8px;background:var(--key);border:1px solid var(--line);border-radius:12px}
.kinds label:has(:checked){border-color:var(--green);box-shadow:inset 0 0 0 1px var(--green)}
input[type=radio]{width:20px;height:20px;margin:0;accent-color:var(--green)}
input[type=text],textarea{width:100%;font:inherit;color:inherit;background:#10161D;border:1px solid var(--line);border-radius:12px;padding:12px 14px}
textarea{min-height:8.5em;resize:vertical}
::placeholder{color:var(--soft);opacity:.75}
:focus-visible{outline:3px solid var(--blue);outline-offset:2px}
.err{color:var(--red);margin:6px 0 0}
button{width:100%;margin-top:26px;font:inherit;font-weight:700;color:#06210F;background:var(--green);border:0;border-radius:12px;padding:15px}
a{color:var(--blue)}
details{margin-top:22px;color:var(--soft)}
summary{cursor:pointer;padding:8px 0}
ul{margin:4px 0 0;padding-left:20px}
.done{font-size:2.6rem;font-weight:750;color:var(--green);margin:18px 0 4px}
.trap{position:absolute;left:-5000px}`;

function layout(title, inner) {
  return `<!doctype html><html lang="en"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1"><meta name="robots" content="noindex"><meta name="theme-color" content="#0A0E12">
<title>${e(title)}</title><style>${STYLE}</style></head><body><main>
${inner}
</main></body></html>`;
}

export function formPage({ id, meta, values = {}, errors = {} }) {
  const m = meta.meta || {};
  const err = (k) => (errors[k] ? `<p class="err" role="alert">${e(errors[k])}</p>` : "");
  const sent = [m.aircraft, m.plugin && `plugin ${m.plugin}`, m.sim, m.deck, m.app && `Stream Deck app ${m.app}`, m.windows].filter(Boolean);
  return layout("Report a problem", `
<h1>What went wrong?</h1>
<p class="soft">${m.aircraft ? `You're in the ${e(m.aircraft)}. ` : ""}The plugin's log is already attached.</p>
<form method="post" action="/api/report">
<input type="hidden" name="id" value="${e(id)}">
<div class="trap" aria-hidden="true"><label>Leave empty <input type="text" name="website" tabindex="-1" autocomplete="off"></label></div>
<fieldset class="kinds"><legend>Which is closest?</legend>
${Object.entries(KINDS).map(([k, text]) => `<label><input type="radio" name="kind" value="${k}" required${values.kind === k ? " checked" : ""}> ${e(text)}</label>`).join("\n")}
</fieldset>
<label class="label" for="key">Words on the key <span class="soft">(if it's about one)</span></label>
<input type="text" id="key" name="key" maxlength="${LIMITS.keyMax}" placeholder="LANDING" autocapitalize="characters" autocomplete="off" value="${e(values.key)}">
${err("key")}
<label class="label" for="description">What happened?</label>
<textarea id="description" name="description" required minlength="${LIMITS.descriptionMin}" maxlength="${LIMITS.descriptionMax}" placeholder="I pressed LANDING. The key turned green but the lights stayed off.">${e(values.description)}</textarea>
${err("description")}
<label class="label" for="name">Your name <span class="soft">(optional)</span></label>
<input type="text" id="name" name="name" maxlength="${LIMITS.nameMax}" autocomplete="nickname" value="${e(values.name)}">
${err("name")}
${err("form")}
<button type="submit">Send report</button>
</form>
<p class="soft" style="margin-top:14px">Anyone can read reports on GitHub, so leave out anything private.</p>
<details><summary>What's attached</summary><ul>
${sent.map((s) => `<li>${e(s)}</li>`).join("\n")}
<li>${meta.log_bytes ? `The plugin's log, ${Math.max(1, Math.round(meta.log_bytes / 1024))} KB, and the last keys you pressed` : "No log"}</li>
<li>Your Windows user name, e-mail and network addresses are taken out first</li>
</ul></details>`);
}

export function donePage({ issue }) {
  return layout("Report sent", `
<h1>Thanks, it's sent</h1>
<p class="done">#${e(issue.number)}</p>
<p>That's your report's number. The key shows it too.</p>
<p><a href="${e(issue.url)}">See it on GitHub</a></p>`);
}

export function messagePage(title, text) {
  return layout(title, `<h1>${e(title)}</h1><p>${e(text)}</p>`);
}
