# Problem reports

The small website behind the REPORT key. It runs on Vercel.

1. You press REPORT. The plugin cleans its log and sends it here.
2. The key turns into a QR code. Your phone opens a form.
3. What you write becomes an issue in this repository, with the aircraft, versions, last keys pressed, names the sim refused, and the useful part of the log.
4. The key shows the issue number.

| Address | Used by | What it does |
|---|---|---|
| `POST /api/upload` | plugin | Stores the log and returns the link and its QR code |
| `GET /api/status?id=` | plugin | `pending`, `submitted` with the issue number, or `expired` |
| `/r/<id>` | phone | The form. `/R/<ID>` works too, because QR codes in capitals are smaller. |
| `POST /api/report` | phone | Makes the issue |
| `/l/<id>` | anyone with the issue | The whole log, once the report has been sent |

## What is kept

- A report nobody finishes: deleted after 3 days. The link stops working after 48 hours.
- The whole log of a sent report: deleted after 90 days (`LOG_RETENTION_DAYS`).
- The issue stays.

## Settings in Vercel

| Name | Value |
|---|---|
| `GITHUB_REPO` | `andrewf13/Flight-Tracker-StreamDeck` |
| `GITHUB_TOKEN` | A fine-grained GitHub token for this repository only, with **Issues: Read and write** |
| `BLOB_READ_WRITE_TOKEN` | Added by Vercel with the Blob store |

Redeploy after changing one. Issues must be turned on in the repository's settings.

## Work on it

```
npm install
npm test
node test/serve-local.js 3000
```

The last one runs the site with a pretend GitHub. Start the plugin with `FLIGHT_TRACKER_REPORT_URL=http://127.0.0.1:3000` to use it.

Based on the report service of [Granary](https://github.com/SoutherlyApps/granary) (MIT, SoutherlyApps).
