<#
.SYNOPSIS
  Notchwick'in kurulum dosyasını üretir: artifacts\Notchwick-Setup-<sürüm>.exe
.DESCRIPTION
  .NET dahil edilir; kullanıcının ayrıca bir şey kurması gerekmez. Sürüm src\Notchwick\Notchwick.csproj'dan okunur.
  Gerekenler: .NET SDK ve Inno Setup 6 (winget install JRSoftware.InnoSetup --scope user).
#>
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$project = Join-Path $root 'src\Notchwick\Notchwick.csproj'
$output = Join-Path $root 'artifacts'
$publish = Join-Path $output 'publish'

$iscc = "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup 6 bulunamadı: winget install JRSoftware.InnoSetup --scope user' }

$version = ([xml](Get-Content $project -Raw -Encoding UTF8)).SelectSingleNode('//Version').InnerText
if (-not $version) { throw 'Notchwick.csproj içinde Version yok' }

if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }
dotnet publish $project -c Release -r win-x64 --self-contained true -o $publish -p:SatelliteResourceLanguages=tr -v q -nologo
if ($LASTEXITCODE) { throw 'Yayın derlemesi başarısız' }

& $iscc /Qp "/DAppVersion=$version" "/DPublishDir=$publish" "/DOutputDir=$output" (Join-Path $PSScriptRoot 'notchwick.iss')
if ($LASTEXITCODE) { throw 'Kurulum dosyası derlenemedi' }

$setup = Get-Item (Join-Path $output "Notchwick-Setup-$version.exe")
$hash = (Get-FileHash $setup -Algorithm SHA256).Hash.ToLower()
Set-Content "$($setup.FullName).sha256" "$hash  $($setup.Name)" -Encoding ascii
'{0}  ({1:0.0} MB)' -f $setup.FullName, ($setup.Length / 1MB)
"SHA-256: $hash"
