# Known limitations / not yet verified

**Verification status (what was and was not actually tested):**
* Tested on a hardlinked *test copy* of the game (the Steam install was never modified): installer install / update / reinstall-after-Steam-verify / uninstall (byte-identical restore) / uninstall after a simulated game update / refusal of an unsupported build / auto-detection of the Steam folder (read-only Status).
* Tested in-engine with a dev-only harness (screenshots + logs): the loader adds the Arabic column (1950 translated, 1 empty), the settings language button really cycles English -> ... -> Italian -> **العربية** (12 presses) and shows the Arabic label, joined letters, right-to-left order, wrapping, mixed Latin/digits, brackets, a TextAnimator typewriter test object revealing right-to-left, and Arabic fallback with every pixel/bitmap TMP font of the game (Cubic_11, SILVER, fusion-pixel, NotJamOldStyle11, Noto CJK bitmap shader).
* **Not tested by me in real gameplay** (checked only through the user's screenshots and logs): the real menus' button sizes/overflow, the real dialogue box + Ruby text component, game-specific tags (`<speed>`, `<talkVolume>`, `<Icon=...>`), texts stored outside the localization table, text inside images, controller / Steam features.
* The translation is a single-pass translation by Claude with a fixed glossary and automated format checks (tags, line breaks, leftover English). It has **not** been proof-read by a human.
* On this PC (Windows in Arabic) the game started with Arabic already active (the game picks the device language); on other systems choose it from Settings.

**Known limitations**
* Diacritics (tashkeel, tanween, kasra) are intentionally removed: the TextMeshPro mark positioning draws them detached. Feminine address (e.g. «لكِ») therefore reads the same as masculine; context shows who is addressed.
* Layout fixes for mixed rows (save time, moon countdown, results/leaderboard "label: value", tutorial checklist rows, obtained-item banner) are applied at runtime and were confirmed in-game for most screens; the 1.0.25 checklist-row layout (after the throwing-knife tutorial) is self-tested only. New screens with separate number objects may still need an entry in `bold_terms.txt` `[pairflip]`/`[rowflip]`.
* Strings in the game that are built by code (e.g. `"Name: " + value`) mix Arabic with other text inside one right-to-left run and may order oddly.
* Texts that exist only as images/textures, and text hard-coded in scenes outside the localization table, remain in their original language.
* After uninstalling while Arabic is selected, Unity/I2 keeps the saved language name in the registry (PlayerPrefs); the game falls back to a default language (verify on your machine).
* Only Steam build 26734516 is supported; game updates require a new package.
* The periodic text sweep costs about 5 ms every 0.25 s while Arabic is selected (nothing runs periodically in other languages).
