import { html } from "../lib/http.js";
import { messagePage } from "../lib/pages.js";

export default function handler(req, res) {
  return html(res, 200, messagePage("Flight Tracker problem reports", "Press the REPORT key on your Stream Deck. It turns into a code to scan with your phone."));
}
