using BonDeCommande.Shared.Models;
using System.Net.Http.Json;

namespace BonDeCommande.Web.Services;

public sealed class CatalogService
{
    private readonly HttpClient _http;
    private List<ArticleDto>? _cachedArticles; // Cache
    private List<ArticleSummaryDto>? _cachedSummaries;
    private bool _cacheIncludesArchived = false;
    private bool _summaryCacheIncludesArchived = false;

    public bool HasSummaryCache => _cachedSummaries != null;

    public CatalogService(HttpClient httpClient)
    {
        _http = httpClient;
    }

    public async Task<List<ArticleDto>> GetArticlesAsync(bool forceReload = false, bool includeArchived = false, string? actingUser = null)
    {
        try
        {
            // On recharge si : forceReload OU pas de cache OU on veut les archivés mais le cache ne les a pas
            if (forceReload || _cachedArticles == null || (includeArchived && !_cacheIncludesArchived))
            {
                var url = $"api/articles?includeArchived={includeArchived}";
                if (!string.IsNullOrEmpty(actingUser))
                {
                    url += $"&actingUser={Uri.EscapeDataString(actingUser)}";
                }

                var articles = await _http.GetFromJsonAsync<List<ArticleDto>>(url);
                _cachedArticles = articles ?? new List<ArticleDto>();
                _cacheIncludesArchived = includeArchived;
            }

            if (includeArchived) return _cachedArticles;
            return _cachedArticles.Where(a => !a.IsArchived).ToList();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erreur API: {ex.Message}");
            return new List<ArticleDto>();
        }
    }

    public async Task<List<ArticleSummaryDto>> GetArticlesSummaryAsync(bool forceReload = false, bool includeArchived = false)
    {
        try
        {
            if (forceReload || _cachedSummaries == null || (includeArchived && !_summaryCacheIncludesArchived))
            {
                var url = includeArchived ? "api/articles/summary?includeArchived=true" : "api/articles/summary?includeArchived=false";
                var summaries = await _http.GetFromJsonAsync<List<ArticleSummaryDto>>(url);
                _cachedSummaries = summaries ?? new List<ArticleSummaryDto>();
                _summaryCacheIncludesArchived = includeArchived;
            }

            if (includeArchived) return _cachedSummaries;
            return _cachedSummaries.Where(a => !a.IsArchived).ToList();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erreur API Summary: {ex.Message}");
            return new List<ArticleSummaryDto>();
        }
    }

    public async Task<ArticleDto?> GetArticleByIdAsync(int id)
    {
        try
        {
            return await _http.GetFromJsonAsync<ArticleDto>($"api/articles/{id}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erreur API GetById: {ex.Message}");
            return null;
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
                _cachedArticles = null;
                _cachedSummaries = null; // Invalidate cache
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
            if (response.IsSuccessStatusCode) { _cachedArticles = null; _cachedSummaries = null; } // Invalidate cache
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
            if (response.IsSuccessStatusCode) { _cachedArticles = null; _cachedSummaries = null; } // Invalidate cache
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
            if (response.IsSuccessStatusCode) { _cachedArticles = null; _cachedSummaries = null; } // Invalidate cache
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
