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
- Keep classes small and single-purpose. Public API documented with XML `///` comments.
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
5. Round ends when the timer reaches 0 **or** all items for the round are done.
6. End screen (see §7.3).

### 4.1 Round structure (MVP = 1 round; levels are post-MVP)
| Parameter | MVP value | Where configured |
|---|---|---|
| Round duration | 90 s | `RoundConfig` |
| Items per round | 20 (random subset of the item database, at least 4 pantti items and at least 3 "trap" items) | `RoundConfig` |
| Spawn interval | starts 4.0 s, decreases to 2.0 s over the round | `RoundConfig` |
| Conveyor travel time | 6 s | `RoundConfig` |
| Max items on screen | 3 | `RoundConfig` |

### 4.2 Scoring
| Event | Points |
|---|---|
| Correct sort | +100 |
| Combo bonus | +20 × (combo − 1), capped at +100 |
| Wrong sort | −50 (score never below 0) |
| Missed item | −50 |
| Time bonus (if all items done before timer ends) | +10 per remaining second |

Star rating on end screen: ≥ 90% correct = 3 stars, ≥ 70% = 2, ≥ 40% = 1, else 0.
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
- End screen converts money into "student lunches": `lunches = floor(totalMoney / studentLunchPrice)`. `studentLunchPrice` is a config value (verify current Metropolia/Kela student lunch price; mark TODO until verified).

---

## 5. Targets (bins + machine)

| ID | Display name | English subtitle | Accepts (summary) |
|---|---|---|---|
| `Bio` | Biojäte | Biowaste | food leftovers, fruit/veg peels, coffee grounds + filter, tea bags, paper towels, napkins |
| `Kartonki` | Kartonki | Cardboard | milk/juice cartons (empty, flattened), pizza boxes (no food leftovers), cereal boxes, paper bags, toilet-roll tubes |
| `Paperi` | Paperi | Paper | newspapers, magazines, flyers, envelopes, printer paper |
| `Lasi` | Lasi | Glass packaging | non-deposit glass bottles and jars (empty) |
| `Metalli` | Metalli | Metal | food tins, aluminium foil, tealight cups, metal lids, non-deposit cans |
| `Muovi` | Muovipakkaukset | Plastic packaging | clean plastic packaging: yoghurt cups, plastic bags, food trays, shampoo bottles |
| `Seka` | Sekajäte | Mixed waste | drinking glass, broken ceramics, receipts, dirty packaging, cigarette butts, toothbrush, chip bags (multi-layer) — `TODO verify chip bag rule` |
| `Pantti` | Pantti machine | Deposit return | cans and bottles with the pantti mark |

Out of MVP but may appear as "special" items later: batteries, small electronics, medicine → feedback "take to special collection point" (separate target or auto-explain).

Source of bin set: HOAS sorting guide lists 7 bins: Sekajäte, Biojäte, Muovipakkaukset, Lasi, Metalli, Paperi, Kartonki.

---

## 6. Item database (MVP: ≥ 24 items)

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
| wine_bottle | Wine bottle (no pantti) | Lasi | – | yes | No pantti mark → glass packaging bin. |
| drinking_glass | Broken drinking glass | Seka | – | yes | Drinking glasses are mixed waste — only glass packaging goes to Lasi. |
| tuna_tin | Tuna tin | Metalli | – | no | Food tins go to Metalli. |
| alu_foil | Aluminium foil | Metalli | – | no | Clean foil is metal. |
| tealight | Tealight cup | Metalli | – | yes | Tealight cups are metal. |
| yoghurt_cup | Rinsed yoghurt cup | Muovi | – | no | Clean plastic packaging goes to Muovi. |
| plastic_bag | Plastic shopping bag | Muovi | – | no | Plastic bags go to Muovi. |
| receipt | Store receipt | Seka | – | yes | Receipts are thermal paper → mixed waste. |
| cig_butt | Cigarette butt | Seka | – | no | Cigarette butts go to Sekajäte. |
| beer_can | Beer can (pantti) | Pantti | 0.15 | yes | This can has a deposit — return it for money! |
| soda_bottle_small | Soda bottle 0.33 l (pantti) | Pantti | 0.10 | no | Deposit bottle → return machine. |
| soda_bottle_15 | Soda bottle 1.5 l (pantti) | Pantti | 0.40 | no | Deposit bottle → return machine. |
| energy_can | Energy drink can (pantti) | Pantti | 0.15 | no | Deposit can → return machine. |

Rules for adding items: verify the rule against HSY/HOAS, add the row here first, then create the asset. Every item must have a feedback sentence (max ~90 characters).

---

## 7. Screens & UI

### 7.1 Flow
`IntroScreen → (Tutorial overlay, first play only) → GameScreen → EndScreen → [Play again | Back to map]`

### 7.2 Game screen layout (16:9, reference 1920×1080, scales with Canvas Scaler "Scale With Screen Size", match 0.5)
- Top bar: timer (left), score + combo (centre), pantti money € (right), pause button.
- Middle: conveyor / pile area where items appear and move left → right.
- Bottom: 8 targets in one row, each with colour, icon, Finnish name + English subtitle.
- Feedback card: appears above the targets, auto-hides.

