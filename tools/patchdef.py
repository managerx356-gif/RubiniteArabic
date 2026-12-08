"""Textual patch definition shared by build (expected hashes) and the PowerShell installer (same ops)."""
import hashlib
DLL = "RubiniteArabicLoader.dll"
ENTRY = '{"assemblyName":"RubiniteArabicLoader","nameSpace":"RubiniteArabic","className":"Boot","methodName":"Init","loadTypes":1,"isUnityClass":false}'
def patch_scripting(s):
    a = '],"types":['
    assert s.count(a) == 1 and s.rstrip().endswith(']}')
    s = s.replace(a, ',"%s"%s' % (DLL, a))
    i = s.rfind(']}')
    return s[:i] + ',16' + s[i:]
def patch_runtime(s):
    assert s.rstrip().endswith(']}')
    i = s.rfind(']}')
    return s[:i] + ',' + ENTRY + s[i:]
def sha(b): return hashlib.sha256(b).hexdigest()
