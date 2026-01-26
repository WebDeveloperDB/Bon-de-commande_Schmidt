using BonDeCommande.Shared.Models;
using BonDeCommande.Web.Services;
using MES.WebComponent.Pages;
using Microsoft.AspNetCore.Components;
using Radzen;

namespace BonDeCommande.Web.Pages.Admin
{
    public partial class AdminArticles : MESPage
    {
        public const string Uri = "/admin/articles";

        [Inject]
        public required ArticleService ArticleService { get; set; }

        private List<ArticleDto> _articles = new();
        private bool _isLoading = false;
        private bool _showArchived = false;

        protected override async Task OnInitializedAsync()
        {
            await LoadArticles();
            await base.OnInitializedAsync();
        }

        private async Task LoadArticles()
        {
            _isLoading = true;
            try
            {
                var articles = await ArticleService.GetArticlesAsync(_showArchived);
                _articles = articles?.ToList() ?? new List<ArticleDto>();
            }
            catch (Exception ex)
            {
                NotificationService.Notify(NotificationSeverity.Error, "Erreur", $"Erreur lors du chargement des articles : {ex.Message}");
                _articles = new List<ArticleDto>();
            }
            finally
            {
                _isLoading = false;
            }
        }

        private async Task OnShowArchivedChanged(bool value)
        {
            _showArchived = value;
            await LoadArticles();
        }
    }
}
