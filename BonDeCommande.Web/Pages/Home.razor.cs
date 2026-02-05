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

        private string? _currentUserWorkPostCharge;

        private int AvailableArticlesCount => _articles.Count(a => IsAvailable(a, _today));
        private int PreparationPostCount => _articles.Select(a => a.PreparationPost).Where(p => !string.IsNullOrWhiteSpace(p)).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        private int SoonExpiringCount => _articles.Count(a => a.AvailableTo.HasValue && a.AvailableTo.Value.Date >= _today.Date && a.AvailableTo.Value.Date <= _today.AddDays(7));

        protected override async Task OnInitializedAsync()
        {
            _isLoading = true;
            await Cart.InitializeAsync();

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

            try
            {
                var authState = await AuthenticationStateProvider.GetAuthenticationStateAsync();
                var userPrincipal = authState.User;

                if (userPrincipal.Identity != null && userPrincipal.Identity.IsAuthenticated)
                {
                    var userName = userPrincipal.Identity.Name;
                    Console.WriteLine($"[Home AUTH] Connected user: {userName}");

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
                                Console.WriteLine($"[Home POST] WorkPost loaded via Include. PostCharge='{currentUser.WorkPost.PostCharge}'");
                                _currentUserWorkPostCharge = currentUser.WorkPost.PostCharge;
                            }
                            else if (currentUser.WorkPostId.HasValue)
                            {
                                Console.WriteLine($"[Home POST] WorkPost navigation is null. Fetching manually by ID {currentUser.WorkPostId.Value}...");
                                var fetchedPost = await UserService.GetWorkPostByIdAsync(currentUser.WorkPostId.Value);
                                if (fetchedPost != null)
                                {
                                    Console.WriteLine($"[Home POST] WorkPost fetched manually. PostCharge='{fetchedPost.PostCharge}'");
                                    _currentUserWorkPostCharge = fetchedPost.PostCharge;
                                }
                            }

                            Notification.Notify(new NotificationMessage
                            {
                                Severity = NotificationSeverity.Info,
                                Summary = "Debug Filtrage",
                                Detail = $"User: {currentUser.Name}, Post: {_currentUserWorkPostCharge ?? "AUCUN"}",
                                Duration = 10000
                            });
                        }
                        else
                        {
                            Notification.Notify(new NotificationMessage
                            {
                                Severity = NotificationSeverity.Warning,
                                Summary = "Debug",
                                Detail = $"Utilisateur non trouvé en base. Auth: '{userName}'",
                                Duration = 10000
                            });
                            Console.WriteLine($"[Home USER] User '{userName}' NOT found in DB. Available users: {users?.Count ?? 0}");
                            if (users != null)
                            {
                                foreach (var u in users.Take(5)) Console.WriteLine($" - DB User: '{u.Name}' / '{u.Email}'");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading user context: {ex.Message}");
            }

            _articles = (await Catalog.GetArticlesAsync()).Data ?? new List<ArticleDto>();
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
            await Task.Delay(500);

            _articles = (await Catalog.GetArticlesAsync(true)).Data ?? new List<ArticleDto>();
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
                    Notification.Notify(new NotificationMessage
                    {
                        Severity = NotificationSeverity.Success,
                        Summary = "Succès",
                        Detail = "Commande créée avec succès !",
                        Duration = 6000
                    });

                    if (!string.IsNullOrEmpty(result.ErrorMessage))
                    {
                        Notification.Notify(new NotificationMessage
                        {
                            Severity = NotificationSeverity.Warning,
                            Summary = "Attention",
                            Detail = result.ErrorMessage,
                            Duration = 8000
                        });
                    }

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
