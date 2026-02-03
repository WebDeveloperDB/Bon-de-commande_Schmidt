using BonDeCommande.Shared.Models;
using System.Net.Http.Json;
using Microsoft.JSInterop;

namespace BonDeCommande.Web.Services
{
    public class ArticleService
    {
        private readonly HttpClient _httpClient;

        private readonly IJSRuntime _js;

        public ArticleService(HttpClient httpClient, IJSRuntime js)
        {
            _httpClient = httpClient;
            _js = js;
        }

        public async Task<List<ArticleDto>> GetArticlesAsync(bool includeArchived = false)
        {
            try
            {
                var url = includeArchived ? "api/Articles?includeArchived=true" : "api/Articles";
                var result = await _httpClient.GetFromJsonAsync<List<ArticleDto>>(url);
                return result ?? new List<ArticleDto>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching articles: {ex.Message}");
                return new List<ArticleDto>();
            }
        }

        public async Task<bool> ArchiveArticleAsync(int id)
        {
            try
            {
                var response = await _httpClient.PatchAsJsonAsync($"api/Articles/{id}/archive", new { });
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error archiving article: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> UnarchiveArticleAsync(int id)
        {
            try
            {
                var response = await _httpClient.PatchAsJsonAsync($"api/Articles/{id}/unarchive", new { });
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error unarchiving article: {ex.Message}");
                return false;
            }
        }

        public async Task DownloadTemplateAsync(bool includeArticles = false)
        {
            try
            {
                var url = includeArticles ? "api/Articles/template?includeArticles=true" : "api/Articles/template";
                var response = await _httpClient.GetAsync(url);
                if (response.IsSuccessStatusCode)
                {
                    var fileBytes = await response.Content.ReadAsByteArrayAsync();
                    var fileName = includeArticles ? "Export_Articles.xlsx" : "Modele_Import_Articles.xlsx";
                    await _js.InvokeVoidAsync(
                        "downloadFile",
                        fileName,
                        Convert.ToBase64String(fileBytes)
                    );
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error downloading template: {ex.Message}");
            }
        }
    }
}
