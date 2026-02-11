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

        [Inject]
        public required UserService UserService { get; set; }

        [Inject]
        public required Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider AuthenticationStateProvider { get; set; }

        public const string Uri = "/catalogue";

        private readonly DateTime _today = DateTime.Today;
        private List<ArticleDto> _articles = new();
        private List<ArticleDto> _filteredArticles = new();
        private string _searchText = string.Empty;
        private bool _onlyAvailable = true;
        private bool _isLoading = false;
        protected IEnumerable<int> _pageSizeOptions = new int[] { 10, 20, 30, 40, 50, 100 };
        private bool _showCartPanel = false;
        private int _mobilePageSize = 10;
        private int _mobileCurrentPage = 1;
        private bool _isAdmin = false;

        private string? _currentUserWorkPostCharge;
        private List<WorkPost> _workPosts = new();

        private int AvailableArticlesCount => _articles.Count(a => IsAvailable(a, _today));
        private int PreparationPostCount => _articles.Select(a => a.PreparationPost).Where(p => !string.IsNullOrWhiteSpace(p)).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        private int SoonExpiringCount => _articles.Count(a => a.AvailableTo.HasValue && a.AvailableTo.Value.Date >= _today.Date && a.AvailableTo.Value.Date <= _today.AddDays(7));

        private string? _initializationError;

        protected override async Task OnInitializedAsync()
        {
            _isLoading = true;
            await Cart.InitializeAsync();

            if (!string.IsNullOrEmpty(Cart.LastOrderMessage))
            {
                // Defer notification until AfterRender
                // Logic moved to OnAfterRenderAsync
            }

            try
            {
                var authState = await AuthenticationStateProvider.GetAuthenticationStateAsync();
                var userPrincipal = authState.User;

                if (userPrincipal.Identity != null && userPrincipal.Identity.IsAuthenticated)
                {
                    var userName = userPrincipal.Identity.Name;

                    if (!string.IsNullOrEmpty(userName))
                    {
                        var users = await UserService.GetUsersAsync();
                        var currentUser = users.FirstOrDefault(u =>
                            (u.Email != null && u.Email.Equals(userName, StringComparison.OrdinalIgnoreCase)) ||
                            (u.Name != null && u.Name.Equals(userName, StringComparison.OrdinalIgnoreCase)));

                        if (currentUser != null)
                        {
                            if (currentUser.WorkPost != null)
                            {
                                _currentUserWorkPostCharge = currentUser.WorkPost.PostCharge;
                            }
                            else if (currentUser.WorkPostId.HasValue)
                            {
                                var fetchedPost = await UserService.GetWorkPostByIdAsync(currentUser.WorkPostId.Value);
                                if (fetchedPost != null)
                                {
                                    _currentUserWorkPostCharge = fetchedPost.PostCharge;
                                }
                            }

                            // Si Admin, on veut voir les indisponibles par défaut
                            if (currentUser.Role != null &&
                                currentUser.Role.Name.Contains("Admin", StringComparison.OrdinalIgnoreCase))
                            {
                                _isAdmin = true;
                                _onlyAvailable = false;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading user context: {ex.Message}");
            }

            // Charger les articles (sans le 3ème paramètre)
            try
            {
                _articles = await Catalog.GetArticlesAsync(false, false);
            }
            catch (Exception ex)
            {
               Console.WriteLine($"Error loading articles: {ex.Message}");
               _initializationError = "Impossible de charger le catalogue. Veuillez réessayer plus tard.";
               _articles = new List<ArticleDto>();
            }

            // Charger les WorkPosts pour pouvoir afficher les sites
            try
            {
                var workPostsResult = await UserService.GetWorkPostsAsync();
                if (workPostsResult.Success)
                {
                    _workPosts = workPostsResult.Data ?? new List<WorkPost>();
                }
                else
                {
                    Console.WriteLine($"Error loading work posts: {workPostsResult.Message}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading work posts: {ex.Message}");
                _workPosts = new List<WorkPost>();
            }

            RefreshFilteredArticles();
            Cart.OnChange += OnCartChanged;
            await base.OnInitializedAsync();
            _isLoading = false;
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                if (!string.IsNullOrEmpty(Cart.LastOrderMessage))
                {
                    var msg = Cart.LastOrderMessage;
                    Cart.LastOrderMessage = null;

                    var severity = NotificationSeverity.Success;
                    var summary = "Succès";
                    if (msg.Contains("Attention", StringComparison.OrdinalIgnoreCase) || msg.Contains("avertissement", StringComparison.OrdinalIgnoreCase))
                    {
                        severity = NotificationSeverity.Warning;
                        summary = "Attention";
                    }

                    Notification.Notify(new NotificationMessage
                    {
                        Severity = severity,
                        Summary = summary,
                        Detail = msg,
                        Duration = 6000
                    });
                }

                if (!string.IsNullOrEmpty(_initializationError))
                {
                    Notification.Notify(NotificationSeverity.Error, "Erreur de chargement", _initializationError);
                    _initializationError = null;
                }
            }
            await base.OnAfterRenderAsync(firstRender);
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
            if (!string.IsNullOrEmpty(_currentUserWorkPostCharge))
            {
                if (string.IsNullOrWhiteSpace(article.Pdc))
                {
                    return false;
                }

                if (!article.Pdc.Contains(_currentUserWorkPostCharge.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            if (_onlyAvailable)
            {
                // Si on veut uniquement les disponibles, on masque aussi ceux en quarantaine (incomplets) et ceux hors stock
                if (!IsAvailable(article, _today) || IsIncomplete(article) || IsOutOfStock(article))
                {
                    return false;
                }
            }


            if (string.IsNullOrWhiteSpace(_searchText)) // Si pas de recherche, on garde tout
            {
                return true;
            }

            // Recherche textuelle sur Ref et Designation (insensible à la casse)
            return article.Reference.Contains(_searchText, StringComparison.OrdinalIgnoreCase)    //contenue dans la reference
                || article.Designation.Contains(_searchText, StringComparison.OrdinalIgnoreCase);    //contenue dans la designation
        }

        private static bool IsIncomplete(ArticleDto a)
        {
            return string.IsNullOrWhiteSpace(a.Reference) ||
                   string.IsNullOrWhiteSpace(a.Designation) ||
                   string.IsNullOrWhiteSpace(a.PreparationPost) ||
                   string.IsNullOrWhiteSpace(a.Unit);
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

        private static bool IsOutOfStock(ArticleDto article)
        {
            if (string.IsNullOrWhiteSpace(article.Quantite)) return false;
            string rawQty = article.Quantite.Replace(",", ".");
            if (double.TryParse(rawQty, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double qte))
            {
                return qte <= 0;
            }
            return false;
        }

        private static bool IsOutOfStockSummary(ArticleSummaryDto article)
        {
            if (string.IsNullOrWhiteSpace(article.Quantite)) return false;
            string rawQty = article.Quantite.Replace(",", ".");
            if (double.TryParse(rawQty, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double qte))
            {
                return qte <= 0;
            }
            return false;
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
            var depot = GetArticleDestinationDepot(article);
            var site = GetArticleDestinationSite(article);
            Cart.AddArticle(article, depot, site);
        }

        private async Task ResetFilters()
        {
            _searchText = string.Empty;
            _onlyAvailable = true;
            _mobileCurrentPage = 1;

            _isLoading = true;
            _filteredArticles = new List<ArticleDto>(); // Hide data during load
            StateHasChanged();
            await Task.Delay(500);

            _articles = await Catalog.GetArticlesAsync(true);
            RefreshFilteredArticles();

            _isLoading = false;
        }

        private void GoToHistory()
        {
            Navigation.NavigateTo("/historique");
        }


        private void ToggleCartPanel()
        {
            _showCartPanel = !_showCartPanel;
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

            await Task.Delay(500);

            RefreshFilteredArticles();
            _isLoading = false;
        }

        private string GetArticleDestinationDepot(ArticleDto article)
        {
            if (article == null) return "-";

            // Logique de priorité qui ignore les chaînes vides ou nulles et les tirets
            string? depot = null;

            if (!string.IsNullOrWhiteSpace(article.DepotPourU1) && article.DepotPourU1 != "-") depot = article.DepotPourU1;
            else if (!string.IsNullOrWhiteSpace(article.DepotPourU2) && article.DepotPourU2 != "-") depot = article.DepotPourU2;
            else if (!string.IsNullOrWhiteSpace(article.DepotPourU3) && article.DepotPourU3 != "-") depot = article.DepotPourU3;
            else if (!string.IsNullOrWhiteSpace(article.DepotPourLvr) && article.DepotPourLvr != "-") depot = article.DepotPourLvr;
            else if (!string.IsNullOrWhiteSpace(article.DepotPourCls) && article.DepotPourCls != "-") depot = article.DepotPourCls;
            else if (!string.IsNullOrWhiteSpace(article.DepotOrigine) && article.DepotOrigine != "-") depot = article.DepotOrigine;

            // Fallback: Si aucun dépôt spécifique n'est défini, utiliser le poste de préparation par défaut
            if (string.IsNullOrWhiteSpace(depot))
            {
                depot = article.PreparationPost;
            }

            // Si le dépôt trouvé est le même que le poste de l'utilisateur,
            // rediriger vers DepotOrigine (éviter l'auto-commande)
            if (!string.IsNullOrEmpty(depot) &&
                !string.IsNullOrEmpty(_currentUserWorkPostCharge) &&
                depot.Equals(_currentUserWorkPostCharge, StringComparison.OrdinalIgnoreCase))
            {
                // Redirection vers DepotOrigine
                if (!string.IsNullOrEmpty(article.DepotOrigine) &&
                    !article.DepotOrigine.Equals(_currentUserWorkPostCharge, StringComparison.OrdinalIgnoreCase))
                {
                    return article.DepotOrigine;
                }
                // Si DepotOrigine est aussi égal au poste utilisateur ou invalide, retourner "-"
                return "-";
            }


            return depot ?? "-";
        }

        private string GetArticleDestinationSite(ArticleDto article)
        {
            var depot = GetArticleDestinationDepot(article);
            if (string.IsNullOrEmpty(depot) || depot == "-") return "-";

            // Trouver le WorkPost correspondant au dépôt
            var workPost = _workPosts.FirstOrDefault(wp =>
                wp.PostCharge != null &&
                wp.PostCharge.Equals(depot, StringComparison.OrdinalIgnoreCase));

            return workPost?.Site?.Name ?? "-";
        }

        public void Dispose()
        {
            Cart.OnChange -= OnCartChanged;
        }


    }
}
