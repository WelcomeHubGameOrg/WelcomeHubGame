# RECYCLING MINIGAME — RULES & SPEC (READ THIS FIRST)

> **To Claude (CLI / Claude Code):**
> This file is the single source of truth for the Recycling minigame.
> 1. Read this whole file **before** doing anything else in every session.
> 2. Follow it strictly. If a user request conflicts with this file, **stop and ask** the user before acting.
> 3. Whenever a new feature, rule, item, screen or technical decision is added to the game, **update this file in the same change** (and add a line to the Changelog at the bottom). Code and this file must never disagree.
> 4. If something is not covered here and the answer is not obvious from the codebase, **ask** instead of guessing.

---

## 0. Bootstrap (do once, then mark as done in the Changelog)

1. Inspect the repository and find how existing minigames are organised (look at `minigame/Hiking`, `SelfCheckoutMinigame`, `StoryMode`, the `MainMap` scene, `PlayerSessionManager`). Record findings in **§9.6 Integration findings**.
2. Decide the minigame folder following the existing convention. Default if no convention exists: `WelcomeHubGame/Assets/Minigames/Recycling/`.
3. Move this file into that folder.
4. Create `CLAUDE.local.md` in the repository root containing exactly one line:
   `Before any task, read and follow <path-to>/RECYCLING_GAME_RULES.md`
   Then add `CLAUDE.local.md` to `.git/info/exclude` (NOT to the shared `.gitignore`) so it is never committed.
5. Confirm Unity version in `ProjectSettings/ProjectVersion.txt` matches the team version (**6000.3.22f**). If not, stop and tell the user.

---

## 1. Hard rules (never break these)

