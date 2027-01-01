# Release notes

## 3.8.3 · Unreleased

- The build now includes the [four GIFs](assets/pets) for music, hops, food requests and hearts. See all six pets performing the same dance in the [pet gallery](README.md#play-with-your-pet).
- The desktop pet starts a dance step on key-down or mouse button down. Holding a key still earns just one action on release.
- Typing and clicking take priority over automatic music while the music animation keeps its place. Sleep, meals and manual previews keep their own animations.
- The pet settings now show when counting is on but dancing is off, or when the desktop counter is needed.

## 3.8.2 · Development build

- Mochi can play four local GIFs for music, hops, food requests and hearts. The other five pets follow the same frames with their own ears, coats and markings.
- Bruma loads the clips in the background and uses the built-in animation for any missing or incompatible clip. The original typing dance is unchanged.

## 3.8.1 · Development build

- Restored Mochi’s original drawing and typing cycle. Canela is a separate solo pack reward. Saved pet selections and owned clothes carry over.
- Restored Focus warnings, runs, close requests and game selection in the pet clock. The optional Chrome and Edge extension handles individual tabs.
- Added per-pet poses for music, idle steps, food requests, bathing and affectionate greetings. The gear controls messages and occasional dances.
- Brought back shared pack opening and the latest care update in Duo. The Steam achievement adapter is optional. Standard builds keep local achievements.

## 3.8.0 · Development build

- Pet controls now open in the pet window. Focus runs on a timer and Duo uses the existing shared save.
- Desktop counting defaults to on for visible pets. The preview shows the switch and remembers an opt-out.
- Music can start three different dances. Duo adds a spinning greeting.
- The first layout confirmation offers sign-in startup by default. The last confirmed layout loads at sign-in.
- Gaming lists memory by process, supports normal close and reversible CPU priority changes for eligible windows, and adds playback controls.
- Added reproducible offscreen memory and CPU measurements for the pet and editor.

## 3.7.1 · 2026-12-30

- The portable ZIP contains the app, runtime libraries, optional browser tools and guides. Source and build tools are in the source ZIP.
- File and folder names are now in English. Use `Build.cmd test` to build and run the tests.
- Existing desktop settings and pet saves use the same locations. Custom artwork now goes in `Covers`. Bruma checks the previous folder when `Covers` is missing.
- If you use browser traffic categories, unlink the old connector before switching folders. Run `browser/LinkBrowser.cmd` in the new folder to reconnect.

## 3.7.0 · 2026-12-30

### Desktop

- Select supported apps to close when starting Gaming. The panel shows available memory before and after cleanup.
- Use the language switch in the title bar. English is the initial language.
- Desktop activity counting resumes after leaving a full-screen game if you granted permission in this session.

### Pet

- Fishing gives 12 XP per catch. Ducklings gives 5 XP per duck. Cooking gives 20 XP per successful serving.
- Game XP counts toward pet levels and stays separate from typing and click milestones.
- Level rewards include two packs and a choice of six food portions.

### Known limits

The app is unsigned. Some dialogs remain in Spanish. The automated checks simulate input, window selection and file eligibility. Verify full-screen transitions and app closure on the target Windows build.
