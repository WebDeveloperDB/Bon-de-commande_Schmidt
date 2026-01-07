# Structure du projet

Ce document explique les dossiers et fichiers principaux, surtout dans `BonDeCommande.API`, `BonDeCommande.Shared` et `BonDeCommande.Web`.

## Vue d ensemble
- `BonDeCommande.API/` : backend API ASP.NET Core (.NET 8)
- `BonDeCommande.Web/` : frontend Blazor WASM (.NET 8)
- `BonDeCommande.Shared/` : contrats partages (DTO, enums)
- `Docs/` : docs fonctionnelles (CDC, backlog, schemas)
- `ScriptsSQL/` : scripts SQL (ici surtout les tables de logs)
- `Library/` : DLLs utilitaires MES references par API et Web
- `Utiles/` : scripts ou fichiers utilitaires

## BonDeCommande.API (backend)
But: fournir les endpoints REST, gerer la securite, la config, et la couche de logs.

### Dossiers
- `Controllers/`
  - `OrdersController.cs` : exemple d endpoint GET pour recuperer une commande par numero.
- `Context/`
  - `MESDbContext.cs` : DbContext EF Core, branchement SQL Server, mapping de `Order` sur `TAB_MES_COMMANDES_INFOS`.
- `Model/`
  - `Order.cs` : entite de base (mapping actuel sur une table MES existante). Ce n est pas encore le modele BdC final.
- `Properties/`
  - `launchSettings.json` : profil `DEBUG` (URL, HTTPS, variables d environnement).
- `bin/` et `obj/` : sorties de build (non modifies manuellement).

### Fichiers racine importants
- `Program.cs`
  - Composition root: localisation, CORS, auth JWT, Swagger.
  - Chargement config par environnement via `appsettings.variables.json` et `appsettings.{ENV}.json`.
  - Middleware de logs MES (si Windows Event Log dispo).
- `appsettings.json`
  - Config de base (logging, hosts).
- `appsettings.DEBUG.json`, `appsettings.DEV.json`
  - Secrets JWT + connection strings (Log/Data).
- `BonDeCommande.API.csproj`
  - References NuGet + references DLL MES.
- `deploy.cmd`
  - Script d aide pour le packaging IIS (Web Deploy).

## BonDeCommande.Shared (contrats partages)
But: definir des objets communs utilises par l API et le Web.

### Dossiers et fichiers
- `Models/`
  - `ArticleDto.cs` : donnees catalogue (ref, designation, unite, disponibilite, poste de prep).
  - `CartLineDto.cs` : ligne de panier (article + quantite).
  - `OrderSummaryDto.cs` : resume commande (numero, date, statut, nb lignes, site, etc.).
  - `OrderStatus.cs` : enum des statuts (Pending, Preparing, Ready, Delivered, etc.).
- `Class1.cs`
  - Fichier placeholder d origine (peut etre supprime plus tard).
- `BonDeCommande.Shared.csproj`
  - Projet net8 partage par API et Web.

## BonDeCommande.Web (frontend)
But: UI Blazor WASM pour catalogue, panier, historique, puis admin.

### Dossiers
- `Pages/`
  - `Home.razor` + `Home.razor.cs` : page Catalogue (route `/` et `/catalogue`), filtre dispo, ajout au panier.
  - `Panier.razor` : page Panier (quantites, commentaire, creation de commande en mock).
  - `Historique.razor` : page Historique (filtre texte + statut, liste des commandes).
  - `SubHome.razor`, `NotionHome.razor` : pages de demo anciennes (pas utilisees dans le menu).
- `Layout/`
  - `MesFilledSimpleLayout.razor` : layout global (menu, header).
  - `MesFilledSimpleLayout.razor.cs` : integration MES (menus, identite, version, culture).
- `Services/`
  - `CatalogService.cs` : donnees mock du catalogue (liste en memoire).
  - `CartState.cs` : etat du panier (ajout, suppression, quantites).
  - `OrderHistoryStore.cs` : historique mock des commandes (creation + seed).
- `wwwroot/`
  - `appsettings*.json` : config front par environnement (URLs API/Auth).
  - `index.html` : page host Blazor.
  - `css/app.css` : styles de base + classes UI MVP.
  - `css/sg_radzen.css` : styles Radzen.
- `Properties/`
  - `launchSettings.json` : profils `DEBUG` et `DEBUGAPI`.
- `bin/` et `obj/` : sorties de build (non modifies manuellement).

### Fichiers racine importants
- `Program.cs`
  - Bootstrapping Blazor, chargement config env, DI services, mock auth, menu UI.
  - Injection des services UI (catalogue/panier/historique).
- `App.razor`
  - Router + layout + gestion auth.
- `_Imports.razor`
  - Usings globaux (Radzen, Shared models, Services).
- `BonDeCommande.Web.csproj`
  - References NuGet, references DLL MES, project reference vers `BonDeCommande.Shared`.

## Remarques
- L UI MVP actuelle est en mock (pas de persistance, pas d API branchee).
- Le modele BdC complet (tables metier, endpoints, regles) reste a implementer.
