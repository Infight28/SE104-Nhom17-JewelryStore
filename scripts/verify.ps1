$ErrorActionPreference = "Stop"
Write-Host "[1/3] Kiem tra static..."
python .\scripts\check_static.py
Write-Host "[2/3] Kiem tra JS..."
node --check .\src\JewelryStore.Web\wwwroot\js\images-map.js
node --check .\src\JewelryStore.Web\wwwroot\js\prototype-app.js
Write-Host "[3/3] Build ASP.NET Core MVC..."
dotnet restore .\src\JewelryStore.Web\JewelryStore.Web.csproj
dotnet build .\src\JewelryStore.Web\JewelryStore.Web.csproj --no-restore
