using System.Net.Http.Json;
using BonDeCommande.Shared.Models;

namespace BonDeCommande.Web.Services
{
    public class SitesService
    {
        private readonly HttpClient _http;

        public SitesService(HttpClient http)
        {
            _http = http;
        }

        public async Task<List<Site>> GetSitesAsync()
        {
            return await _http.GetFromJsonAsync<List<Site>>("api/Sites") ?? new List<Site>();
        }

         public async Task<Site?> GetSiteAsync(int id)
        {
            return await _http.GetFromJsonAsync<Site>($"api/Sites/{id}");
        }

        public async Task<bool> CreateSiteAsync(Site site)
        {
            var response = await _http.PostAsJsonAsync("api/Sites", site);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> UpdateSiteAsync(int id, Site site)
        {
            var response = await _http.PutAsJsonAsync($"api/Sites/{id}", site);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> DeleteSiteAsync(int id)
        {
            var response = await _http.DeleteAsync($"api/Sites/{id}");
            return response.IsSuccessStatusCode;
        }

        public async Task<(bool Success, string Message, ImportPreviewDto? Preview)> GetSiteImportPreviewAsync(MultipartFormDataContent content)
        {
            try
            {
                var response = await _http.PostAsync("api/Sites/import-preview", content);
                if (response.IsSuccessStatusCode)
                {
                    var preview = await response.Content.ReadFromJsonAsync<ImportPreviewDto>();
                    return (true, string.Empty, preview);
                }
                var errorMsg = await response.Content.ReadAsStringAsync();
                return (false, string.IsNullOrWhiteSpace(errorMsg) ? "Erreur lors de l'analyse du fichier." : errorMsg, null);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error analyzing site import: {ex.Message}");
                return (false, ex.Message, null);
            }
        }

        public async Task<(bool Success, string Message)> ImportSitesAsync(MultipartFormDataContent content)
        {
            try
            {
                var response = await _http.PostAsync("api/Sites/import", content);
                var contentStr = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return (true, contentStr);
                }
                return (false, contentStr);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error importing sites: {ex.Message}");
                return (false, ex.Message);
            }
        }
    }
}
