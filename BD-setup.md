# BD Setup (premiere execution)

Ce guide explique exactement ce qui a ete fait pour lancer le projet proprement avec une base SQL Server visible dans SSMS, en local Windows.

## Preconditions
- Windows + SQL Server LocalDB (ou SQL Server classique).
- .NET SDK 8+ installe (le projet cible net8.0-windows).
- Acces a SQLCMD (fourni avec SQL Server / SSMS).

Verifications rapides:
```powershell
dotnet --info
sqllocaldb info
sqlcmd -?
```

## 1) Config locale (DEBUG)
La config par defaut en DEBUG utilise LocalDB.
Fichier: `BonDeCommande.API/appsettings.DEBUG.json`

```json
"ConnectionStrings_CEN": {
  "Log": "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=DB_BonDeCommande_LOG;Integrated Security=True;TrustServerCertificate=True",
  "Data": "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=DB_BonDeCommande;Integrated Security=True;TrustServerCertificate=True"
}
```

Si tu utilises un autre serveur SQL, adapte ces connection strings.

## 2) Creation des bases (SQL Server / LocalDB)
Creer les bases si elles n existent pas:
```powershell
sqlcmd -S "(localdb)\\MSSQLLocalDB" -E -Q "IF DB_ID('DB_BonDeCommande_LOG') IS NULL CREATE DATABASE [DB_BonDeCommande_LOG];"
sqlcmd -S "(localdb)\\MSSQLLocalDB" -E -Q "IF DB_ID('DB_BonDeCommande') IS NULL CREATE DATABASE [DB_BonDeCommande];"
```

Tu peux confirmer dans SSMS: base `DB_BonDeCommande` et `DB_BonDeCommande_LOG`.

## 3) Schema de logs (base LOG)
Executer les scripts logs fournis:
```powershell
sqlcmd -S "(localdb)\\MSSQLLocalDB" -E -d DB_BonDeCommande_LOG -i "ScriptsSQL\\01-NOYAU\\CEN\\CENT\\06-LOG\\10_Tables\\10_001_TAB_LOG_BonDeCommande.sql"
sqlcmd -S "(localdb)\\MSSQLLocalDB" -E -d DB_BonDeCommande_LOG -i "ScriptsSQL\\01-NOYAU\\CEN\\CENT\\06-LOG\\10_Tables\\10_002_TAB_LOG_BonDeCommande_IncomingMessages.sql"
sqlcmd -S "(localdb)\\MSSQLLocalDB" -E -d DB_BonDeCommande_LOG -i "ScriptsSQL\\01-NOYAU\\CEN\\CENT\\06-LOG\\10_Tables\\10_003_TAB_LOG_BonDeCommande_OutgoingMessages.sql"
```

## 4) Schema metier via EF Core (base DATA)
Le projet contient deja une migration (`BonDeCommande.API/Migrations/20260114110211_InitialCreate.cs`).

Installer l outil EF si besoin:
```powershell
dotnet tool install --global dotnet-ef --version 8.0.22
dotnet ef --version
```

Appliquer la migration sur `DB_BonDeCommande`:
```powershell
$env:ASPNETCORE_ENVIRONMENT="DEBUG"
dotnet ef database update --project BonDeCommande.API --startup-project BonDeCommande.API
```

Verifier la creation des tables:
```powershell
sqlcmd -S "(localdb)\\MSSQLLocalDB" -E -d DB_BonDeCommande -Q "SET NOCOUNT ON; SELECT COUNT(*) AS TableCount FROM sys.tables;"
```

## 5) Donnees de test (seed)
Le seed est declenche au demarrage de l API en DEBUG (`BonDeCommande.API/Program.cs`).

Demarrer l API une fois:
```powershell
dotnet run --project BonDeCommande.API --launch-profile DEBUG
```

Dans la console, tu dois voir:
- Connexion a la base reussie
- Insertion des donnees de test (sites, postes, users, articles, commandes, lignes)

Arreter ensuite l API (Ctrl+C) si tu veux juste seed la base.

Verification rapide:
```powershell
sqlcmd -S "(localdb)\\MSSQLLocalDB" -E -d DB_BonDeCommande -Q "SET NOCOUNT ON; SELECT (SELECT COUNT(*) FROM Sites) AS Sites,(SELECT COUNT(*) FROM WorkPosts) AS WorkPosts,(SELECT COUNT(*) FROM Users) AS Users,(SELECT COUNT(*) FROM Articles) AS Articles,(SELECT COUNT(*) FROM Orders) AS Orders,(SELECT COUNT(*) FROM OrderLines) AS OrderLines;"
```

## 6) Lancer l application (API + Web)
API:
```powershell
dotnet run --project BonDeCommande.API --launch-profile DEBUG
```
URL: `https://localhost:7070/swagger`

Web:
```powershell
dotnet run --project BonDeCommande.Web --launch-profile DEBUGAPI
```
URL: `https://localhost:7080/`

## Notes utiles
- En non DEBUG, l API attend `appsettings.variables.json` (absent par defaut).
- Les roles dans l API sont fournis par un catalogue en memoire (`BonDeCommande.API/Data/RoleCatalog.cs`).
- Si tu veux reset complet: drop `DB_BonDeCommande`, puis relancer `dotnet ef database update`.

