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
        [Parameter] public EventCallback OnClose { get; set; }

        protected ArticleFormModel Model = new();

        [Inject] UserService UserService { get; set; }
        [Inject] CatalogService CatalogService { get; set; }
        [Inject] NotificationService NotificationService { get; set; }
        [Inject] FamillesService FamillesService { get; set; }
        [Inject] UnitesService UnitesService { get; set; }

        protected string FamilleSearchText { get; set; } = string.Empty;
        protected string UniteSearchText { get; set; } = string.Empty;
        protected string PrepPostSearchText { get; set; } = string.Empty;
        public class PrepPostItem
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;

            public string Designation { get; set; } = string.Empty;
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

        protected override async Task OnInitializedAsync()
        {

            Familles = await FamillesService.GetFamillesAsync();
            Unites = await UnitesService.GetUnitesAsync();
            PreparationPosts = (await CatalogService.GetWorkPostsAsync())
                .Select(p => new PrepPostItem { Id = p.Id, Designation = p.Designation })
                .ToList();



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
                Model.PreparationPostId = ArticleToEdit.PreparationPostId;

                // Données annexes - Dépôts
                Model.Annexes.DepotPourU1 = ArticleToEdit.DepotPourU1 ?? string.Empty;
                Model.Annexes.DepotPourU2 = ArticleToEdit.DepotPourU2 ?? string.Empty;
                Model.Annexes.DepotPourU3 = ArticleToEdit.DepotPourU3 ?? string.Empty;
                Model.Annexes.DepotPourLvr = ArticleToEdit.DepotPourLvr ?? string.Empty;
                Model.Annexes.DepotPourCls = ArticleToEdit.DepotPourCls ?? string.Empty;
                Model.Annexes.DepotOrigine = ArticleToEdit.DepotOrigine ?? string.Empty;

                // Données annexes - Unités
                Model.Annexes.UnitePourU1 = ArticleToEdit.UnitePourU1 ?? string.Empty;
                Model.Annexes.UnitePourU2 = ArticleToEdit.UnitePourU2 ?? string.Empty;
                Model.Annexes.UnitePourU3 = ArticleToEdit.UnitePourU3 ?? string.Empty;
                Model.Annexes.UnitePourCls = ArticleToEdit.UnitePourCls ?? string.Empty;
                Model.Annexes.UniteDepotOrigine = ArticleToEdit.UniteDepotOrigine ?? string.Empty;

                // Données annexes - Lieux de stockage
                Model.Annexes.LieuStockageU1 = ArticleToEdit.LieuStockageU1 ?? string.Empty;
                Model.Annexes.LieuStockageU2 = ArticleToEdit.LieuStockageU2 ?? string.Empty;
                Model.Annexes.LieuStockageU3 = ArticleToEdit.LieuStockageU3 ?? string.Empty;
                Model.Annexes.LieuStockageLvr = ArticleToEdit.LieuStockageLvr ?? string.Empty;
                Model.Annexes.LieuStockageLvrQuinc = ArticleToEdit.LieuStockageLvrQuinc ?? string.Empty;
                Model.Annexes.LieuStockageCls = ArticleToEdit.LieuStockageCls ?? string.Empty;
                Model.Annexes.LieuStockageDepotOrigine = ArticleToEdit.LieuStockageDepotOrigine ?? string.Empty;

                // Données annexes - Autres
                Model.Annexes.StatutArticle1 = ArticleToEdit.StatutArticle1 ?? string.Empty;
                Model.Annexes.DebutValidite1 = ArticleToEdit.DebutValidite1;
                Model.Annexes.Commentaires = ArticleToEdit.Commentaires ?? string.Empty;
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

        protected void Cancel() => OnClose.InvokeAsync();
        protected bool ShowExtraFields { get; set; } = false;



        protected async Task Save()
        {
            try
            {
                var article = new ArticleDto
                {
                    Id = ArticleToEdit?.Id ?? 0,
                    Reference = Model.Reference,
                    Designation = Model.Designation,
                    Unit = Model.Unit,
                    Quantite = Model.Quantite.ToString(),
                    FamilleId = Model.FamilleId,
                    UniteId = Model.UniteId,
                    PreparationPostId= Model.PreparationPostId,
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
                var result = ArticleToEdit != null
                    ? await CatalogService.UpdateArticleAsync(article)
                    : await CatalogService.CreateArticleAsync(article);

                if (result.Success)
                {
                    NotificationService.Notify(NotificationSeverity.Success, "Succès", "Article enregistré !");
                    await OnClose.InvokeAsync();
                }
                else
                {
                    NotificationService.Notify(NotificationSeverity.Error, "Erreur", result.Message);
                }
            }
            catch (Exception ex)
            {
                NotificationService.Notify(NotificationSeverity.Error, "Erreur", $"Erreur lors de l'enregistrement : {ex.Message}");
            }
        }
    }
}
