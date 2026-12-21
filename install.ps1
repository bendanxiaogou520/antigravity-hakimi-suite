$ErrorActionPreference = "Stop"

$RootDir   = Split-Path -Parent $MyInvocation.MyCommand.Path
$ThemeDst  = Join-Path $env:USERPROFILE ".gemini\config\plugins\hakimi-starlight"
$PetDst    = Join-Path $env:LOCALAPPDATA "HakimiPet"
$HooksPath = Join-Path $env:USERPROFILE ".gemini\config\hooks.json"

Write-Host "=== Installing Antigravity Hakimi Suite ===" -ForegroundColor Cyan

# 1. Stop running pet if any
Stop-Process -Name "HakimiPet" -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 300

# 2. Install Hakimi Starlight dual-mode theme plugin
Write-Host "[1/4] Installing Hakimi Starlight theme plugin -> $ThemeDst"
New-Item -ItemType Directory -Force -Path $ThemeDst | Out-Null
Copy-Item -Path (Join-Path $RootDir "theme\*") -Destination $ThemeDst -Recurse -Force

# 3. Install Hakimi Desktop Pet (use prebuilt exe if present, else compile with csc.exe)
Write-Host "[2/4] Installing HakimiPet -> $PetDst"
New-Item -ItemType Directory -Force -Path $PetDst | Out-Null
Copy-Item -Path (Join-Path $RootDir "pet\assets") -Destination $PetDst -Recurse -Force
Copy-Item -Path (Join-Path $RootDir "pet\HakimiPet.cs") -Destination $PetDst -Force
Copy-Item -Path (Join-Path $RootDir "pet\pet_hook.py") -Destination $PetDst -Force

$ExeDst = Join-Path $PetDst "HakimiPet.exe"
$PrebuiltExe = Join-Path $RootDir "pet\HakimiPet.exe"
if (Test-Path $PrebuiltExe) {
    Copy-Item -Path $PrebuiltExe -Destination $ExeDst -Force
    Write-Host "      Copied prebuilt HakimiPet.exe"
} else {
    $Csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    if (-not (Test-Path $Csc)) {
        throw ".NET Framework 4.x csc.exe not found at $Csc"
    }
    Write-Host "      Compiling HakimiPet.cs with csc.exe..."
    & $Csc /nologo /target:winexe /optimize+ /out:$ExeDst /r:System.Drawing.dll /r:System.Windows.Forms.dll (Join-Path $PetDst "HakimiPet.cs")
    if ($LASTEXITCODE -ne 0) {
        throw "Compilation failed with exit code $LASTEXITCODE"
    }
}

# 4. Safely register zero-token Antigravity lifecycle hook (if real Python is available)
Write-Host "[3/4] Configuring Antigravity status bubble hook..."
$PyExe = $null
foreach ($cand in @("python", "py", "python3")) {
    $cmd = Get-Command $cand -ErrorAction SilentlyContinue
    if ($cmd -and $cmd.Source -and ($cmd.Source -notmatch "WindowsApps")) {
        if ($cand -eq "py") {
            try {
                $resolved = (& $cmd.Source -c "import sys; print(sys.executable)").Trim()
                if ($resolved -and (Test-Path $resolved)) { $PyExe = $resolved; break }
            } catch {}
        } else {
            $PyExe = $cmd.Source
            break
        }
    }
}

if ($PyExe) {
    $PyNorm = ($PyExe -replace "\\", "/")
    $HookScriptNorm = ((Join-Path $PetDst "pet_hook.py") -replace "\\", "/")
    $HooksDir = Split-Path -Parent $HooksPath
    New-Item -ItemType Directory -Force -Path $HooksDir | Out-Null

    $hooksObj = [ordered]@{}
    if (Test-Path $HooksPath) {
        try {
            $parsed = Get-Content -Path $HooksPath -Raw -Encoding UTF8 | ConvertFrom-Json
            if ($parsed) {
                foreach ($prop in $parsed.PSObject.Properties) {
                    $hooksObj[$prop.Name] = $prop.Value
                }
            }
        } catch {
            Write-Warning "Existing hooks.json could not be parsed; creating backup hooks.json.bak"
            Copy-Item -Path $HooksPath -Destination "$HooksPath.bak" -Force
        }
    }

    $hooksObj["hakimi-pet-bridge"] = [ordered]@{
        enabled = $true
        PreToolUse = @(
            [ordered]@{
                matcher = ".*"
                hooks = @(
                    [ordered]@{
                        type = "command"
                        command = "$PyNorm -X utf8 `"$HookScriptNorm`" --event pre_tool"
                        timeout = 3
                    }
                )
            }
        )
        Stop = @(
            [ordered]@{
                type = "command"
                command = "$PyNorm -X utf8 `"$HookScriptNorm`" --event stop"
                timeout = 3
            }
        )
    }

    $json = $hooksObj | ConvertTo-Json -Depth 12
    [System.IO.File]::WriteAllText($HooksPath, $json, (New-Object System.Text.UTF8Encoding($false)))
    Write-Host "      Registered hakimi-pet-bridge using $PyNorm"
} else {
    Write-Warning "Python not found on PATH; skipping status bubble hook (all other pet & theme features work normally)."
}

# 5. Create Desktop shortcut and launch pet detached
Write-Host "[4/4] Creating Desktop shortcut and starting HakimiPet..."
$Desktop = [Environment]::GetFolderPath("Desktop")
$LnkPath = Join-Path $Desktop "HakimiPet.lnk"
$ws = New-Object -ComObject WScript.Shell
$sc = $ws.CreateShortcut($LnkPath)
$sc.TargetPath = $ExeDst
$sc.WorkingDirectory = $PetDst
$sc.Description = "Hakimi Dual-Skin Desktop Pet for Google Antigravity"
$sc.Save()

Start-Process -FilePath $ExeDst -WorkingDirectory $PetDst | Out-Null

Write-Host ""
Write-Host "Done! Next steps:" -ForegroundColor Green
Write-Host "  1. Open Antigravity -> Settings -> Appearance -> Preset -> select 'Hakimi Starlight'."
Write-Host "  2. Double-click the Hakimi tray icon to switch between 5.5-head Anime and 2.3-head Chibi skins."
Write-Host "  3. Right-click Hakimi directly (or tray icon) for modes, size, position, and click-through toggle."
