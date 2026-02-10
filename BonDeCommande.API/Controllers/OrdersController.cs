using System;
using System.Globalization;
using BonDeCommande.API.Context;
using BonDeCommande.API.Models;
using BonDeCommande.API.Pdf;
using MES.Utilitaires.API.Controller;
using MES.Utilitaires.API.Model;
using Microsoft.AspNetCore.Authorization;
using BonDeCommande.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BonDeCommande.Shared.Models;
using CartPdfDto = BonDeCommande.Shared.Models.CartPdfDto;
using Order = BonDeCommande.API.Models.Order;
using OrderLine = BonDeCommande.API.Models.OrderLine;
using Article = BonDeCommande.API.Models.Article;

namespace BonDeCommande.API.Controllers
{
    [ApiController]
    [Route("api/v1/[controller]")]
    public class OrdersController : BaseController
    {
        private MESDbContext _context;
        private readonly IEmailService _emailService;

        public OrdersController(ControllerSettings settings, MESDbContext context, IEmailService emailService) : base(settings)
        {
            _context = context;
            _emailService = emailService;
        }

        /// <summary>
        /// Récupère les emails de tous les administrateurs actifs
        /// </summary>
        private async Task<List<string>> GetAdminEmailsAsync()
        {
            // Filtrer par le nom du rôle "Administrateur" au lieu de l'ID
            var adminEmails = await _context.Users
                .Include(u => u.Role)
                .Where(u => u.Role != null && 
                           u.Role.Name.ToLower().Contains("admin") &&
                           u.IsActive && 
                           !string.IsNullOrEmpty(u.Email) && 
                           u.Email.Contains("@"))
                .Select(u => u.Email)
                .ToListAsync();

            Console.WriteLine($"[DEBUG] GetAdminEmailsAsync: {adminEmails.Count} admin(s) trouvé(s).");
            foreach (var email in adminEmails)
            {
                Console.WriteLine($"[DEBUG] Admin email: {email}");
            }

            // Fallback sur l'email par défaut si aucun admin n'est trouvé
            if (!adminEmails.Any())
            {
                Console.WriteLine("[WARNING] Aucun admin trouvé en base, utilisation de l'email par défaut.");
                adminEmails.Add("pourcommandesss@gmail.com");
            }

            return adminEmails;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<OrderSummaryDto>>> Get()
        {
            try
            {
                if (_context.Orders == null)
                {
                    return Problem(
                        detail: "La table Orders n'existe pas dans la base de données. Veuillez contacter l'administrateur.",
                        statusCode: 500,
                        title: "Erreur de configuration de la base de données"
                    );
                }

                var ordersList = await _context.Orders
                    .Include(o => o.User)
                    .Include(o => o.PreparationPost)
                    .ThenInclude(p => p!.Site)
                    .Include(o => o.OrderLines)
                        .ThenInclude(ol => ol.Article)
                            .ThenInclude(a => a.PreparationPost)
                                .ThenInclude(p => p.Site)
                    .OrderByDescending(o => o.CreatedDate)
                    .ToListAsync();

                var dtos = ordersList.Select(o => new OrderSummaryDto
                {
                    OrderNumber = o.OrderNumber,
                    CreatedAt = o.CreatedDate,
                    Status = MapStatus(o.Status),
                    LineCount = o.OrderLines.Count,
                    UserId = o.UserId,
                    Site = o.PreparationPost != null && o.PreparationPost.Site != null ? o.PreparationPost.Site.Name : "N/A",
                    PreparationPost = o.PreparationPost != null ? o.PreparationPost.Designation : "N/A",
                    RequestedBy = !string.IsNullOrEmpty(o.RequestedBy) ? o.RequestedBy : (o.User != null ? o.User.Name : "Inconnu"),
                    Comment = o.Comments ?? string.Empty,
                    Sites = o.OrderLines
                        .Select(ol => ol.Article?.PreparationPost?.Site?.Name)
                        .Where(s => !string.IsNullOrEmpty(s))
                        .Distinct()
                        .ToList()!,
                    ProductionPosts = o.OrderLines
                        .Select(ol => ol.Article?.PreparationPost?.Designation)
                        .Where(d => !string.IsNullOrEmpty(d))
                        .Distinct()
                        .ToList()!
                }).ToList();

                return Ok(dtos);
            }
            catch (DbUpdateException dbEx)
            {
                return Problem(
                    detail: $"Erreur de base de données lors du chargement de l'historique. Détails: {dbEx.InnerException?.Message ?? dbEx.Message}",
                    statusCode: 500,
                    title: "Erreur de base de données"
                );
            }
            catch (InvalidOperationException ioEx)
            {
                return Problem(
                    detail: $"Erreur de configuration: {ioEx.Message}. Veuillez vérifier la configuration de la base de données.",
                    statusCode: 500,
                    title: "Erreur de configuration"
                );
            }
            catch (Exception ex)
            {
                return Problem(
                    detail: $"Une erreur inattendue s'est produite lors du chargement de l'historique: {ex.Message}",
                    statusCode: 500,
                    title: "Erreur serveur"
                );
            }
        }

        private static OrderStatus MapStatus(string? status)
        {
            if (string.IsNullOrEmpty(status)) return OrderStatus.Pending;

            return status.ToLower() switch
            {
                "en attente" => OrderStatus.Pending,
                "en préparation" => OrderStatus.Preparing,
                "en preparation" => OrderStatus.Preparing,
                "validée" => OrderStatus.Ready,
                "validée " => OrderStatus.Ready,
                "prêt" => OrderStatus.Ready,
                "livré" => OrderStatus.Delivered,
                "annulé" => OrderStatus.Canceled,
                "bloqué" => OrderStatus.Blocked,
                _ => Enum.TryParse<OrderStatus>(status, true, out var result) ? result : OrderStatus.Pending
            };
        }

        [HttpGet]
        [Route("{orderNumber}")]
        [AllowAnonymous]
        public async Task<IActionResult> Get(string orderNumber)
        {
            try
            {
                if (_context.Orders == null)
                {
                    return Problem(
                        detail: "La table Orders n'existe pas dans la base de données. Veuillez contacter l'administrateur.",
                        statusCode: 500,
                        title: "Erreur de configuration de la base de données"
                    );
                }

                if (string.IsNullOrWhiteSpace(orderNumber))
                {
                    return BadRequest(new
                    {
                        message = "Le numéro de commande est obligatoire.",
                        errorType = "ValidationError",
                        field = "orderNumber"
                    });
                }

                SetDefaultParameterValue();
                await SendInfo(String.Format("Demande de récupération sur la commande n°{0}", orderNumber));

                Order? o = await _context.Orders
                    .Include(o => o.User)
                    .Include(o => o.WorkPost)
                    .Include(o => o.PreparationPost)
                    .ThenInclude(p => p!.Site)
                    .Include(o => o.OrderLines)
                    .ThenInclude(ol => ol.Article)
                    .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber);

                if (o != null)
                    return Ok(o);
                else
                    return NotFound(new
                    {
                        message = $"La commande avec le numéro '{orderNumber}' n'existe pas ou a été supprimée.",
                        errorType = "NotFound"
                    });
            }
            catch (DbUpdateException dbEx)
            {
                return Problem(
                    detail: $"Erreur de base de données lors du chargement de la commande. Détails: {dbEx.InnerException?.Message ?? dbEx.Message}",
                    statusCode: 500,
                    title: "Erreur de base de données"
                );
            }
            catch (InvalidOperationException ioEx)
            {
                return Problem(
                    detail: $"Erreur de configuration: {ioEx.Message}. Veuillez vérifier la configuration de la base de données.",
                    statusCode: 500,
                    title: "Erreur de configuration"
                );
            }
            catch (Exception ex)
            {
                return Problem(
                    detail: $"Une erreur inattendue s'est produite lors du chargement de la commande: {ex.Message}",
                    statusCode: 500,
                    title: "Erreur serveur"
                );
            }
        }

