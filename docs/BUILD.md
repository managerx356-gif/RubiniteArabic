# Build steps (Windows, Python 3.10, .NET SDK 8)
1. `pip install UnityPy fonttools arabic-reshaper python-bidi uharfbuzz pillow`; `dotnet tool install -g ilspycmd --version 8.2.0.7535`.
2. Extract the I2 table: `tools/dump_i2.py`/`tools/parse_i2.py` read `resources.assets` (object path id 54925) -> `extract/i2_terms.json`.
3. Translation: edit `translation/batches/*.json` (key = term index) then `python tools/merge.py` -> `ar_logical.json` + `ar_display.json` (QA report printed).
4. Font: download Handjet from Google Fonts, then `python tools/build_font.py font/Handjet-VF.ttf ArabicFont.ttf 500 1 2`.
5. Loader: `dotnet build src/loader -c Release` (references the game's `Managed` folder). Add `-p:DefineConstants=SELFTEST` for the dev-only render test.
6. Package: `python tools/build_package.py`.
Test only on a copy of the game (hardlinks + `steam_appid.txt`), never edit your Steam install by hand.
7. Setup EXE: put the payload in `setup/payload.zip` (`Managed/RubiniteArabicLoader.dll` plus the `RubiniteArabic/` files: fonts, `ar_display.json`, `bold_terms.txt`, `logo_ar.png`, `tuning.json`, `VERSION.txt`), then `dotnet build setup -c Release`. Targets .NET Framework 4.8, so no runtime install is needed on Windows 10/11. Command line for testing: `RubiniteArabic-Setup.exe --install|--uninstall|--status --game "<game folder>"`.
