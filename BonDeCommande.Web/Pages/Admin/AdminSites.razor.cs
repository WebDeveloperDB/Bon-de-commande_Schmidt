using BonDeCommande.Shared.Models;
using BonDeCommande.Web.Services;
using MES.WebComponent.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using Radzen;
using BonDeCommande.Web.Pages.Admin.Dialogs;

namespace BonDeCommande.Web.Pages.Admin
{
    public partial class AdminSites : MESPage
    {
        private List<Site> _sites = new();
        private string _searchText = "";
        private bool _onlyActive = false;
        private bool _isImporting = false;
        private bool _isLoading = false;
        private int _mobileCurrentPage = 1;
        private const int _mobilePageSize = 10;
        private List<Site> _filteredSitesCache = new();
        private IEnumerable<int> _pageSizeOptions = new int[] { 10, 20, 30, 40, 50, 100 };

        protected override async Task OnInitializedAsync()
        {
            _isLoading = true;
            await LoadSites();
            _isLoading = false;
        }

        private async Task LoadSites()
        {
            try
            {
                _sites = await SitesService.GetSitesAsync();
            }
            catch (Exception ex)
            {
                NotificationService.Notify(NotificationSeverity.Error, "Erreur", $"Erreur lors du chargement des sites : {ex.Message}");
            }
        }

        private IEnumerable<Site> FilteredSites
        {
            get
            {
                if (_isLoading)
                    return _filteredSitesCache;

                var query = _sites.AsEnumerable();

                if (_onlyActive)
                {
                    query = query.Where(s => s.IsActive);
                }

                if (!string.IsNullOrWhiteSpace(_searchText))
                {
                    query = query.Where(s =>
                    (s.Name != null && s.Name.Contains(_searchText, StringComparison.OrdinalIgnoreCase)) ||
                    (s.Code != null && s.Code.Contains(_searchText, StringComparison.OrdinalIgnoreCase)));
                }
                _filteredSitesCache = query.ToList();
                return _filteredSitesCache;
            }
        }

        protected async Task ResetFilters()
        {
            _isLoading = true;
            _filteredSitesCache = new List<Site>();
            StateHasChanged();
            await Task.Delay(500);

            _searchText = "";
            _onlyActive = false;
            _mobileCurrentPage = 1;
            await LoadSites();
            _isLoading = false;
            StateHasChanged();
        }

        private int MobileTotalPages => (int)Math.Ceiling((double)FilteredSites.Count() / _mobilePageSize);

        private IEnumerable<Site> PaginatedSites => FilteredSites
            .Skip((_mobileCurrentPage - 1) * _mobilePageSize)
            .Take(_mobilePageSize);

        void OpenAddSite()
        {
            DialogService.Open<AddSiteDialog>(
            "",
            new Dictionary<string, object>
            {
                { "OnClose", EventCallback.Factory.Create(this, CloseDialogAndRefresh) }
            },
            new Radzen.DialogOptions
            {
                Width = "700px",
                Height = "auto",
                Resizable = false,
                Draggable = false
            });
        }

        void OpenEditSite(Site site)
        {
            DialogService.Open<AddSiteDialog>(
            "Éditer le site",
            new Dictionary<string, object>
            {
                { "SiteToEdit", site },
                { "OnClose", EventCallback.Factory.Create(this, CloseDialogAndRefresh) }
            },
            new Radzen.DialogOptions
            {
                Width = "700px",
                Height = "auto",
                Resizable = false,
                Draggable = false
            });
        }

        async Task CloseDialogAndRefresh()
        {
            DialogService.Close();
            await LoadSites();
        }

        private async Task DeleteSite(int id)
        {
            var confirm = await DialogService.Confirm("Voulez-vous vraiment supprimer ce site ?", "Confirmation suppression",
                new ConfirmOptions() { OkButtonText = "Oui", CancelButtonText = "Non" });

            if (confirm == true)
            {
                try
                {
                    bool success = await SitesService.DeleteSiteAsync(id);
                    if (success)
                    {
                        NotificationService.Notify(NotificationSeverity.Success, "Succès", "Site supprimé !");
                        await LoadSites();
                    }
                    else
                    {
                        NotificationService.Notify(NotificationSeverity.Error, "Erreur", "Impossible de supprimer le site.");
                    }
                }
                catch (Exception ex)
                {
                    NotificationService.Notify(NotificationSeverity.Error, "Erreur", $"Erreur lors de la suppression : {ex.Message}");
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

                    var previewResult = await SitesService.GetSiteImportPreviewAsync(contentPreview);

                    if (!previewResult.Success)
                    {
                        NotificationService.Notify(NotificationSeverity.Error, "Erreur", previewResult.Message);
                        return;
                    }

                    var preview = previewResult.Preview;

                    var confirmed = await DialogService.OpenAsync<ImportConfirmationDialog>("Confirmation de l'import des sites",
                        new Dictionary<string, object> { { "Preview", preview ?? new ImportPreviewDto() } },
                        new Radzen.DialogOptions { Width = "800px", Height = "auto" });

                    if (confirmed == true)
                    {
                        using var contentImport = new MultipartFormDataContent();
                        var streamImport = file.OpenReadStream(maxFileSize);
                        var fileContentImport = new StreamContent(streamImport);
                        fileContentImport.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(
                            string.IsNullOrEmpty(file.ContentType) ? "application/octet-stream" : file.ContentType);
                        contentImport.Add(fileContentImport, "file", file.Name);

                        var result = await SitesService.ImportSitesAsync(contentImport);

                        if (result.Success)
                        {
                            NotificationService.Notify(NotificationSeverity.Success, "Succès", "Les sites ont été importés avec succès !");
                            await LoadSites();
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
            _filteredSitesCache = new List<Site>();
            StateHasChanged();

            await Task.Delay(500);

            _filteredSitesCache = FilteredSites.ToList();
            _isLoading = false;
        }
    }
}
