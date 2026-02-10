# BonDeCommande

Application web interne pour gerer des bons de commande (BdC) entre postes de travail et magasins. Objectif: remplacer un fichier Excel/VBA par une appli web securisee, multi-utilisateur, avec historique et generation de PDF.

## Analyse du projet (etat actuel)
- Perimetre fonctionnel: catalogue articles, panier, historique, gestion referentiels, creation de commande et generation PDF cote API.
- API: CRUD articles/sites/postes/users/roles/unites/familles, routage de commande, PDF, envoi email, Swagger, logs SQL.
- Web: Blazor WASM avec catalogue, historique, gestionnaire, ecrans admin; authentification simulee en dev.
- Donnees: schema metier via EF Core, tables de logs via scripts SQL, seed en DEBUG.
- Maturite: base fonctionnelle pour un MVP technique, mais SSO reel, regles metier completes, et processus de prod restent a finaliser.
- Risques/points durs: dependance SMTP (erreurs 500 en dev sans SMTP), peu de tests automatises, plusieurs warnings de nullabilite.

## Architecture
- .NET 8 (cible `net8.0-windows`, Windows obligatoire).
- Backend: `BonDeCommande.API` (ASP.NET Core, EF Core, JWT, Swagger, logs SQL).
- Frontend: `BonDeCommande.Web` (Blazor WASM + Radzen + MES components).
- Partage: `BonDeCommande.Shared` (DTO et enums partages).
- Import: `BonDeCommande.ArticlesImport` (import Excel vers SQL).
- DLLs internes: `Library/` (MES.*). Indispensable pour build/run.

## Donnees et base SQL
- SGBD: SQL Server (LocalDB par defaut).
- Bases attendues:
  - `DB_BonDeCommande` (metier)
  - `DB_BonDeCommande_LOG` (logs API)
- Migrations EF Core: `BonDeCommande.API/Migrations`.
- Scripts logs: `ScriptsSQL/01-NOYAU/CEN/CENT/06-LOG/10_Tables/*`.
- Seed en DEBUG: declenche au demarrage de l API (`BonDeCommande.API/Data/DbSeeder.cs`).

## API (backend)
- URL locale: `https://localhost:7070`.
- Swagger: `https://localhost:7070/swagger`.
- Routes principales:
  - `api/v1/orders/*` (creation commande, PDF, blocage/deblocage)
  - `api/articles/*` (catalogue, import, archive)
  - `api/sites`, `api/workposts`, `api/users`, `api/roles`, `api/familles`, `api/unites`
  - `api/testconnection/*` (tests lecture DB)
- Auth: JWT configure, mais usage mock en dev.
- Logs: middleware MES vers tables SQL (necessite tables log).
- Email: SMTP via `SmtpSettings`.

## Web (frontend)
- URL locale: `https://localhost:7080`.
- Pages principales:
  - Catalogue: `/` ou `/catalogue`
  - Historique: `/historique`
  - Gestionnaire: `/manager/orders`
  - Admin: `/admin/*` (articles, sites, postes, users, droits)
- Auth: `TestAuthenticationStateProvider` + `MesClient` en mode mock.
- Services: appels API pour articles/commandes/referentiels + cache local.

## Configuration
- API:
  - `BonDeCommande.API/appsettings.json` (SMTP par defaut, logging)
  - `BonDeCommande.API/appsettings.DEBUG.json` (LocalDB + JWT)
  - `BonDeCommande.API/appsettings.variables.json` (utilise hors DEBUG)
- Web:
  - `BonDeCommande.Web/wwwroot/appsettings.DEBUGAPI.json` (URL API/Auth)
- Variables attendues (hors DEBUG): `MES_ENVIRONMENT`, `MES_SITE`, `MES_LEVEL`.
- CORS API: `https://localhost:7080` et `http://localhost:5288`.

## SMTP en dev (pour eviter les 500)
- Flag: `SmtpSettings.Enabled`.
- En DEBUG/DEV, il est desactive par defaut pour court-circuiter l envoi.
- Fichiers:
  - `BonDeCommande.API/appsettings.DEBUG.json`
  - `BonDeCommande.API/appsettings.DEV.json`

## Demarrage premiere fois
- Voir `firstStart.md` pour toutes les commandes (DB, migrations, import, run, verifs).
- Ports a ouvrir: 7070 (API HTTPS), 7080 (Web HTTPS).

## Import articles (Excel)
- Outil: `BonDeCommande.ArticlesImport`.
- Detecte un unique fichier `.xlsx` a la racine si `--excel` non fourni.
- Feuille par defaut: `BaseArticle`.
- Par defaut, l import remplace les articles (delete + reseed). Utiliser `--no-replace` pour conserver.

## Documentation
- `Docs/` contient CDC, backlog, schemas et exemples.
- `BD-setup.md` detaille la creation des bases et l import.

## Roadmap courte (suggestion)
- SSO/roles/policies reelles.
- CRUD metier complet (commandes, lignes, regles de routage).
- Tests (API + UI) et monitoring.
- Templates PDF + email definitifs.
