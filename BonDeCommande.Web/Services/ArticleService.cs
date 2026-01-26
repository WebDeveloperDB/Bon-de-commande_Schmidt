using BonDeCommande.Shared.Models;
using System.Net.Http.Json;

namespace BonDeCommande.Web.Services
{
    public class ArticleService
    {
        private readonly HttpClient _httpClient;

        public ArticleService(HttpClient httpClient)
        {
            _httpClient = httpClient;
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
    }
}
