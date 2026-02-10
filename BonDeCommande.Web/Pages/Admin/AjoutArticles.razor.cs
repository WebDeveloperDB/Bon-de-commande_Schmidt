using BonDeCommande.Shared.Models;
using BonDeCommande.Web.Pages.Admin;
using BonDeCommande.Web.Services;
using Microsoft.AspNetCore.Components;
using Radzen;
namespace BonDeCommande.Web.Pages.Admin
{
    public partial class AjoutArticles : ComponentBase
    {
        [Parameter] public ArticleDto? ArticleToEdit { get; set; }
        [Parameter] public bool IsDuplicate { get; set; }
        [Parameter] public EventCallback OnClose { get; set; }

        protected ArticleFormModel Model = new();

        [Inject] UserService UserService { get; set; } = default!;
        [Inject] CatalogService CatalogService { get; set; } = default!;
        [Inject] NotificationService NotificationService { get; set; } = default!;
        [Inject] FamillesService FamillesService { get; set; } = default!;
        [Inject] UnitesService UnitesService { get; set; } = default!;

        protected string FamilleSearchText { get; set; } = string.Empty;
        protected string UniteSearchText { get; set; } = string.Empty;
        protected string PrepPostSearchText { get; set; } = string.Empty;
        public class PrepPostItem
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;

            public string Designation { get; set; } = string.Empty;
            public string PostCharge { get; set; } = string.Empty;
        }

        // Listes pour les données filtrées
        protected List<FamilleDto> FilteredFamilles = new();
        protected List<UnitesDto> FilteredUnites = new();
        protected List<PrepPostItem> FilteredPreparationPosts = new();

        // Listes non filtrées
        protected List<FamilleDto> Familles = new();
        protected List<UnitesDto> Unites = new();
        protected List<PrepPostItem> PreparationPosts = new();

        protected string PrePostSearchText { get; set; } = string.Empty;

        protected List<string> DepotOrigineOptions = new() { "Poste de production" };

