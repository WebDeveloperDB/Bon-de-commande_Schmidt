using BonDeCommande.Shared.Models;
using System.Net.Http.Json;

namespace BonDeCommande.Web.Services;

public sealed class CatalogService
{
    private readonly HttpClient _http;
    private List<ArticleDto>? _cachedArticles; // Cache

    public CatalogService(HttpClient httpClient)
    {
        _http = httpClient;
    }

    public async Task<List<ArticleDto>> GetArticlesAsync(bool forceReload = false, bool includeArchived = false)
    {
        try
        {
            if (forceReload || _cachedArticles == null)
            {
                var articles = await _http.GetFromJsonAsync<List<ArticleDto>>("api/articles?includeArchived=true");
                _cachedArticles = articles ?? new List<ArticleDto>();
            }

            if (includeArchived)
            {
                return _cachedArticles;
            }

            return _cachedArticles.Where(a => !a.IsArchived).ToList();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erreur API: {ex.Message}");
            // En cas d'erreur, retourner une liste vide
            return new List<ArticleDto>();
        }
    }

    public async Task<(bool Success, string Message, ImportPreviewDto? Preview)> GetImportPreviewAsync(MultipartFormDataContent content)
    {
        try
        {
            var response = await _http.PostAsync("api/articles/import-preview", content);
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
            Console.WriteLine($"Error analyzing import: {ex.Message}");
            return (false, ex.Message, null);
        }
    }

    public async Task<(bool Success, string Message)> ImportArticlesAsync(MultipartFormDataContent content)
    {
        try
        {
            var response = await _http.PostAsync("api/Articles/import", content);
            var contentStr = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                _cachedArticles = null; // Invalidate cache
                return (true, contentStr);
            }
            return (false, contentStr);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error importing articles: {ex.Message}");
            return (false, ex.Message);
        }
    }
    public async Task<(bool Success, string Message)> CreateArticleAsync(ArticleDto article)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/articles", article);
            var contentStr = await response.Content.ReadAsStringAsync();
            if (response.IsSuccessStatusCode) _cachedArticles = null; // Invalidate cache
            return (response.IsSuccessStatusCode, contentStr);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erreur création article: {ex.Message}");
            return (false, ex.Message);
        }
    }

    public async Task<(bool Success, string Message)> UpdateArticleAsync(ArticleDto article)
    {
        try
        {
            var response = await _http.PutAsJsonAsync($"api/articles/{article.Id}", article);
            var contentStr = await response.Content.ReadAsStringAsync();
            if (response.IsSuccessStatusCode) _cachedArticles = null; // Invalidate cache
            return (response.IsSuccessStatusCode, contentStr);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erreur mise à jour article: {ex.Message}");
            return (false, ex.Message);
        }
    }
    public async Task<bool> DeleteArticleAsync(int id)
    {
        try
        {
            var response = await _http.DeleteAsync($"api/articles/{id}");
            if (response.IsSuccessStatusCode) _cachedArticles = null; // Invalidate cache
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
    public async Task<List<WorkPost>> GetWorkPostsAsync()
    {
        return await _http.GetFromJsonAsync<List<WorkPost>>("api/WorkPosts") ?? new List<WorkPost>();
    }

}