### 1.1 Scope of changes
- Only create/modify files inside the Recycling minigame folder.
- **Do not modify** shared scenes (`MainMap`, other minigames' scenes), shared scripts, `ProjectSettings/`, `Packages/manifest.json`, render pipeline assets, or other people's folders **unless the user explicitly asks** and confirms. If integration needs a change outside the folder, describe the exact change and ask first.
- Do not add new packages/plugins without asking.
- Do not rename or move existing team assets.

### 1.2 Git
- Never commit or push to `main`. Work on `minigame/recycling` or a feature branch `feature/recycling-<description>` / `bugfix/recycling-<description>` created from it.
- Commit small and often, with clear messages: `Recycling: <what changed>`.
- Always commit `.meta` files together with their assets.
- Binary assets (png, wav, mp3, ttf…) must go through Git LFS — check `.gitattributes` covers them before committing.
- Do not commit: `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Builds/`, `.DS_Store`.
- Never force-push.

### 1.3 Code
- C#, Unity 6 (6000.3.22f), 2D, Universal Render Pipeline as configured by the team.
- All scripts in namespace `WelcomeHub.Minigames.Recycling`.
- No hard-coded gameplay data in scripts: items, bins, scores, timings, prices live in **ScriptableObjects** (see §9).
- No `FindObjectOfType` / `GameObject.Find` in Update loops. Use serialized references or events.
- No `static` mutable state except a clearly documented singleton if the team pattern requires it.
- Keep classes small and single-purpose. Comments are short `//` lines in plain English, only where the name does not already say it: explain why, not what. No `///` blocks and no § references in code (changed 2026-12-15, user decision).
- Must compile with **zero errors and zero new warnings**.

### 1.4 WebGL constraints (target platform)
- No `System.Threading` threads, no `System.IO` file writes, no blocking calls.
- No `Application.Quit()` reliance (does nothing in browser).
- Use `PlayerPrefs` only if persistence is really needed.
- Audio must start only after a user click (browser autoplay rules).
- Keep textures small (max 1024 px, compressed); total minigame assets target < 10 MB.
- Must run at stable 60 fps in Chrome on a normal laptop.

### 1.5 Content
- All in-game text in **English**. Finnish words (bin names) shown in Finnish **with English subtitle**, e.g. `Biojäte — Biowaste`.
- Real-world facts (sorting rules, deposit values) must match official sources: HSY (hsy.fi), HOAS sorting guide, Palpa (palpa.fi). If unsure about a fact, mark it `// TODO verify` and list it in §12 Open questions. **Never invent a rule.**
- Tone: friendly, light humour, never mocking international students.

---

## 2. Project context

- Parent project: **Metropolia Welcoming Game** — web-based 2D game for new international students at Metropolia UAS. Each team member builds a minigame about Finnish student life.
- Engine: Unity 2D, target WebGL, CI via GitHub Actions (GameCI). PRs into `main` require Code Owner review + green pipeline.
- Other minigames (avoid overlap): Sauna, Hiking, Self Check-out, Public Transport, Finnish Winter (clothing layers), Sleeping (HOAS apartment), Climbing stairs, Karaoke, Disc Golf, Story Mode.
- Team agreement: simple controls, playable by "anyone".

---

## 3. Game concept

**Working title:** *The Morning After — Recycling at HOAS*

**Pitch:** The morning after a student party in a HOAS apartment, the room is full of cans, bottles, pizza boxes and leftovers. The housing inspection arrives soon. The player must sort everything into the correct Finnish recycling bins before time runs out. Deposit (pantti) bottles and cans go to the return machine — that money becomes a cheap student lunch.

**Learning goals (what a player should remember after playing):**
1. Finnish apartment buildings sort waste into 7 bins: Sekajäte, Biojäte, Muovi(pakkaukset), Lasi, Metalli, Paperi, Kartonki.
2. Bottles and cans with the pantti mark are returned to a store machine for money — not thrown in bins.
3. Common traps: drinking glass is mixed waste (not glass), milk cartons go to cardboard, receipts go to mixed waste, coffee grounds and paper towels go to biowaste, batteries and electronics go to special collection.

**Why it is student culture:** student party aftermath, HOAS student housing, collecting pantti as student pocket money, cheap student lunch.

---

## 4. Core gameplay loop

1. Intro screen → short story text (2–3 lines) → **Start** button (this click also unlocks audio).
2. Items appear one at a time on a conveyor/"pile" area at the top of the screen.
3. Player **drags** the item and **drops** it on one of the 8 targets at the bottom:
   7 bins + 1 **Pantti return machine**.
4. Result:
   - **Correct** → green flash, positive sound, `+points`, combo +1. If it was a pantti item into the machine → add deposit money.
   - **Wrong** → red flash, negative sound, combo reset, a **feedback card** shows 1 short sentence: *"Drinking glasses are mixed waste — only glass packaging goes to Lasi."* The game does not pause; the card fades after ~2.5 s.
   - **Item not sorted before it reaches the end of the conveyor** → counts as a miss (same as wrong, explanation shown).
5. Round ends when the timer reaches 0, **or immediately when the mess meter is full** ("Inspection failed!", see §4.4). Items keep coming until then (see "Refill" in §4.1), so the final rush is always busy.
6. End screen (see §7.3).

### 4.1 Round structure (MVP = 1 round; levels are post-MVP)
| Parameter | MVP value | Where configured |
|---|---|---|
| Round duration | 90 s | `RoundConfig` |
| Refill | When the first batch runs out, a refill batch of 20 items is appended (no guaranteed items, at least 4 pantti, same pantti spacing, including across the batch boundary). This repeats until time is up. About 60 items spawn in a 90 s round. | `RoundConfig` (`refillBatchSize`, `refillMinPantti`) |
| First batch | 45 items (all of them spawn before the rush ends, so the can bag always appears): every **guaranteed item** (1 × can bag), then at least 10 more pantti items, at least 3 "trap" items, and a random fill. Pantti items may repeat when the pool has fewer unique pantti items than required (a party leaves many identical cans). | `RoundConfig` |
| Belt speed | 120 px/s at the start, rising linearly to 170 px/s at the end of the round (reference-canvas pixels; about 13.7 s → 9.7 s to cross a 1920-wide belt). All items share one belt speed, so spacing never changes. | `RoundConfig` |
| Final rush | During the **last 20 s** the belt speed is multiplied by **1.5** (about 238 px/s at 70 s, reaching 255 px/s at the end). The timer turns red when the rush starts (the HUD low-time warning uses the same 20 s). | `RoundConfig` (`rushDuration`, `rushSpeedMultiplier`) |
| Spawning | **Continuous, nose-to-tail:** the next item spawns as soon as the last spawned item has moved `itemWidth + 20 px` from the belt start. There is no spawn timer and no max-on-screen limit; a full belt limits itself. | `RoundConfig` (`itemGap`) |
| Pantti spacing | Two pantti items are never next to each other in the spawn order: at least `minGapBetweenPantti` = 1 non-pantti item between them. Extra gaps are random (stars-and-bars distribution), so the rhythm is unpredictable. If there are too few non-pantti items, the gap shrinks automatically. | `RoundConfig` |

### 4.2 Scoring
| Event | Points |
|---|---|
| Correct sort | +100 |
| Combo bonus | +20 × (combo − 1), capped at +200 (reached at x11; raised from +100 at x6 on 2026-11-30 so long streaks keep paying off) |
| Wrong sort | −50 (score never below 0) |
| Missed item | −50 |

There is no time bonus: the round always runs the full 90 s.
Star rating on end screen: ≥ 90% correct = 3 stars, ≥ 70% = 2, ≥ 40% = 1, else 0.
"% correct" = correct ÷ (correct + wrong + missed), i.e. out of the items the player had to handle.
When the timer hits 0, items still on the conveyor are removed without penalty and do not count in the percentage.
Win rule for `MinigameController.Finish(won)`: a finished round with ≥ `minStarsToWin` stars (default 1). Leaving before the round ends = not won.
All numbers live in `RoundConfig` — never in code.

### 4.3 Pantti money
- Each pantti item has a deposit value stored in its `WasteItemData`.
- Default values (**must be verified on palpa.fi before release**, tracked in §12):
  - Can: 0.15 €
  - Plastic bottle ≤ 0.35 l: 0.10 €
  - Plastic bottle 0.35–1.0 l: 0.20 €
  - Plastic bottle > 1.0 l: 0.40 €
  - Glass bottle (pantti): 0.10 €
- Pantti item thrown into Metalli/Muovi/Lasi bin = **wrong** (feedback: "This has a deposit — return it to the store machine and get money back!").
- **Money balance target:** a near-perfect round must reach one student lunch (2.95 €). With the defaults there are 11 pantti items in a 45-item round: the can bag (1.50 €) plus 10 regular items averaging about 0.175 €, about **3.25 € in total**. Missing the can bag, or about 2 regular pantti items, drops the player below one lunch. Refill batches add roughly 3–4 more pantti items (about +0.60 €), so a near-perfect round gives about 3.8 €. Deposit values stay real; balance is tuned only through item counts, never by inventing deposit values.
- Pantti money is kept even if the inspection fails (the bottles were really returned), but a failed round stops early, so less money is collected.
- End screen converts money into "student lunches": `lunches = floor(totalMoney / studentLunchPrice)`. `studentLunchPrice` is a config value (verify current Metropolia/Kela student lunch price; mark TODO until verified).

### 4.4 Mess meter (inspection)
Purpose: stop the "only grab the pantti, ignore the rest" strategy; the room must be cleaned, not just looted.
| Event | Mess |
|---|---|
| Missed item | +1 |
| Wrong sort | +1 |
| Correct sort | −0.25 (never below 0) |
- Meter max = 10. When it is full, the round ends immediately with **"Inspection failed!"**: `Won = false` regardless of stars; the end title changes; the sad theme plays (§10).
- Expected effect: ignoring all non-pantti items (about 3 of 4 items) fills the meter in about 20–25 s, at roughly 1 € collected, which is below one lunch.
- HUD: a "Mess" bar under the top bar, from green to red as it fills.
- Numbers live in `RoundConfig` (`messMax`, `messPerMiss`, `messPerWrong`, `messCleanPerCorrect`). This is a game mechanic, not a real HOAS rule; no fines or fees are shown.

---

## 5. Targets (bins + machine)

| ID | Display name | English subtitle | Accepts (summary) |
|---|---|---|---|
| `Bio` | Biojäte | Biowaste | food leftovers, fruit/veg peels, fish bones, coffee grounds + filter, tea bags, paper towels, napkins, tissues, plant parts and wilted flowers |
| `Kartonki` | Kartonki | Cardboard | milk/juice cartons (empty, flattened), pizza boxes (no food leftovers), cereal boxes, paper bags, toilet-roll tubes, egg cartons, corrugated cardboard |
| `Paperi` | Paperi | Paper | newspapers, magazines, flyers, envelopes (also with windows), printer paper. Not paper bags, receipts or gift wrap |
| `Lasi` | Lasi | Glass packaging | non-deposit glass bottles and jars (empty) |
| `Metalli` | Metalli | Metal | food tins, aluminium foil, tealight cups, metal lids and caps, non-deposit cans, empty aerosol cans, small metal objects |
| `Muovi` | Muovipakkaukset | Plastic packaging | clean plastic packaging: yoghurt cups, plastic bags, food trays, shampoo bottles, coffee bags, chip bags |
| `Seka` | Sekajäte | Mixed waste | drinking glass, porcelain and ceramics, receipts, dirty packaging, cigarette butts, clay cat litter, gift wrap, vacuum cleaner bags, incandescent/halogen bulbs, candle leftovers, hygiene products |
| `Pantti` | Pantti machine | Deposit return | cans and bottles with the pantti mark |

Out of MVP but may appear as "special" items later: batteries, small electronics, medicine → feedback "take to special collection point" (separate target or auto-explain).

Source of bin set: HOAS sorting guide lists 7 bins: Sekajäte, Biojäte, Muovipakkaukset, Lasi, Metalli, Paperi, Kartonki.

---

## 6. Item database (MVP: ≥ 24 items; now 53)

Each item = one `WasteItemData` asset. Columns map 1:1 to fields.

| id | Name (EN) | Correct target | Pantti € | Trap? | Feedback when wrong |
|---|---|---|---|---|---|
| banana_peel | Banana peel | Bio | – | no | Food waste and peels go to Biojäte. |
| pizza_leftover | Leftover pizza slice | Bio | – | no | Leftover food is biowaste. |
| coffee_grounds | Coffee grounds & filter | Bio | – | yes | Coffee grounds and the paper filter both go to Biojäte. |
| paper_towel | Used paper towel | Bio | – | yes | Kitchen paper and napkins are biowaste, not paper. |
| tea_bag | Tea bag | Bio | – | no | Tea bags go to Biojäte. |
| pizza_box | Empty pizza box | Kartonki | – | yes | Pizza boxes are cardboard — remove the leftovers first. |
| milk_carton | Milk carton | Kartonki | – | yes | Milk and juice cartons go to Kartonki, not Paperi. |
| cereal_box | Cereal box | Kartonki | – | no | Cardboard packaging goes to Kartonki. |
| toilet_roll | Toilet-roll tube | Kartonki | – | no | Cardboard tubes go to Kartonki. |
| newspaper | Newspaper | Paperi | – | no | Newspapers go to Paperi. |
| flyer | Party flyer | Paperi | – | no | Flyers and printed paper go to Paperi. |
| jam_jar | Empty jam jar | Lasi | – | no | Glass jars go to Lasi. |
| wine_bottle | Wine bottle | Lasi | – | yes | No pantti mark → glass packaging bin. |
| drinking_glass | Broken drinking glass | Seka | – | yes | Drinking glasses are mixed waste — only glass packaging goes to Lasi. |
| tuna_tin | Tuna tin | Metalli | – | no | Food tins go to Metalli. |
| alu_foil | Aluminium foil | Metalli | – | no | Clean foil is metal. |
| tealight | Tealight cup | Metalli | – | yes | Tealight cups are metal. |
| yoghurt_cup | Rinsed yoghurt cup | Muovi | – | no | Clean plastic packaging goes to Muovi. |
| plastic_bag | Plastic shopping bag | Muovi | – | no | Plastic bags go to Muovi. |
| receipt | Store receipt | Seka | – | yes | Receipts are thermal paper → mixed waste. |
| cig_butt | Cigarette butt | Seka | – | no | Cigarette butts go to Sekajäte. |
| beer_can | Beer can | Pantti | 0.15 | yes | This can has a deposit — return it for money! |
| soda_bottle_small | Soda bottle 0.33 l | Pantti | 0.10 | no | Deposit bottle → return machine. |
| soda_bottle_15 | Soda bottle 1.5 l | Pantti | 0.40 | no | Deposit bottle → return machine. |
| energy_can | Energy drink can | Pantti | 0.15 | no | Deposit can → return machine. |
| lonkero_can | Lonkero long drink can | Pantti | 0.15 `TODO verify` | no | Lonkero cans have a deposit — return them for money! |
| cider_can | Cider can | Pantti | 0.15 `TODO verify` | no | Deposit can → return machine. |
| water_bottle_05 | Water bottle 0.5 l | Pantti | 0.20 `TODO verify` | no | Plastic deposit bottles go to the return machine, not Muovi. |
| beer_bottle_glass | Glass beer bottle | Pantti | 0.10 `TODO verify` | yes | Glass bottles with the pantti mark go back to the store, not to Lasi. |
| can_bag | Bag of 10 empty cans | Pantti | 1.50 (10 × 0.15) `TODO verify` | no | Every can in the bag has a deposit — return the whole bag! |
| orange_peel | Orange peel | Bio | – | no | Fruit and vegetable peels go to Biojäte. |
| fish_bones | Fish bones | Bio | – | no | Fish bones are biowaste. |
| wilted_flowers | Wilted flowers | Bio | – | no | Plant parts and wilted flowers go to Biojäte. |
| used_tissue | Used tissues | Bio | – | yes | Tissues and napkins are soft paper: Biojäte, not Paperi. |
| egg_carton | Egg carton | Kartonki | – | no | Egg cartons go to Kartonki. |
| paper_bag | Paper bag | Kartonki | – | yes | Paper bags go to Kartonki, not Paperi. |
| cardboard_box | Delivery box | Kartonki | – | no | Corrugated cardboard boxes go to Kartonki. Flatten them first. |
| juice_carton | Juice carton | Kartonki | – | yes | Juice cartons go to Kartonki, even with an aluminium lining. |
| envelope | Window envelope | Paperi | – | yes | Envelopes go to Paperi, even with a plastic window. |
| magazine | Magazine | Paperi | – | no | Newspapers and magazines go to Paperi. |
| lecture_notes | Printed lecture notes | Paperi | – | no | Copy paper and printouts go to Paperi. |
| bottle_caps | Metal bottle caps | Metalli | – | no | Metal lids and caps go to Metalli. |
| aerosol_can | Empty deodorant spray | Metalli | – | yes | An empty aerosol can (no sloshing, no hissing) goes to Metalli. |
| frying_pan | Old frying pan | Metalli | – | yes | Small metal objects like a frying pan go to Metalli. |
| coffee_bag | Empty coffee bag | Muovi | – | yes | Coffee bags look like metal but go to Muovipakkaukset. |
| chip_bag | Empty chip bag | Muovi | – | yes | Chip bags are plastic packaging, even with the shiny inside. |
| cat_litter | Clay cat litter | Seka | – | yes | Clay cat litter does not compost: it goes to Sekajäte. |
| gift_wrap | Gift wrapping paper | Seka | – | yes | Strongly coloured gift wrap is mixed waste, not Paperi. |
| broken_mug | Broken coffee mug | Seka | – | yes | Porcelain and ceramics are mixed waste, never Lasi. |
| light_bulb | Old light bulb | Seka | – | yes | Incandescent and halogen bulbs are mixed waste. LEDs go to e-waste. |
| vacuum_bag | Vacuum cleaner bag | Seka | – | no | Vacuum cleaner dust bags go to Sekajäte. |
| candle_stub | Candle stub | Seka | – | yes | Candle leftovers are mixed waste. Only the tealight cup is Metalli. |
| cotton_swabs | Cotton swabs | Seka | – | no | Hygiene products like cotton swabs go to Sekajäte. |

`can_bag` is a **guaranteed item** (`RoundConfig.guaranteedItems`): it appears exactly once per round and is **not** in the random `itemPool`. It is a gameplay simplification of returning 10 cans one by one; its value is 10 × the can deposit.

The 23 items from `orange_peel` to `cotton_swabs` were added on 2026-12-09 and checked against the HSY sorting pages (biowaste, carton and cardboard, paper, glass, metal, mixed waste; hsy.fi, read 2026-12-09). Two rest on weaker evidence: `chip_bag` (HOAS sorting info pack as quoted by a search result, plus HSY's metal page sending "plastic and coffee bags" to plastic collection; HSY's plastic page could not be opened) and `frying_pan` (HSY waste guide entry seen only as a search result). Both are listed in §12. They are not pantti items, so the money balance (§4.3) is unchanged.

Rules for adding items: verify the rule against HSY/HOAS, add the row here first, then create the asset. Every item must have a feedback sentence (max ~90 characters).

---

## 7. Screens & UI

### 7.1 Flow
`IntroScreen → (Tutorial overlay, first play only) → GameScreen → EndScreen → [Play again | Back to map]`
- "First play" is remembered with `PlayerPrefs` key `recycling.tutorialSeen`.
- Play again / Restart restart the round in place (no scene reload, intro is skipped).

### 7.2 Game screen layout (16:9, reference 1920×1080, scales with Canvas Scaler "Scale With Screen Size", screen match mode **Expand** so the whole 1920×1080 layout always fits and other aspect ratios only add space at the edges; changed from "match 0.5" on 2026-11-30 because wide/short windows overlapped the feedback card with the belt)
- Top bar: timer (left, caption "Inspection in"), score + combo (centre), pantti money € on a paper slip (right), pause button ("II").
- Under the bar: the Mess bar on a small paper plate (§4.4).
- Middle: rubber conveyor belt with steel rails where items appear and move left → right; hazard stripes mark the end.
- Bottom: 8 targets in one row. Each is a sorting sign on the wall (bin colour, Finnish name + English subtitle) with the bin standing under it on the floor. The whole column is the drop area.
- Feedback card: a paper note above the targets, auto-hides.
- Look of all of this: §10 "Waste-room look".

### 7.2.1 Combo feedback (approved by user 2026-11-30, implemented)
Goal: the longer the streak, the stronger the feedback, so the player wants to keep it going. Visual and audio only; scoring follows §4.2.
| Combo | Display | Effects |
|---|---|---|
| x2–x4 | combo sticker "Combo x2", "x3"… above the bins; the sticker goes from white to yellow | counter pops on every increase; floating "+points" rises from the drop point |
| x5–x9 | orange, bigger; stamp "NICE SORTING x5" (green ink) the first time x5 is reached | more confetti from the bin; small rattle (a few px, 0.2 s) when the stamp hits |
| x10+ | red, largest, the sticker swings; stamp "SORTING PRO x10" (red ink) | dense confetti; stamp and rattle at every milestone (x10, x15, x20…) |
| Combo lost (≥ x3, wrong or missed) | the counter breaks and falls, with "Combo lost" | short "deflate" sound |
- **Milestone stamp (changed 2026-12-09, user: the red "On fire!" text, the glow and the milestone sound looked and sounded generic):** the milestone is no longer floating text over the belt. A paper slip with a stamped frame and text is slammed onto the wall between the belt and the signs (so it never covers the items), the wall rattles and scraps fly when it hits, and after about 1.5 s it drops off. The counter is a paper sticker with the caption "Combo" (tier = sticker colour **and** size, text always dark or white for contrast). The screen-edge glow and the colour pulse are removed.
- Pitch of the correct cue keeps rising with the combo (§10). Every milestone (x5, x10, x15…) plays the stamp hitting the wall: a wooden thump plus a paper slap (Kenney `impactWood_medium_000` + `bookPlace2`, CC0, already in the project), timed to the impact. The Pizzicato jingle is no longer used here.
- All thresholds, sizes and colours live in `Data/ComboFeedbackConfig_Default.asset` (referenced from `RoundConfig.comboFeedback`). The counter shows from x1. Milestone sound = `comboMilestone` + `comboMilestonePaper`, combo lost = Kenney `minimize_003` (both CC0, swappable in `RecyclingAudioSet_Default`). The shake moves `GameRoot` only; the background, top-bar bleed and floor stay still, so no edges are revealed.

### 7.2.2 Physical feel of the effects (user request 2026-12-09, implemented)
Goal: effects should feel like objects being handled, not like glows on a screen. Looks only; no rule, score or timing of the game changes. The numbers live in the effect scripts (`ItemVisual`, `SortTarget`, `ComboFeedback`, `HUDController`, `EndScreen`, `FeedbackCard`); curves are in `Ease`.
| Moment | What happens |
|---|---|
| Item appears | pops onto the belt (grows past its size and settles) and lies a few degrees crooked, each item differently |
| Item carried | grows a little and leans against the direction it is moved; squashes briefly when put back on the belt |
| Correct sort | the item drops into the bin in a short arc and shrinks; as it lands the bin squashes onto the floor and springs back, the sign pulses, and paper confetti in the bin's colour is thrown out and tumbles down. The green flash is only a light tint |
| Wrong sort | the bin shakes sideways ("no") and throws the item back out: it flies up, spins and falls off the screen; red tint |
| Missed item | tumbles off the end of the belt instead of vanishing |
| Belt | the rubber surface scrolls at the real belt speed (also faster in the rush) and stops with the round |
| Combo | the counter and "+points" spring in and sit slightly tilted; the milestone banner springs in; the shake is a short rattle, not a random flicker. The round "sparkles" of §7.2.1 are replaced by the confetti (same counts per tier) |
| HUD | score counts up and bumps on a gain; the pantti amount bumps when money comes in; the mess bar flashes when the mess grows; the timer beats once a second during the rush |
| Feedback card | slaps onto the wall (pops in, short rattle) before fading as before |
| End screen | earned stars pop in one after another and the score counts up |
| Buttons | the face sinks onto its edge while pressed |
- While the game is paused the in-game animations freeze with it.

### 7.3 End screen
- Stars, final score, correct/wrong/missed counts.
- Pantti money total → "That's **N** student lunches!"
- A small line **always** explains the price: "(One student lunch costs €2.95, €X more to go!)" when N is 0, otherwise "(…, €X left over)". Changed 2026-11-30 at the user's request (it used to show only when N was 0).
- "You learned" list: the feedback sentences of the items the player got wrong (max 5, no duplicates).
- **Online top scores (user decision 2026-12-09):** like Hiking, Blueberry, Self Check-out and Bottle Return, a finished round sends its score to the team backend (`MinigameApiClient.SubmitScoreAsync`) and the end screen shows the top `leaderboardCount` (5) to the right of the "You learned" list, with the current player marked "(you)". Leaving before the round ends sends nothing. A failed inspection still sends its score. If no player is saved on the device (scene started without the main menu) nothing is sent, but the list is still shown; in the **Unity editor only**, a test player `EditorTester_<number>` is registered once instead, so the scene can be tested on its own (same as Self Check-out). Backend errors never block the game: the list says "Not available right now."
  - **Switched on 2026-12-09 with backend id 6** (`RoundConfig.minigameId`; 0 would switch it off: nothing sent, list not built). History: On 2026-12-09 the backend listed ids 1 Hiking, 2 Blueberry, 3 SelfCheckout, 4 BottleReturn, 5 StairsOfMalmin; "Recycling" must be added by the backend owner, then the id goes into `RoundConfig_Default` (§12).
- Buttons: **Play again**, **Back to map** (uses the team's scene-return method from §9.6).

### 7.4 Pause
Pause button and `Esc` key: freezes timer and spawning (`Time.timeScale = 0` only if it doesn't break shared systems — check §9.6), shows Resume / Restart / Back to map.

---

## 8. Controls & accessibility
- Mouse drag-and-drop and touch drag (use Unity UI `IBeginDragHandler/IDragHandler/IEndDragHandler` or the Input System pointer — follow whatever input system the project already uses).
- Dropped outside any target → item snaps back to its **current** conveyor position (no penalty). The belt keeps moving while an item is held, so items keep their spacing and never overlap. If the item reached the end of the belt while held, it counts as missed when released outside a target.
- Targets highlight while an item hovers over them.
- Colour is never the only signal: every bin has an icon + text.
- Minimum touch target 80 px at reference resolution.
- Font size ≥ 28 px at reference resolution for body text.
  Exception: the Finnish bin heading auto-sizes 36 → 24 px so long names (`Muovipakkaukset`) fit one row of 8 targets; the English subtitle stays 28 px.
- Pause key `Esc` uses the legacy Input Manager (project input handling = Both), with an Input System fallback. UI uses `StandaloneInputModule` (created only if the scene has no EventSystem).

---

## 9. Technical architecture

### 9.1 Folder structure (inside the minigame folder)
Minigame folder: **`WelcomeHubGame/Assets/Minigames/Recycling/`**.
Scene exception (user decision 2026-11-29): the scene stays at **`Assets/Scenes/Recycling.unity`** (created by the user before the spec). It only contains the default camera/light and one `RecyclingGame` object with `RecyclingGameManager` (refs: `RoundConfig_Default`, `RecyclingAudioSet_Default`).
```
Recycling/
  RECYCLING_GAME_RULES.md   (this file)
  Scripts/
    Core/      RecyclingGameManager.cs, GameState.cs, RoundController.cs, RoundItemPicker.cs, RoundResult.cs,
               ScoreSystem.cs, PanttiWallet.cs, RecyclingAudioPlayer.cs, RecyclingHighscores.cs
    Items/     WasteItem.cs, ItemSpawner.cs, ConveyorMover.cs, DraggableItem.cs, ItemVisual.cs
    Targets/   SortTarget.cs
    UI/        RecyclingUiBuilder.cs, UiFactory.cs, HUDController.cs, FeedbackCard.cs, EndScreen.cs,
               IntroScreen.cs, PauseMenu.cs, ComboFeedback.cs, Ease.cs, PressButton.cs
    Data/      WasteItemData.cs, TargetData.cs, RoundConfig.cs, WasteCategory.cs, RecyclingAudioSet.cs
  Data/
    Items/     Item_<id>.asset (one per item)
    Targets/   Target_<Category>.asset
    RoundConfig_Default.asset
    RecyclingAudioSet_Default.asset   (sound and music IDs of the shared libraries, §10)
  Art/         CREDITS.md; Items/, Bins/, UI/, Fonts/ (Barlow Semi Condensed + OFL.txt)
  Tools~/      sticker.py (offline script that makes the sticker cut-outs; ignored by Unity)
  Audio/       (all CC0 .ogg, see §10)
    Music/     party_theme, party_theme_sad + licence file
    Kenney/    material/action sounds, Jingles/ + License_*.txt files
```
**UI is built in code** (`RecyclingUiBuilder` + `UiFactory`, the same approach as the Blueberry minigame's `UiKit`) instead of prefabs. That keeps the scene minimal and avoids hand-editing prefabs. `UiFactory` generates the chrome sprites at runtime (`PH_Rounded`, `PH_Star` and the tiles `PH_Wood`, `PH_Concrete`, `PH_Belt`, `PH_Hazard`) and creates the TextMesh Pro font assets from the two fonts in `RoundConfig` (§10). Real art goes into `WasteItemData.sprite` / `TargetData.icon` and is picked up automatically. Layout constants (sizes and colours of the UI chrome) live in the builder; gameplay data never does.
Texts (intro story, tutorial, hint, end title, pantti and missed feedback) live in `RoundConfig`.

### 9.2 Data (ScriptableObjects)
- `WasteCategory` (enum): `Bio, Kartonki, Paperi, Lasi, Metalli, Muovi, Seka, Pantti`.
- `WasteItemData`: `id`, `displayName`, `sprite`, `correctTarget : WasteCategory`, `depositValue : float` (0 if none), `isTrap : bool`, `feedbackText : string`, `material : WasteMaterial` (which sound the item makes, §10).
- `WasteMaterial` (enum): `Glass, Metal, Plastic, Paper, Cardboard, Organic, Mixed`.
- `TargetData`: `category`, `finnishName`, `englishName`, `icon`, `color`.
- `RoundConfig`: all numbers from §4.1, §4.2, §4.3 (`studentLunchPrice`), item pool reference, `guaranteedItems` (always in the round once, not drawn from the pool), min pantti/trap counts (guaranteed items count toward them), belt speed start/end, `rushDuration`, `rushSpeedMultiplier`, `itemGap`, `minGapBetweenPantti`, `headingFont`, `bodyFont` (§10; empty = TextMesh Pro default), `minigameId`, `leaderboardCount` (§7.3).

### 9.3 Responsibilities
- `RecyclingGameManager`: state machine `Intro → Playing → Paused → Ended`; owns references; entry/exit point of the minigame.
- `RoundController`: builds the item list for the round (random, respecting min counts), drives timer and spawn rate.
- `ItemSpawner` + `ConveyorMover`: spawn prefabs from data, move them, report "missed" at the end.
- `DraggableItem`: drag logic only; on drop asks the `SortTarget` under the pointer.
- `SortTarget`: compares `WasteItemData.correctTarget` with its own category and raises `ItemSorted(target, item, isCorrect)`.
- `ScoreSystem`: points, combo, stats. `PanttiWallet`: deposit money.
- UI scripts only listen to events; they never change game state directly.

### 9.4 Events
Use C# events or `UnityEvent` on the manager (choose one style and record it here):
`OnRoundStarted`, `OnScoreChanged(int)`, `OnComboChanged(int)`, `OnMoneyChanged(float)`, `OnTimeChanged(float)`, `OnRoundEnded(RoundResult)`.
**Chosen style: plain C# `event Action<…>` on `RecyclingGameManager`.** Added: `OnStateChanged(GameState)`, `OnFeedback(string)` (the text for the feedback card, which depends on the target too) and `OnHighscoresLoaded(list)` (online top list after a finished round; null = backend not reachable).
Internal flow: `DraggableItem.Dropped` → `ItemSpawner.ItemDropped` → manager → `SortTarget.Receive` → `SortTarget.ItemSorted` → manager updates the score/wallet and raises the events above. UI scripts raise only button events (`StartClicked`, `PauseClicked`, …); the manager decides what happens.
`ScoreSystem`, `PanttiWallet`, `RoundController` and `RoundItemPicker` are plain C# classes (no MonoBehaviour). The wallet stores cents to avoid float rounding.

### 9.5 Randomness
Use `System.Random` with an optional seed in `RoundConfig` so a round can be reproduced for testing.

### 9.6 Integration findings (fill in during Bootstrap — do not guess)
_Recorded 2026-11-29 from branch `RecyclingGame` @ 02f6415._
- **How other minigames are started from `MainMap`:** each minigame has a `MinigameData` asset (`Assets/ScriptableObjects/Minigames/*.asset`: `displayName`, `scene : ScenePathSO`, `allowedZones : MapZoneType`, `icon`, `description`) and a `ScenePathSO` asset (`Assets/ScriptableObjects/ScenePath/SP_*.asset`) pointing at the scene. `GameManager.Instance.AvailableMinigames` (a list on the `GameManager` object in `MainMap`) is the pool; `MapDirector.SpawnRandomButton()` picks a random entry and spawns a map button; `TravelManager` animates the bus, then calls `GameManager.Instance.LaunchMinigame(data)` → `SceneManager.LoadScene(data.scene.Path)`. Registering Recycling = new `MinigameData` + `ScenePathSO` asset (shared folders) **and** adding it to `AvailableMinigames` in `MainMap` (shared scene) → needs user approval.
- **How a minigame returns to the map:** the game's manager inherits the global abstract `MinigameController` (`Scripts/Non-Mono/MinigameController.cs`) and calls `Finish(bool won)` / `WinMinigame()` / `LoseMinigame()`. Default `OnFinished` calls `GameManager.Instance.ReturnToMap(won)` (increments `completedMinigames`/`failedMinigames`, loads `mainMapScene`); if `GameManager` is absent (scene played standalone) it only logs. Used by `HikingGameManager`, `ChoiceGame`, `ClickerGame`, `SelfCheckoutGame`. Result is only a win/lose bool — need a rule for what counts as "won" (e.g. ≥ 1 star) → §12.
- **`PlayerSessionManager`:** does **not** take minigame results. It only stores player name/GUID in `PlayerPrefs` (`HasPlayerSession`, `GetPlayer`, `RegisterNewPlayerAsync`). Scores go to the backend via static `MinigameApiClient.SubmitScoreAsync(guid, score, minigame_id, startedAt, endedAt)` (Hiking does this through `HikeHighscores` with a serialized `_minigameId`). Recycling would need its own `minigame_id` from the backend → §12. Note §14 currently forbids network calls/leaderboards.
- **Input system:** `activeInputHandler: 2` = **Both** (old Input Manager + new Input System 1.20.0). Most team code uses legacy `Input.GetKeyDown`; `SaunaGame` uses `UnityEngine.InputSystem`. For drag-and-drop we use uGUI `IBeginDragHandler/IDragHandler/IEndDragHandler` (works with either); `Esc` via legacy `Input.GetKeyDown(KeyCode.Escape)` like Blueberry/Hiking, unless the user prefers the Input System.
- **Shared UI font / style / prefabs:** no shared custom font — only TextMesh Pro default `LiberationSans SDF`. Shared prefabs `Prefabs/UI/Button.prefab` (plus ticket UI, map-specific). No shared UI style/theme. `AudioManager` + `SoundLibrary`/`MusicLibrary` SOs with `SoundID`/`MusicID` enums exist (shared; adding IDs = shared change).
- **`Time.timeScale`:** Blueberry `PauseMenu` and Hiking set `Time.timeScale = 0` and restore to 1 on exit; `GameManager`/map don't depend on it. Safe to use for §7.4 as long as we reset it to 1 before leaving the scene.
- **Build Settings:** `ProjectSettings/EditorBuildSettings.asset` lists scenes but all are disabled except `CookieTester` (seems to be someone's local test state). Adding `Recycling` scene = shared file change → ask user / whoever owns the build config. `LaunchMinigame` uses scene paths, so the scene must be in Build Settings for WebGL builds.
- **Folder convention:** the team does **not** use one folder per minigame. Files are split by type: `Scripts/<Game>/` (or `Scripts/Minigames/<Game>/`), `Scenes/Minigames/<Game>.unity`, `Prefabs/<Game>/`, `Graphics/<Game>/`, `Data/<Game>/`, plus the `MinigameData`/`ScenePathSO` assets in `ScriptableObjects/`. Other minigames use namespaces like `HikingMinigame` (many use none). Folder decision for Recycling: `Assets/Minigames/Recycling/` (spec default) + scene at `Assets/Scenes/Recycling.unity` (user decision, see §9.1).
- **Existing Recycling files:** `Assets/Scenes/Recycling.unity` was committed in 02f6415 as an empty scene with a Main Camera and Directional Light (3D template defaults). The `RecyclingGame` object was added on 2026-11-29.
- **Git LFS:** `WelcomeHubGame/.gitattributes` routes png/jpg/jpeg/psd/tga/wav/mp3/mp4/mov/fbx/obj/blend/unitypackage through LFS. `.ogg` was added on 2026-11-29 and `.ttf` inside the Recycling folder on 2026-12-09 (§10). **Not covered:** `.otf`, `.ttf` elsewhere — add before committing such files (shared file → ask).
- **Unity version:** `ProjectVersion.txt` = `6000.3.22f1` → matches team version.

---

## 10. Art & audio
- **Waste-room look (user decision 2026-12-09, implemented):** the screen is a HOAS-style waste shed (jätekatos), not a generic app UI. Everything except the item and bin photos was restyled; rules, layout sizes and texts are unchanged.
  - Scene: wooden slat wall, concrete floor, dark rubber belt with steel rails, yellow/black hazard stripes at the belt end. All of it is generated in code (`PH_*` tiles in `UiFactory`), so there are no new texture files.
  - Bins: the photo stands on the floor under a sorting sign in the bin colour (Finnish name + English subtitle), like signs on a waste-room wall.
  - Photos as stickers: item and bin photos are die-cut (white background removed, white border, drop shadow) with `Tools~/sticker.py`; an item is a sticker plus a paper name tag instead of a white square card. New photos must go through the same script.
  - Menus (intro, tutorial, pause, end) and the feedback card are paper notices; menus are taped at the corners. Buttons are chunky with a darker edge. End-screen stars are real stars.
  - Palette: charcoal bar, warm brown wood, concrete grey, paper cream, recycling green for primary buttons, hazard yellow as the accent. Bin colours still come from `TargetData`.
  - Fonts: **Barlow Semi Condensed** Bold (headings, signs, buttons, numbers) and Medium (body), SIL OFL 1.1, in `Art/Fonts/`, referenced from `RoundConfig`. Bold text automatically uses the Bold cut. Font assets are created at runtime (dynamic SDF).
  - **No HOAS logo or brand graphics** are used (same reasoning as the Palpa mark below); the place is only suggested.
- **Background art slots (user request 2026-12-15):** `RoundConfig_Default` → "Background art (optional)". An empty slot keeps the version drawn in code, so they can be replaced one by one. Sizes are reference-canvas px (1920×1080). All four are **tiled, never stretched**: import as Sprite, Mesh Type **Full Rect**; at Pixels Per Unit 100 one texture pixel is one canvas px, at 50 the tile is drawn twice as big (so a texture can stay within the 1024 px limit of §1.4).

  | Slot | Area it covers | Empty slot draws | Notes |
  |---|---|---|---|
  | `wallSprite` | whole screen, 1920×1080 or more | `PH_Wood` 256×256 | edges must match on all four sides |
  | `floorSprite` | full width × 150 | `PH_Concrete` 128×128 | left and right edges must match; 150 high = no vertical repeat |
  | `beltSprite` | full width × 320 (rails cover 14 px at the top and bottom) | `PH_Belt` 64×64 | scrolls right at belt speed; left and right edges must match; the scroll loop follows the tile width |
  | `beltEndSprite` | 24 × 320 at the right end | `PH_Hazard` 32×32 | drawn over the belt |
- Sprites named `PH_*` are generated at runtime. Item and bin pictures are referenced only through data assets, so they can be replaced without code changes.
- Style: readable at small size; colour is never the only signal (§8).
- Bin colours (suggested, adjust to real HOAS/HSY signs if available): Bio = green, Kartonki = brown, Paperi = blue, Lasi = light blue/teal, Metalli = grey, Muovi = yellow, Seka = dark grey/black, Pantti = Palpa-style blue-green.
- Only use assets that are self-made or have a licence allowing use (CC0 / team-provided). Record source + licence of every external asset in `Art/CREDITS.md`.
- **Item art (user decision 2026-11-29):** realistic AI-generated product photos made with **Canva AI** at the user's request (exception to the "self-made or CC0" rule; **confirm with the course teacher that AI images are allowed**). One shared prompt style: single object, centred, plain white background (it blends into the white item card), soft studio light, three-quarter view, **no text, no brand logo**. 200×200 PNG in `Art/Items/<item id>.png`, imported as Sprite (max 256). Items without an image still show the text card.
  - Status: **53/53 done** (prompts in `Art/Items/PROMPTS.md`; the 23 items added on 2026-12-09 were generated the same day through the Canva connector). Deposit items show their real object (can, bottle…) plus the pantti badge.
- **Bin art (user request 2026-11-29):** Canva AI photos in `Art/Bins/<Category>.png`, used as `TargetData.icon`: a dark grey wheeled courtyard container (240 l; 660 l for Sekajäte), as found in Finnish apartment buildings, with a lid in the bin colour (Bio green, Kartonki brown, Paperi blue, Lasi turquoise with a bottle hole, Metalli light grey, Muovi yellow, Seka black). Pantti = supermarket reverse vending machine, plus the pantti badge. Shown on a white plate under the lid strip; the Finnish name and English subtitle stay as text (colour + picture + text).
- **Pantti mark:** self-made badge `Art/UI/pantti_badge.png` (teal rounded square, circular arrows around "€", "PANTTI" label). It deliberately does **not** copy the Palpa trademark. Shown in the top-right corner of every deposit item card (players must spot the mark, as on real cans) and as the Pantti machine icon. Item names no longer say "(pantti)" / "(no pantti)" (§6), so the text does not give the answer away.
- Audio: short SFX (< 1 s), one looping music track, master volume control in pause menu.
- **Central audio (PR #60 review by ramonarv, user decision 2026-12-09):** the minigame no longer plays sound through its own sources. `RecyclingAudioPlayer` only decides *when* a sound plays and calls the team's `AudioManager` (`PlaySFX`, `PlayUISound`, `PlayMusic`, `StopMusic`, `Pause`/`Resume`), so the shared mixer and the shared Master/Music/SFX/UI volumes apply.
  - The clips stay in `Recycling/Audio/` but are registered in the shared `ScriptableObjects/Audio/SoundLibrary.asset` and `MusicLibrary.asset`. Their IDs were added to the shared `SoundID` / `MusicID` enums with explicit numbers from 600 (**shared files, changed with the user's approval because the reviewer asked for it**). `RecyclingAudioSet_Default` now holds IDs instead of clips; a sound is still swapped there, or its clip in the library.
  - The volume buttons in the pause menu now change the **shared master volume** (saved, applies to the whole game).
  - Pausing pauses all game audio through `AudioManager.Pause()`; button clicks stay audible.
  - **Lost for now:** the music no longer speeds up in the final rush and no longer plays at half volume, because `AudioManager` has neither a music pitch nor a per-track volume (asked in the PR; §12). The double knock still marks the rush.
  - **One exception:** the rising combo cue needs a pitch per sound, which `AudioManager` cannot do, so `RecyclingAudioPlayer` keeps a single `AudioSource` for it. It plays the clip from the shared library into the shared SFX mixer group, so the shared volumes still apply.
- **Audio policy (user decision 2026-11-29): no self-generated audio.** Every clip is a third-party **CC0** recording or track, stored as `.ogg` (Git LFS) and listed in `Art/CREDITS.md` with its licence file next to it. All clips can be swapped in `RecyclingAudioSet_Default` without code changes.

  **Music**
  | Clip | When | Source |
  |---|---|---|
  | `Music/party_theme.ogg` (48 s loop) | from Start until the end screen (the ×1.15 rush pitch is off since the move to `AudioManager`, see above) | gilzoide, "Party and Gameover loop" (OpenGameArt, CC0) |
  | `Music/party_theme_sad.ogg` (loop) | end screen when the round was not won (incl. "Inspection failed!") | same pack, its sister "sad game over" theme |
  | `Kenney/Jingles/jingles_PIZZI10.ogg` (chosen by ear by the user), then `Music/party_theme.ogg` loops again | end screen when won (the happy theme returns after the jingle, so a win never ends in silence; fixed 2026-11-30 after a 3-star win "sounded like a loss") | Kenney "Music Jingles" (CC0); all 17 Pizzicato jingles are included so another one can be picked by ear |
  | `Kenney/Jingles/jingles_PIZZI07.ogg` (chosen by ear by the user) | lose jingle, then the sad theme loops |

- **Material sounds (real recordings, CC0, approved and implemented 2026-11-29):** when an item lands in any target, the item's **material** sound plays (a random variant from the list, so repeats do not sound robotic). The correct/wrong cue plays on top, quieter. Source: Kenney "Impact Sounds", "RPG Audio" and "Interface Sounds" (kenney.nl, **CC0 1.0**), stored as `.ogg` under `Recycling/Audio/Kenney/`.

  | Material | Items | Clips |
  |---|---|---|
  | Glass | jam_jar, wine_bottle, drinking_glass, beer_bottle_glass, broken_mug, light_bulb | `impactGlass_light_000–004` |
  | Metal | tuna_tin, alu_foil, tealight, beer_can, energy_can, lonkero_can, cider_can, can_bag, bottle_caps, aerosol_can, frying_pan | `impactTin_medium_000–004` |
  | Plastic | yoghurt_cup, plastic_bag, soda_bottle_small, soda_bottle_15, water_bottle_05, coffee_bag, chip_bag | `impactGeneric_light_000–004` |
  | Paper | newspaper, flyer, receipt, paper_towel, used_tissue, envelope, magazine, lecture_notes, gift_wrap | `bookFlip1–3` |
  | Cardboard | pizza_box, milk_carton, cereal_box, toilet_roll, egg_carton, paper_bag, cardboard_box, juice_carton | `bookPlace1–3` |
  | Organic | banana_peel, pizza_leftover, coffee_grounds, tea_bag, orange_peel, fish_bones, wilted_flowers | `impactSoft_medium_000–004` |
  | Mixed | cig_butt, cat_litter, vacuum_bag, candle_stub, cotton_swabs | `dropLeather` |

  | Action | Clip (replaces the synthesized one) |
  |---|---|
  | Pick up an item (drag starts) | `handleSmallLeather` |
  | Pantti accepted by the machine | `handleCoins` (real coins) + the correct cue |
  | Correct sort | `confirmation_002` (combo pitch rule unchanged) |
  | Wrong sort / miss | `error_004` |
  | UI button | `click_002` |
  | Rush starts ("knock-knock") | `impactWood_medium_000` twice, 0.25 s apart |
- `*.ogg filter=lfs diff=lfs merge=lfs -text` added to `WelcomeHubGame/.gitattributes` (shared file; approved by the user on 2026-11-29, mention it in the PR).
- `Assets/Minigames/Recycling/**/*.ttf filter=lfs diff=lfs merge=lfs -text` added to the same file on 2026-12-09 (approved by the user; mention it in the PR). It is limited to the Recycling folder on purpose, so the team's existing `LiberationSans.ttf` is not moved into LFS.

---

## 11. Milestones (each = one GitHub Issue in Feature Set "Recycling")

| # | Issue | Type | Size | Acceptance criteria |
|---|---|---|---|---|
| 1 | Setup folder, scene, data classes | feature | S | Scene opens, ScriptableObject classes compile, 3 sample items exist. |
| 2 | Drag-and-drop + targets | feature | M | Item can be dragged onto any of 8 targets; correct/wrong detected and logged. |
| 3 | Spawner + conveyor + missed items | feature | M | Items spawn by `RoundConfig`, move, and count as missed at the end. |
| 4 | Score, combo, timer, pantti wallet | feature | M | Numbers follow §4.2/§4.3 exactly; HUD updates. |
| 5 | Feedback card | feature | S | Wrong/missed shows the item's feedback text, auto-hides. |
| 6 | Intro, end screen, pause | feature | M | Full flow §7.1 works; "You learned" list correct. |
| 7 | Full item database (≥ 24) | feature | M | All rows of §6 exist as assets, facts verified or marked TODO. |
| 8 | Integration with MainMap | feature | M | Entered from map and returns to map per §9.6 (after user approval of shared changes). |
| 9 | Art + audio pass | feature | L | Placeholders replaced, credits file complete. |
| 10 | WebGL test + polish | bugfix | S | Checklist §13 fully passes in a CI WebGL build. |

---

## 12. Open questions / facts to verify
- [ ] Current pantti deposit values (palpa.fi), including the new items: lonkero/cider cans 0.15, 0.5 l plastic bottle 0.20, glass beer bottle 0.10.
- [ ] Current student lunch price at Metropolia restaurants.
- [x] Chip bag / multi-layer packaging → **Muovi** (HOAS sorting info pack via search result; HSY metal page: "plastic and coffee bags" go to plastic collection). 2026-12-09.
- [ ] Re-check `chip_bag` and `frying_pan` directly in the HSY waste guide (hsy.fi/jateopas); they were only seen in search results.
- [x] Pictures for the 23 items added on 2026-12-09: done the same day (Canva AI, sticker cut-outs).
- [ ] Pizza box with grease stains: Kartonki or Bio/Seka per HSY?
- [ ] Are bin colours standardised in HOAS buildings? Get a photo if possible.
- [x] Minigame results: the map gets `Finish(bool won)`; the score goes to the backend via `MinigameApiClient.SubmitScoreAsync` like the other minigames (§7.3, §14 updated 2026-12-09).
- [x] Backend id: **6** ("Recycling" registered on 2026-12-09; `RoundConfig_Default.minigameId` = 6).
- [ ] Test score submit + top list in the editor (via the main menu, so a player exists) and in WebGL; check the two-column end screen fits.
- [ ] Ask the audio owner (ramonarv, PR #60): can `AudioManager` get a music pitch and a per-track music volume, so the rush speed-up and the quieter music come back (§10)?
- [ ] Play-test the audio through `AudioManager`: every sound, pause/resume, volume buttons, win and lose endings, loudness of the music against the effects.
- [ ] What counts as "won" for `MinigameController.Finish(bool)`? Implemented as ≥ 1 star (`minStarsToWin`) — confirm with the team.
- [x] Minigame folder → `Assets/Minigames/Recycling/`; scene stays `Assets/Scenes/Recycling.unity` (user, 2026-11-29).
- [x] Bin icons: Canva AI photos of Finnish courtyard bins + reverse vending machine (2026-11-29, §10).
- [ ] Bin lid colours follow this game's scheme; real HSY/HOAS buildings mostly use dark bins with coloured stickers. Check with a photo of a real HOAS waste room.
- [ ] Branch: currently `RecyclingGame`; §1.2 asks for `minigame/recycling` (team uses e.g. `minigame/Hiking`).

When a question is answered, tick it, write the answer, and update the affected sections.

---

## 13. Definition of Done (every PR)
- [ ] Compiles with 0 errors, 0 new warnings.
- [ ] Only files inside the minigame folder changed (or shared changes approved by user and listed in the PR).
- [ ] Play mode test: full round from Intro to End, Play again, Back to map.
- [ ] Drag works with mouse; touch tested in browser device emulation.
- [ ] WebGL build from CI downloaded and tested with `serve-unity 8080`: no console errors, audio works after first click, 60 fps.
- [ ] All new gameplay data in ScriptableObjects, none hard-coded.
- [ ] This file updated + Changelog line added.
- [ ] PR description: what changed, screenshots/GIF, how to test.

---

## 14. Out of scope (do not build unless this file is updated first)
- Multiple levels / difficulty selection.
- Network calls other than the team's shared highscore backend through `MinigameApiClient` (§7.3). No own server, no other services.
- Localisation other than English UI + Finnish bin names.
- Character movement / exploring the apartment.
- Special-collection items (batteries, electronics, medicine).

---

## 15. How to add something new (process Claude must follow)
1. User describes the new feature.
2. Claude writes the change into the relevant sections of this file (rules, data table, UI, architecture) and shows the diff to the user.
3. User approves → Claude implements.
4. Claude adds a Changelog line.

---

## 16. Changelog / decision log
| Date | Change | By |
|---|---|---|
| 2026-11-29 | Initial spec created. | Nhân + Claude |
| 2026-11-29 | **Bootstrap §0 done.** Findings in §9.6. Folder `Assets/Minigames/Recycling/`; this file moved here; `CLAUDE.local.md` created at the repo root and excluded via `.git/info/exclude`; Unity 6000.3.22f1 confirmed. | Claude |
| 2026-11-29 | MVP playable loop (milestones 1–7 in code, placeholder art): data classes, 25 item assets, 8 target assets, `RoundConfig_Default`, drag-and-drop, conveyor + miss, score/combo/timer/pantti, feedback card, intro/tutorial/pause/end screens. UI built in code. The scene at `Scenes/Recycling.unity` is kept per user decision. Added §4.2 clarifications, §7.1/§7.3/§8/§9.1/§9.4 notes. | Claude |
| 2026-11-29 | Bugfix: a held item was frozen while the belt kept moving, so on snap-back it could overlap the next item. The belt position now keeps advancing while held (§8). | Claude |
| 2026-11-29 | **(Approved by user, implemented)** More pantti so a near-perfect round buys one student lunch: 5 new pantti items incl. a guaranteed can bag (§6); 24 items per round with ≥ 11 pantti, pantti may repeat (§4.1); money balance target (§4.3); `guaranteedItems` in `RoundConfig` (§9.2). | Claude |
| 2026-11-29 | **(Approved by user, implemented)** Continuous nose-to-tail belt with a slower, ramping belt speed (120 → 170 px/s) instead of spawn interval/travel time/max on screen; pantti items never adjacent, with random extra gaps; final 20 s rush at ×1.5 belt speed; 45 items per round so the belt is still busy during the rush (§4.1, §9.2). | Claude |
| 2026-11-29 | **(Approved by user, implemented)** Round runs the full 90 s with refill batches; no time bonus; stars out of handled items (§4, §4.1, §4.2, §4.3). Full self-made audio set incl. rush knock + faster music, combo, end jingles, button click (§10). | Claude |
| 2026-11-29 | **(Approved by user, implemented)** Mess meter (§4.4); a tutorial line explains it; layout: a 60 px mess strip between the top bar and the belt: misses and wrong sorts fill it, correct sorts clean it; when full → "Inspection failed!" (round ends, not won). Stops the "pantti only" exploit. | Claude |
| 2026-11-29 | **(Approved by user, implemented)** Material sounds from real CC0 recordings (Kenney): `WasteMaterial` on every item, random variants, pick-up sound, real coins for pantti, UI correct/wrong/click, wooden knock for the rush (§9.2, §10). Needs `*.ogg` in Git LFS (shared `.gitattributes`). | Claude |
| 2026-11-29 | All audio now third-party CC0 (user decision): music = gilzoide "Party and Gameover loop" (sad theme on the lose screen), win jingle = Kenney Pizzicato; self-made WAVs and `Tools~/generate_audio.py` removed (§10). | Claude |
| 2026-11-29 | Item art: Canva AI product photos (user decision; all 30 items); self-made pantti badge on deposit cards and on the Pantti machine; "(pantti)" removed from item names (§6, §10). | Claude |
| 2026-11-30 | Bug-fix pass (each verified first): (1) round fill used pantti items after the minimum, giving ~14.6 pantti and ~4.70 EUR instead of 11 and ~3.8 EUR; fill is now non-pantti only (§4.1/§4.3). (2) An item that ran off the belt while held and was released during pause stayed stuck and was never counted; it now counts as missed on Resume. (3) Pantti could still be adjacent at a refill boundary (~3 % of rounds); fixed. (4) Canvas scaler set to Expand (§7.2). (5) Hover scale 1.06 to 1.04 so neighbouring bins do not overlap. Rush speed text corrected to ~238 px/s. | Claude |
| 2026-11-30 | Combo feedback (§7.2.1, user-approved): growing xN counter, floating points, sparkles, milestone banner + shake + jingle, tier-3 pulse and edge glow, 'Combo lost' break effect. Combo bonus cap raised to +200 at x11 (§4.2). | Claude |
| 2026-11-30 | Audio: after a won round the party theme loops again after the win jingle (it used to end in silence, which felt like a loss). The win jingle was picked without listening; pick by ear if it still sounds sad (§10). | Claude |
| 2026-11-30 | Jingles picked by ear by the user: win = PIZZI10, lose = PIZZI07 (before: PIZZI07 was wrongly used as the win jingle). A loss now plays the lose jingle, then the sad theme (§10). | Claude |
| 2026-11-30 | End screen always shows the student lunch price, with the amount still missing or left over (§7.3). | Claude |
| 2026-11-30 | Bug fixes (verified by code trace + independent review): (1) 'Play again' during the lose jingle no longer switches the new round to the sad theme; (2) the combo counter now hides when a small combo (x1–x2) breaks instead of showing a stale value. | Claude |
| 2026-12-09 | **Waste-room look (user decision, implemented):** HOAS-style waste shed scene built in code (wood wall, concrete floor, rubber belt, hazard stripes), sorting signs above the bins, photos as die-cut stickers with paper name tags, paper-notice menus, chunky buttons, real stars, Barlow Semi Condensed fonts (OFL, Recycling-only `.ttf` LFS rule). HUD captions: "Inspection in", "Pantti". Gameplay unchanged (§7.2, §9.1, §9.2, §10). Compiles clean; **not yet play-tested in the editor or WebGL** (dynamic font in WebGL to be checked, §13). | Claude |
| 2026-12-09 | **23 new non-pantti items (user request: more variety, incl. cat litter):** 4 Bio, 4 Kartonki, 3 Paperi, 3 Metalli, 2 Muovi, 7 Seka (§6), checked against HSY sorting pages; chip bag question answered → Muovi (§5, §12). Pool is 52 random items + the can bag. Pantti counts and money balance unchanged. No pictures yet: they show a paper name card (§10, `PROMPTS.md`). | Claude |
| 2026-12-09 | Pictures for the 23 new items: Canva AI photos with the shared prompt style, cut into stickers with `Tools~/sticker.py` and assigned to the item assets (§10). | Claude |
| 2026-12-09 | **Online highscores (user decision):** `RecyclingHighscores` sends the score of a finished round to the team backend and the end screen shows the top 5 (§7.3, §9.4, §14). Switched off (`minigameId` 0) until the backend owner registers "Recycling" (§12). Compiles clean; not testable until the id exists. | Claude |
| 2026-12-09 | Online highscores switched on: backend id 6 for "Recycling" (§7.3, §12). Not yet play-tested. | Claude |
| 2026-12-09 | Highscores: in the editor a test player is registered when none is saved, because the scene started on its own had no player and sent nothing (§7.3). | Claude |
| 2026-12-09 | **Physical feel of the effects (user request):** items pop, tilt, lean and leave with an animation (into the bin, thrown back, off the belt); bins squash/shake; confetti replaces the round sparkles; scrolling belt; counting, bumping HUD; springy counter/banner; star reveal; pressable buttons (§7.2.2). Compiles clean; **not yet play-tested**. | Claude |
| 2026-12-09 | **Combo milestone reworked (user: "On fire" effect and its sound look generic):** stamped paper slip slammed on the wall instead of the red banner over the belt, combo counter as a paper sticker, edge glow and colour pulse removed, texts "Nice sorting" / "Sorting pro", milestone sound = wooden thump + paper slap instead of the jingle (§7.2.1). Compiles clean; **not yet play-tested, sound not heard by the author**. | Claude |
| 2026-12-09 | **Audio moved to the team's `AudioManager` (PR #60 review, user decision):** clips registered in the shared Sound/Music libraries (new IDs from 600), audio set holds IDs, pause and volume go through the shared manager; music rush pitch and the 0.5 music volume dropped until `AudioManager` supports them; one pitched source kept for the combo cue (§10). `main` merged into the branch first. Compiles clean; **not yet play-tested**. | Claude |
| 2026-12-09 | Bug fix: "Back to map" from the pause menu in a scene started on its own (no map to return to) let the belt run on under the menu; the belt and dragging are now frozen before time is released. | Claude |
| 2026-12-09 | Scene started on its own (no map): "Back to map" now returns to the intro screen. Before, the pause menu stayed open and Resume continued without music. With the map nothing changes: the scene is left. | Claude |
| 2026-12-09 | Scene started on its own: "Back to map" now opens the `MainMap` scene directly (same fallback as Bottle Return); the intro screen is only the fallback when the map scene is not in the build. | Claude |
| 2026-12-09 | **Map registration (shared files, user decision; the two assets were created empty by ramonarv in PR #60):** `SP_RecyclingMinigame` points to `Assets/Scenes/Recycling.unity`; `RecyclingMinigame` has name "Recycling", a description and the Biojäte bin as a temporary icon; the scene is in Build Settings. **Still missing:** Recycling in `AvailableMinigames` of `MainMap` (left to the map owner). Not tested from the map. | Claude |
| 2026-12-15 | **Background art slots (user request, same idea as Blueberry):** optional wall, floor, belt and belt-end sprites in `RoundConfig`; empty = drawn in code as before. The belt scroll loop now follows the tile width instead of a fixed 32 px (§10). Compiles clean; **not yet play-tested**. | Claude |
| 2026-12-15 | **Code cleanup (user request), no gameplay change:** `///` blocks replaced by short comments (§1.3); unused code removed (`OnItemSpawned`, `OnItemSorted`, `OnItemMissed`, `ActiveCount`, `PH_Circle`, §9.4); `UiFactory.AddShadow` replaces repeated shadow code; sorting split into `SortedCorrect` / `SortedWrong`; the timer text is only rebuilt when the second changes. Compiles clean; **not yet play-tested**. | Claude |
