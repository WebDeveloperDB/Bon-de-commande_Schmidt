# ToDo (plan priorise de stabilisation globale)

Date audit: 2026-02-12
Objectif: rendre le projet stable, securise, performant, maintenable et exploitable en production.

## 1) Constat de l audit (front, back, base, ops)

### Front (Blazor WASM)
- Authentification simulee active par defaut (mode mock + roles simules).
- Chargements massifs de donnees puis filtrage/pagination cote client (catalogue, historique, pages admin).
- Injection `HttpClient` en double dans le bootstrap.
- Plusieurs traitements UI artificiels avec `Task.Delay(500)`.
- Validation metier front limitee (beaucoup de controles relies au back).

### Back (API)
- Incoherence de versionnement: certaines routes sont en `api/v1/*`, d autres en `api/*`.
- Endpoints sensibles en `AllowAnonymous` (commandes et operations associees).
- Secrets sensibles versionnes (JWT, SMTP), plus fallback email hardcode.
- Gestion d erreurs heterogene (`StatusCode(500, ex.Message)`, `Problem(...)`, stacktrace exposee).
- Controllers tres charges (logique metier, acces DB, PDF, email, routage dans les memes classes).
- Creation de commande non decouplee (transaction metier + side effects externes dans la meme requete HTTP).

### Base de donnees (EF Core + SQL Server)
- Champs metier critiques encore en `string` (ex: stock/quantite article), parse repetitifs dans le code.
- Contraintes et indexes metier insuffisants (pas de garantie forte sur unicite de certaines donnees).
- Historique des migrations fragile (renommages avec caracteres speciaux, down migration risquee).
- Peu de garde-fous de qualite de donnees (normalisation, contraintes metier, checks).

### Qualite, tests, ops
- Pas de projet de tests automatises (unitaires/integration/E2E).
- Pas de pipeline CI/CD actif dans `.github`.
- Warnings de nullabilite encore presents au build.
- Observabilite partielle (logs) mais pas de strategy complete health/readiness/metrics/traces.

## 2) Plan priorise

## P0 - Securite et disponibilite (immediat: semaine 0 a 2)

- [ ] [SEC-01] Sortir tous les secrets du repo et les faire tourner
Pourquoi: les secrets exposes (JWT/SMTP) sont exploitables immediatement.
But: eliminer le risque de compromission et de reuse des credentials.
Done: secrets retires des fichiers versionnes, rotation effectuee, stockage via variables d environnement/user-secrets/secret manager, guide de rotation documente.

- [ ] [SEC-02] Verrouiller les endpoints critiques (orders/workposts/admin)
Pourquoi: des endpoints sensibles sont accessibles anonymement.
But: imposer authentification + autorisation par role/policy sur toutes les operations metier.
Done: endpoints commandes/import/admin proteges, policies explicites, tests d acces anon -> 401/403.

- [ ] [SEC-03] Mettre fin au mode auth mock en dehors du local explicite
Pourquoi: le mode mock peut contourner les controles de securite en environnement non maitrise.
But: forcer un mode d auth strict par environnement.
Done: flag unique `AuthMode` (`Mock` local seulement, `Real` ailleurs), guard au startup, echec au demarrage si config incoherente.

- [ ] [SEC-04] Uniformiser la gestion des erreurs avec `ProblemDetails`
Pourquoi: renvoyer `ex.Message`/`StackTrace` divulgue des informations internes.
But: standardiser les erreurs clients sans fuite d info sensible.
Done: middleware global d exception, mapping des erreurs metier/techniques, correlation id, plus de stacktrace en reponse HTTP.

- [ ] [SEC-05] Proteger ou supprimer les endpoints de diagnostic ouverts
Pourquoi: les endpoints de test exposent des details internes de la base et de l etat applicatif.
But: conserver des diagnostics utiles sans exposition publique.
Done: endpoints de debug supprimes ou restreints (admin/dev only), version securisee des checks d infra.

- [ ] [REL-01] Ajouter healthchecks `live` et `ready` (DB + SMTP + dependencies)
Pourquoi: impossible de piloter correctement la disponibilite sans endpoints de sante fiables.
But: permettre supervision et orchestration robustes.
Done: `/health/live` (process) et `/health/ready` (DB + SMTP + prerequis), swagger/doc a jour.

- [ ] [REL-02] Deporter PDF + emails en background job
Pourquoi: creation commande synchrone + PDF + SMTP augmente les timeouts et 500.
But: rendre l API reactive et resiliente aux pannes externes.
Done: requete commande persiste vite (202/200), queue de traitement, retries parametrables, statut de traitement consultable.

- [ ] [REL-03] Encadrer la creation commande par transaction metier + idempotence
Pourquoi: risque d etat partiel (stock decremente, email partiellement envoye, erreurs intermediaires).
But: garantir coherence et re-execution sans doublon.
Done: transaction DB pour ecriture metier, cle idempotence, numero commande unique garanti par contrainte.

