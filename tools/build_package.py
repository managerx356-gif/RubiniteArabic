import shutil, os, json, sys, subprocess
sys.path.insert(0, "tools")
VER = "1.0.28"
OUT = f"package/RubiniteArabic-{VER}"
shutil.rmtree(OUT, ignore_errors=True)
if os.path.exists(f"package/RubiniteArabic-{VER}.zip"): os.remove(f"package/RubiniteArabic-{VER}.zip")
os.makedirs(OUT + "/installer"); os.makedirs(OUT + "/payload/Managed"); os.makedirs(OUT + "/payload/RubiniteArabic"); os.makedirs(OUT + "/docs"); os.makedirs(OUT + "/source")
shutil.copy("installer/Install-RubiniteArabic.ps1", OUT + "/installer/")
for b in ("Install.bat", "Uninstall.bat", "Status.bat"): shutil.copy("installer/" + b, OUT + "/" + b)
shutil.copy("src/loader/out_release/RubiniteArabicLoader.dll", OUT + "/payload/Managed/")
shutil.copy("package_supported.json", OUT + "/payload/supported.json")
subprocess.check_call([sys.executable, "-I", "-X", "utf8", "tools/build_font.py", "font/Handjet-VF.ttf", OUT + "/payload/RubiniteArabic/ArabicFont.ttf", "500", "1", "2"])
subprocess.check_call([sys.executable, "-I", "-X", "utf8", "tools/build_font.py", "font/Handjet-VF.ttf", OUT + "/payload/RubiniteArabic/ArabicFontBold.ttf", "700", "1", "2", "bold"])
subprocess.check_call([sys.executable, "-I", "-X", "utf8", "tools/build_font.py", "font/Handjet-VF.ttf", OUT + "/payload/RubiniteArabic/ArabicFontSemi.ttf", "600", "1", "2", "bold"])
json.dump({"glyphScale": 1.0, "shortScale": 1.0, "titleCenterX": -661}, open(OUT + "/payload/RubiniteArabic/tuning.json", "w"), indent=2)
if os.path.exists("logo/logo_ar.png"): shutil.copy("logo/logo_ar.png", OUT + "/payload/RubiniteArabic/logo_ar.png")
shutil.copy("logo/bold_terms.txt", OUT + "/payload/RubiniteArabic/bold_terms.txt")
shutil.copy("translation/ar_display.json", OUT + "/payload/RubiniteArabic/ar_display.json")
shutil.copy("font/OFL.txt", OUT + "/payload/RubiniteArabic/OFL-Handjet.txt")
open(OUT + "/payload/RubiniteArabic/VERSION.txt", "w").write(VER + "\n")
# docs
for f in ("README_AR.txt", "README.md", "LICENSES.md", "KNOWN_ISSUES.md", "CHANGELOG.md", "BUILD.md"):
    shutil.copy("docs/" + f, OUT + "/docs/" + f)
shutil.copy("docs/README_AR.txt", OUT + "/README_AR.txt")
# sources (no game files)
shutil.copytree("src/loader", OUT + "/source/loader", ignore=shutil.ignore_patterns("bin", "obj", "out*"))
os.makedirs(OUT + "/source/tools"); [shutil.copy("tools/" + f, OUT + "/source/tools/") for f in ("ar_display.py", "build_font.py", "merge.py", "patchdef.py", "parse_i2.py", "batch.py")]
os.makedirs(OUT + "/source/translation"); shutil.copy("translation/ar_logical.json", OUT + "/source/translation/"); shutil.copy("translation/GLOSSARY.md", OUT + "/source/translation/")
shutil.copytree("translation/batches", OUT + "/source/translation/batches")
os.makedirs(OUT + "/source/font"); shutil.copy("font/OFL.txt", OUT + "/source/font/"); shutil.copy("font/SOURCE_HASHES.txt", OUT + "/source/font/")
os.makedirs(OUT + "/source/logo"); [shutil.copy(p, OUT + "/source/logo/") for p in ("logo/OFL-Amiri.txt", "logo/SOURCE_HASHES.txt", "logo/logo_ar.png")]; shutil.copy("tools/make_logo.py", OUT + "/source/tools/"); shutil.copy("logo/OFL-Amiri.txt", OUT + "/docs/OFL-Amiri.txt")
shutil.make_archive(f"package/RubiniteArabic-{VER}", "zip", "package", f"RubiniteArabic-{VER}")
print("built", OUT)
