<#
Tạo gói đưa web lên hosting trong thư mục deploy-output (không đưa vào Git):
  web.zip                nội dung thư mục web
  01_tao_bang.sql        tạo/cập nhật bảng, chạy lại không mất dữ liệu
  02_du_lieu_mau.sql     danh mục mẫu, không bắt buộc
Script chỉ đọc mã nguồn, không kết nối Database và không ghi chuỗi kết nối hay mật khẩu.
#>
[CmdletBinding()]
param([string]$RepoPath)

$ErrorActionPreference = 'Stop'
if (-not $RepoPath) { $RepoPath = Split-Path -Parent $PSScriptRoot }
$repoRoot = (Resolve-Path -LiteralPath $RepoPath).Path
$project = Join-Path $repoRoot 'src/JewelryStore.Web/JewelryStore.Web.csproj'
$output = Join-Path $repoRoot 'deploy-output'
$web = Join-Path $output 'web'
$utf8Bom = New-Object System.Text.UTF8Encoding($true)

$userSdk = Join-Path $env:USERPROFILE '.dotnet'
if (Test-Path -LiteralPath (Join-Path $userSdk 'sdk')) {
    $env:DOTNET_ROOT = $userSdk
    $env:PATH = "$userSdk;$env:PATH"
}
function Assert-Success([string]$Step) { if ($LASTEXITCODE -ne 0) { throw "$Step không thành công." } }

if (Test-Path -LiteralPath $web) { Remove-Item -LiteralPath $web -Recurse -Force }
New-Item -ItemType Directory -Force -Path $output | Out-Null

$previous = $env:ConnectionStrings__DefaultConnection
Push-Location $repoRoot
try {
    dotnet publish $project -c Release -o $web --nologo -v quiet
    Assert-Success 'Đóng gói web'
    # Cấu hình chỉ dùng trên máy lập trình.
    Remove-Item -LiteralPath (Join-Path $web 'appsettings.Development.json') -ErrorAction SilentlyContinue

    dotnet tool restore
    Assert-Success 'Tải công cụ dotnet-ef'
    # Lệnh xuất script chỉ cần biết loại Database, không kết nối tới địa chỉ này.
    $env:ConnectionStrings__DefaultConnection = 'Server=not-used;Database=not-used'
    $schema = Join-Path $output '01_tao_bang.sql'
    dotnet ef migrations script --idempotent --project $project --configuration Release --output $schema
    Assert-Success 'Xuất script tạo bảng'
}
finally {
    $env:ConnectionStrings__DefaultConnection = $previous
    Pop-Location
}

# Script mẫu gốc chỉ cho chạy trên JewelryStore_Dev; bản hosting kiểm tra bảng của app thay cho tên Database.
$seed = [IO.File]::ReadAllText((Join-Path $repoRoot 'scripts/database/SeedDemoCatalog.sql'))
$guard = "DB_NAME() <> N'JewelryStore_Dev'"
$guardMessage = "N'Chỉ được chạy trên JewelryStore_Dev.'"
if (-not $seed.Contains($guard) -or -not $seed.Contains($guardMessage)) { throw 'SeedDemoCatalog.sql đã đổi phần kiểm tra Database; cập nhật lại script này.' }
$seed = $seed.Replace($guard, "OBJECT_ID(N'dbo.SANPHAM') IS NULL").Replace($guardMessage, "N'Chưa có bảng. Hãy chạy 01_tao_bang.sql trước.'")
[IO.File]::WriteAllText((Join-Path $output '02_du_lieu_mau.sql'), $seed, $utf8Bom)
[IO.File]::WriteAllText($schema, [IO.File]::ReadAllText($schema), $utf8Bom)

$zip = Join-Path $output 'web.zip'
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::Open($zip, 'Create')
try {
    # Tên file trong ZIP dùng dấu "/" để giải nén đúng thư mục trên mọi hosting.
    foreach ($file in Get-ChildItem -LiteralPath $web -Recurse -File) {
        $entry = $file.FullName.Substring($web.Length + 1).Replace('\', '/')
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $file.FullName, $entry) | Out-Null
    }
}
finally { $archive.Dispose() }

Write-Host "Đã tạo gói trong $output"
Get-ChildItem -LiteralPath $output -File | Select-Object Name, Length