- [ ] [API-01] Normaliser toutes les routes en `/api/v1/*`
Pourquoi: incoherence actuelle qui complique clients, doc, versionning et deprecation.
But: offrir un contrat API stable et evolutif.
Done: routes homogenes, redirections/deprecations documentees, clients front alignes.

## P1 - Architecture applicative et qualite metier (semaine 2 a 5)

- [ ] [ARC-01] Extraire la logique metier des controllers vers des services applicatifs
Pourquoi: controllers trop volumineux, maintenance et testabilite faibles.
But: separer transport HTTP, regles metier, acces donnees et integrations externes.
Done: services metier par domaine (orders, articles, imports, notifications), controllers minces, dependances injectees clairement.

- [ ] [ARC-02] Introduire validation d entree systematique (FluentValidation ou equivalent)
Pourquoi: validations disperses et inegales selon endpoints.
But: bloquer les donnees invalides au plus tot avec erreurs explicites.
Done: validateurs pour DTO critiques, reponses 400 uniformes, tests de validation.

- [ ] [ARC-03] Clarifier le modele de statut commande et ses transitions
Pourquoi: statuts manipules sous forme de strings avec variantes (accents, espaces, casse).
But: fiabiliser les transitions et eviter les regressions.
Done: enum/etat metier central, transitions autorisees explicites, mapping I18N propre.

- [ ] [ARC-04] Decoupler notification email de la logique transactionnelle
Pourquoi: l envoi email est un side effect fragile melange au coeur de la logique commande.
But: isoler ce qui peut echouer sans casser la transaction metier.
Done: pattern outbox/event interne, worker d envoi, reprise sur incident.

- [ ] [ARC-05] Standardiser les DTO API (pas d exposition d entites EF)
Pourquoi: l exposition directe d entites couplent API, persistence et serialisation.
But: proteger le contrat public et simplifier evolutions schema.
Done: DTO request/response explicites sur tous les endpoints, mapping centralise.

## P2 - Performance front/back/base (semaine 3 a 7)

- [ ] [PERF-API-01] Pagination/tri/filtrage serveur sur articles, commandes, users, workposts, sites
Pourquoi: chargements complets + filtrage client degradent latence et memoire.
But: reduire payloads, temps de reponse et cout DB.
Done: endpoints pagines (`page`, `pageSize`, `sort`, `filters`), metadata de pagination, front adapte.

- [ ] [PERF-API-02] Generaliser `AsNoTracking()` sur lectures et projections ciblées
Pourquoi: tracking inutile sur lecture augmente consommation et cout EF.
But: optimiser throughput API.
Done: requetes de lecture lourdes en no-tracking, revues de requetes avec objectifs de perf.

- [ ] [PERF-API-03] Revoir requetes N+1 et `Include` excessifs
Pourquoi: certaines requetes chargent trop de graphe en memoire.
But: limiter cardinalite chargee au strict necessaire.
Done: projections SQL explicites, suppression includes inutiles, mesures avant/apres.

- [ ] [PERF-DB-01] Ajouter indexes metier manquants
Pourquoi: scans couteux sur tables en croissance.
But: stabiliser les temps de reponse en charge.
Done: indexes cibles (au minimum `Orders(OrderNumber)`, `Orders(CreatedDate)`, `Articles(Reference)`, `WorkPosts(SiteId)`, `Users(Email)`), plan d execution verifie.

- [ ] [PERF-DB-02] Imposer unicites metier critiques
Pourquoi: sans contrainte unique, risque de doublons silencieux.
But: garantir integrite fonctionnelle.
Done: contraintes uniques sur identifiants metier choisis (ex: `OrderNumber`, `Site.Code`, eventuellement `Article.Reference` selon regle), gestion des collisions.

- [ ] [PERF-DB-03] Migrer les champs quantite/stock string vers numerique
Pourquoi: parse runtime repetitifs, erreurs culture/precision et calculs fragiles.
But: fiabiliser calcul stock et accelerer traitements.
Done: nouvelles colonnes numeriques (`decimal`), migration de donnees, fallback erreurs conversion, suppression progressive des anciens usages string.

- [ ] [PERF-IMPORT-01] Industrialiser les imports (batch, transaction, erreurs ligne par ligne)
Pourquoi: imports actuels restent fragiles sur gros volumes et reporting d erreurs limite.
But: importer vite et de facon audit-able.
Done: taille batch configurable, transaction par lot, rapport detaille (ligne/colonne/raison), resume final exploitable UI.

- [ ] [PERF-FRONT-01] Passer les grilles en mode serveur ou virtualise
Pourquoi: pages actuelles manipulent de gros jeux en memoire navigateur.
But: fluidifier UX desktop/mobile sur gros volumes.
Done: virtualisation ou data source serveur sur catalogue/historique/admin.

- [ ] [PERF-FRONT-02] Debouncer recherches et filtres (300-500ms)
Pourquoi: recalculs frequents et rerenders inutiles a chaque frappe.
But: reduire cout UI et appels API.
Done: debounce uniforme sur zones de recherche, experience utilisateur plus stable.

