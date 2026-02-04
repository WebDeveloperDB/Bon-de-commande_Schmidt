using BonDeCommande.Shared.Models;
using BonDeCommande.Web.Pages.admin;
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

                Model.Annexes.DepotPourU1 = ArticleToEdit.DepotPourU1;
                Model.Annexes.DepotPourU2 = ArticleToEdit.DepotPourU2;
                Model.Annexes.DepotPourU3 = ArticleToEdit.DepotPourU3;
                Model.Annexes.DepotPourLvr = ArticleToEdit.DepotPourLvr;
                Model.Annexes.DepotPourCls = ArticleToEdit.DepotPourCls;
                Model.Annexes.DepotOrigine = ArticleToEdit.DepotOrigine;

                Model.Annexes.UnitePourU1 = ArticleToEdit.UnitePourU1;
                Model.Annexes.UnitePourU2 = ArticleToEdit.UnitePourU2;
                Model.Annexes.UnitePourU3 = ArticleToEdit.UnitePourU3;
                Model.Annexes.UnitePourCls = ArticleToEdit.UnitePourCls;
                Model.Annexes.UniteDepotOrigine = ArticleToEdit.UniteDepotOrigine;

                Model.Annexes.LieuStockageU1 = ArticleToEdit.LieuStockageU1;
                Model.Annexes.LieuStockageU2 = ArticleToEdit.LieuStockageU2;
                Model.Annexes.LieuStockageU3 = ArticleToEdit.LieuStockageU3;
                Model.Annexes.LieuStockageLvr = ArticleToEdit.LieuStockageLvr;
                Model.Annexes.LieuStockageLvrQuinc = ArticleToEdit.LieuStockageLvrQuinc;
                Model.Annexes.LieuStockageCls = ArticleToEdit.LieuStockageCls;
                Model.Annexes.LieuStockageDepotOrigine = ArticleToEdit.LieuStockageDepotOrigine;

                Model.Annexes.StatutArticle1 = ArticleToEdit.StatutArticle1;
                Model.Annexes.Commentaires = ArticleToEdit.Commentaires;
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

        public enum FieldType
        {
            Text,
            Date,
            Number,
            Boolean
        }

        public class ExtraField
        {
            public string Label { get; set; } = string.Empty;
            public FieldType FieldType { get; set; } = FieldType.Text;

            // Typage strict selon FieldType
            public string? TextValue { get; set; } = string.Empty;
            public DateTime? DateValue { get; set; }
            public int? NumberValue { get; set; }
            public bool BoolValue { get; set; }
        }

        protected List<ExtraField> ExtraFields = new()
{
                            // DEPOT //
    new ExtraField { Label = "DepotPourU1", FieldType = FieldType.Text,  },
    new ExtraField { Label = "DepotPourU2", FieldType = FieldType.Text,  },
    new ExtraField { Label = "DepotPourU3", FieldType = FieldType.Text,  },
    new ExtraField { Label = "DepotPourLvr", FieldType = FieldType.Text },
    new ExtraField { Label = "DepotPourCls", FieldType = FieldType.Text },
    new ExtraField { Label = "DepotOrigine", FieldType = FieldType.Text },

                              // UNITE //
    new ExtraField { Label = "UnitePourU1", FieldType = FieldType.Text },
    new ExtraField { Label = "UnitePourU2", FieldType = FieldType.Text   },
    new ExtraField { Label = "UnitePourU3", FieldType = FieldType.Text },
    new ExtraField { Label = "UnitePourCls", FieldType = FieldType.Text },
    new ExtraField { Label = "UniteDepotOrigine", FieldType = FieldType.Text },

                              // LIEUSTOCKAGE //
    new ExtraField { Label = "LieuStockageU1", FieldType = FieldType.Text },
    new ExtraField { Label = "LieuStockageU2", FieldType = FieldType.Text },
    new ExtraField { Label = "LieuStockageU3", FieldType = FieldType.Text },
    new ExtraField { Label = "LieuStockageLvr", FieldType = FieldType.Text },
    new ExtraField { Label = "LieuStockageLvrQuinc", FieldType = FieldType.Text },
    new ExtraField { Label = "LieuStockageCls", FieldType = FieldType.Text },
    new ExtraField { Label = "LieuStockageDepotOrigine", FieldType = FieldType.Text },

                               // Random ?//
    new ExtraField { Label = "StatutArticle1", FieldType = FieldType.Text },
    new ExtraField { Label = "DebutValidite1", FieldType = FieldType.Date, },
    new ExtraField { Label = "Commentaires", FieldType = FieldType.Text }
};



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
                    AvailableTo = Model.Permanent ? null : Model.AvailableTo
             
                };
                var dtoType = typeof(ArticleDto);
                foreach (var field in ExtraFields)
                {
                    var prop = dtoType.GetProperty(field.Label);
                    if (prop == null || !prop.CanWrite)
                        continue;

                    object? value = field.FieldType switch
                    {
                        FieldType.Text => string.IsNullOrWhiteSpace(field.TextValue) ? null : field.TextValue,
                        FieldType.Date => field.DateValue,
                        FieldType.Number => field.NumberValue,
                        FieldType.Boolean => field.BoolValue,
                        _ => null
                    };

                    prop.SetValue(article, value);
                }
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
