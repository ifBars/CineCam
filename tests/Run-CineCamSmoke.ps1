#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Runs the release-facing CineCam smoke test on Mono or IL2CPP.

.DESCRIPTION
    Rebuilds CineCam, temporarily installs only the matching runtime DLL, loads
    an existing save, validates camera/input transitions, captures the editor,
    preserves evidence, and restores the live CineCam install and UI state.
#>

param(
    [ValidateSet("Mono", "Il2cpp")]
    [string]$Runtime = "Il2cpp",
    [Parameter(Mandatory = $true)]
    [string]$GamePath,
    [string]$OutputRoot = "",
    [int]$SaveSlot = 1,
    [ValidateRange(30, 600)]
    [int]$TimeoutSeconds = 150,
    [switch]$AllowExtraMods
)

$ErrorActionPreference = "Stop"

function Assert-Path([string]$Path, [string]$Description) {
    if (-not (Test-Path -LiteralPath $Path)) {
        throw "$Description not found: $Path"
    }
}

function Capture-WindowScreenshot([int]$ProcessId, [string]$OutputPath) {
    Add-Type -AssemblyName System.Drawing
    if (-not ("CineCamWin32" -as [type])) {
        Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class CineCamWin32 {
    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }
}
"@
    }

    $process = Get-Process -Id $ProcessId -ErrorAction Stop
    if ($process.MainWindowHandle -eq [IntPtr]::Zero) { return $false }
    $rect = New-Object CineCamWin32+RECT
    if (-not [CineCamWin32]::GetWindowRect($process.MainWindowHandle, [ref]$rect)) { return $false }

    $width = [Math]::Max(1, $rect.Right - $rect.Left)
    $height = [Math]::Max(1, $rect.Bottom - $rect.Top)
    $bitmap = New-Object System.Drawing.Bitmap($width, $height)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    try {
        $graphics.CopyFromScreen($rect.Left, $rect.Top, 0, 0, $bitmap.Size)
        $bitmap.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
        return $true
    }
    finally {
        $graphics.Dispose()
        $bitmap.Dispose()
    }
}

$repoRoot = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($OutputRoot)) {
    $OutputRoot = Join-Path $repoRoot "artifacts\smoke"
}

$GamePath = [IO.Path]::GetFullPath($GamePath)
$runId = "{0}-{1}" -f (Get-Date -Format "yyyyMMdd-HHmmss"), $Runtime.ToLowerInvariant()
$outputDir = Join-Path ([IO.Path]::GetFullPath($OutputRoot)) $runId
$backupDir = Join-Path $outputDir "backups"
$resultPath = Join-Path $outputDir "result.txt"
$windowScreenshotPath = Join-Path $outputDir "window-capture.png"
$logCopyPath = Join-Path $outputDir "Latest.log"
$timelinePath = Join-Path $outputDir "timeline.txt"
$exePath = Join-Path $GamePath "Schedule I.exe"
$modsPath = Join-Path $GamePath "Mods"
$logPath = Join-Path $GamePath "MelonLoader\Latest.log"
$projectPath = Join-Path $repoRoot "CineCam.csproj"
$configuration = if ($Runtime -eq "Mono") { "Mono" } else { "Il2cpp" }
$targetFramework = if ($Runtime -eq "Mono") { "netstandard2.1" } else { "net6.0" }
$dllName = if ($Runtime -eq "Mono") { "CineCam_Mono.dll" } else { "CineCam_Il2CPP.dll" }
$dllPath = Join-Path $repoRoot "bin\$configuration\$targetFramework\$dllName"
$managedStateFiles = @(
    (Join-Path $GamePath "UserData\CineCam\ui_state.json"),
    (Join-Path $GamePath "UserData\CineCam\panel_states.json")
)
$cineCamDllNames = @("CineCam_Mono.dll", "CineCam_Il2CPP.dll")
$launchedProcess = $null
$mutatedFiles = @()
$timeline = [Collections.Generic.List[string]]::new()

New-Item -ItemType Directory -Path $backupDir -Force | Out-Null
Assert-Path $exePath "Schedule I executable"
Assert-Path $modsPath "Mods directory"
if ($Runtime -eq "Mono") {
    Assert-Path (Join-Path $GamePath "Schedule I_Data\Managed\Assembly-CSharp.dll") "Mono game assembly"
} else {
    Assert-Path (Join-Path $GamePath "GameAssembly.dll") "IL2CPP GameAssembly"
    Assert-Path (Join-Path $GamePath "MelonLoader\Il2CppAssemblies\Assembly-CSharp.dll") "IL2CPP wrapper assembly"
}

$existingProcesses = Get-CimInstance Win32_Process -Filter "Name = 'Schedule I.exe'" -ErrorAction SilentlyContinue |
    Where-Object { $_.ExecutablePath -and ([IO.Path]::GetFullPath($_.ExecutablePath)).StartsWith($GamePath, [StringComparison]::OrdinalIgnoreCase) }
if ($existingProcesses) {
    throw "Schedule I is already running from the target install. Close it before running the smoke test."
}

$otherMods = Get-ChildItem -LiteralPath $modsPath -Filter "*.dll" -File |
    Where-Object { $_.Name -notin $cineCamDllNames }