- [ ] [PERF-FRONT-03] Supprimer les `Task.Delay` de simulation
Pourquoi: latence artificielle et perception degradee.
But: afficher la vraie progression (loading state reel).
Done: suppression des delays fixes, loaders relies a l etat reel des appels.

## P3 - Fiabilite schema et maintenabilite (semaine 5 a 8)

- [ ] [DB-01] Nettoyer l historique des migrations et corriger les migrations risquees
Pourquoi: certaines migrations (notamment down) touchent des objets hors perimetre et peuvent casser un rollback.
But: rendre les migrations predictibles et reproductibles.
Done: audit complet migration par migration, correction des down dangereux, strategie de baseline documentee.

- [ ] [DB-02] Renforcer contraintes de qualite de donnees
Pourquoi: peu de checks sur formats/coherence metier.
But: reduire la dette data et les cas invalides.
Done: contraintes CHECK utiles (ex: quantite >= 0), longueurs/nullable alignes metier, policies de normalisation.

- [ ] [QUAL-01] Traiter les warnings de nullabilite et obsolescence
Pourquoi: warnings actuels cachent des risques de NRE en production.
But: augmenter robustesse et lisibilite du code.
Done: build sans warnings critiques (au moins sur API/Web), corrections ciblees avec tests.

- [ ] [QUAL-02] Unifier conventions techniques
Pourquoi: style heterogene (dates local/UTC, nommage, messages d erreur, logs console).
But: faciliter maintenance et onboarding.
Done: conventions documentees + appliquees (UTC, logs structures, nommage DTO/routes/status).

## P4 - Tests, CI/CD et exploitation (semaine 6 a 10)

- [ ] [TEST-01] Creer un socle de tests unitaires metier
Pourquoi: aucune protection automatique contre les regressions sur regles complexes.
But: securiser evolutions de routing, stock, statuts, validation.
Done: suite de tests sur services metier critiques (orders/articles/import).

- [ ] [TEST-02] Ajouter tests d integration API (DB + auth + erreurs)
Pourquoi: besoin de verifier comportement reel HTTP/EF.
But: valider contrats API et cas d erreur majeurs.
Done: tests d integration pour endpoints essentiels (orders/articles/users/imports), jeu de donnees de test isole.

- [ ] [TEST-03] Ajouter tests E2E front sur parcours critiques
Pourquoi: front riche avec nombreux etats/filtres/imports.
But: prevenir regressions UX/fonctionnelles sur parcours majeurs.
Done: scenarios E2E minimum (catalogue -> panier -> commande, historique, ecrans admin).

- [ ] [CI-01] Mettre en place CI minimale dans `.github/workflows`
Pourquoi: absence de garde-fous automatiques a chaque commit.
But: bloquer les regressions avant merge.
Done: pipeline build + tests + verif format/analyzers + publication des artefacts.

- [ ] [OPS-01] Ajouter supervision applicative et runbook exploitation
Pourquoi: peu de visibilite en cas d incident prod.
But: reduire MTTR et fiabiliser exploitation.
Done: logs structures, metriques de base, alertes health, runbook incidents (DB down, SMTP down, queue bloquee).

- [ ] [OPS-02] Rendre l envoi email tolerant aux pannes
Pourquoi: SMTP est une dependance externe instable.
But: eviter l echec brutal des flux metier.
Done: retries bornees + circuit breaker + dead-letter sur echec definitif, tableaux de suivi.

- [ ] [DOC-01] Mettre a jour documentation de demarrage et de troubleshooting
Pourquoi: docs actuelles ne couvrent pas completement les changements cibles (secrets, queue, health, CI).
But: faciliter prise en main et support.
Done: `README.md` + `firstStart.md` + section troubleshooting completes et coherentes.

## 3) Ordre d execution recommande

- [ ] Phase 1 (S0-S2): SEC-01 a SEC-05, REL-01, API-01.
- [ ] Phase 2 (S2-S5): REL-02, REL-03, ARC-01 a ARC-05.
- [ ] Phase 3 (S3-S7): PERF-API-01 a PERF-FRONT-03, PERF-DB-01 a PERF-DB-03.
- [ ] Phase 4 (S5-S10): DB-01, DB-02, QUAL-01, QUAL-02, TEST-01 a OPS-02, DOC-01.

## 4) Definition de succes (cibles mesurables)

- [ ] Zero secret sensible dans le repo, credentials rotates.
- [ ] 100% des endpoints metier critiques proteges par auth/policies.
- [ ] 100% des erreurs API en `ProblemDetails` sans fuite de stacktrace.
- [ ] Temps de reponse p95 reduit sur les listes volumineuses (avant/apres mesure).
- [ ] Flux commande resilient (pas de timeout HTTP du a PDF/email).
- [ ] Build propre + tests automatiques en CI a chaque PR.
- [ ] Documentation operationnelle suffisante pour demarrage et incident niveau 1.