        [HttpGet("{orderNumber}/pdf")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPdf(string orderNumber)
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.WorkPost)
                .Include(o => o.PreparationPost)
                .ThenInclude(p => p!.Site)
                .Include(o => o.OrderLines)
                .ThenInclude(ol => ol.Article)
                .ThenInclude(a => a!.PreparationPost)
                .ThenInclude(p => p!.Site)
                .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber);

            if (order == null)
            {
                return NotFound("Commande introuvable");
            }

            var dto = new CartPdfDto
            {
                Site = order.PreparationPost?.Site?.Name ?? "N/A",
                RequestedBy = !string.IsNullOrEmpty(order.RequestedBy) ? order.RequestedBy : (order.User?.Name ?? "N/A"),
                PreparationPost = order.PreparationPost?.Designation ?? "N/A",
                Comment = order.Comments,
                CreatedAt = order.CreatedDate,
                ProductionPosts = order.OrderLines
                    .Select(ol => ol.Article?.PreparationPost?.Designation)
                    .Where(d => !string.IsNullOrEmpty(d))
                    .Distinct()
                    .ToList()!,
                Lines = order.OrderLines.Select(ol => new CartLinePdfDto
                {
                    ArticleId = ol.ArticleId,
                    Reference = ol.Article?.Reference ?? "",
                    Designation = ol.Article?.Designation ?? "",
                    Unit = ol.Unit,
                    // Use the site from the ARTICLE's prep post if available, otherwise fallback to order post site
                    Location = GetStorageLocation(ol.Article, ol.Article?.PreparationPost?.Site?.Name ?? order.PreparationPost?.Site?.Name, ol.Article?.PreparationPost?.Designation ?? order.PreparationPost?.Designation),
                    Quantity = ol.Quantity
                }).ToList()
            };

            var document = new BonDeCommandeDocument(dto);
            var pdf = document.GeneratePdf();

