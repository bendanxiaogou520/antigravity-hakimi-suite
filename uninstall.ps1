$ErrorActionPreference = "SilentlyContinue"

Write-Host "=== Uninstalling Antigravity Hakimi Suite ===" -ForegroundColor Cyan

# 1. Stop running pet
Stop-Process -Name "HakimiPet" -Force
Start-Sleep -Milliseconds 300

# 2. Remove autostart registry entry
Remove-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run" -Name "HakimiPet" -ErrorAction SilentlyContinue

# 3. Remove hakimi-pet-bridge from hooks.json (keep all other user hooks intact)
$HooksPath = Join-Path $env:USERPROFILE ".gemini\config\hooks.json"
if (Test-Path $HooksPath) {
    try {
        $parsed = Get-Content -Path $HooksPath -Raw -Encoding UTF8 | ConvertFrom-Json
        if ($parsed -and $parsed.PSObject.Properties["hakimi-pet-bridge"]) {
            $hooksObj = [ordered]@{}
            foreach ($prop in $parsed.PSObject.Properties) {
                if ($prop.Name -ne "hakimi-pet-bridge") {
                    $hooksObj[$prop.Name] = $prop.Value
                }
            }
            $json = $hooksObj | ConvertTo-Json -Depth 12
            [System.IO.File]::WriteAllText($HooksPath, $json, (New-Object System.Text.UTF8Encoding($false)))
            Write-Host "Removed hakimi-pet-bridge from hooks.json"
        }
    } catch {}
}

# 4. Remove installed files and Desktop shortcut
$ThemeDst = Join-Path $env:USERPROFILE ".gemini\config\plugins\hakimi-starlight"
$PetDst   = Join-Path $env:LOCALAPPDATA "HakimiPet"
$LnkPath  = Join-Path ([Environment]::GetFolderPath("Desktop")) "HakimiPet.lnk"

if (Test-Path $ThemeDst) { Remove-Item -Path $ThemeDst -Recurse -Force }
if (Test-Path $PetDst)   { Remove-Item -Path $PetDst -Recurse -Force }
if (Test-Path $LnkPath)  { Remove-Item -Path $LnkPath -Force }

Write-Host "Uninstalled cleanly. Switch back to 'Default' under Antigravity Settings -> Appearance -> Preset if needed." -ForegroundColor Green
