# First start (premiere fois)

Objectif: demarrer le projet proprement (API + Web), initialiser la base, appliquer les migrations, importer les articles, puis verifier que tout repond.

## Ports a ouvrir
- 7080 (front-end Blazor HTTPS)
- 7070 (API HTTPS)
- Optionnel: 7000/44346 (Web IIS Express), 62353/44321 (API IIS Express) selon `BonDeCommande.Web/Properties/launchSettings.json` et `BonDeCommande.API/Properties/launchSettings.json`
- Optionnel: 5288 (HTTP front si besoin, reference CORS)

## Prerequis
- .NET SDK 8+ (le projet cible net8.0-windows)
- SQL Server LocalDB (ou un SQL Server classique)
- sqlcmd (fourni avec SQL Server/SSMS)
- Acces aux DLLs MES dans `Library/` (deja dans le repo)
- L outil EF Core via tool manifest: `dotnet tool restore`

## Demarrage propre (recommande)

### 1) Verifications rapides
```powershell
dotnet --info
sqllocaldb info
sqlcmd -?
```

### 2) Restaurer tools/NuGet + build
```powershell
dotnet tool restore
dotnet restore BonDeCommande.sln
dotnet build BonDeCommande.sln -c Debug
```

### 3) Creer les bases LocalDB (logs + data)
```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -Q "IF DB_ID('DB_BonDeCommande_LOG') IS NULL CREATE DATABASE [DB_BonDeCommande_LOG]; IF DB_ID('DB_BonDeCommande') IS NULL CREATE DATABASE [DB_BonDeCommande];"
```

### 4) Installer le schema logs
```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -d DB_BonDeCommande_LOG -i "ScriptsSQL\01-NOYAU\CEN\CENT\06-LOG\10_Tables\10_001_TAB_LOG_BonDeCommande.sql"
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -d DB_BonDeCommande_LOG -i "ScriptsSQL\01-NOYAU\CEN\CENT\06-LOG\10_Tables\10_002_TAB_LOG_BonDeCommande_IncomingMessages.sql"
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -d DB_BonDeCommande_LOG -i "ScriptsSQL\01-NOYAU\CEN\CENT\06-LOG\10_Tables\10_003_TAB_LOG_BonDeCommande_OutgoingMessages.sql"
```

### 5) Appliquer les migrations EF Core (base DATA)
```powershell
$env:ASPNETCORE_ENVIRONMENT="DEBUG"; dotnet ef database update --project BonDeCommande.API --startup-project BonDeCommande.API
```

### 6) Importer les articles (Excel)
```powershell
dotnet run --project BonDeCommande.ArticlesImport -- --sheet BaseArticle
```
Note: par defaut, l import remplace les donnees (delete + reseed). Pour conserver les articles existants, utiliser `--no-replace`.

### 7) Lancer l API et le Web
```powershell
dotnet run --project BonDeCommande.API --launch-profile DEBUG
dotnet run --project BonDeCommande.Web --launch-profile DEBUGAPI
```

### 8) Verifier que tout repond
```powershell
curl.exe -k -s -o $env:TEMP\api_swagger.html -w "%{http_code}" https://localhost:7070/swagger/index.html
curl.exe -k -s -o $env:TEMP\web_home.html -w "%{http_code}" https://localhost:7080/
```

### 9) Arreter les serveurs (optionnel)
```powershell
$pids = Get-CimInstance Win32_Process | Where-Object { $_.CommandLine -like "*dotnet*run --project BonDeCommande.API*" -or $_.CommandLine -like "*dotnet*run --project BonDeCommande.Web*" } | Select-Object -ExpandProperty ProcessId; if ($pids) { Stop-Process -Id $pids -Force }
```