if ($otherMods -and -not $AllowExtraMods) {
    throw "Extra mods are installed: $($otherMods.Name -join ', '). Re-run with -AllowExtraMods to acknowledge this reduced-isolation lane."
}

try {
    $timeline.Add("BUILD|Runtime=$Runtime|Started=$(Get-Date -Format o)")
    dotnet build $projectPath -c $configuration -t:Rebuild -p:AutomateLocalDeployment=false -v:q
    if ($LASTEXITCODE -ne 0) { throw "CineCam $Runtime build failed" }
    Assert-Path $dllPath "CineCam build artifact"
    $artifactHash = (Get-FileHash -LiteralPath $dllPath -Algorithm SHA256).Hash
    $timeline.Add("BUILD_PASS|Runtime=$Runtime|SHA256=$artifactHash")

    foreach ($name in $cineCamDllNames) {
        $installedPath = Join-Path $modsPath $name
        if (Test-Path -LiteralPath $installedPath) {
            $backupPath = Join-Path $backupDir $name
            Copy-Item -LiteralPath $installedPath -Destination $backupPath -Force
            Remove-Item -LiteralPath $installedPath -Force
            $mutatedFiles += [pscustomobject]@{ Path = $installedPath; Backup = $backupPath; Existed = $true }
        } else {
            $mutatedFiles += [pscustomobject]@{ Path = $installedPath; Backup = $null; Existed = $false }
        }
    }

    foreach ($statePath in $managedStateFiles) {
        $stateName = "state-" + [IO.Path]::GetFileName($statePath)
        if (Test-Path -LiteralPath $statePath) {
            $backupPath = Join-Path $backupDir $stateName
            Copy-Item -LiteralPath $statePath -Destination $backupPath -Force
            $mutatedFiles += [pscustomobject]@{ Path = $statePath; Backup = $backupPath; Existed = $true }
        } else {
            $mutatedFiles += [pscustomobject]@{ Path = $statePath; Backup = $null; Existed = $false }
        }
    }

    Copy-Item -LiteralPath $dllPath -Destination (Join-Path $modsPath $dllName) -Force
    $timeline.Add("INSTALL_PASS|Runtime=$Runtime|Dll=$dllName|ExtraMods=$($otherMods.Count)")

    $arguments = @(
        "--cinecam-smoke",
        "--cinecam-smoke-dir", "`"$outputDir`"",
        "--cinecam-smoke-save-slot", $SaveSlot,
        "--cinecam-smoke-timeout", $TimeoutSeconds
    )
    $launchedProcess = Start-Process -FilePath $exePath -ArgumentList $arguments -WorkingDirectory $GamePath -PassThru -WindowStyle Normal
    $timeline.Add("LAUNCH|Runtime=$Runtime|PID=$($launchedProcess.Id)")

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds + 15)
    $windowCaptured = $false
    while ((Get-Date) -lt $deadline) {
        Start-Sleep -Milliseconds 500
        $launchedProcess.Refresh()

        if (-not $windowCaptured -and -not $launchedProcess.HasExited) {
            $windowCaptured = Capture-WindowScreenshot -ProcessId $launchedProcess.Id -OutputPath $windowScreenshotPath
        }

        if (Test-Path -LiteralPath $resultPath) {
            $currentResult = Get-Content -LiteralPath $resultPath -Raw
            if ($currentResult -match "^(PASS|FAIL)\|") { break }
        }
        if ($launchedProcess.HasExited) { break }
    }

    if (Test-Path -LiteralPath $logPath) {
        Copy-Item -LiteralPath $logPath -Destination $logCopyPath -Force
    }
    $resultText = if (Test-Path -LiteralPath $resultPath) {
        Get-Content -LiteralPath $resultPath -Raw
    } else {
        "FAIL|No smoke result file was written"
    }
    $timeline.Add("RESULT|$resultText")
    if ($resultText -notmatch "^PASS\|Runtime=$Runtime\|") {
        throw "CineCam $Runtime smoke failed: $resultText"
    }

    Write-Host "CineCam $Runtime smoke passed." -ForegroundColor Green
    Write-Host "Evidence: $outputDir" -ForegroundColor Green
}
finally {
    if ($launchedProcess) {
        $launchedProcess.Refresh()
        if (-not $launchedProcess.HasExited) {
            Stop-Process -Id $launchedProcess.Id -Force -ErrorAction SilentlyContinue
            [void]$launchedProcess.WaitForExit(15000)
        }
    }

    foreach ($mutation in $mutatedFiles) {
        if ($mutation.Existed -and $mutation.Backup -and (Test-Path -LiteralPath $mutation.Backup)) {
            $parent = Split-Path -Parent $mutation.Path
            New-Item -ItemType Directory -Path $parent -Force | Out-Null
            Copy-Item -LiteralPath $mutation.Backup -Destination $mutation.Path -Force
        } elseif (-not $mutation.Existed -and (Test-Path -LiteralPath $mutation.Path)) {
            Remove-Item -LiteralPath $mutation.Path -Force
        }
    }

    $timeline.Add("CLEANUP|Completed=$(Get-Date -Format o)")
    $timeline | Set-Content -LiteralPath $timelinePath -Encoding utf8
}