            return File(
                pdf,
                "application/pdf",
                $"commande_{order.OrderNumber}.pdf"
            );
        }

        [HttpPost("create-pdf")]
        [AllowAnonymous]
        public async Task<IActionResult> CreatePdf([FromBody] CartPdfDto dto, [FromQuery] string? email)
        {
            try
            {
                // On récupère l'utilisateur qui fait la demande.
                User? user = null;

                if (dto.UserId > 0)
                {
                    user = await _context.Users.FirstOrDefaultAsync(u => u.Id == dto.UserId);
                    if (user != null)
                    {
                        Console.WriteLine($"[INFO] Utilisateur trouvé par ID ({dto.UserId}) : {user.Name}");
                    }
                }

                if (user == null && !string.IsNullOrEmpty(dto.RequestedBy))
                {
                    user = await _context.Users.FirstOrDefaultAsync(u => u.Name == dto.RequestedBy);
                    if (user != null)
                    {
                         Console.WriteLine($"[INFO] Utilisateur trouvé par Nom ({dto.RequestedBy}) : {user.Name} (ID: {user.Id})");
                    }
                }

                if (user == null)
                {
                    Console.WriteLine("[WARNING] Aucun utilisateur trouvé par ID ou Nom. Utilisation du premier user par défaut.");
                    user = await _context.Users.FirstOrDefaultAsync() ?? throw new Exception("Aucun utilisateur trouvé en base");
                }

                var workPost = await _context.WorkPosts.FirstOrDefaultAsync(wp => wp.Id == user.WorkPostId)
                            ?? await _context.WorkPosts.FirstOrDefaultAsync();

                if (workPost == null)
                {
                    throw new Exception("Aucun poste de travail trouvé en base");
                }

                // On récupère les IDs des articles concernés
                var articleIds = dto.Lines.Select(l => l.ArticleId).ToList();
                
                // On récupère tous les articles de la commande pour vérifier leurs infos (Stock, Dépôt, etc.)
                var articles = await _context.Articles
                    .Include(a => a.PreparationPost)
                    .ThenInclude(p => p!.Site)
                    .Where(a => articleIds.Contains(a.Id))
                    .ToListAsync();

                var allWorkPosts = await _context.WorkPosts.Include(wp => wp.Site).ToListAsync();

                // --- 1. VERIFICATION DU STOCK (Priorité 1) ---
                var lowStockArticles = new List<string>();
                foreach (var lineDto in dto.Lines)
                {
                    var art = articles.FirstOrDefault(a => a.Id == lineDto.ArticleId);
                    if (art != null)
                    {
                        if (string.IsNullOrWhiteSpace(art.Quantite)) continue;

                        string rawQty = art.Quantite.Replace(",", ".");
                        if (decimal.TryParse(rawQty, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal currentStock))
                        {
                            if (currentStock < lineDto.Quantity)
                            {
                                lowStockArticles.Add($"{art.Reference} ({art.Designation}) : Stock {currentStock}, Demandé {lineDto.Quantity:0.##}");
                            }
                        }
                    }
                }

                if (lowStockArticles.Any())
                {
                    return BadRequest($"Stock insuffisant pour les articles suivants :\n{string.Join("\n", lowStockArticles)}");
                }

                // --- 2. VERIFICATION DU DEPOT ET ROUTAGE (Priorité 2) ---
                foreach (var article in articles)
                {
                    WorkPost? targetPost = null;

                    WorkPost? FindPost(string? name)
                    {
                        if (string.IsNullOrWhiteSpace(name)) return null;
                        var trimmed = name.Trim();
                        return allWorkPosts.FirstOrDefault(wp =>
                            wp.Designation.Equals(trimmed, StringComparison.OrdinalIgnoreCase) ||
                            wp.PostCharge.Equals(trimmed, StringComparison.OrdinalIgnoreCase));
                    }

                    targetPost = FindPost(article.DepotPourU1)
                              ?? FindPost(article.DepotPourU2)
                              ?? FindPost(article.DepotPourU3)
                              ?? FindPost(article.DepotPourLvr)
                              ?? FindPost(article.DepotPourCls)
                              ?? FindPost(article.DepotOrigine);

                    // On met à jour le poste de préparation de l'article pour cette commande.
                    article.PreparationPost = targetPost;
                    article.PreparationPostId = targetPost?.Id;

                    if (targetPost != null)
                    {
                        Console.WriteLine($"[INFO] Routing article {article.Reference} to {targetPost.Designation} (Found via U1-Origine logic)");
                    }
                }

                // Ici c'est la validation critique : on liste les articles qui n'ont pas de "Poste de préparation" associé.
                // Ce sont eux qui bloquent la commande.
                var invalidArticles = articles
                    .Where(a => a.PreparationPostId == null)
                    .Select(a => $"{a.Reference} - {a.Designation}")
                    .ToList();

                if (invalidArticles.Any())
                {
                    // Si on a des articles invalides, on crée quand même une trace de la commande mais avec le statut "Bloqué".
                    // Ça permet à l'admin de voir ce qui a été tenté.
                    var blockedOrder = new Order
                    {
                        OrderNumber = $"CMD-{DateTime.Now:yyyyMMdd-HHmmss}",
                        CreatedDate = DateTime.Now,
                        UserId = user.Id,
                        WorkPostId = workPost.Id,
                        Status = "Bloqué",
                        Comments = dto.Comment,
                        RequestedBy = dto.RequestedBy
                    };

                    // On ajoute les lignes pour que la commande soit complète en base.
                    foreach (var lineDto in dto.Lines)
                    {
                        blockedOrder.OrderLines.Add(new OrderLine
                        {
                            ArticleId = lineDto.ArticleId,
                            Quantity = lineDto.Quantity,
                            Unit = lineDto.Unit,
                            CreatedAt = DateTime.Now
                        });
                    }

                    // Sauvegarde de la commande bloquée.
                    _context.Orders.Add(blockedOrder);
                    await _context.SaveChangesAsync();

                    // ALERTE ADMIN : On envoie un mail à tous les admins pour prévenir qu'une commande est bloquée.
                    var adminEmails = await GetAdminEmailsAsync();
                    var subject = $"ALERTE : Commande bloquée {blockedOrder.OrderNumber}";
                    var body = $@"
                        <h3>Une commande a été bloquée</h3>
                        <p><strong>Numéro de commande :</strong> {blockedOrder.OrderNumber}</p>
                        <p><strong>Raison :</strong> Les articles suivants n'ont pas de dépôt configuré :</p>
                        <ul>
                            {string.Join("", invalidArticles.Select(a => $"<li>{a}</li>"))}
                        </ul>
                        <p>Vous pouvez accéder à la commande via ce lien : <a href='https://localhost:7080/manager/orders?showBlocked=true'>Gérer les commandes bloquées</a></p>
                    ";

                    await _emailService.SendEmailToMultipleAsync(adminEmails, subject, body);
                    Console.WriteLine($"[INFO] Email d'alerte commande bloquée envoyé à {adminEmails.Count} admin(s): {string.Join(", ", adminEmails)}");

                    if (!string.IsNullOrEmpty(user.Email) && user.Email.Contains("@"))
                    {
                        try
                        {
                            var subjectUser = $"ALERTE : Votre commande {blockedOrder.OrderNumber} est bloquée";
                            var bodyUser = $@"
                                <h3>Votre commande a été bloquée</h3>
                                <p>Bonjour {user.Name},</p>
                                <p>Votre commande <strong>{blockedOrder.OrderNumber}</strong> ne peut pas être traitée automatiquement car certains articles n'ont pas de poste de préparation configuré :</p>
                                <ul>
                                    {string.Join("", invalidArticles.Select(a => $"<li>{a}</li>"))}
                                </ul>
                                <p>Un administrateur a été notifié et traitera votre commande manuellement ou vous recontactera.</p>
                            ";

                            await _emailService.SendEmailAsync(user.Email, subjectUser, bodyUser);
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"[WARNING] Failed to send user blocked alert: {ex.Message}");
                        }
                    }

                    // Et on renvoie une erreur au client pour qu'il sache pourquoi ça ne passe pas.
                    return BadRequest($"Impossible de commander. Les articles suivants n'ont pas de dépôt configuré : {string.Join(", ", invalidArticles)}. Un mail a été envoyé à l'administrateur.");
                }

                var prepPost = await _context.WorkPosts
                    .Include(wp => wp.Site) // Include Site!
                    .FirstOrDefaultAsync(wp => wp.Designation == dto.PreparationPost);

                var order = new Order
                {
                    OrderNumber = $"CMD-{DateTime.Now:yyyyMMdd-HHmmss}",
                    CreatedDate = DateTime.Now,
                    UserId = user.Id,
                    WorkPostId = workPost.Id,
                    PreparationPostId = prepPost?.Id,
                    Status = "En attente",
                    Comments = dto.Comment,
                    RequestedBy = dto.RequestedBy
                };

                dto.CreatedAt = order.CreatedDate;

                // --- LOGIQUE DE ROUTAGE (OVERRIDE DEPOT ORIGINE) ---
                var allPosts = await _context.WorkPosts.ToListAsync();
                var articleDestinations = new Dictionary<int, WorkPost>();

                foreach (var art in articles)
                {
                    if (art.PreparationPostId == null) continue;
                    WorkPost destination = art.PreparationPost!;

                    if (workPost.Id == art.PreparationPostId)
                    {
                        if (!string.IsNullOrWhiteSpace(art.DepotOrigine) &&
                            !art.DepotOrigine.Equals("Poste de production", StringComparison.OrdinalIgnoreCase))
                        {
                            var overridePost = allPosts.FirstOrDefault(p =>
                                !string.IsNullOrEmpty(p.Designation) &&
                                p.Designation.Equals(art.DepotOrigine, StringComparison.OrdinalIgnoreCase));

                            if (overridePost != null)
                            {
                                destination = overridePost;
                                Console.WriteLine($"[INFO] ROUTING OVERRIDE: User in {workPost.Designation} ordered local article {art.Reference}. 'Depot Origine' is '{art.DepotOrigine}' -> Redirecting to {destination.Designation}.");
                            }
                            else
                            {
                                Console.WriteLine($"[WARNING] ROUTING FAILED: User in {workPost.Designation} ordered local article {art.Reference}. 'Depot Origine' is '{art.DepotOrigine}' BUT no WorkPost found with that name.");
                            }
                        }
                    }
                    articleDestinations[art.Id] = destination;
                }

                var groups = articles
                    .Where(a => articleDestinations.ContainsKey(a.Id))
                    .GroupBy(a => articleDestinations[a.Id].Id)
                    .ToList();

                dto.ProductionPosts = articleDestinations.Values
                    .Select(p => p.Designation)
                    .Where(d => !string.IsNullOrEmpty(d))
                    .Distinct()
                    .ToList()!;

                // (La vérification de stock a été déplacée en haut de la méthode)

                // Populate Location for the FULL PDF (Main DTO)
                foreach (var line in dto.Lines)
                {
                    var art = articles.FirstOrDefault(a => a.Id == line.ArticleId);
                    var artPrepPost = art?.PreparationPost;

                    // Determine which post we are ACTUALLY routing to
                    var routedPost = articleDestinations.ContainsKey(line.ArticleId) ? articleDestinations[line.ArticleId] : artPrepPost;

                    // Use the article's specific preparation post site first (or the routed post's site if we had that info handy, but here routedPost is the WorkPost Entity)
                    // We should use the ROUTED post's designation for the location check
                    var siteToCheck = routedPost?.Site?.Name ?? artPrepPost?.Site?.Name ?? prepPost?.Site?.Name ?? dto.Site;

                    // For main PDF, use the ROUTED post's designation
                    var effectiveDesignation = routedPost?.Designation;
                    Console.WriteLine($"[DEBUG] Main PDF Line: Art={art?.Reference}, RoutedPost={effectiveDesignation}, DepotOrigine={art?.DepotOrigine}");
                    line.Location = GetStorageLocation(art, siteToCheck, effectiveDesignation);
                    Console.WriteLine($"[DEBUG] Resulting Location: '{line.Location}'");
                }

                foreach (var lineDto in dto.Lines)
                {
                    order.OrderLines.Add(new OrderLine
                    {
                        ArticleId = lineDto.ArticleId,
                        Quantity = lineDto.Quantity,
                        Unit = lineDto.Unit,
                        CreatedAt = DateTime.Now
                    });

                    var art = articles.FirstOrDefault(a => a.Id == lineDto.ArticleId);
                    if (art != null)
                    {
                        if (string.IsNullOrWhiteSpace(art.Quantite)) continue;

                        string rawQty = art.Quantite.Replace(",", ".");
                        if (decimal.TryParse(rawQty, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal currentStock))
                        {
                            decimal orderedQty = lineDto.Quantity;
                            decimal newStock = currentStock - orderedQty;
                            
                            art.Quantite = newStock.ToString(CultureInfo.InvariantCulture);
                            art.UpdatedAt = DateTime.Now;
                            
                            Console.WriteLine($"[STOCK] Article {art.Reference}: {currentStock} -> {newStock} (Commande de {orderedQty})");
                        }
                        else
                        {
                            Console.WriteLine($"[WARNING] Impossible de parser le stock de l'article {art.Reference} ('{art.Quantite}'). Mise à jour ignorée.");
                        }
                    }
                }

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                Console.WriteLine($"[DEBUG] CreatePdf: {articles.Count} articles trouvés en base.");
                foreach (var art in articles) Console.WriteLine($"[DEBUG] Art: {art.Reference}, Post: {art.PreparationPost?.Designation ?? "NULL"} (ID: {art.PreparationPostId})");
                Console.WriteLine($"[DEBUG] CreatePdf: {groups.Count} groupes de préparation détectés.");

                var userAttachments = new Dictionary<string, byte[]>();

                foreach (var group in groups)
                {
                    // get effective destination post for this group
                    var firstArtId = group.First().Id;
                    var post = articleDestinations[firstArtId];
                    if (post == null) continue;

                    Console.WriteLine($"[DEBUG] Poste trouvé : {post.Designation}, Email en BDD : '{(post.Email ?? "NULL")}'");

                    var articleIdsInGroup = group.Select(a => a.Id).ToList();
                    var groupLines = dto.Lines
                        .Where(l => articleIdsInGroup.Contains(l.ArticleId))
                        // CREATE A COPY of the lines so we don't mess up the references if we needed to different logic (though standard is fine here)
                        // Actually dto.Lines already has Location set for the MAIN SITE.
                        // Wait, for SPLIT PDFs, the site might be DIFFERENT if the split is for a different post/site?
                        // The 'post' here is the ARTICLE'S preparation post.
                        // GetStorageLocation uses 'siteName'.
                        // For split PDF, we want the location relevant to THAT split post's site.
                        // So we should recalculate Location for these new DTO lines.
                        .Select(l => new CartLinePdfDto
                        {
                            ArticleId = l.ArticleId,
                            Reference = l.Reference,
                            Designation = l.Designation,
                            Unit = l.Unit,
                            Quantity = l.Quantity,
                            Location = "" // Will be set below
                        })
                        .ToList();

                    if (!groupLines.Any()) continue;

                    var postName = post.Designation ?? "Inconnu";
                    var recipientEmail = !string.IsNullOrEmpty(post.Email) ? post.Email : (await GetAdminEmailsAsync()).FirstOrDefault() ?? "pourcommandesss@gmail.com";

                    // Populate Location for each line (Specific to this split post's site)
                    foreach (var line in groupLines)
                    {
                        var art = group.FirstOrDefault(a => a.Id == line.ArticleId);
                        var siteName = post.Site?.Name ?? dto.Site;
                        // Use the EFFECTIVE post name (post.Designation) for location matching
                        line.Location = GetStorageLocation(art, siteName, post.Designation);
                    }

                    var splitDto = new CartPdfDto
                    {
                        Site = post.Site?.Name ?? dto.Site,
                        RequestedBy = dto.RequestedBy,
                        PreparationPost = postName,
                        Comment = dto.Comment,
                        CreatedAt = order.CreatedDate,
                        Lines = groupLines
                    };

                    var doc = new BonDeCommandeDocument(splitDto);
                    var splitPdf = doc.GeneratePdf();
                    var splitFileName = $"commande_{order.OrderNumber}_{postName.Replace(" ", "_")}.pdf";

                    if (!userAttachments.ContainsKey(splitFileName))
                        userAttachments.Add(splitFileName, splitPdf);

                    await _emailService.SendEmailWithAttachmentAsync(
                        recipientEmail,
                         $"Nouveau BDC {order.OrderNumber} - {postName} - {DateTime.Now:dd/MM/yyyy}",
                         $"Veuillez trouver ci-joint le bon de commande pour le poste {post.Designation}.",
                         splitPdf,
                         splitFileName
                    );

                    Console.WriteLine($"[INFO] Email envoyé au poste {postName} ({recipientEmail})");
                }

                var fullDocument = new BonDeCommandeDocument(dto);
                var fullPdf = fullDocument.GeneratePdf();

                var fullFileName = $"commande_{order.OrderNumber}_Complet.pdf";
                if (!userAttachments.ContainsKey(fullFileName))
                    userAttachments.Add(fullFileName, fullPdf);

                if (!string.IsNullOrEmpty(user.Email) && user.Email.Contains("@"))
                {
                    try
                    {
                        Console.WriteLine($"[INFO] Sending user copy (with {userAttachments.Count} files) to {user.Email}");
                        await _emailService.SendEmailWithAttachmentsAsync(
                            user.Email,
                            $"Confirmation de votre commande {order.OrderNumber} - {DateTime.Now:dd/MM/yyyy}",
                            $"<p>Bonjour {user.Name},</p><p>Votre commande <strong>{order.OrderNumber}</strong> a bien été enregistrée.</p><p>Vous trouverez ci-joint le récapitulatif complet ainsi que les bons de commande transmis aux différents postes.</p>",
                            userAttachments
                        );
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[WARNING] Failed to send user copy: {ex.Message}");
                    }
                }
                else
                {
                    Response.Headers.Append("X-Warning", "Aucun email configurer sur votre compte. Vous ne recevrez pas de copie.");
                }

                Response.Headers.Append("X-Email-Sent-To", "MultipleSites");

                return File(
                    fullPdf,
                    "application/pdf",
                    $"commande_{order.OrderNumber}.pdf"
                );
            }
            catch (DbUpdateException dbEx)
            {
                var innerMessage = dbEx.InnerException?.Message ?? dbEx.Message;
                return Problem($"Erreur base de données lors de l'enregistrement : {innerMessage}");
            }
            catch (Exception ex)
            {
                var innerMessage = ex.InnerException?.Message ?? ex.Message;
                return Problem($"Erreur lors de l'enregistrement ou de la génération : {innerMessage}");
            }
        }

        [HttpGet("blocked")]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<OrderSummaryDto>>> GetBlockedOrders()
        {
            try
            {
                if (_context.Orders == null)
                {
                    return Problem(
                        detail: "La table Orders n'existe pas dans la base de données. Veuillez contacter l'administrateur.",
                        statusCode: 500,
                        title: "Erreur de configuration de la base de données"
                    );
                }

                var ordersList = await _context.Orders
                    .Include(o => o.User)
                    .Include(o => o.PreparationPost)
                    .ThenInclude(p => p!.Site)
                    .Include(o => o.OrderLines)
                        .ThenInclude(ol => ol.Article)
                            .ThenInclude(a => a.PreparationPost)
                                .ThenInclude(p => p.Site)
                    .Where(o => o.Status.Contains("Bloqu"))
                    .OrderByDescending(o => o.CreatedDate)
                    .ToListAsync();

                Console.WriteLine($"[DEBUG] Commandes bloquées trouvées : {ordersList.Count}");
                foreach (var o in ordersList) Console.WriteLine($"[DEBUG] ID: {o.OrderNumber} - Statut brut: '{o.Status}'");

                var dtos = ordersList.Select(o => new OrderSummaryDto
                {
                    OrderNumber = o.OrderNumber,
                    CreatedAt = o.CreatedDate,
                    Status = o.Status.Contains("Bloqu", StringComparison.OrdinalIgnoreCase) ? OrderStatus.Blocked : MapStatus(o.Status),
                    LineCount = o.OrderLines.Count,
                    UserId = o.UserId,
                    Site = o.PreparationPost != null && o.PreparationPost.Site != null ? o.PreparationPost.Site.Name : "N/A",
                    PreparationPost = o.PreparationPost != null ? o.PreparationPost.Designation : "N/A",
                    RequestedBy = !string.IsNullOrEmpty(o.RequestedBy) ? o.RequestedBy : (o.User != null ? o.User.Name : "Inconnu"),
                    Comment = o.Comments ?? string.Empty,
                    Sites = o.OrderLines
                        .Select(ol => ol.Article?.PreparationPost?.Site?.Name)
                        .Where(s => !string.IsNullOrEmpty(s))
                        .Distinct()
                        .ToList()!,
                    ProductionPosts = o.OrderLines
                        .Select(ol => ol.Article?.PreparationPost?.Designation)
                        .Where(d => !string.IsNullOrEmpty(d))
                        .Distinct()
                        .ToList()!
                }).ToList();

                return Ok(dtos);
            }
            catch (DbUpdateException dbEx)
            {
                return Problem(
                    detail: $"Erreur de base de données lors du chargement des commandes bloquées. Détails: {dbEx.InnerException?.Message ?? dbEx.Message}",
                    statusCode: 500,
                    title: "Erreur de base de données"
                );
            }
            catch (InvalidOperationException ioEx)
            {
                return Problem(
                    detail: $"Erreur de configuration: {ioEx.Message}. Veuillez vérifier la configuration de la base de données.",
                    statusCode: 500,
                    title: "Erreur de configuration"
                );
            }
            catch (Exception ex)
            {
                return Problem(
                    detail: $"Une erreur inattendue s'est produite lors du chargement des commandes bloquées: {ex.Message}",
                    statusCode: 500,
                    title: "Erreur serveur"
                );
            }
        }

        [HttpPut("{orderNumber}/unblock")]
        [AllowAnonymous]
        public async Task<IActionResult> UnblockOrder(string orderNumber)
        {
            try
            {
                var order = await _context.Orders
                    .Include(o => o.User)
                    .Include(o => o.WorkPost)
                    .Include(o => o.PreparationPost)
                    .ThenInclude(p => p!.Site)
                    .Include(o => o.OrderLines)
                    .ThenInclude(ol => ol.Article)
                    .ThenInclude(a => a!.PreparationPost)
                    .ThenInclude(p => p!.Site)
                    .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber);

                if (order == null) return NotFound("Commande introuvable.");

                var lowStockArticles = new List<string>();
                foreach (var line in order.OrderLines)
                {
                    if (line.Article != null)
                    {
                        if (string.IsNullOrWhiteSpace(line.Article.Quantite)) continue;
                        string rawQty = line.Article.Quantite.Replace(",", ".");
                        if (decimal.TryParse(rawQty, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal currentStock))
                        {
                            if (currentStock < line.Quantity)
                            {
                                lowStockArticles.Add($"{line.Article.Reference} ({line.Article.Designation}) : Stock {currentStock}, Demandé {line.Quantity:0.##}");
                            }
                        }
                        else
                        {
                            Console.WriteLine($"[STOCK-UNBLOCK] WARNING: Could not parse stock for article {line.Article.Reference} during validation: '{line.Article.Quantite}'");
                        }
                    }
                }

                if (lowStockArticles.Any())
                {
                    order.Status = "Annulé";
                    await _context.SaveChangesAsync();

                    if (!string.IsNullOrEmpty(order.User?.Email) && order.User.Email.Contains("@"))
                    {
                        try
                        {
                            var subject = $"Commande annulée {order.OrderNumber} - Stock insuffisant";
                            var body = $@"
                                <h3>Votre commande a été annulée</h3>
                                <p>Bonjour {order.User.Name},</p>
                                <p>Nous sommes au regret de vous informer que votre commande <strong>{order.OrderNumber}</strong> a été annulée car certains articles ne sont plus disponibles en stock :</p>
                                <ul>
                                    {string.Join("", lowStockArticles.Select(a => $"<li>{a}</li>"))}
                                </ul>
                                <p>La commande est maintenant marquée comme 'Annulée' dans votre historique.</p>
                                <p>Merci de votre compréhension.</p>";

                            await _emailService.SendEmailAsync(order.User.Email, subject, body);
                            Console.WriteLine($"[INFO] Email d'annulation envoyé à {order.User.Email} pour la commande {order.OrderNumber}");
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"[WARNING] Failed to send cancellation email: {ex.Message}");
                        }
                    }

                    return BadRequest($"La commande {order.OrderNumber} a été annulée car le stock est insuffisant. L'utilisateur a été prévenu par email.");
                }

                bool wasBlocked = order.Status.Contains("Bloqu", StringComparison.OrdinalIgnoreCase);
                order.Status = "En attente";

                var allWorkPosts = await _context.WorkPosts.Include(wp => wp.Site).ToListAsync();

                WorkPost? FindPost(string? name)
                {
                    if (string.IsNullOrWhiteSpace(name)) return null;
                    var trimmed = name.Trim();
                    return allWorkPosts.FirstOrDefault(wp =>
                        wp.Designation.Equals(trimmed, StringComparison.OrdinalIgnoreCase) ||
                        wp.PostCharge.Equals(trimmed, StringComparison.OrdinalIgnoreCase));
                }

                foreach (var line in order.OrderLines)
                {
                    if (line.Article == null) continue;

                    var targetPost = FindPost(line.Article.DepotPourU1)
                                  ?? FindPost(line.Article.DepotPourU2)
                                  ?? FindPost(line.Article.DepotPourU3)
                                  ?? FindPost(line.Article.DepotPourLvr)
                                  ?? FindPost(line.Article.DepotPourCls)
                                  ?? FindPost(line.Article.DepotOrigine);

                    line.Article.PreparationPost = targetPost;
                    line.Article.PreparationPostId = targetPost?.Id;
                }

                var articlesWithoutDepot = order.OrderLines
                    .Where(ol => ol.Article != null && ol.Article.PreparationPostId == null)
                    .Select(ol => $"{ol.Article!.Reference} - {ol.Article.Designation}")
                    .ToList();

                if (articlesWithoutDepot.Any())
                {
                    return BadRequest($"Impossible de débloquer : les articles suivants n'ont aucun dépôt configuré (U1, U2, U3, Lvr, Cls, ou Dépôt Origine) :\n{string.Join("\n", articlesWithoutDepot)}");
                }

                // Mise à jour des stocks seulement si la commande était bloquée 
                // (pour éviter de déduire deux fois si on appelle deux fois l'unblock)
                if (wasBlocked)
                {
                    Console.WriteLine($"[STOCK-UNBLOCK] Processing stock reduction for order {order.OrderNumber}");
                    foreach (var line in order.OrderLines)
                    {
                        if (line.Article != null)
                        {
                            if (string.IsNullOrWhiteSpace(line.Article.Quantite))
                            {
                                Console.WriteLine($"[STOCK-UNBLOCK] Article {line.Article.Reference} has no quantity defined. Skipping.");
                                continue;
                            }

                            string rawQty = line.Article.Quantite.Replace(",", ".");
                            if (decimal.TryParse(rawQty, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal currentStock))
                            {
                                decimal orderedQty = line.Quantity;
                                decimal newStock = currentStock - orderedQty;
                                
                                line.Article.Quantite = newStock.ToString(CultureInfo.InvariantCulture);
                                line.Article.UpdatedAt = DateTime.Now;
                                
                                Console.WriteLine($"[STOCK-UNBLOCK] Article {line.Article.Reference}: {currentStock} -> {newStock} (Commande de {orderedQty})");
                            }
                            else
                            {
                                Console.WriteLine($"[STOCK-UNBLOCK] WARNING: Could not parse stock for article {line.Article.Reference}: '{line.Article.Quantite}'");
                            }
                        }
                    }
                }
                else
                {
                    Console.WriteLine($"[STOCK-UNBLOCK] Order {order.OrderNumber} was not blocked (Status: {order.Status}). Skipping stock reduction.");
                }

                if (order.PreparationPostId == null)
                {
                    var firstValidPost = order.OrderLines
                        .Select(ol => ol.Article?.PreparationPost)
                        .FirstOrDefault(p => p != null);

                    if (firstValidPost != null)
                    {
                        order.PreparationPostId = firstValidPost.Id;
                        order.PreparationPost = firstValidPost;
                    }
                }

                await _context.SaveChangesAsync();

                var dto = new CartPdfDto
                {
                    Site = order.PreparationPost?.Site?.Name ?? "N/A",
                    RequestedBy = !string.IsNullOrEmpty(order.RequestedBy) ? order.RequestedBy : (order.User?.Name ?? "N/A"),
                    PreparationPost = order.PreparationPost?.Designation ?? "N/A",
                    Comment = order.Comments,
                    CreatedAt = order.CreatedDate,
                    ProductionPosts = order.OrderLines
                        .Select(ol => ol.Article?.PreparationPost?.Designation)
                        .Where(d => !string.IsNullOrEmpty(d))
                        .Distinct()
                        .ToList()!,
                    Lines = order.OrderLines.Select(ol => new CartLinePdfDto
                    {
                        ArticleId = ol.ArticleId,
                        Reference = ol.Article?.Reference ?? "",
                        Designation = ol.Article?.Designation ?? "",
                        Unit = ol.Unit,
                        // Use the site from the article's prep post, or fallback to main order
                        Location = GetStorageLocation(ol.Article, ol.Article?.PreparationPost?.Site?.Name ?? order.PreparationPost?.Site?.Name),
                        Quantity = ol.Quantity
                    }).ToList()
                };

                // Group logic for splitting emails
                var groups = order.OrderLines
                    .Where(ol => ol.Article?.PreparationPost != null)
                    .GroupBy(ol => ol.Article!.PreparationPostId)
                    .ToList();

                Console.WriteLine($"[DEBUG] UnblockOrder: {order.OrderLines.Count} lignes, {groups.Count} groupes.");
                foreach (var ol in order.OrderLines) Console.WriteLine($"[DEBUG] Line Art: {ol.Article?.Reference}, Post: {ol.Article?.PreparationPost?.Designation ?? "NULL"}");

                if (!groups.Any())
                {
                    Console.WriteLine($"[WARNING] Aucun poste de préparation pour {order.OrderNumber}. Email admin.");
                    var fullDoc = new BonDeCommandeDocument(dto);
                    var adminEmails = await GetAdminEmailsAsync();
                    await _emailService.SendEmailWithAttachmentToMultipleAsync(
                        adminEmails,
                        $"[ADMIN] Déblocage {order.OrderNumber}",
                        "Déblocage effectué mais aucun poste de préparation trouvé.",
                        fullDoc.GeneratePdf(),
                        $"commande_{order.OrderNumber}.pdf"
                    );
                    Console.WriteLine($"[INFO] Email de déblocage envoyé à {adminEmails.Count} admin(s): {string.Join(", ", adminEmails)}");
                }
                else
                {
                    foreach (var group in groups)
                    {
                        var post = group.First().Article!.PreparationPost!;
                        Console.WriteLine($"[DEBUG] Poste déblocage : {post.Designation}, Email en BDD : '{(post.Email ?? "NULL")}'");

                        var groupLines = group.Select(ol => new CartLinePdfDto
                        {
                            ArticleId = ol.ArticleId,
                            Reference = ol.Article?.Reference ?? "",
                            Designation = ol.Article?.Designation ?? "",
                            Unit = ol.Unit,
                            // Use the specific post info for location
                            Location = GetStorageLocation(ol.Article, post.Site?.Name, post.Designation),
                            Quantity = ol.Quantity
                        }).ToList();

                        await SendSplitOrderEmail(
                            order.OrderNumber,
                            order.CreatedDate,
                            post,
                            groupLines,
                            dto,
                            "Déblocage BDC",
                            $"La commande {order.OrderNumber} a été débloquée.");
                    }
                }

                if (!string.IsNullOrEmpty(order.User?.Email) && order.User.Email.Contains("@"))
                {
                    try
                    {
                        await _emailService.SendEmailAsync(
                            order.User.Email,
                            $"Commande débloquée {order.OrderNumber}",
                            $"<p>Bonjour {order.User.Name},</p><p>Votre commande <strong>{order.OrderNumber}</strong> a été débloquée par un administrateur et est maintenant en cours de traitement.</p>"
                        );
                        Console.WriteLine($"[INFO] Notification de déblocage envoyée à l'utilisateur {order.User.Email}");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[WARNING] Failed to send user unblock notification: {ex.Message}");
                    }
                }

                return Ok();
            }
            catch (Exception ex)
            {
                return Problem($"Erreur lors du déblocage ou de l'envoi mail : {ex.Message}");
            }
        }



        private async Task SendSplitOrderEmail(string orderNumber, DateTime createdAt, WorkPost post, List<CartLinePdfDto> lines, CartPdfDto baseDto, string subjectPrefix, string body)
        {
            var postName = post.Designation ?? "Inconnu";
            var recipientEmail = !string.IsNullOrEmpty(post.Email) ? post.Email : (await GetAdminEmailsAsync()).FirstOrDefault() ?? "pourcommandesss@gmail.com";

            var splitDto = new CartPdfDto
            {
                Site = post.Site?.Name ?? baseDto.Site,
                RequestedBy = baseDto.RequestedBy,
                PreparationPost = postName,
                Comment = baseDto.Comment,
                CreatedAt = createdAt,
                Lines = lines
            };

            var doc = new BonDeCommandeDocument(splitDto);
            var pdf = doc.GeneratePdf();

            await _emailService.SendEmailWithAttachmentAsync(
                recipientEmail,
                $"{subjectPrefix} {orderNumber} - {postName} - {DateTime.Now:dd/MM/yyyy}",
                body,
                pdf,
                $"commande_{orderNumber}_{postName.Replace(" ", "_")}.pdf"
            );

            Console.WriteLine($"[INFO] Email envoyé au poste {postName} ({recipientEmail})");
        }

        private static string GetStorageLocation(Article? article, string? siteName, string? postName = null)
        {
            if (article == null) return "";

            // Standardize site name and post designation for switching
            var normalizedSite = (siteName ?? "").Trim().ToUpper();
            // Use provided postName if available (effective routed post), otherwise fallback to article's default prep post
            var effectivePostName = postName ?? article.PreparationPost?.Designation ?? "";
            var normalizedPost = effectivePostName.Trim().ToUpper();

            // 1. Check if we are routed to the specific "Depot Origine"
            if (!string.IsNullOrWhiteSpace(article.DepotOrigine) &&
                effectivePostName.Equals(article.DepotOrigine, StringComparison.OrdinalIgnoreCase))
            {
                var loc = article.LieuStockageDepotOrigine ?? "";
                Console.WriteLine($"[DEBUG] GetStorageLocation: Start Match! Post='{effectivePostName}' matches DepotOrigine='{article.DepotOrigine}'. Returning '{loc}'");
                return loc;
            }

            Console.WriteLine($"[DEBUG] GetStorageLocation: No DepotOrigine match. Post='{effectivePostName}', DepotOrigine='{article.DepotOrigine}'. Checking patterns...");

            // Helper to check for a pattern in both site name and post name
            bool Matches(string pattern) => normalizedSite.Contains(pattern) || normalizedPost.Contains(pattern);

            // Handle composite names or simple codes
            if (Matches("U1")) return article.LieuStockageU1 ?? "";
            if (Matches("U2")) return article.LieuStockageU2 ?? "";
            if (Matches("U3")) return article.LieuStockageU3 ?? "";
            if (Matches("LVR") || Matches("LIVRAISON") || Matches("LPV")) return article.LieuStockageLvr ?? "";
            if (Matches("CLS") || Matches("COLIS")) return article.LieuStockageCls ?? "";
            if (Matches("DEPOT") || Matches("ORIGINE")) return article.LieuStockageDepotOrigine ?? "";

            // Exact match fallback (on site name only)
            return normalizedSite switch
            {
                "U1" => article.LieuStockageU1 ?? "",
                "U2" => article.LieuStockageU2 ?? "",
                "U3" => article.LieuStockageU3 ?? "",
                "LVR" => article.LieuStockageLvr ?? "",
                "LPV" => article.LieuStockageLvr ?? "",
                "CLS" => article.LieuStockageCls ?? "",
                "DEPOT ORIGINE" => article.LieuStockageDepotOrigine ?? "",
                _ => ""
            };
        }
    }
}

