# Contributing

Contact `@akaizxi` on Discord to discuss a contribution. Mention the feature, fix or translation you have in mind.

Build and test on Windows 11 x64 as described in [README](README.md). Include the Windows build, display scaling, steps to reproduce and expected behavior when reporting a bug. Crop screenshots to the relevant window and omit personal paths, invitation codes and notes.

## Project layout

- `src/` contains the desktop app. Each folder groups a feature and its views.
- `src/Pet/` handles individual play. `src/Duo/` handles the separate shared collection.
- `browser/extension/` contains the optional browser integration.
- `lib/` contains the runtime libraries and license notices.
- `tests/IntegrationTests.cs` runs through `Build.cmd test`.

Use English file names and keep user profiles and generated files out of commits.

## Translations

Use UTF-8 for `src/Strings.txt`. Each line contains eight fields separated by a vertical bar. The Spanish lookup key comes first, followed by English, Russian, Polish, Portuguese, Korean, Japanese and Simplified Chinese. Keep the same numbered placeholders in each field. Test long labels at the minimum window width.

## Before a release

Run the tests from a clean copy. Check the eight languages, the pet menu, a full-screen round trip and the exit shortcut. Test cleanup only on disposable data. Review source licenses and update the screenshots and changelog. Keep personal settings, generated output and local paths out of version control.
