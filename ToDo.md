# ToDo (optimization plan)

Objectif: rendre le projet stable, propre et performant sur le front, le back et la base.

## P0 - Stabilite et securite (priorite max)
- [ ] Retirer les secrets du repo (JWT/SMTP) et basculer vers user-secrets ou variables d'environnement.
- [ ] Ajouter un healthcheck (DB + SMTP) et le documenter dans Swagger.
- [ ] Deporter la generation PDF + envoi email en background job pour eviter les 500/timeouts.
- [ ] Normaliser le versioning des routes API (`/api/v1` partout).
- [ ] Centraliser la gestion d'erreurs (ProblemDetails uniformes).

## P1 - Performance
- [ ] Pagination + filtrage serveur pour articles, orders, users, workposts.
- [ ] Ajouter `AsNoTracking()` sur les lectures lourdes et caches cote API si besoin.
- [ ] Indexer les colonnes clefs (ex: Orders.OrderNumber, Orders.CreatedDate, Articles.Reference, WorkPosts.SiteId).
- [ ] Optimiser l'import Excel (batch configurable, transaction, feedback d'erreurs ligne par ligne).

## P2 - Qualite et maintenabilite
- [ ] Corriger les warnings de nullabilite (risque de NRE).
- [ ] Extraire la logique metier des controllers vers des services.
- [ ] Ajouter des tests unitaires et d'integration (API + services).
- [ ] Mettre en place une CI minimale (build + tests).

## Front (Blazor)
- [ ] Virtualiser le catalogue et l'historique (composant Virtualize ou pagination).
- [ ] Debouncer les recherches et filtres.
- [ ] Nettoyer l'injection HttpClient (eviter les doublons).
- [ ] Clarifier le mode mock vs mode prod (auth, roles).

## Back (API)
- [ ] Ajouter validation d'entrees (FluentValidation ou annotations).
- [ ] Rendre l'envoi d'emails tolerant aux pannes (retry, circuit breaker).
- [ ] Ajouter des endpoints de version/info (health/version).

## Base de donnees
- [ ] Remplacer les champs stock/quantite string par des types numeriques (decimal).
- [ ] Verifier les contraintes/cles et ajouter indexes manquants.
- [ ] Ajouter migrations pour l'historique et le nettoyage des logs.

## Documentation
- [ ] Mettre a jour `firstStart.md` si le flow change (queue email/PDF, secrets).
- [ ] Ajouter une section "Troubleshooting" dans le README.