## Notes de configuration
- `BonDeCommande.API/appsettings.DEBUG.json`: connection strings, JWT secret, variables.
- `BonDeCommande.Web/wwwroot/appsettings.DEBUGAPI.json`: base URI API/Auth.
- `BonDeCommande.API/Properties/launchSettings.json`: profil DEBUG (https://localhost:7070).
- `BonDeCommande.Web/Properties/launchSettings.json`: profil DEBUGAPI (https://localhost:7080).
- Si vous utilisez un SQL Server autre que LocalDB, ajuster les connection strings dans `BonDeCommande.API/appsettings.DEBUG.json`.

## Emails en dev (optionnel)
Pour eviter les erreurs 500 liees au SMTP en local, l envoi d email peut etre desactive:
- `BonDeCommande.API/appsettings.DEBUG.json`: `"SmtpSettings": { "Enabled": false }`
- `BonDeCommande.API/appsettings.DEV.json`: `"SmtpSettings": { "Enabled": false }`
- `BonDeCommande.API/appsettings.json`: valeur par defaut `true`

Quand `Enabled` est a `false`, l API loggue l action et ignore l envoi sans echouer la requete.

## Commandes executees par l agent (ordre chronologique)
Ces commandes incluent la collecte d infos et les essais de demarrage. Elles sont listees ici pour la trace, pas forcement a rejouer telles quelles.

```powershell
Get-ChildItem -Force
Get-Content -Path PROJECT_STRUCTURE.md
Get-Content -Path README.md
Get-Content -Path BonDeCommande.API\BonDeCommande.API.csproj
Get-Content -Path BonDeCommande.Web\BonDeCommande.Web.csproj
Get-Content -Path BonDeCommande.Shared\BonDeCommande.Shared.csproj
dotnet --info
Get-ChildItem -Path BonDeCommande.API -Filter "appsettings*.json" -Force
Get-Content -Path BonDeCommande.API\appsettings.variables.json
Get-Content -Path BonDeCommande.API\appsettings.DEBUG.json
Get-Content -Path BD-setup.md
sqllocaldb info
sqlcmd -?
Get-ChildItem -Path ScriptsSQL\01-NOYAU\CEN\CENT\06-LOG\10_Tables
Get-ChildItem -Path BonDeCommande.API\Migrations
Get-Content -Path BonDeCommande.API\Program.cs
Get-Content -Path BonDeCommande.API\Properties\launchSettings.json
Get-Content -Path BonDeCommande.Web\Properties\launchSettings.json
Get-ChildItem -Path BonDeCommande.Web\wwwroot -Filter "appsettings*.json" -Force
Get-Content -Path BonDeCommande.Web\wwwroot\appsettings.DEBUGAPI.json
Get-Content -Path dotnet-tools.json
Get-Content -Path BonDeCommande.ArticlesImport\BonDeCommande.ArticlesImport.csproj
Get-ChildItem -Path Library -Filter "*.dll"
dotnet tool restore
dotnet restore BonDeCommande.sln
dotnet build BonDeCommande.sln -c Debug
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -Q "IF DB_ID('DB_BonDeCommande_LOG') IS NULL CREATE DATABASE [DB_BonDeCommande_LOG];"
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -Q "IF DB_ID('DB_BonDeCommande') IS NULL CREATE DATABASE [DB_BonDeCommande];"
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -d DB_BonDeCommande_LOG -i "ScriptsSQL\01-NOYAU\CEN\CENT\06-LOG\10_Tables\10_001_TAB_LOG_BonDeCommande.sql"
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -d DB_BonDeCommande_LOG -i "ScriptsSQL\01-NOYAU\CEN\CENT\06-LOG\10_Tables\10_002_TAB_LOG_BonDeCommande_IncomingMessages.sql"
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -d DB_BonDeCommande_LOG -i "ScriptsSQL\01-NOYAU\CEN\CENT\06-LOG\10_Tables\10_003_TAB_LOG_BonDeCommande_OutgoingMessages.sql"
$env:ASPNETCORE_ENVIRONMENT="DEBUG"; dotnet ef database update --project BonDeCommande.API --startup-project BonDeCommande.API
$apiLog = Join-Path $env:TEMP "BonDeCommande.API.log"; $webLog = Join-Path $env:TEMP "BonDeCommande.Web.log"; $api = Start-Process dotnet -ArgumentList @("run","--project","BonDeCommande.API","--launch-profile","DEBUG") -PassThru -RedirectStandardOutput $apiLog -RedirectStandardError $apiLog; $web = Start-Process dotnet -ArgumentList @("run","--project","BonDeCommande.Web","--launch-profile","DEBUGAPI") -PassThru -RedirectStandardOutput $webLog -RedirectStandardError $webLog; "API_PID=$($api.Id) WEB_PID=$($web.Id)"
$apiOut = Join-Path $env:TEMP "BonDeCommande.API.out.log"; $apiErr = Join-Path $env:TEMP "BonDeCommande.API.err.log"; $webOut = Join-Path $env:TEMP "BonDeCommande.Web.out.log"; $webErr = Join-Path $env:TEMP "BonDeCommande.Web.err.log"; $api = Start-Process dotnet -ArgumentList @("run","--project","BonDeCommande.API","--launch-profile","DEBUG") -PassThru -RedirectStandardOutput $apiOut -RedirectStandardError $apiErr; $web = Start-Process dotnet -ArgumentList @("run","--project","BonDeCommande.Web","--launch-profile","DEBUGAPI") -PassThru -RedirectStandardOutput $webOut -RedirectStandardError $webErr; "API_PID=$($api.Id) WEB_PID=$($web.Id)"
Get-Process | Where-Object { $_.ProcessName -eq "dotnet" } | Select-Object Id,ProcessName,Path
Get-CimInstance Win32_Process | Where-Object { $_.CommandLine -like "*BonDeCommande.API*" -or $_.CommandLine -like "*BonDeCommande.Web*" } | Select-Object ProcessId,CommandLine
Start-Sleep -Seconds 6; curl.exe -k -s -o $env:TEMP\api_swagger.html -w "%{http_code}" https://localhost:7070/swagger/index.html
curl.exe -k -s -o $env:TEMP\web_home.html -w "%{http_code}" https://localhost:7080/
$apiOut = Join-Path $env:TEMP "BonDeCommande.API.out.log"; $apiErr = Join-Path $env:TEMP "BonDeCommande.API.err.log"; $webOut = Join-Path $env:TEMP "BonDeCommande.Web.out.log"; $webErr = Join-Path $env:TEMP "BonDeCommande.Web.err.log"; "API OUT:"; Get-Content -Path $apiOut -Tail 20; "API ERR:"; Get-Content -Path $apiErr -Tail 20; "WEB OUT:"; Get-Content -Path $webOut -Tail 20; "WEB ERR:"; Get-Content -Path $webErr -Tail 20
$pids = Get-CimInstance Win32_Process | Where-Object { $_.CommandLine -like "*dotnet*run --project BonDeCommande.API*" -or $_.CommandLine -like "*dotnet*run --project BonDeCommande.Web*" } | Select-Object -ExpandProperty ProcessId; if ($pids) { Stop-Process -Id $pids -Force }
Get-CimInstance Win32_Process | Where-Object { $_.CommandLine -like "*BonDeCommande.API*" -or $_.CommandLine -like "*BonDeCommande.Web*" } | Select-Object ProcessId,CommandLine
Get-Content -Path BonDeCommande.Web\Program.cs
Get-Content -Path BonDeCommande.Web\Services\CatalogService.cs
Get-ChildItem -Path BonDeCommande.ArticlesImport -Force
Get-Content -Path BonDeCommande.ArticlesImport\Program.cs
Get-Content -Path ScriptsSQL\01-NOYAU\CEN\CENT\06-LOG\10_Tables\10_001_TAB_LOG_BonDeCommande.sql
dotnet tool restore
dotnet restore BonDeCommande.sln
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -Q "IF DB_ID('DB_BonDeCommande_LOG') IS NULL CREATE DATABASE [DB_BonDeCommande_LOG]; IF DB_ID('DB_BonDeCommande') IS NULL CREATE DATABASE [DB_BonDeCommande];"
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -d DB_BonDeCommande_LOG -i "ScriptsSQL\01-NOYAU\CEN\CENT\06-LOG\10_Tables\10_001_TAB_LOG_BonDeCommande.sql"
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -d DB_BonDeCommande_LOG -i "ScriptsSQL\01-NOYAU\CEN\CENT\06-LOG\10_Tables\10_002_TAB_LOG_BonDeCommande_IncomingMessages.sql"
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -d DB_BonDeCommande_LOG -i "ScriptsSQL\01-NOYAU\CEN\CENT\06-LOG\10_Tables\10_003_TAB_LOG_BonDeCommande_OutgoingMessages.sql"
$env:ASPNETCORE_ENVIRONMENT="DEBUG"; dotnet ef database update --project BonDeCommande.API --startup-project BonDeCommande.API
dotnet run --project BonDeCommande.ArticlesImport -- --sheet BaseArticle
$apiOut = Join-Path $env:TEMP "BonDeCommande.API.out.log"; $apiErr = Join-Path $env:TEMP "BonDeCommande.API.err.log"; $webOut = Join-Path $env:TEMP "BonDeCommande.Web.out.log"; $webErr = Join-Path $env:TEMP "BonDeCommande.Web.err.log"; $api = Start-Process dotnet -ArgumentList @("run","--project","BonDeCommande.API","--launch-profile","DEBUG") -PassThru -RedirectStandardOutput $apiOut -RedirectStandardError $apiErr; $web = Start-Process dotnet -ArgumentList @("run","--project","BonDeCommande.Web","--launch-profile","DEBUGAPI") -PassThru -RedirectStandardOutput $webOut -RedirectStandardError $webErr; "API_PID=$($api.Id) WEB_PID=$($web.Id) API_LOG_OUT=$apiOut API_LOG_ERR=$apiErr WEB_LOG_OUT=$webOut WEB_LOG_ERR=$webErr"
Get-CimInstance Win32_Process | Where-Object { $_.CommandLine -like "*BonDeCommande.API*" -or $_.CommandLine -like "*BonDeCommande.Web*" } | Select-Object ProcessId,CommandLine
Start-Sleep -Seconds 6; curl.exe -k -s -o $env:TEMP\api_swagger.html -w "%{http_code}" https://localhost:7070/swagger/index.html
curl.exe -k -s -o $env:TEMP\web_home.html -w "%{http_code}" https://localhost:7080/
$env:TEMP; Get-ChildItem -Path $env:TEMP -Filter "BonDeCommande.*.log" | Select-Object FullName,Length,LastWriteTime
Get-Content -Path firstStart.md
$pids = Get-CimInstance Win32_Process | Where-Object { $_.CommandLine -like "*dotnet*run --project BonDeCommande.API*" -or $_.CommandLine -like "*dotnet*run --project BonDeCommande.Web*" } | Select-Object -ExpandProperty ProcessId; if ($pids) { Stop-Process -Id $pids -Force }
Get-CimInstance Win32_Process | Where-Object { $_.CommandLine -like "*BonDeCommande.API*" -or $_.CommandLine -like "*BonDeCommande.Web*" } | Select-Object ProcessId,CommandLine
```
