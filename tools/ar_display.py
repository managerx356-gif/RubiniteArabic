"""Logical Arabic -> display string for Unity 6 TMP with isRightToLeftText=true.
TMP lays chars right-to-left in string order, so: keep logical order, shape letters
(presentation forms), reverse LTR runs (Latin/digits), mirror brackets. Tags are opaque."""
import re, arabic_reshaper
CFG = arabic_reshaper.ArabicReshaper(configuration={
    'delete_harakat': True, 'support_ligatures': True, 'delete_tatweel': False, 'ARABIC LIGATURE ALLAH': False})
TAG = re.compile(r"(<[^>]*>|\{[^}]*\}|\[i2s_[^\]]*\]|\n|\r|\n)")
MIRROR = str.maketrans("()[]{}<>«»", ")(][}{><»«")
LTR = re.compile(r"[A-Za-z0-9][A-Za-z0-9%$.,:'’\-+/_&!?#@ ]*")
ARABIC = re.compile(r"[؀-ۿݐ-ݿﭐ-﷿ﹰ-﻿]")
def _ltr(m):
    s = m.group(0)
    core = s.rstrip(" .,:'’-+/_&!?#@")
    tail = s[len(core):]
    return core[::-1] + tail
def has_arabic(s): return bool(ARABIC.search(s))
def to_display(logical: str) -> str:
    if not has_arabic(logical): return logical   # no Arabic -> component stays LTR, nothing to reorder
    out = []
    for i, seg in enumerate(TAG.split(logical)):
        if i % 2 == 1 or not seg: out.append(seg); continue
        seg = CFG.reshape(seg) if has_arabic(seg) else seg
        seg = seg.translate(MIRROR) if has_arabic(seg) else seg
        seg = LTR.sub(_ltr, seg)
        out.append(seg)
    return "".join(out)
if __name__ == "__main__":
    for s in ["لا شيء هنا (Rubinite) <color=red>100%</color> {0}", "العربية", "هل تريد حفظ اللعبة؟"]:
        print(repr(to_display(s)))
