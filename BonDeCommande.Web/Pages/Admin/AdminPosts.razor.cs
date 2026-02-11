using BonDeCommande.Shared.Models;
using BonDeCommande.Web.Services;
using MES.WebComponent.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using Radzen;
using Radzen.Blazor;
using BonDeCommande.Web.Pages.Admin.Dialogs;

namespace BonDeCommande.Web.Pages.Admin
{
    public partial class AdminPosts : MESPage
    {
        public const string Uri = "/admin/posts";

        [Inject]
        public required UserService UserService { get; set; }

        private List<WorkPost> _workPosts = new();
        private bool _isLoading = false;
        private bool _isImporting = false;
        private string _searchText = "";
        private bool _onlyActive = false;
        private int _mobileCurrentPage = 1;
        private const int _mobilePageSize = 10;
        private List<WorkPost> _filteredPostsCache = new();
        private IEnumerable<int> _pageSizeOptions = new int[] { 10, 20, 30, 40, 50, 100 };

        protected override async Task OnInitializedAsync()
        {
            _isLoading = true;
            await LoadWorkPosts();
            _isLoading = false;
            await base.OnInitializedAsync();
        }

        private async Task LoadWorkPosts(bool forceReload = false)
        {
            _isLoading = true;
            if (forceReload)
            {
                _workPosts = new List<WorkPost>();
                StateHasChanged();
                await Task.Delay(1);
            }
            try
            {
                var result = await UserService.GetWorkPostsAsync(forceReload);
                
                if (!result.Success)
                {
                    NotificationService.Notify(NotificationSeverity.Error, "Erreur de chargement", result.Message);
                    _workPosts = new List<WorkPost>();
                    return;
                }
                
                _workPosts = result.Data ?? new List<WorkPost>();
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
                if (_isLoading)
                    return _filteredPostsCache;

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

                _filteredPostsCache = query.ToList();
                return _filteredPostsCache;
            }
        }

        private int MobileTotalPages => (int)Math.Ceiling((double)FilteredPosts.Count() / _mobilePageSize);

        private IEnumerable<WorkPost> PaginatedPosts => FilteredPosts
            .Skip((_mobileCurrentPage - 1) * _mobilePageSize)
            .Take(_mobilePageSize);

        private async Task ResetFilters()
        {
            _isLoading = true;
            _filteredPostsCache = new List<WorkPost>();
            StateHasChanged();
            await Task.Delay(500);

            _searchText = "";
            _onlyActive = false;
            _mobileCurrentPage = 1;
            await LoadWorkPosts(true);
            _isLoading = false;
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
                var result = await UserService.DeleteWorkPostAsync(post.Id);
                
                if (result.Success)
                {
                    NotificationService.Notify(NotificationSeverity.Success, "Succès", result.Message);
                    await LoadWorkPosts();
                }
                else
                {
                    NotificationService.Notify(NotificationSeverity.Error, "Erreur de suppression", result.Message);
                }
            }
        }

        private async Task ImportExcel()
        {
            await JSRuntime.InvokeVoidAsync("eval", "document.getElementById('fileInput').click()");
        }

        private async Task UploadFiles(InputFileChangeEventArgs e)
        {
            if (_isImporting) return;
            _isImporting = true;
            try
            {
                var file = e.File;
                if (file != null)
                {
                    long maxFileSize = 10 * 1024 * 1024;
                    using var contentPreview = new MultipartFormDataContent();
                    var streamPreview = file.OpenReadStream(maxFileSize);
                    var fileContentPreview = new StreamContent(streamPreview);
                    fileContentPreview.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(
                        string.IsNullOrEmpty(file.ContentType) ? "application/octet-stream" : file.ContentType);
                    contentPreview.Add(fileContentPreview, "file", file.Name);

                    var previewResult = await UserService.GetWorkPostImportPreviewAsync(contentPreview);

                    if (!previewResult.Success)
                    {
                        NotificationService.Notify(NotificationSeverity.Error, "Erreur", previewResult.Message);
                        return;
                    }

                    var preview = previewResult.Preview;

                    var confirmed = await DialogService.OpenAsync<ImportConfirmationDialog>("Confirmation de l'import des postes",
                        new Dictionary<string, object> { { "Preview", preview! } },
                        new Radzen.DialogOptions { Width = "800px", Height = "auto" });

                    if (confirmed == true)
                    {
                        using var contentImport = new MultipartFormDataContent();
                        var streamImport = file.OpenReadStream(maxFileSize);
                        var fileContentImport = new StreamContent(streamImport);
                        fileContentImport.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(
                            string.IsNullOrEmpty(file.ContentType) ? "application/octet-stream" : file.ContentType);
                        contentImport.Add(fileContentImport, "file", file.Name);

                        var result = await UserService.ImportWorkPostsAsync(contentImport);

                        if (result.Success)
                        {
                            NotificationService.Notify(NotificationSeverity.Success, "Succès", "Les postes ont été importés avec succès !");
                            await LoadWorkPosts();
                        }
                        else
                        {
                            NotificationService.Notify(NotificationSeverity.Error, "Erreur", $"Erreur import: {result.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                NotificationService.Notify(NotificationSeverity.Error, "Erreur", $"Erreur lors de l'import : {ex.Message}");
            }
            finally
            {
                _isImporting = false;
            }
        }

        public async Task OnPageSizeChanged(int pageSize)
        {
            _isLoading = true;
            _filteredPostsCache = new List<WorkPost>();
            StateHasChanged();

            await Task.Delay(500);

            _filteredPostsCache = FilteredPosts.ToList();
            _isLoading = false;
        }
    }
}