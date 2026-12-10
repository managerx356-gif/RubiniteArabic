# Changelog
## 1.0.29
* Supports the game update of 10 Dec 2026 (Steam build 27284952). The update added 2 texts (Half V-Sync, Unlimited frame rate), now translated: «نصف المزامنة العمودية», «بلا حد». All other texts are unchanged.
* New single-file installer: RubiniteArabic-Setup.exe (no PowerShell). Finds the game through Steam, keeps a backup of the two files it edits, and restores them on uninstall. It no longer refuses to install after a game update: it adds its entry to whatever the current files are.
* Manual-install zip (copy two folders into the game folder) for people who do not want to run an EXE.
## 1.0.28
* Performance (real fix for the stutter): the 4x-per-second text pass took 13 ms on average (up to 24 ms) in gameplay. Texts whose state has not changed for 3 passes are now skipped.
* Dialogue lines whose right-to-left flag the game resets (e.g. «...هناك شيء يُحمى» showed left-to-right) are corrected every frame.
* Logo credit line: «تعريب: LojiEXE».
## 1.0.27
* Performance: the Arabic logo check no longer scans every SpriteRenderer (and reads its sprite name) four times a second during gameplay; Images are checked every 2 s, SpriteRenderers only on scene load. The moon-countdown word fix caches the number object instead of searching the canvas every frame.
* The log now records the time of the periodic work once a minute (`perf:` lines) to diagnose stutter.
## 1.0.26
* Roy: «كما أنه لا تنخدعي…» → «ولا تنخدعي أيضًا…» (smoother wording).
* Moon countdown: the word after the number follows Arabic number agreement (1 يوم، 2 يومان، 3-10 أيام، 11+ يومًا); the game showed «9 يوم».
* Campfire (8 days left): Wichiwi's "You're a pretty good cook for an amateur" is said to Roy (masculine), not Ruby.
* Tutorial/mission lines that start with <line-height=0> (e.g. «حاولي جهدكِ لإنهاء العدو!») no longer wrap: the game draws the wrapped line on top of the first one. They stay on one line and shrink to fit the screen.
## 1.0.25
* Checklist rows are laid out from the checkbox's real right edge: counter first, then the line; if the row is wider than the visible screen (camera area, not the canvas) both are shrunk together. Long tutorial lines no longer run off the left edge or sit on the checkbox.
## 1.0.24
* Single-line Arabic that runs off the screen is shrunk to fit and kept on screen (long tutorial lines).
* RTL flag is re-applied (and logged) when the game resets it; moon intertitle rows added to [rowflip].
## 1.0.23
* Checklist rows (tutorial steps / objectives with a sibling CheckBox): no wrapping (wrapped word was drawn over the first word) and the line starts right after the checkbox.
* "Obtained [icon] item" banner (GotItemUI): «تم الحصول على» right of the icon, item name left of it.
## 1.0.22
* "mark/marks" is always علامة/علامات (two texts used وسم/موسوم).
## 1.0.21
* Tutorial counters "(n/m)" are placed where the English line starts (right after the checkbox) and the Arabic line follows them, so short lines no longer push the counter off-screen.
## 1.0.20
* Tutorial lines that have a step counter no longer wrap (the wrapped last word was drawn over the first word).
## 1.0.19
* Save slot "last save was X mins and Y secs ago": the HorizontalLayoutGroup of that row is reversed (new [rowflip] list). Tutorial step counters "(n/m)" are placed left of the Arabic line instead of on top of its first word.
## 1.0.18
* Value detection for "label: value" rows ignores rich-text tags, prefers *Value objects on the same row and re-checks a stale partner (after-battle time row was not mirrored; the leaderboard paired the time with RankNum). Logs when no value is found.
## 1.0.17
* Real cause of the gaps: the game's titles use letter-spacing, which splits joined Arabic letters; positive character spacing is now removed on Arabic text. Letter overlap back to 0 (1.0.14 look). "label: value" rows are re-mirrored every frame (the result screen animates them, which undid the 1.0.16 fix).
## 1.0.16
* Joined letters overlap again (RA_OVERLAP=360) so words have no gaps in the game's low-res UI. "label: value" rows on the challenge result screen (time elapsed, times injured) are mirrored so the label comes first on the right and the value to its left (new [pairflip] list in bold_terms.txt). Not verified on the real screen, only on a mock layout.
## 1.0.14.1
* Reverted 1.0.15 (banner replacement dropped). "Equipment" label (UI_Equipment) now uses the regular font like the rest.
## 1.0.14
* Title/pause-menu buttons use the regular small font. Character names use a semibold face (wght 600, ~15% lighter than bold). Page titles (Item/Charm/Skill/Status/Documents) are centred on the red ribbon (titleCenterX in tuning.json). Crafting and memory-selection titles are bold. bold_terms.txt now has [bold], [semibold], [center] sections.
## 1.0.13
* Font back to the original look (regular wght 500, original spacing, no glyph scaling). Bold face (wght 700) ONLY for boss names, area titles and main-menu titles via bold_terms.txt; dialogues and all other text untouched. Logo: Amiri-based with the credit line.
## 1.0.12
* Logo: back to the old Amiri-based logo (1.0.7 look), keeping the credit line «تعريب: LojiEXE» under it.
## 1.0.11
* Logo: letters raised so the game's red flare line cuts the tooth tops like the original; the red jewel sits on the nun's tooth as its dot; small credit line under the logo (تعريب: LojiEXE) in the dialogue font.
## 1.0.10
* Logo: Noto Kufi-based, word balanced so the nun sits at the centre of the logo and the game's red jewel is the nun's dot.
## 1.0.9
* Logo: back to the Amiri-based version of 1.0.7 (the hand-built 1.0.8 logo was cancelled; a Canva-generated attempt was rejected: unreadable Arabic).
## 1.0.8
* Logo redrawn by hand in an angular high-contrast style close to the original; the nun's dot is the game's red flare centre.
## 1.0.7
* Arabic title-screen logo (first version, Amiri-based; superseded in 1.0.8) (replaces the Latin logo sprite at runtime while Arabic is active; the game's own flare layer is kept). Lighter strokes again: regular wght 330 (bold face 450).
## 1.0.6
* Lighter strokes everywhere: regular weight 540 -> 380 (bold face 500).
## 1.0.5
* Bold face disabled by default (it filled letter counters at small sizes); boldMaxChars=0 in tuning.json, bold face lighter (580) if re-enabled.
## 1.0.4
* Real glyph scale (faceInfo.scale) 1.15 + 1.1 extra for short labels (the 1.0.2 'larger glyphs' change had no effect: sampling size does not change on-screen size); stronger overlap between joined letters (360); tuning.json (glyphScale, shortScale, boldMaxChars) preserved across updates.
## 1.0.3
* Bold face lighter (wght 650, was 800) for clearer letters (ح vs ع); joined letters overlap more so no gaps appear after downscaling.
## 1.0.2
* Short titles/names/buttons keep their original placement (alignment is mirrored only for long paragraphs) and use bolder Arabic glyphs; Arabic glyphs are ~18% larger.
## 1.0.1
* Fix: short labels/titles showed reversed on first opening of a menu (RTL flag was applied after the mesh was built; now the text is rebuilt on the next frame).
## 1.0.0 (2026-12-06)
* First release: Arabic added as 13th language (1950 texts), Handjet-derived font, installer/uninstaller, SHA-256 gated install.
