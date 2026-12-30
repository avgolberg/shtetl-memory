# Progress: complete game

Read this first when continuing. Design: [GAME_BLUEPRINT.md](GAME_BLUEPRINT.md). Story source: [STORY_SPEC.md](STORY_SPEC.md) (Ukrainian).
Branch `dev/full-game`. Nothing is merged into `main` or pushed. Backup of the starting state: `C:\Users\Alyona\Backups\ShtetlMemory_2026-12-30`.

## Phase
E (testing and release). All story content, places and systems are written; the end-to-end run is being tested and fixed.

## How to work
| Job | Command |
|---|---|
| Rebuild scene content (safe to repeat; touches only its own groups) | Unity batch mode, `-executeMethod FullGameSetup.SetUpBatch` |
| Development build with autopilot | `-executeMethod GameBuild.DevelopmentBatch` → `Builds/Dev/` |
| Release build | `-executeMethod GameBuild.ReleaseBatch` → `Builds/ShtetlMemory/` |
| Play the whole game automatically | `Builds/Dev/ShtetlMemory.exe -autopilot full\|short\|girl\|early -shots <folder> -save <file> -screen-fullscreen 0`; result in `<folder>/result.txt` |
| Play-mode tests | `Validation\Run-Validation.ps1 -Steps Refresh,Tests` |
| Art and sound | `python Tools/ArtGen/build.py`, `portraits.py`, `graves.py`, `audio.py` |

If Unity exits with 198 ("No valid Unity Editor license"), open Unity Hub once while online: it refreshes the Personal licence.

## Decisions
- The save folder is now `LocalLow\Shtetl Memory\Shtetl Memory`. Older saves stay untouched in `DefaultCompany\Messing Around`.
- The player starts in a shortened forest; the road to the village is open from the start.
- Market memories, the lost wallet and most questions to neighbours are optional.
- After the epilogue the game goes on from the save, so nothing is lost by finishing early.

## Test log
See the end of this file; newest first.

### 2026-12-30, final code (`cc7e48e`)
- Play-mode tests: 18 of 18 pass.
- Automatic complete games on the development build: `full` (Yasha, all optional tasks, papercut cut by mouse, save → menu → continue), `short` (Yasha, only what is needed, prologue skipped, 4:3), `girl` (Sonya, 16:10), `early` (Sonya, Semen before the House of Culture, 21:9). All pass with no logged errors. Repeat with `Run-Validation.ps1 -Steps Play`.
- A cut-off save file is restored from its backup; the game was finished from there.
- Release build: starts with no errors, contains no test tools.
- The hidden-object boxes were tested by sending clicks straight to the objects, so dragging covering things away by hand is not covered.

## Known limits
- Nobody has listened to the generated music and sounds, or judged difficulty, pacing and feeling. Length for a person is not measured.
- The controls for a gamepad exist in code but were never tested.
- The licence of the font "Veteran Typewriter", of the two older music tracks and of some older sounds is not verified. Check before publishing.

## Next steps
1. The owner plays the release build once from start to end.
2. Fix what comes out of it; review HISTORICAL_REVIEW with an expert; replace art from ART_REQUESTS as it arrives.
3. With the owner's approval: push the branch, merge into `main`.
