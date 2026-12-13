param([switch]$Test, [switch]$Reel)
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $compiler = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (!(Test-Path -LiteralPath $compiler)) {throw '64-bit .NET Framework is required.'}
    & .\Tools\pack.ps1
    $filename = ([string][char]0x5927)+[char]0x80A5+[char]0x9C7C+'.exe'
    & $compiler /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /win32icon:Build\whale.ico /resource:Build\frames.bin,TideFrames "/out:Build\$filename" Source\Life.cs Source\Art.cs Source\Layer.cs Source\Desktop.cs Source\Checks.cs Source\Demo.cs
    if ($LASTEXITCODE -ne 0) {throw 'Build failed'}
    $exe = Get-Item -LiteralPath (Join-Path 'Build' $filename)
    $exe | Select-Object Name,Length,LastWriteTime
    if ($Test -or $Reel) {
        $params = @('--self-test')
        if ($Reel) { $params += '--reel' }
        $process = Start-Process -FilePath $exe.FullName -ArgumentList $params -WorkingDirectory $exe.DirectoryName -WindowStyle Hidden -PassThru -Wait
        $report = Get-Content -LiteralPath .\Build\Build\test-result.txt
        $report
        if ($process.ExitCode -ne 0 -or $report -notcontains 'PASS') {throw 'Self-test failed'}
    }
} finally { Pop-Location }
