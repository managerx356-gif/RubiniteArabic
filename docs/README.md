# Rubinite — Arabic localization (1.0.28)

Adds **Arabic (العربية)** as a 13th language, selectable from *Settings → Language* (last option, after Italian).

* Supported: Steam build **26734516**, Unity 6000.3.23f1 (Mono), Windows. Other builds are refused by the installer.
* Install / update: close the game, run `Install.bat` (no need to uninstall an older version first). Uninstall: `Uninstall.bat`. Installed version: `Status.bat`. Beginner instructions in Arabic: `README_AR.txt`.
* No game files are distributed. The installer patches two small JSON files (backed up first, SHA-256 verified) and adds a small loader DLL, the translation (`ar_display.json`), three fonts and two config files.
* Save data (`%LOCALAPPDATA%Low\Cup Dog Games\Rubinite`) is never touched.

## How it works
`Rubinite_Data/Managed/RubiniteArabicLoader.dll` is registered through Unity's `RuntimeInitializeOnLoads.json`/`ScriptingAssemblies.json`.
At startup it appends an Arabic column to the game's I2 Localization table, builds dynamic TextMeshPro fallback fonts from
`ArabicFont.ttf` / `ArabicFontSemi.ttf` / `ArabicFontBold.ttf` (Handjet-derived, with Arabic presentation forms), and appends an Arabic
entry to the settings language selector. Text is pre-shaped at build time (joined letters, LTR runs reversed, brackets mirrored);
the logical (unshaped) translation is kept in `source/translation/ar_logical.json`, terminology in `source/translation/GLOSSARY.md`.

While Arabic is selected, a light sweep (every 0.25 s) and a per-frame pass fix the layout of Arabic texts:
* right-to-left mode on, positive letter spacing removed (it split joined letters);
* "label: value" rows mirrored (label right, value left) and re-applied every frame because the game animates them;
* rows built by a `HorizontalLayoutGroup` (last-save time, moon countdown) reversed;
* tutorial checklist rows: checkbox → counter `(n/m)` → line, shrunk to fit the visible screen when too wide;
* single-line texts that run off screen shrunk to fit; "obtained item" banner reordered around the icon.

## Configuration (`<game>/RubiniteArabic/`)
* `bold_terms.txt` — I2 term keys per section: `[bold]`, `[semibold]`, `[center]`, `[pairflip]`, `[rowflip]` (one key per line, one `*` wildcard allowed).
* `tuning.json` — `glyphScale`, `shortScale`, `titleCenterX`. Kept on update.
* `RubiniteArabic.log` — runtime log (useful for bug reports; layout decisions are logged, e.g. `row fit:`).

See `docs/BUILD.md`, `docs/LICENSES.md`, `docs/KNOWN_ISSUES.md`, `docs/CHANGELOG.md`.
