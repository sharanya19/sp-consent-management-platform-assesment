# Notes

Video walkthrough: https://www.loom.com/share/970ba1c529414899997ca2de23c2bb34
Demo : https://drive.google.com/file/d/1VyObJLT-Y1BgQCA37cBb_dKwp4v58owa/view?usp=sharing

## What I changed and why

### SP-1431 – Visitors can't withdraw consent

**Problem:** Turning Marketing off and saving didn't stick. The web app only sent the categories that were switched on, and the API merged them into the old record, so the old "on" values stayed.

**Fix:**
- The API now **replaces** the saved choice instead of merging. Anything not sent counts as "off".
- The web app now sends **every** category, including the ones switched off.
- If the request has no `categories`, the API returns **400** instead of crashing.

This also fixed "Reject all", which used to change nothing for visitors who had already accepted.

### SP-1423 – Ask visitors again after 12 months

**Problem:** Consent never expired.

**Fix:**
- If consent is **12 months old or more**, the banner shows again and only necessary cookies are allowed until the visitor chooses again.
- The banner explains why: *"It's been a year — please review your cookie choices"*, just like it already did for a policy change.
- The service now uses the existing `IClock`, so the tests can use a fixed date.

### SP-1440 – Tidy up the cookie banner

**Problem:** The banner looked unfinished: default fonts, raw labels like `marketing`, plain buttons.

**Fix (only the banner component, no new dependencies):**
- A clean, light card with rounded corners, a soft shadow and clear text.
- Proper category names, with a small eye button to show or hide each description. This keeps the card compact.
- "Always on" label for necessary cookies, and switches for the rest.
- **Reject all** and **Accept all** look exactly the same, so neither choice is pushed on the visitor.
- Buttons stack on phone screens.

### Tests

- API: 18 tests pass (11 new). The test that was failing on purpose now passes.
- Web: 10 tests pass (6 new).
- `pnpm build` has no warnings.

## Assumptions

- Saving replaces the whole choice. A category that isn't sent means "not allowed".
- Sending `{"categories": {}}` is the same as "Reject all".
- Consent expires **at** 12 months (calendar months), not one day after.
- Consent imported from the old platform has no date, so it counts as expired and the visitor is asked again.
- If the policy changed **and** the consent is old, the banner says "policy changed".
- When the banner comes back, all switches start off. This matches how it already worked for policy changes.
- I didn't add any packages, so the "400 for missing categories" rule was checked by hand against the running API instead of with an automated test.

## Things I noticed but left alone

1. **The banner can't be reopened.** Once it closes, there's no "Cookie settings" button. GDPR Article 7(3) says withdrawing consent should be as easy as giving it, so this is a real gap. It's a new feature, so I kept it out to stay focused on the three tickets. It would be my first follow-up.
2. **No consent history.** Each save overwrites the last one, so you can't prove what a visitor agreed to before.
3. **Wrong comment in `Stores.cs`.** It says a missing record means "all allowed". The code (correctly) does the opposite.
4. **Unexpected saved data crashes the API.** An unknown category name in the database causes a 500 error.
5. **Imported consent loses its origin.** When a `v1-import` visitor saves again, the record just says `banner`.
6. **Old imported records are never cleaned up.** The retention check skips records without a date.
7. **No errors are shown to visitors.** If loading or saving fails, the banner doesn't say so.
8. **Privacy and security.** Anyone can read or change any visitor's consent, and visitor ids appear in the request logs.
9. **The Demo Shop page is unstyled.** I left it alone because it stands in for the customer's site.
10. **Switch colour.** The green "on" switch is a little low on contrast. A darker green (`#248a3d`) would fix it with a one-line change.
11. **Seed data dates are fixed,** so `visitor-recent` will itself be "a year old" in November 2027.

## How I used AI

Full session transcript: [AI_SESSION_TRANSCRIPT.md](AI_SESSION_TRANSCRIPT.md)

_To be written in my own words. Outline of what I did:_

- Used Claude Code to explore the repo and trace how consent is loaded, shown and saved.
- Asked it for a plan for each ticket and reviewed the plan before any code was written.
- Did the tickets one at a time: plan → my approval → code → tests → I checked it myself → commit.
- Questioned its suggestions along the way (for example the empty and `null` request cases, and the GDPR reasoning for equal buttons).
- Made the design decisions myself (light card, eye buttons, equal Reject/Accept buttons) and had it check them in the browser on desktop and phone.
- Kept anything outside the three tickets as a note instead of a fix.
