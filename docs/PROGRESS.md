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