### 7.3 End screen
- Stars, final score, correct/wrong/missed counts.
- Pantti money total → "That's **N** student lunches!"
- "You learned" list: the feedback sentences of the items the player got wrong (max 5, no duplicates).
- Buttons: **Play again**, **Back to map** (uses the team's scene-return method from §9.6).

### 7.4 Pause
Pause button and `Esc` key: freezes timer and spawning (`Time.timeScale = 0` only if it doesn't break shared systems — check §9.6), shows Resume / Restart / Back to map.

---

## 8. Controls & accessibility
- Mouse drag-and-drop and touch drag (use Unity UI `IBeginDragHandler/IDragHandler/IEndDragHandler` or the Input System pointer — follow whatever input system the project already uses).
- Dropped outside any target → item snaps back to its conveyor position (no penalty).
- Targets highlight while an item hovers over them.
- Colour is never the only signal: every bin has an icon + text.
- Minimum touch target 80 px at reference resolution.
- Font size ≥ 28 px at reference resolution for body text.

---

## 9. Technical architecture

### 9.1 Folder structure (inside the minigame folder)
```
Recycling/
  RECYCLING_GAME_RULES.md   (this file)
  Scenes/      RecyclingGame.unity
  Scripts/
    Core/      RecyclingGameManager.cs, RoundController.cs, ScoreSystem.cs, PanttiWallet.cs
    Items/     WasteItem.cs, ItemSpawner.cs, ConveyorMover.cs, DraggableItem.cs
    Targets/   SortTarget.cs
    UI/        HUDController.cs, FeedbackCard.cs, EndScreen.cs, IntroScreen.cs, PauseMenu.cs
    Data/      WasteItemData.cs, TargetData.cs, RoundConfig.cs, WasteCategory.cs
  Data/
    Items/     *.asset (one per item)
    Targets/   *.asset
    RoundConfig_Default.asset
  Prefabs/     WasteItem.prefab, SortTarget.prefab, FeedbackCard.prefab
  Art/         Items/, Bins/, Background/, UI/
  Audio/       sfx_correct, sfx_wrong, sfx_pantti, sfx_drop, music_loop
  Fonts/       (only if the team has no shared font)
```

### 9.2 Data (ScriptableObjects)
- `WasteCategory` (enum): `Bio, Kartonki, Paperi, Lasi, Metalli, Muovi, Seka, Pantti`.
- `WasteItemData`: `id`, `displayName`, `sprite`, `correctTarget : WasteCategory`, `depositValue : float` (0 if none), `isTrap : bool`, `feedbackText : string`.
- `TargetData`: `category`, `finnishName`, `englishName`, `icon`, `color`.
- `RoundConfig`: all numbers from §4.1, §4.2, §4.3 (`studentLunchPrice`), item pool reference, min pantti/trap counts.

### 9.3 Responsibilities
- `RecyclingGameManager`: state machine `Intro → Playing → Paused → Ended`; owns references; entry/exit point of the minigame.
- `RoundController`: builds the item list for the round (random, respecting min counts), drives timer and spawn rate.
- `ItemSpawner` + `ConveyorMover`: spawn prefabs from data, move them, report "missed" at the end.
- `DraggableItem`: drag logic only; on drop asks the `SortTarget` under the pointer.
- `SortTarget`: compares `WasteItemData.correctTarget` with its own category and raises `OnItemSorted(item, isCorrect)`.
- `ScoreSystem`: points, combo, stats. `PanttiWallet`: deposit money.
- UI scripts only listen to events; they never change game state directly.

### 9.4 Events
Use C# events or `UnityEvent` on the manager (choose one style and record it here):
`OnRoundStarted`, `OnItemSpawned`, `OnItemSorted(WasteItemData, bool)`, `OnItemMissed(WasteItemData)`, `OnScoreChanged(int)`, `OnComboChanged(int)`, `OnMoneyChanged(float)`, `OnTimeChanged(float)`, `OnRoundEnded(RoundResult)`.

### 9.5 Randomness
Use `System.Random` with an optional seed in `RoundConfig` so a round can be reproduced for testing.

### 9.6 Integration findings (fill in during Bootstrap — do not guess)
- How other minigames are started from `MainMap`: _TODO_
- How a minigame returns to the map: _TODO_
- Does `PlayerSessionManager` expect a score/result from minigames? API: _TODO_
- Input system used (old Input Manager / new Input System): _TODO_
- Shared UI font / style / prefabs to reuse: _TODO_
- Scene must be added to Build Settings? Who does it (needs shared file change → ask user): _TODO_

---

## 10. Art & audio
- MVP uses simple placeholder sprites (flat shapes + icons), clearly named `PH_*`. Replace later without code changes (sprites referenced only through data assets).
- Style: clean flat 2D, bright colours, readable at small size.
- Bin colours (suggested, adjust to real HOAS/HSY signs if available): Bio = green, Kartonki = brown, Paperi = blue, Lasi = light blue/teal, Metalli = grey, Muovi = yellow, Seka = dark grey/black, Pantti = Palpa-style blue-green.
- Only use assets that are self-made or have a licence allowing use (CC0 / team-provided). Record source + licence of every external asset in `Art/CREDITS.md`.
- Audio: short SFX (< 1 s), one looping music track, master volume control in pause menu.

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
- [ ] Current pantti deposit values (palpa.fi).
- [ ] Current student lunch price at Metropolia restaurants.
- [ ] Chip bag / multi-layer packaging: Muovi or Seka in HSY area?
- [ ] Pizza box with grease stains: Kartonki or Bio/Seka per HSY?
- [ ] Are bin colours standardised in HOAS buildings? Get a photo if possible.
- [ ] How does the team want minigame results reported to `PlayerSessionManager`?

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
- Online leaderboard or any network calls.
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
