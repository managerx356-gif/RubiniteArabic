<#
 Rubinite Arabic localization - installer / uninstaller (Windows PowerShell 5.1, no admin required).
 Usage:  powershell -NoProfile -ExecutionPolicy Bypass -File Install-RubiniteArabic.ps1 -Action Install|Uninstall|Status [-GamePath "D:\...\Rubinite"] [-Quiet]
 Touches ONLY: Rubinite_Data\ScriptingAssemblies.json, Rubinite_Data\RuntimeInitializeOnLoads.json (small text patch),
 adds Rubinite_Data\Managed\RubiniteArabicLoader.dll and the folder RubiniteArabic\. Never touches save data.
#>
param(
  [ValidateSet('Install','Uninstall','Status')][string]$Action = 'Install',
  [string]$GamePath = '',
  [switch]$Quiet
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$Root    = Split-Path -Parent $PSScriptRoot
$Payload = Join-Path $Root 'payload'
$Utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$LogDir  = Join-Path $env:LOCALAPPDATA 'RubiniteArabic\logs'
New-Item -ItemType Directory -Force -Path $LogDir | Out-Null
$LogFile = Join-Path $LogDir 'installer.log'
$DllName = 'RubiniteArabicLoader.dll'
$Entry = '{"assemblyName":"RubiniteArabicLoader","nameSpace":"RubiniteArabic","className":"Boot","methodName":"Init","loadTypes":1,"isUnityClass":false}'

function Log([string]$m, [string]$lvl = 'INFO') {
  $line = '{0} [{1}] {2}' -f (Get-Date -Format 's'), $lvl, $m
  Add-Content -LiteralPath $LogFile -Value $line -Encoding UTF8
  Write-Host $line
}
function Box([string]$text, [string]$title, [string]$icon) {
  if ($Quiet) { return }
  $opts = [System.Windows.Forms.MessageBoxOptions]::RtlReading -bor [System.Windows.Forms.MessageBoxOptions]::RightAlign
  [void][System.Windows.Forms.MessageBox]::Show($text, $title, 'OK', $icon, 'Button1', $opts)
}
function Fail([string]$en, [string]$ar) {
  Log $en 'ERROR'
  Box ($ar + "`r`n`r`n" + $en + "`r`n`r`nالسجل / Log: " + $LogFile) 'Rubinite Arabic - خطأ' 'Error'
  exit 1
}
function Sha([string]$p) { (Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLower() }
function ReadText([string]$p) { $Utf8NoBom.GetString([IO.File]::ReadAllBytes($p)) }
function WriteText([string]$p, [string]$s) { [IO.File]::WriteAllBytes($p, $Utf8NoBom.GetBytes($s)) }
function HashOfString([string]$s) {
  $sha = [Security.Cryptography.SHA256]::Create()
  ($sha.ComputeHash($Utf8NoBom.GetBytes($s)) | ForEach-Object { $_.ToString('x2') }) -join ''
}

# ---- patch operations (must mirror tools/patchdef.py) ----
function Patch-Scripting([string]$s) {
  $a = '],"types":['
  if ($s.IndexOf($a) -lt 0 -or $s.IndexOf($a) -ne $s.LastIndexOf($a)) { throw 'ScriptingAssemblies.json structure not recognised' }
  $s = $s.Replace($a, (',"' + $DllName + '"' + $a))
  $i = $s.LastIndexOf(']}'); if ($i -lt 0) { throw 'ScriptingAssemblies.json end not recognised' }
  return $s.Insert($i, ',16')
}
function Patch-Runtime([string]$s) {
  $i = $s.LastIndexOf(']}'); if ($i -lt 0) { throw 'RuntimeInitializeOnLoads.json end not recognised' }
  return $s.Insert($i, (',' + $Entry))
}
function Unpatch-Scripting([string]$s) {
  $s = $s.Replace((',"' + $DllName + '"'), '')
  if ($s.EndsWith(',16,16]}')) { $s = $s.Substring(0, $s.Length - 8) + ',16]}' }
  return $s
}
function Unpatch-Runtime([string]$s) { return $s.Replace((',' + $Entry), '') }

# ---- locate game ----
function Test-GameDir([string]$d) { return ($d -and (Test-Path -LiteralPath (Join-Path $d 'Rubinite.exe')) -and (Test-Path -LiteralPath (Join-Path $d 'Rubinite_Data'))) }
function Find-Game {
  $cands = New-Object System.Collections.Generic.List[string]
  $steam = $null
  foreach ($k in 'HKCU:\Software\Valve\Steam','HKLM:\SOFTWARE\WOW6432Node\Valve\Steam','HKLM:\SOFTWARE\Valve\Steam') {
    try { $v = (Get-ItemProperty -Path $k -ErrorAction Stop); if ($v.SteamPath) { $steam = $v.SteamPath } elseif ($v.InstallPath) { $steam = $v.InstallPath } } catch {}
    if ($steam) { break }
  }
  $libs = New-Object System.Collections.Generic.List[string]
  if ($steam) {
    $libs.Add(($steam -replace '/', '\'))
    $vdf = Join-Path ($steam -replace '/', '\') 'steamapps\libraryfolders.vdf'
    if (Test-Path -LiteralPath $vdf) {
      foreach ($m in [regex]::Matches((Get-Content -LiteralPath $vdf -Raw), '"path"\s+"([^"]+)"')) { $libs.Add(($m.Groups[1].Value -replace '\\\\', '\')) }
    }
  }
  foreach ($d in 'C:\Program Files (x86)\Steam','C:\Program Files\Steam') { $libs.Add($d) }
  foreach ($l in $libs) { $cands.Add((Join-Path $l 'steamapps\common\Rubinite')) }
  foreach ($c in $cands) { if (Test-GameDir $c) { return $c } }
  return $null
}
function Pick-Game {
  $dlg = New-Object System.Windows.Forms.FolderBrowserDialog
  $dlg.Description = 'اختر مجلد لعبة Rubinite (الذي يحتوي Rubinite.exe) / Select the Rubinite game folder (contains Rubinite.exe)'
  if ($dlg.ShowDialog() -eq 'OK') { return $dlg.SelectedPath }
  return $null
}

# ================= main =================
Log "=== Rubinite Arabic installer, action=$Action ==="
$supportedPath = Join-Path $Payload 'supported.json'
if (-not (Test-Path -LiteralPath $supportedPath)) { Fail 'payload\supported.json missing - package is incomplete.' 'الحزمة ناقصة: ملف supported.json مفقود.' }
$sup = Get-Content -LiteralPath $supportedPath -Raw | ConvertFrom-Json
$version = (Get-Content -LiteralPath (Join-Path $Payload 'RubiniteArabic\VERSION.txt') -Raw).Trim()

$game = $GamePath
if (-not (Test-GameDir $game)) { $game = Find-Game }
if (-not (Test-GameDir $game)) {
  Log 'Game not found automatically; asking user to pick the folder.'
  if ($Quiet) { Fail 'Game folder not found. Use -GamePath.' 'لم يتم العثور على مجلد اللعبة.' }
  $game = Pick-Game
}
if (-not (Test-GameDir $game)) { Fail 'No valid Rubinite folder selected.' 'لم يتم اختيار مجلد صالح للعبة Rubinite.' }
$game = (Resolve-Path -LiteralPath $game).Path
Log "Game folder: $game"
$data = Join-Path $game 'Rubinite_Data'
$managed = Join-Path $data 'Managed'
$modDir = Join-Path $game 'RubiniteArabic'
$backup = Join-Path $modDir 'backup'
$jsonRel = @('Rubinite_Data\ScriptingAssemblies.json','Rubinite_Data\RuntimeInitializeOnLoads.json')

if (Get-Process -Name 'Rubinite' -ErrorAction SilentlyContinue) { Fail 'Close the game before continuing.' 'أغلق اللعبة أولًا ثم أعد المحاولة.' }

# ---- build identity ----
$bad = @()
foreach ($p in $sup.files.PSObject.Properties) {
  if ($p.Value.patch) { continue }
  $f = Join-Path $game ($p.Name -replace '/', '\')
  if (-not (Test-Path -LiteralPath $f)) { $bad += "$($p.Name): missing"; continue }
  if ((Sha $f) -ne $p.Value.original_sha256) { $bad += "$($p.Name): hash differs" }
}
if ($bad.Count -gt 0) {
  Log ("Unsupported game build: " + ($bad -join '; ')) 'ERROR'
  if ($Action -eq 'Install') {
    Fail ("This game version is not supported by this package (supported Steam build $($sup.supported_build.steam_buildid), Unity $($sup.supported_build.unity)). Nothing was changed.`r`n" + ($bad -join "`r`n")) 'إصدار اللعبة غير مدعوم من هذه الحزمة. لم يتم تغيير أي شيء.'
  }
}

# ---- JSON state ----
function Get-JsonState([string]$rel) {
  $f = Join-Path $game $rel; $h = Sha $f
  $e = $sup.files.PSObject.Properties[($rel -replace '\\','/')].Value
  if ($h -eq $e.original_sha256) { return 'original' }
  if ($h -eq $e.patched_sha256) { return 'patched' }
  return 'unknown'
}
$states = @{}
foreach ($r in $jsonRel) { $states[$r] = Get-JsonState $r; Log "$r : $($states[$r])" }

if ($Action -eq 'Status') {
  $inst = Join-Path $modDir 'installed.json'
  $msg = "Game: $game`r`n" + (($jsonRel | ForEach-Object { "$_ : $($states[$_])" }) -join "`r`n") + "`r`nInstalled marker: $(Test-Path -LiteralPath $inst)"
  Log $msg; Box $msg 'Rubinite Arabic - Status' 'Information'; exit 0
}

if ($Action -eq 'Install') {
  foreach ($r in $jsonRel) { if ($states[$r] -eq 'unknown') { Fail "$r has unexpected content (not the supported original and not our patch). Nothing was changed." 'ملف الإعدادات الداخلي مختلف عن المتوقع. لم يتم تغيير أي شيء.' } }
  New-Item -ItemType Directory -Force -Path $backup | Out-Null
  # 1) backup originals (only when still original)
  foreach ($r in $jsonRel) {
    $name = Split-Path $r -Leaf
    $b = Join-Path $backup ($name + '.orig')
    if ($states[$r] -eq 'original' -and -not (Test-Path -LiteralPath $b)) { Copy-Item -LiteralPath (Join-Path $game $r) -Destination $b; Log "Backed up $name" }
  }
  try {
    # 2) payload files
    New-Item -ItemType Directory -Force -Path $modDir | Out-Null
    foreach ($f in Get-ChildItem -LiteralPath (Join-Path $Payload 'RubiniteArabic') -File) { if ($f.Name -eq 'tuning.json' -and (Test-Path -LiteralPath (Join-Path $modDir 'tuning.json'))) { continue }; Copy-Item -LiteralPath $f.FullName -Destination (Join-Path $modDir $f.Name) -Force }
    Copy-Item -LiteralPath (Join-Path $Payload "Managed\$DllName") -Destination (Join-Path $managed $DllName) -Force
    # 3) patch JSONs last (this is what activates the mod)
    foreach ($r in $jsonRel) {
      if ($states[$r] -eq 'patched') { continue }
      $f = Join-Path $game $r
      $s = ReadText $f
      $n = if ($r -like '*Scripting*') { Patch-Scripting $s } else { Patch-Runtime $s }
      $exp = $sup.files.PSObject.Properties[($r -replace '\\','/')].Value.patched_sha256
      if ((HashOfString $n) -ne $exp) { throw "Patched content hash mismatch for $r" }
      WriteText $f $n
      Log "Patched $r"
    }
    @{ version = $version; installed = (Get-Date -Format 's'); game = $game; build = $sup.supported_build.steam_buildid } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $modDir 'installed.json') -Encoding UTF8
  } catch {
    Log ("Install failed, rolling back: " + $_) 'ERROR'
    foreach ($r in $jsonRel) { $b = Join-Path $backup ((Split-Path $r -Leaf) + '.orig'); if (Test-Path -LiteralPath $b) { Copy-Item -LiteralPath $b -Destination (Join-Path $game $r) -Force } }
    Remove-Item -LiteralPath (Join-Path $managed $DllName) -Force -ErrorAction SilentlyContinue
    Fail ("Install failed and was rolled back: " + $_) 'فشل التثبيت وتمت إعادة الملفات إلى حالتها الأصلية.'
  }
  Log "Install OK (version $version)"
  Box ("تم تثبيت التعريب (الإصدار $version) بنجاح.`r`n`r`nافتح اللعبة ← الإعدادات ← اللغة، ثم اضغط زر اللغة حتى تظهر «العربية» (آخر خيار).`r`n`r`nلم يتم المساس بملفات الحفظ.") 'Rubinite Arabic' 'Information'
  exit 0
}

if ($Action -eq 'Uninstall') {
  try {
    foreach ($r in $jsonRel) {
      $f = Join-Path $game $r; $name = Split-Path $r -Leaf
      $exp = $sup.files.PSObject.Properties[($r -replace '\\','/')].Value
      switch ($states[$r]) {
        'original' { Log "$name already original" }
        'patched'  {
          $b = Join-Path $backup ($name + '.orig')
          if ((Test-Path -LiteralPath $b) -and ((Sha $b) -eq $exp.original_sha256)) { Copy-Item -LiteralPath $b -Destination $f -Force; Log "Restored $name from backup" }
          else { $s = ReadText $f; $n = if ($r -like '*Scripting*') { Unpatch-Scripting $s } else { Unpatch-Runtime $s }; WriteText $f $n; Log "Un-patched $name textually" }
        }
        default {
          $s = ReadText $f; $n = if ($r -like '*Scripting*') { Unpatch-Scripting $s } else { Unpatch-Runtime $s }
          if ($n -ne $s) { WriteText $f $n; Log "Removed our entries from changed $name (game was updated)" } else { Log "$name has no Rubinite Arabic entries" }
        }
      }
    }
    Remove-Item -LiteralPath (Join-Path $managed $DllName) -Force -ErrorAction SilentlyContinue
    if (Test-Path -LiteralPath $modDir) { Remove-Item -LiteralPath $modDir -Recurse -Force }
  } catch { Fail ("Uninstall failed: " + $_) 'فشلت الإزالة. راجع السجل.' }
  foreach ($r in $jsonRel) { Log ("After uninstall: $r : " + (Get-JsonState $r)) }
  Log 'Uninstall OK'
  Box "تمت إزالة التعريب واستعادة ملفات اللعبة الأصلية.`r`nلم يتم المساس بملفات الحفظ." 'Rubinite Arabic' 'Information'
  exit 0
}