        protected override async Task OnInitializedAsync()
        {

            Familles = await FamillesService.GetFamillesAsync();
            Unites = await UnitesService.GetUnitesAsync();
            PreparationPosts = (await CatalogService.GetWorkPostsAsync())
                .Select(p => new PrepPostItem
                {
                    Id = p.Id,
                    Designation = p.Designation,
                    PostCharge = !string.IsNullOrEmpty(p.PostCharge) ? p.PostCharge.Trim() : p.Designation,
                    Name = !string.IsNullOrEmpty(p.PostCharge) ? p.PostCharge.Trim() : p.Designation
                })
                .ToList();

            DepotOrigineOptions = new List<string> { "Poste de production" };
            DepotOrigineOptions.AddRange(PreparationPosts.Select(p => p.Designation).Distinct().OrderBy(d => d));



            ApplyFilters();

            if (ArticleToEdit != null)
            {

                Model.Reference = ArticleToEdit.Reference;
                Model.Designation = ArticleToEdit.Designation;
                Model.Unit = ArticleToEdit.Unit;
                Model.PreparationPost = ArticleToEdit.PreparationPost;
                Model.ProductionSite = ArticleToEdit.ProductionSite;
                Model.Quantite = int.TryParse(ArticleToEdit.Quantite, out var q) ? q : 1;
                Model.FamilleId = ArticleToEdit.FamilleId;
                Model.UniteId = ArticleToEdit.UniteId;
                Model.AvailableFrom = ArticleToEdit.AvailableFrom;
                Model.AvailableTo = ArticleToEdit.AvailableTo;
                Model.Permanent = !ArticleToEdit.AvailableFrom.HasValue && !ArticleToEdit.AvailableTo.HasValue;
                Model.PreparationPostIds = ArticleToEdit.PreparationPostIds ?? new List<int>();

                // Helper local pour remplacer vide/null par "-"
                string DefaultIfEmpty(string? val) => string.IsNullOrWhiteSpace(val) ? "-" : val;

                // Données annexes - Dépôts
                Model.Annexes.DepotPourU1 = DefaultIfEmpty(ArticleToEdit.DepotPourU1);
                Model.Annexes.DepotPourU2 = DefaultIfEmpty(ArticleToEdit.DepotPourU2);
                Model.Annexes.DepotPourU3 = DefaultIfEmpty(ArticleToEdit.DepotPourU3);
                Model.Annexes.DepotPourLvr = DefaultIfEmpty(ArticleToEdit.DepotPourLvr);
                Model.Annexes.DepotPourCls = DefaultIfEmpty(ArticleToEdit.DepotPourCls);
                Model.Annexes.DepotOrigine = DefaultIfEmpty(ArticleToEdit.DepotOrigine);

                // Données annexes - Unités
                Model.Annexes.UnitePourU1 = DefaultIfEmpty(ArticleToEdit.UnitePourU1);
                Model.Annexes.UnitePourU2 = DefaultIfEmpty(ArticleToEdit.UnitePourU2);
                Model.Annexes.UnitePourU3 = DefaultIfEmpty(ArticleToEdit.UnitePourU3);
                Model.Annexes.UnitePourCls = DefaultIfEmpty(ArticleToEdit.UnitePourCls);
                Model.Annexes.UniteDepotOrigine = DefaultIfEmpty(ArticleToEdit.UniteDepotOrigine);

                // Données annexes - Lieux de stockage
                Model.Annexes.LieuStockageU1 = DefaultIfEmpty(ArticleToEdit.LieuStockageU1);
                Model.Annexes.LieuStockageU2 = DefaultIfEmpty(ArticleToEdit.LieuStockageU2);
                Model.Annexes.LieuStockageU3 = DefaultIfEmpty(ArticleToEdit.LieuStockageU3);
                Model.Annexes.LieuStockageLvr = DefaultIfEmpty(ArticleToEdit.LieuStockageLvr);
                Model.Annexes.LieuStockageLvrQuinc = DefaultIfEmpty(ArticleToEdit.LieuStockageLvrQuinc);
                Model.Annexes.LieuStockageCls = DefaultIfEmpty(ArticleToEdit.LieuStockageCls);
                Model.Annexes.LieuStockageDepotOrigine = DefaultIfEmpty(ArticleToEdit.LieuStockageDepotOrigine);

                // Données annexes - Autres
                Model.Annexes.StatutArticle1 = DefaultIfEmpty(ArticleToEdit.StatutArticle1);
                Model.Annexes.DebutValidite1 = ArticleToEdit.DebutValidite1; // Pas de modif pour celui-ci car string? mais sert de date/texte potentiellement, user demande "tous les autres champs". On peut le faire aussi si c'est null/empty.
                if (string.IsNullOrWhiteSpace(Model.Annexes.DebutValidite1)) Model.Annexes.DebutValidite1 = "-";

                Model.Annexes.Commentaires = DefaultIfEmpty(ArticleToEdit.Commentaires);

                if (Model.FamilleId.HasValue)
                {
                    var selected = Familles.FirstOrDefault(f => f.Id == Model.FamilleId);
                    if (selected != null)
                    {
                        Familles.Remove(selected);
                        Familles.Insert(0, selected);
                    }
                }

                if (Model.UniteId.HasValue)
                {
                    var selected = Unites.FirstOrDefault(u => u.Id == Model.UniteId);
                    if (selected != null)
                    {
                        Unites.Remove(selected);
                        Unites.Insert(0, selected);
                    }
                }

                if (Model.PreparationPostIds != null && Model.PreparationPostIds.Any())
                {
                    var selectedPosts = PreparationPosts.Where(p => Model.PreparationPostIds.Contains(p.Id)).ToList();
                    foreach (var p in selectedPosts)
                    {
                        PreparationPosts.Remove(p);
                    }
                    PreparationPosts.InsertRange(0, selectedPosts);
                }
            }
        }
        protected void ApplyFilters()
        {
            // Filtrage des familles par texte de recherche
            FilteredFamilles = string.IsNullOrWhiteSpace(FamilleSearchText)
                ? Familles
                : Familles.Where(f => f.Nom.Contains(FamilleSearchText, StringComparison.OrdinalIgnoreCase)).ToList();

            // Filtrage des unités par texte de recherche
            FilteredUnites = string.IsNullOrWhiteSpace(UniteSearchText)
                ? Unites
                : Unites.Where(u => u.Nom_unites.Contains(UniteSearchText, StringComparison.OrdinalIgnoreCase)).ToList();

            // Filtrage des posts de préparation par texte de recherche
            FilteredPreparationPosts = string.IsNullOrWhiteSpace(PrepPostSearchText)
                ? PreparationPosts
                : PreparationPosts.Where(p => p.Name.Contains(PrepPostSearchText, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        protected void OnPermanentChanged(bool value)
        {
            Model.Permanent = value;

            if (value)
            {
                Model.AvailableFrom = null;
                Model.AvailableTo = null;
            }
        }

        protected void Cancel() => DialogService.Close(null);
        protected bool ShowExtraFields { get; set; } = false;



        protected async Task Save()
        {
            try
            {
                var article = new ArticleDto
                {
                    Id = (ArticleToEdit != null && !IsDuplicate) ? ArticleToEdit.Id : 0,
                    Reference = Model.Reference,
                    Designation = Model.Designation,
                    Unit = Model.Unit,
                    Quantite = Model.Quantite.ToString(),
                    FamilleId = Model.FamilleId,
                    UniteId = Model.UniteId,
                    PreparationPostIds = Model.PreparationPostIds?.ToList() ?? new List<int>(),
                    AvailableFrom = Model.Permanent ? null : Model.AvailableFrom,
                    AvailableTo = Model.Permanent ? null : Model.AvailableTo,

                    // Données annexes - Dépôts
                    DepotPourU1 = Model.Annexes.DepotPourU1,
                    DepotPourU2 = Model.Annexes.DepotPourU2,
                    DepotPourU3 = Model.Annexes.DepotPourU3,
                    DepotPourLvr = Model.Annexes.DepotPourLvr,
                    DepotPourCls = Model.Annexes.DepotPourCls,
                    DepotOrigine = Model.Annexes.DepotOrigine,

                    // Données annexes - Unités
                    UnitePourU1 = Model.Annexes.UnitePourU1,
                    UnitePourU2 = Model.Annexes.UnitePourU2,
                    UnitePourU3 = Model.Annexes.UnitePourU3,
                    UnitePourCls = Model.Annexes.UnitePourCls,
                    UniteDepotOrigine = Model.Annexes.UniteDepotOrigine,

                    // Données annexes - Lieux de stockage
                    LieuStockageU1 = Model.Annexes.LieuStockageU1,
                    LieuStockageU2 = Model.Annexes.LieuStockageU2,
                    LieuStockageU3 = Model.Annexes.LieuStockageU3,
                    LieuStockageLvr = Model.Annexes.LieuStockageLvr,
                    LieuStockageLvrQuinc = Model.Annexes.LieuStockageLvrQuinc,
                    LieuStockageCls = Model.Annexes.LieuStockageCls,
                    LieuStockageDepotOrigine = Model.Annexes.LieuStockageDepotOrigine,

                    // Données annexes - Autres
                    StatutArticle1 = Model.Annexes.StatutArticle1,
                    DebutValidite1 = Model.Annexes.DebutValidite1,
                    Commentaires = Model.Annexes.Commentaires
                };
                
                bool success;
                string message;
                ArticleDto? savedArticle = null;
                
                if (ArticleToEdit != null && !IsDuplicate)
                {
                    // Mode édition : UpdateArticleAsync retourne (bool, string, ArticleDto?)
                    (success, message, savedArticle) = await CatalogService.UpdateArticleAsync(article);
                }
                else
                {
                    // Mode création : CreateArticleAsync retourne (bool, string)
                    (success, message) = await CatalogService.CreateArticleAsync(article);
                    if (success)
                    {
                        savedArticle = article; // On utilise l'article qu'on vient de créer
                    }
                }

                if (success)
                {
                    NotificationService.Notify(NotificationSeverity.Success, "Succès", "Article enregistré !");
                    DialogService.Close(savedArticle);
                }
                else
                {
                    NotificationService.Notify(NotificationSeverity.Error, "Erreur", message);
                }
            }
            catch (Exception ex)
            {
                NotificationService.Notify(NotificationSeverity.Error, "Erreur", $"Erreur lors de l'enregistrement : {ex.Message}");
            }
        }
    }
}
