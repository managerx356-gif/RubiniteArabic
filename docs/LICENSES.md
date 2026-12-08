# Licenses and sources

| Component | License | Notes |
|---|---|---|
| Handjet font (Rosetta / The Handjet Project Authors) | SIL Open Font License 1.1 (`payload/RubiniteArabic/OFL-Handjet.txt`) | Source: https://github.com/google/fonts/tree/main/ofl/handjet (SHA-256 of the downloaded files in `source/font/SOURCE_HASHES.txt`). `ArabicFont.ttf` is a **modified version**: static instance (wght 500, ELGR 1, ELSH 2) with Arabic Presentation Forms (U+FB50–FEFC) added to the cmap, renamed "RubiniteArabic Handjet". The OFL declares no Reserved Font Name. |
| Arabic title logo `logo_ar.png` (rendered artwork, not a font) | Letterforms rendered from **Amiri** (The Amiri Project Authors), SIL OFL 1.1 (`docs/OFL-Amiri.txt`, source https://github.com/google/fonts/tree/main/ofl/amiri, SHA-256 in `source/logo/SOURCE_HASHES.txt`); the small credit line uses the Handjet-derived dialogue font | The Amiri font itself is **not** distributed. The red flare is drawn by the game from its own assets. Unofficial fan adaptation. |
| Loader (`source/loader`), tools, translation | © project contributors | **No open-source license has been chosen yet.** Until the project owner picks one, they are provided for personal, non-commercial use together with this package. Placeholder: owner must decide before public release. |
| Build-time tools (not distributed): arabic-reshaper (MIT), fontTools (MIT), uharfbuzz/HarfBuzz (MIT), UnityPy (MIT), ILSpy (MIT) | — | Used to analyse the game, shape text and build the font. |
| Newtonsoft.Json, Unity, I2 Localization, TextMeshPro | Belong to their owners | Referenced from the user's own game install; **not** redistributed. |
| *Rubinite* game, name, art, text | © Cup Dog Games | This is an unofficial fan localization; no game assets are included. |

The earlier leftover file `Rubinite_Data/Managed/RubiniteArabic.Runtime.dll` (from an unknown earlier attempt on some systems) is not part of this package and is never modified or deleted.
