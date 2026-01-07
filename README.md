# BonDeCommande

## Contexte
Application web interne pour gerer des bons de commande (BdC) entre postes de travail et magasins.  
Objectif: remplacer un fichier Excel/VBA par une appli web securisee, multi-utilisateur, avec historique et envoi automatique d'un PDF par email.

## Documents sources
- `Docs/docs.txt` : backlog et decoupage par epics/US (MVP et nice-to-have)
- `Docs/CDC Appli BDC.pdf` : cahier des charges fonctionnel
- `Docs/BDC - Prez UHA.pdf` : schema des acteurs et du flux
- `Docs/Exemple BonDeCommande Actuel.pdf` : exemple de BdC actuel (format PDF)

## Resume fonctionnel (MVP)
- Catalogue d'articles filtrable (droits, periode de disponibilite)
- Panier multi-articles + saisie quantites + validations
- Routage automatique vers poste de preparation (par site et regles)
- Generation PDF + envoi email automatique
- Historique des commandes selon droits
- Administration: sites, postes, articles, roles, regles de preparation

Contraintes techniques:
- Front: Blazor WASM .NET 8
- API: ASP.NET Core .NET 8
- DB: SQL Server + Entity Framework
- Hebergement: IIS + Web Deploy package
- Auth: SSO (tokens ou API d'auth)

## Etat actuel du code
- API: squelette + logs, 1 route GET `OrdersController`, pas de Health/Version
- Modele DB: une entite `Order` mappee sur une table MES existante, pas de modele BdC
- Web: UI MVP en place (catalogue, panier, historique) avec donnees mockees + etat en memoire
- Shared: DTOs de base (articles, lignes panier, resume commande, statuts)
- SQL: scripts uniquement pour tables de logs
- Config env: OK en DEBUG; `appsettings.variables.json` attendu en non-DEBUG mais absent

## Ecarts principaux (par rapport au CDC)
- Absence du modele de donnees metier (sites, postes, articles, commandes, lignes, droits, etc.)
- Pas de CRUD referentiels ni logique de creation de commande
- Pas d'integration SSO/roles/policies
- Pas de generation PDF / envoi email / notifications
- UI MVP non branchee a l'API (mock + pas de persistance)

## Etape suivante conseillee (ordre propose)
1) Cadrer le modele de donnees et les regles (routage, droits, statuts)
2) Creer le schema DB + migrations EF + seed minimal
3) Construire le socle API (Health/Version + CRUD referentiels + creation commande)
4) Brancher l'UI MVP sur l'API (remplacer les mocks)
5) Brancher SSO et policies (roles)
6) PDF + email (template, stockage, SMTP, alertes admin)

## Informations manquantes a valider
- Details SSO (endpoints, claims, mapping roles)
- Serveur SMTP / comptes / templates email
- Donnees initiales (sites, postes, magasins, articles, unites)
- Regles de routage (priorites, fallback, blocage)
- Gabarit PDF (logo, champs obligatoires, stockage)
- Format d'export (Excel) et champs requis

## Structure du repo
- `BonDeCommande.API/` : API .NET 8
- `BonDeCommande.Web/` : Blazor WASM
- `BonDeCommande.Shared/` : contrats partages (DTOs de base)
- `Docs/` : docs fonctionnelles
- `ScriptsSQL/` : scripts SQL (logs seulement)
- `Library/` : DLLs utilitaires MES

## Demarrage premiere fois (Windows + Visual Studio)
1) Prerequis
   - Visual Studio 2022 (workload "ASP.NET and web development")
   - .NET 8 SDK
   - Acces a un SQL Server (local ou dev) pour les bases Log/Data
2) Ouvrir la solution `BonDeCommande.sln` dans Visual Studio
3) Laisser Visual Studio restaurer les packages (ou "Restore NuGet Packages")
4) Configurer les bases SQL (etape par etape)
   - Ouvrir SQL Server Management Studio (SSMS)
   - Se connecter au serveur SQL (local ou dev)
   - Mettre a jour `BonDeCommande.API/appsettings.DEBUG.json` avec des connection strings valides
     Exemple:
     ```json
     "ConnectionStrings_CEN": {
       "Log": "Data Source=TON_SERVEUR;Initial Catalog=TON_DB_LOG;Integrated Security=True;TrustServerCertificate=True",
       "Data": "Data Source=TON_SERVEUR;Initial Catalog=TON_DB_DATA;Integrated Security=True;TrustServerCertificate=True"
     }
     ```
   - Creer la base log si elle n'existe pas:
     ```sql
     CREATE DATABASE TON_DB_LOG;
     ```
   - Executer les scripts de logs dans la base log:
     - `ScriptsSQL/01-NOYAU/CEN/CENT/06-LOG/10_Tables/10_001_TAB_LOG_BonDeCommande.sql`
     - `ScriptsSQL/01-NOYAU/CEN/CENT/06-LOG/10_Tables/10_002_TAB_LOG_BonDeCommande_IncomingMessages.sql`
     - `ScriptsSQL/01-NOYAU/CEN/CENT/06-LOG/10_Tables/10_003_TAB_LOG_BonDeCommande_OutgoingMessages.sql`
   - (Optionnel) Executer la procedure de purge:
     - `ScriptsSQL/01-NOYAU/CEN/CENT/06-LOG/35_ProceduresStockees/35_999_spSALM_purge_BonDeCommande.sql`
   - Verifier la creation:
     ```sql
     SELECT TOP 10 * FROM dbo.TAB_LOG_BonDeCommande;
     ```
5) Configurer les projets de demarrage
   - Solution > Properties > "Multiple startup projects"
   - `BonDeCommande.API` : profile `DEBUG`
   - `BonDeCommande.Web` : profile `DEBUGAPI` (pointe sur l API locale)
6) (Optionnel) Trust du certificat HTTPS si besoin
   - `dotnet dev-certs https --trust`
7) Lancer en debug (F5)
   - API: `https://localhost:7070/swagger`
   - Web: `https://localhost:7080/` (Catalogue)

## Lancement local (socle)
- API: `BonDeCommande.API` avec `launchSettings` profile DEBUG
- Web: `BonDeCommande.Web` avec `launchSettings` profile DEBUG ou DEBUGAPI
- Variables env: `MES_ENVIRONMENT`, `MES_SITE`, `MES_LEVEL`
- Routes UI MVP: `/` (catalogue), `/panier`, `/historique`

Note: une page Health/Version est attendue pour verifier la connexion DB (a implementer).
