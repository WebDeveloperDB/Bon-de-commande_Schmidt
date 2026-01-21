using BonDeCommande.Shared.Models;
using BonDeCommande.Web.Services;
using MES.WebComponent.Pages;
using Microsoft.AspNetCore.Components;

namespace BonDeCommande.Web.Pages.Admin
{
    public partial class AdminPosts : MESPage
    {
        public const string Uri = "/admin/posts";

        [Inject]
        public required UserService UserService { get; set; }

        private List<WorkPost>? _workPosts;
        private bool _isLoading = false;

        protected override async Task OnInitializedAsync()
        {
            await LoadWorkPosts();
            await base.OnInitializedAsync();
        }

        private async Task LoadWorkPosts()
        {
            _isLoading = true;
            try
            {
                _workPosts = await UserService.GetWorkPostsAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur lors du chargement des postes : {ex.Message}");
                _workPosts = new List<WorkPost>();
            }
            finally
            {
                _isLoading = false;
            }
        }
    }
}