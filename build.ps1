$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$srcDir = Join-Path $root 'src'
$src = Get-ChildItem -LiteralPath $srcDir -Filter '*.cs' -ErrorAction SilentlyContinue | Select-Object -First 1
$outDir = Join-Path $root 'release'

if (!(Test-Path -LiteralPath $csc)) { throw 'csc.exe not found' }
if ($null -eq $src) { throw 'No .cs source file found in src\' }
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

$name = [IO.Path]::GetFileNameWithoutExtension($src.Name) + '.exe'
$out = Join-Path $outDir $name

& $csc /nologo /target:winexe /optimize+ /out:$out `
  /reference:System.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll `
  $src.FullName

if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
Write-Host "Built: $out" -ForegroundColor Green
