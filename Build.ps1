$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(!(Test-Path -LiteralPath $csc)){throw 'Windows .NET Framework 4.x compiler required.'}
[IO.Directory]::CreateDirectory("$PSScriptRoot\dist")|Out-Null
$common=@('/nologo','/codepage:65001','/platform:x64','/reference:System.IO.Compression.dll','/optimize+','SteamLocator.cs','Window.cs','Setup.cs')
& $csc /target:winexe /win32manifest:app.manifest /out:dist\ARK-DLSSG-Setup.exe @common
if($LASTEXITCODE){throw 'Installer build failed'}
& $csc /main:Verify /target:exe /out:dist\Verify.exe @common Verify.cs
if($LASTEXITCODE){throw 'Test build failed'}

