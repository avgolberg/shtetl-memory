# Game Blueprint (2026-12-30)

Full-game design used for autonomous completion. Facts come from [STORY_SPEC.md](STORY_SPEC.md); where this file differs, the reason is given. Progress: [PROGRESS.md](PROGRESS.md).

## Idea in one line
A sealed letter in letters you cannot read, a girl's name nobody told you, and a town that still remembers a little. You rebuild Feiga's family from things you found yourself.

**Loop:** explore → notice → investigate → collect evidence → connect two finds on the *Family Story* board → new understanding opens the next step.

**Art direction:** the present is the flat illustrated world. The past is always a layered **papercut** (prologue, market memories, epilogue). The vytynanka the player cuts and the professor's reyzele belong to the same visual language.

## Navigation
Forest Road (1) ↔ Village Street (2) ↔ Market Square (5) ↔ School Street (7). Street (2) ↔ River and Cemetery (3).
Interiors: Halyna's house (4) from the street, House of Culture (6) from the square, Art College (8) and Library (9) from School Street.
Town map (M): fast travel to any outdoor place already visited. Shift: run.

## Main story and dependencies
| Step | Where | Player does | Opens |
|---|---|---|---|
| Prologue | papercut | habits, choice of Yasha/Sonya, memory box (house photo, passport, prayer book, candlesticks, sealed letter) | Find the house |
| 1 | Street | find the house, flowers, key box, chest of drawers | School and Synagogue leads (any order) |
| 2a | House of Culture | reveal by invitation **or** plastered arch | Semen lead |
| 2b | Art College | search the 1932 class register for Feiga | her real name, father Natan, a tailor |
| 3 | Cemetery gate | Semen: the invitation is his parents' | Library lead (also open by simply visiting) |
| 4 | Library | search the donation notebook for the 1937 wedding | Natan ben Shlomo Shapiro |
| 5 | Board | connect register + notebook | Natan is Feiga's father |
| 6 | Semen | he writes the name in Hebrew and reads the envelope: "To my father" | find the grave |
| 7 | Cemetery | compare letters on nine stones; stork stone | place a stone, read the letter |
| 8 | anywhere | finish optional threads, then "go home" (Semen or map) | Epilogue: biography, candles, credits |

Semen, the college, the library, the square and the cemetery are open from the start. Early visits give real but partial talk; nothing can be missed or locked.

## Family Story board (evidence)
Pick a question, then two finds that answer it together. Wrong pairs cost nothing; after two tries a hint, after four the right cards glow.
1. *Was this really her home?* house photo + Halyna's story
2. *What did her habits mean?* her habits + prayer book
3. *What was her real name?* passport + class register
4. *Who paid for the wedding?* invitation + donation notebook
5. *Who was Natan ben Shlomo?* class register + donation notebook (**required**)
6. *Why was the wall not finished?* family photo + Semen's words (optional)
7. *Who saved Feiga?* the letter + Petro's story (optional, after the letter)

## Optional content
Pavlo's wallet · Maria's borscht (kashrut) · five market memories from Zina's flea-market stall objects (tailor, klezmer, fish stall on Friday, peddler, two women) · vytynanka → professor on reyzele · visitors' book → Semen is "S." · House of Culture clues · fisherman and the mikvah · Semen's topics · grave symbols · Petro the grandson. Optional finds add lines to the epilogue; skipping them never blocks it.

## Characters
- **Halyna**, warm, always busy. **Oksana**, dry humour, phone. **Semen** (70), gentle, jokes to hide feeling, talks to the stones. **Professor Levko**, forgets his glasses, loves paper more than people. **Nadiia**, librarian, whispers, has read everything. **Zina**, flea-market seller, bargains about everything. **Petro**, on the forest road, grandson of the Petro who hid Feiga. **Pavlo**, **Maria**, **Fisherman**, two children late for art club.

## Changes to the spec, with reasons
- **The letter** starts in the memory box, sealed, and is read at the grave. Feiga never came back, so it could not have been lying there. The player carries it from the first minute to the last.
- **Natan was a tailor who died in the winter before the war.** This explains why he has a grave, and links the register, the market memory and the letter ("your workshop").
- **1937 donations:** an official fund could not exist by then. The money is neighbours' help, written in a private notebook. *For historical review.*
- **Hidden for three years** in Petro's family cellar (spec: a cellar, three years; existing letter: Petro).
- Hisa's prototype coin quest is removed.
- Percentages of Jewish population stay out until verified.

## Emotional line
curiosity → warmth (Halyna) → unease (what is missing) → recognition (a building, a name) → friendship (Semen) → grief (stone, letter) → responsibility (candles).
