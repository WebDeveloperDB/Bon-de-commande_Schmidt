using BonDeCommande.Shared.Models;
using BonDeCommande.Web.Services;
using MES.WebComponent.Pages;
using Microsoft.AspNetCore.Components;
using Radzen;

namespace BonDeCommande.Web.Pages
{
    public partial class Home : MESPage, IDisposable
    {
        [Inject]
        public required CatalogService Catalog { get; set; }

        [Inject]
        public required CartState Cart { get; set; }

        [Inject]
        public required NavigationManager Navigation { get; set; }

        [Inject]
        public required OrderService Order { get; set; }

        [Inject]
        public required NotificationService Notification { get; set; }

        public const string Uri = "/catalogue";

        private readonly DateTime _today = DateTime.Today;
        private List<ArticleDto> _articles = new();
        private List<ArticleDto> _filteredArticles = new();
        private string _searchText = string.Empty;
        private bool _onlyAvailable = true;
        private bool _isLoading = false;
        private IEnumerable<int> _pageSizeOptions = new int[] { 10, 20, 30, 40, 50, 100 };
        private int _mobileCurrentPage = 1;
        private const int _mobilePageSize = 10;

        private int AvailableArticlesCount => _articles.Count(a => IsAvailable(a, _today));
        private int PreparationPostCount => _articles.Select(a => a.PreparationPost).Where(p => !string.IsNullOrWhiteSpace(p)).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        private int SoonExpiringCount => _articles.Count(a => a.AvailableTo.HasValue && a.AvailableTo.Value.Date >= _today.Date && a.AvailableTo.Value.Date <= _today.AddDays(7));

        protected override async Task OnInitializedAsync()
        {
            _isLoading = true;
            await Cart.InitializeAsync();
            _articles = (await Catalog.GetArticlesAsync()).ToList();
            RefreshFilteredArticles();
            Cart.OnChange += OnCartChanged;
            await base.OnInitializedAsync();
            _isLoading = false;
        }

        private void OnCartChanged()
        {
            // Ne pas appeler RefreshFilteredArticles() ici pour préserver les filtres du DataGrid
            _ = InvokeAsync(StateHasChanged);
        }

        private void RefreshFilteredArticles()
        {
            _filteredArticles = _articles.Where(MatchesFilter).ToList();
        }

        private IEnumerable<ArticleDto> FilteredArticles => _filteredArticles;

        private int MobileTotalPages => (int)Math.Ceiling((double)_filteredArticles.Count / _mobilePageSize);

        private IEnumerable<ArticleDto> PaginatedArticles => _filteredArticles
            .Skip((_mobileCurrentPage - 1) * _mobilePageSize)
            .Take(_mobilePageSize);

        private bool MatchesFilter(ArticleDto article)
        {

            if (_onlyAvailable && !IsAvailable(article, _today))  // Vérification de la disponibilité
            {
                return false;
            }


            if (string.IsNullOrWhiteSpace(_searchText)) // Si pas de recherche, on garde tout
            {
                return true;
            }

            // Recherche textuelle sur Ref et Designation (insensible à la casse)
            return article.Reference.Contains(_searchText, StringComparison.OrdinalIgnoreCase)    //contenue dans la reference
                || article.Designation.Contains(_searchText, StringComparison.OrdinalIgnoreCase);    //contenue dans la designation
        }

        private static bool IsAvailable(ArticleDto article, DateTime date)
        {
            if (article.AvailableFrom.HasValue && article.AvailableFrom.Value.Date > date.Date)
            {
                return false;
            }

            if (article.AvailableTo.HasValue && article.AvailableTo.Value.Date < date.Date)
            {
                return false;
            }

            return true;
        }

        private string AvailabilityLabel(ArticleDto article)
        {
            return IsAvailable(article, _today) ? "Disponible" : "Indisponible";
        }

        private string AvailabilityRange(ArticleDto article)
        {
            var start = article.AvailableFrom?.ToString("yyyy-MM-dd") ?? "-";
            var end = article.AvailableTo?.ToString("yyyy-MM-dd") ?? "-";
            return $"{start} -> {end}";
        }

        private void AddToCart(ArticleDto article)
        {
            Cart.AddArticle(article);
        }

        private async Task ResetFilters()
        {
            _searchText = string.Empty;
            _onlyAvailable = true;
            _mobileCurrentPage = 1;

            _isLoading = true;
            _filteredArticles = new List<ArticleDto>(); // Hide data during load
            StateHasChanged();
            await Task.Delay(1);

            _articles = (await Catalog.GetArticlesAsync(true)).ToList();
            RefreshFilteredArticles();

            _isLoading = false;
        }

        private void GoToCart()
        {
            Navigation.NavigateTo("/panier");
        }

        private void GoToHistory()
        {
            Navigation.NavigateTo("/historique");
        }

        private void GoToCatalogueSection()
        {
            Navigation.NavigateTo("/catalogue#catalogue");
        }

        public async Task OnPageSizeChanged(int pageSize)
        {
            _isLoading = true;
            _filteredArticles = new List<ArticleDto>();
            StateHasChanged();
            await Task.Delay(20);

            await Task.Delay(500);

            RefreshFilteredArticles();
            _isLoading = false;
        }

        private async Task OrderNow()
        {
            if (Cart.IsEmpty)
            {
                GoToCatalogueSection();
                return;
            }

            _isLoading = true;
            try
            {
                var result = await Order.CreateOrderAndDownloadPdfAsync();
                if (result.Success)
                {
                    var severity = string.IsNullOrEmpty(result.ErrorMessage) ? NotificationSeverity.Success : NotificationSeverity.Warning;
                    var detail = result.ErrorMessage ?? "Commande créée et PDF envoyé.";

                    Notification.Notify(new NotificationMessage { Severity = severity, Summary = severity == NotificationSeverity.Success ? "Succès" : "Attention", Detail = detail, Duration = 6000 });

                    _isLoading = false;
                    StateHasChanged();
                    Cart.Clear();
                    await Task.Delay(4000);
                }
                else
                {
                    // Cas spécial : commande bloquée mais traitée (mail admin)
                    if (!string.IsNullOrEmpty(result.ErrorMessage) &&
                       result.ErrorMessage.Contains("mail", StringComparison.OrdinalIgnoreCase) &&
                       result.ErrorMessage.Contains("administrateur", StringComparison.OrdinalIgnoreCase))
                    {
                        Notification.Notify(new NotificationMessage
                        {
                            Severity = NotificationSeverity.Warning,
                            Summary = "Information",
                            Detail = "Votre commande est bloquée (articles sans poste de prépa), mais elle a été transmise à l'administrateur.",
                            Duration = 8000
                        });

                        Cart.Clear();
                        _isLoading = false;
                        StateHasChanged();
                    }
                    else
                    {
                        Notification.Notify(new NotificationMessage { Severity = NotificationSeverity.Error, Summary = "Erreur", Detail = result.ErrorMessage, Duration = 6000 });
                    }
                }
            }
            catch (Exception ex)
            {
                Notification.Notify(new NotificationMessage { Severity = NotificationSeverity.Error, Summary = "Erreur critique", Detail = ex.Message, Duration = 6000 });
            }
            finally
            {
                _isLoading = false;
            }
        }

        public void Dispose()
        {
            Cart.OnChange -= OnCartChanged;
        }
    }
}
