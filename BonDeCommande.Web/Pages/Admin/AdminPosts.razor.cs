using BonDeCommande.Shared.Models;
using BonDeCommande.Web.Services;
using MES.WebComponent.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using Radzen;
using Radzen.Blazor;

namespace BonDeCommande.Web.Pages.Admin
{
    public partial class AdminPosts : MESPage
    {
        public const string Uri = "/admin/posts";

        [Inject]
        public required UserService UserService { get; set; }

        private List<WorkPost> _workPosts = new();
        private bool _isLoading = false;
        private string _searchText = "";
        private bool _onlyActive = false;

        protected override async Task OnInitializedAsync()
        {
            await LoadWorkPosts();
            await base.OnInitializedAsync();
        }

        private async Task LoadWorkPosts(bool forceReload = false)
        {
            _isLoading = true;
            if (forceReload) _workPosts = new List<WorkPost>();
            try
            {
                var posts = await UserService.GetWorkPostsAsync(forceReload);
                _workPosts = posts?.ToList() ?? new List<WorkPost>();
            }
            catch (Exception ex)
            {
                NotificationService.Notify(NotificationSeverity.Error, "Erreur", $"Erreur lors du chargement des postes : {ex.Message}");
                _workPosts = new List<WorkPost>();
            }
            finally
            {
                _isLoading = false;
            }
        }

        private IEnumerable<WorkPost> FilteredPosts
        {
            get
            {
                var query = _workPosts.AsEnumerable();

                if (_onlyActive)
                {
                    query = query.Where(p => p.IsActive);
                }

                if (!string.IsNullOrWhiteSpace(_searchText))
                {
                    query = query.Where(p =>
                       (p.PostCharge != null && p.PostCharge.Contains(_searchText, StringComparison.OrdinalIgnoreCase)) ||
                       (p.Designation != null && p.Designation.Contains(_searchText, StringComparison.OrdinalIgnoreCase)) ||
                        (p.Site?.Name != null && p.Site.Name.Contains(_searchText, StringComparison.OrdinalIgnoreCase))
                   );
                }

                return query;
            }
        }

        private async Task ResetFilters()
        {
            _searchText = "";
            _onlyActive = false;
            await LoadWorkPosts(true);
            StateHasChanged();
        }

        private async Task OpenAjoutPosts()
        {
            var result = await DialogService.OpenAsync<AjoutPosts>("Nouveau Poste",
               new Dictionary<string, object>(),
               new DialogOptions() { Width = "700px", Height = "570px", Resizable = false, Draggable = false });

            if (result == true)
            {
                await LoadWorkPosts();
            }
        }

        private async Task OpenEditPosts(WorkPost post)
        {
            var result = await DialogService.OpenAsync<AjoutPosts>("Modifier Poste",
              new Dictionary<string, object> { { "PostId", post.Id } },
              new DialogOptions() { Width = "700px", Height = "570px", Resizable = false, Draggable = false });

            if (result == true)
            {
                await LoadWorkPosts();
            }
        }

        private async Task DeleteWorkPost(WorkPost post)
        {
            var confirm = await DialogService.Confirm("Êtes-vous sûr de vouloir supprimer ce poste ?", "Confirmation suppression",
                new ConfirmOptions() { OkButtonText = "Oui", CancelButtonText = "Non" });

            if (confirm == true)
            {
                try
                {
                    await UserService.DeleteWorkPostAsync(post.Id);
                    NotificationService.Notify(NotificationSeverity.Success, "Succès", "Poste supprimé avec succès");
                    await LoadWorkPosts();
                }
                catch (Exception ex)
                {
                    NotificationService.Notify(NotificationSeverity.Error, "Erreur", $"Impossible de supprimer le poste : {ex.Message}");
                }
            }
        }

        private async Task ImportExcel()
        {
            await JSRuntime.InvokeVoidAsync("eval", "document.getElementById('fileInput').click()");
        }

        private async Task UploadFiles(InputFileChangeEventArgs e)
        {
            try
            {
                var file = e.File;
                if (file != null)
                {
                    long maxFileSize = 10 * 1024 * 1024;
                    using var content = new MultipartFormDataContent();

                    var fileContent = new StreamContent(file.OpenReadStream(maxFileSize));
                    fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(string.IsNullOrEmpty(file.ContentType) ? "application/octet-stream" : file.ContentType);

                    content.Add(fileContent, "file", file.Name);

                    var result = await UserService.ImportWorkPostsAsync(content);

                    if (result.Success)
                    {
                        NotificationService.Notify(NotificationSeverity.Success, "Succès", "Import effectué avec succès");
                        await LoadWorkPosts();
                    }
                    else
                    {
                        NotificationService.Notify(NotificationSeverity.Error, "Erreur", $"Erreur import: {result.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                NotificationService.Notify(NotificationSeverity.Error, "Erreur", $"Erreur lors de l'import : {ex.Message}");
            }
        }
    }
}