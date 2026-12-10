# RubiniteArabic — Arabic fan localization for *Rubinite*

Unofficial Arabic translation for the game *Rubinite* by Cup Dog Games. The developer has allowed sharing it, but it is not official.

Download: https://www.nexusmods.com/rubinite/mods/9

This repository holds the full source of the mod, so the files in the release can be checked and rebuilt.

## What the release contains

| File | What it does |
|---|---|
| `RubiniteArabicLoader.dll` | A small Unity (Mono) plugin built from `loader/Loader.cs`. It loads the Arabic text and font, sets right-to-left layout, and swaps the title logo. It uses no network and does not touch DRM or saves. |
| `RubiniteArabic-Setup.exe` | Built from `setup/Program.cs`. Finds the game through Steam, backs up the two Unity config files it edits (`ScriptingAssemblies.json`, `RuntimeInitializeOnLoads.json`), adds one entry to each, and copies the mod files. Uninstall restores the backup. No admin rights, no network. |
| Manual zip | The same files, already placed, for copying into the game folder by hand. |
| Fonts, `ar_display.json`, `logo_ar.png` | Data only: the Arabic font (built from Handjet, OFL), the translation, and the logo. |

No game assets are included. The only game files in any release are the two small Unity config files in the manual zip, already patched with the one-line entry.

## Layout

- `loader/`: C# source of the loader DLL (`SelfTest.cs` is a dev-only test, compiled only with `SELFTEST`).
- `setup/`: C# source of the setup EXE and the supported-build info.
- `data/`: `bold_terms.txt` and `tuning.json` shipped with the mod.
- `translation/`: the Arabic text (`batches/*.json`, keyed by term index) and the glossary.
- `tools/`: Python scripts for extracting terms, merging the translation, building the font, the logo and the package.
- `font/`, `logo/`: font license and source hashes.
- `docs/`: build steps, changelog, known issues and licenses.

## Build

See [docs/BUILD.md](docs/BUILD.md). In short: .NET SDK 8, then run `dotnet build loader -c Release` with the game's `Rubinite_Data/Managed` folder available for references. Then run `python tools/build_package.py`, and build the setup EXE with `dotnet build setup -c Release`.

## Licenses

See [docs/LICENSES.md](docs/LICENSES.md). *Rubinite* and all its content belong to Cup Dog Games.

Translation and code: LojiEXE.
