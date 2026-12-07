# Audit copied sample drawings in an installed AutoCAD Core Console.
# Never treats a successful process launch as completed AutoCAD acceptance.
[CmdletBinding()]
param([string]$CoreConsole, [string]$PackageRoot = $PSScriptRoot)
$ErrorActionPreference = 'Stop'
if (!$CoreConsole) {
    $choices = @(Get-ChildItem -LiteralPath "$env:ProgramFiles\Autodesk" -Filter accoreconsole.exe -Recurse -ErrorAction SilentlyContinue)
    if ($choices.Count -ne 1) { throw 'Specify -CoreConsole with the full path to the target AutoCAD accoreconsole.exe.' }
    $CoreConsole = $choices[0].FullName
}
if (!(Test-Path -LiteralPath $CoreConsole -PathType Leaf)) { throw 'AutoCAD Core Console was not found.' }
$source = Join-Path $PackageRoot 'Sample-DWG'
$drawings = @(Get-ChildItem -LiteralPath $source -Filter '*.dwg' -Recurse | Where-Object { $_.FullName -notmatch '[\\/]References[\\/]' -and $_.Name -notlike 'synthetic-title-block*' })
if (!$drawings.Count) { throw 'No sample DWGs were found beside this script.' }
$resultDir = Join-Path $env:LOCALAPPDATA ('JoistDetailer\AutoCAD-Review\' + [guid]::NewGuid().ToString())
New-Item -ItemType Directory -Path $resultDir | Out-Null
$results = @()
$caseIndex = 0
foreach ($drawing in $drawings) {
    $caseIndex++
    $caseDir = Join-Path $resultDir ("{0:D3}-{1}" -f $caseIndex,$drawing.BaseName)
    New-Item -ItemType Directory -Path $caseDir | Out-Null
    $copy = Join-Path $caseDir $drawing.Name
    Copy-Item -LiteralPath $drawing.FullName -Destination $copy
    $references = Join-Path $drawing.DirectoryName 'References'
    if (Test-Path -LiteralPath $references -PathType Container) { Copy-Item -LiteralPath $references -Destination (Join-Path $caseDir 'References') -Recurse }
    $originalHash = (Get-FileHash -LiteralPath $copy -Algorithm SHA256).Hash
    $runs = @()
    foreach ($pass in 1,2) {
        $script = Join-Path $caseDir "pass-$pass.scr"
        # Inline expressions avoid requiring a trusted external LISP path or weakening SECURELOAD.
        $commands = @(
            '(setq jd-old-filedia (getvar "FILEDIA"))',
            '(setvar "FILEDIA" 0)',
            '(setq jd-old-auditctl (getvar "AUDITCTL"))',
            '(setvar "AUDITCTL" 1)',
            '_.AUDIT', '_No',
            '_.REGENALL',
            '_.QSAVE',
            '(setvar "AUDITCTL" jd-old-auditctl)',
            '(setvar "FILEDIA" jd-old-filedia)',
            "(setq jd-proof (open (strcat (getvar `"DWGPREFIX`") `"pass-$pass.complete`") `"w`"))",
            '(write-line (strcat "ACADVER=" (getvar "ACADVER") ";INSUNITS=" (itoa (getvar "INSUNITS"))) jd-proof)',
            '(close jd-proof)',
            '_.QUIT', ''
        )
        [IO.File]::WriteAllText($script,($commands -join "`r`n"),[Text.Encoding]::ASCII)
        $stdout=Join-Path $caseDir "pass-$pass.stdout.log"; $stderr=Join-Path $caseDir "pass-$pass.stderr.log"
        $process=Start-Process -FilePath $CoreConsole -ArgumentList @('/i',('"'+$copy+'"'),'/s',('"'+$script+'"'),'/l','en-US') -PassThru -NoNewWindow -RedirectStandardOutput $stdout -RedirectStandardError $stderr
        if (!$process.WaitForExit(180000)) { $process.Kill(); throw "AutoCAD timed out. Logs: $caseDir" }
        $process.WaitForExit()
        $log=Get-Content -LiteralPath $stdout -Raw
        $proof=Test-Path -LiteralPath (Join-Path $caseDir "pass-$pass.complete")
        $auditZero=$log -match '(?is)Total errors found\s+0\s+fixed\s+0'
        $runs += [ordered]@{ Pass=$pass; ExitCode=$process.ExitCode; ReachedSave=$proof; AuditZeroErrors=$auditZero; Status=if($process.ExitCode -eq 0 -and $proof -and $auditZero){'passed'}else{'review required'} }
        Get-ChildItem -LiteralPath $caseDir -Filter '*.adt' | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $caseDir "pass-$pass.audit.txt") }
    }
    $results += [ordered]@{File=$drawing.FullName.Substring($source.Length).TrimStart([char[]]"\/");OriginalSha256=$originalHash;SavedSha256=(Get-FileHash -LiteralPath $copy -Algorithm SHA256).Hash;Runs=$runs}
}
$report=[ordered]@{Engine=$CoreConsole;CreatedUtc=[DateTime]::UtcNow.ToString('o');Results=$results;InteractiveEditAndPlot='not tested by this script';ExternalReferenceReloadAndAppearance='manual check required';Note='Pass 1 audits and saves a copy; pass 2 reopens, audits and saves it again. Audit errors are not automatically repaired.'}
$report | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $resultDir 'autocad-results.json') -Encoding UTF8
Write-Host "AutoCAD evidence saved in $resultDir"
if (@($results | Where-Object { @($_.Runs | Where-Object Status -ne 'passed').Count -gt 0 }).Count -gt 0) { exit 1 }
