@echo off
title Installation Mod Menu - Supermarket Together
echo ===================================================
echo   Installation Automatique - Supermarket Together
echo ===================================================
echo.

powershell -NoProfile -ExecutionPolicy Bypass -Command ^
"$ErrorActionPreference = 'Stop'; ^
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12; ^
function Find-GameDir { ^
    $candidates = @('C:\Program Files (x86)\Steam', 'C:\Program Files\Steam', 'D:\Steam', 'D:\SteamLibrary', 'D:\JEUX\Steam', 'E:\Steam', 'E:\SteamLibrary'); ^
    try { $reg = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath; if ($reg) { $candidates += $reg } } catch {} ^
    $vdf = 'C:\Program Files (x86)\Steam\steamapps\libraryfolders.vdf'; ^
    if (Test-Path $vdf) { ^
        foreach ($m in [regex]::Matches((Get-Content $vdf -Raw), '\"path\"\s+\"([^\"]+)\"')) { ^
            $candidates += ($m.Groups[1].Value -replace '\\\\', '\') ^
        } ^
    } ^
    foreach ($root in ($candidates | Select-Object -Unique)) { ^
        $p = Join-Path $root 'steamapps\common\Supermarket Together'; ^
        if (Test-Path (Join-Path $p 'Supermarket Together.exe')) { return $p } ^
    } ^
    return $null ^
}; ^
$gameDir = Find-GameDir; ^
if (-not $gameDir) { $gameDir = Read-Host 'Chemin du dossier Supermarket Together (ex: D:\Steam\steamapps\common\Supermarket Together)' }; ^
if (-not (Test-Path (Join-Path $gameDir 'Supermarket Together.exe'))) { Write-Host 'Dossier invalide !' -ForegroundColor Red; exit 1 }; ^
Write-Host \"[1/4] Jeu trouve : $gameDir\" -ForegroundColor Green; ^
$tmpFiles = @(); ^
try { ^
    if (-not (Test-Path (Join-Path $gameDir 'winhttp.dll'))) { ^
        Write-Host '[2/4] Telechargement de BepInEx x64...' -ForegroundColor Cyan; ^
        $zip = Join-Path $env:TEMP ('BepInEx_ST_' + [guid]::NewGuid().ToString('N') + '.zip'); ^
        $tmpFiles += $zip; ^
        Invoke-WebRequest -Uri 'https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.2/BepInEx_win_x64_5.4.23.2.zip' -OutFile $zip -UseBasicParsing; ^
        Expand-Archive -Path $zip -DestinationPath $gameDir -Force ^
    } else { Write-Host '[2/4] BepInEx deja present.' -ForegroundColor Green }; ^
    $plugins = Join-Path $gameDir 'BepInEx\plugins'; ^
    $scripts = Join-Path $gameDir 'BepInEx\scripts'; ^
    $cfgDir = Join-Path $gameDir 'BepInEx\config'; ^
    New-Item -ItemType Directory -Path $plugins, $scripts, $cfgDir -Force | Out-Null; ^
    if (-not (Test-Path (Join-Path $plugins 'ScriptEngine.dll'))) { ^
        Write-Host '[3/4] Telechargement de ScriptEngine...' -ForegroundColor Cyan; ^
        $seZip = Join-Path $env:TEMP ('ScriptEngine_ST_' + [guid]::NewGuid().ToString('N') + '.zip'); ^
        $seTmp = Join-Path $env:TEMP ('ScriptEngine_ST_ext_' + [guid]::NewGuid().ToString('N')); ^
        $tmpFiles += @($seZip, $seTmp); ^
        Invoke-WebRequest -Uri 'https://github.com/BepInEx/BepInEx.Debug/releases/download/r11.2/ScriptEngine_r11.2.zip' -OutFile $seZip -UseBasicParsing; ^
        Expand-Archive -Path $seZip -DestinationPath $seTmp -Force; ^
        Copy-Item (Join-Path $seTmp 'BepInEx\plugins\ScriptEngine.dll') (Join-Path $plugins 'ScriptEngine.dll') -Force ^
    }; ^
    $doorstop = Join-Path $gameDir 'doorstop_config.ini'; ^
    if (Test-Path $doorstop) { (Get-Content $doorstop) -replace '^enabled\s*=\s*false', 'enabled = true' | Set-Content $doorstop -Encoding UTF8 }; ^
    $seCfg = Join-Path $cfgDir 'com.bepis.bepinex.scriptengine.cfg'; ^
    if (-not (Test-Path $seCfg)) { ^
        \"[AutoReload]`r`nEnableFileSystemWatcher = true`r`nAutoReloadDelay = 3`r`n[General]`r`nLoadOnStart = true`r`nReloadKey = F6\" | Set-Content $seCfg -Encoding UTF8 ^
    } else { ^
        $c = Get-Content $seCfg; ^
        $c = $c -replace '^EnableFileSystemWatcher\s*=\s*false', 'EnableFileSystemWatcher = true'; ^
        $c = $c -replace '^LoadOnStart\s*=\s*false', 'LoadOnStart = true'; ^
        $c | Set-Content $seCfg -Encoding UTF8 ^
    }; ^
    $bepCfg = Join-Path $cfgDir 'BepInEx.cfg'; ^
    if (Test-Path $bepCfg) { (Get-Content $bepCfg) -replace '^HideManagerGameObject\s*=\s*false', 'HideManagerGameObject = true' | Set-Content $bepCfg -Encoding UTF8 }; ^
    Write-Host '[4/4] Installation du Mod Menu...' -ForegroundColor Cyan; ^
    $here = Split-Path -Parent '%~f0'; ^
    $localDll = Join-Path $here 'SupermarketTogetherKacker.dll'; ^
    $localPdb = Join-Path $here 'SupermarketTogetherKacker.pdb'; ^
    if (Test-Path $localDll) { ^
        Copy-Item $localDll (Join-Path $scripts 'SupermarketTogetherKacker.dll') -Force; ^
        if (Test-Path $localPdb) { Copy-Item $localPdb (Join-Path $scripts 'SupermarketTogetherKacker.pdb') -Force } ^
    } else { ^
        $baseUrl = 'https://raw.githubusercontent.com/Kurotsuki-Studio/Supermarket-Mod/main/dist/'; ^
        Invoke-WebRequest -Uri ($baseUrl + 'SupermarketTogetherKacker.dll') -OutFile (Join-Path $scripts 'SupermarketTogetherKacker.dll') -UseBasicParsing; ^
        Invoke-WebRequest -Uri ($baseUrl + 'SupermarketTogetherKacker.pdb') -OutFile (Join-Path $scripts 'SupermarketTogetherKacker.pdb') -UseBasicParsing ^
    }; ^
    Write-Host ''; ^
    Write-Host 'Installation terminee ! Aucun fichier temporaire conserve.' -ForegroundColor Green; ^
    Write-Host 'Touches: F1 = Menu | F2 = Curseur | F3 = Fly | F6 = Reload' -ForegroundColor Yellow ^
} finally { ^
    foreach ($f in $tmpFiles) { if (Test-Path $f) { Remove-Item $f -Recurse -Force -ErrorAction SilentlyContinue } } ^
}"

echo.
pause
(goto) 2>nul & del "%~f0"
