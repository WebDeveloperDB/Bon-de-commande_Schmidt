using BonDeCommande.Shared.Models;
using System.Net.Http.Json;
using System.Net;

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

    public async Task<List<ArticleDto>> GetArticlesAsync(bool forceReload = false, bool includeArchived = false)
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

            var result = includeArchived 
                ? _cachedArticles 
                : _cachedArticles.Where(a => !a.IsArchived).ToList();
                
            return (true, string.Empty, result);
        }
        catch (HttpRequestException httpEx)
        {
            return (false, $"Erreur de connexion au serveur: {httpEx.Message}. Vérifiez votre connexion réseau.", null);
        }
        catch (TaskCanceledException)
        {
            return (false, "La requête a expiré. Le serveur met trop de temps à répondre. Veuillez réessayer.", null);
        }
        catch (Exception ex)
        {
            return (false, $"Erreur inattendue lors du chargement des articles: {ex.Message}", null);
        }
    }

    public async Task<(bool Success, string Message, List<ArticleSummaryDto>? Data)> GetArticlesSummaryAsync(bool forceReload = false, bool includeArchived = false)
    {
        try
        {
            if (forceReload || _cachedSummaries == null || (includeArchived && !_summaryCacheIncludesArchived))
            {
                var url = includeArchived ? "api/articles/summary?includeArchived=true" : "api/articles/summary?includeArchived=false";
                var summaries = await _http.GetFromJsonAsync<List<ArticleSummaryDto>>(url);
                
                if (summaries == null)
                {
                    return (false, "Aucune donnée reçue du serveur", null);
                }

                _cachedSummaries = summaries;
                _summaryCacheIncludesArchived = includeArchived;
            }

            var result = includeArchived 
                ? _cachedSummaries 
                : _cachedSummaries.Where(a => !a.IsArchived).ToList();
                
            return (true, string.Empty, result);
        }
        catch (HttpRequestException httpEx)
        {
            return (false, $"Erreur de connexion au serveur: {httpEx.Message}", null);
        }
        catch (TaskCanceledException)
        {
            return (false, "La requête a expiré. Veuillez réessayer.", null);
        }
        catch (Exception ex)
        {
            return (false, $"Erreur inattendue: {ex.Message}", null);
        }
    }

    public async Task<ArticleDto?> GetArticleByIdAsync(int id)
    {
        try
        {
            return await _http.GetFromJsonAsync<ArticleDto>($"api/articles/{id}");
        }
        catch
        {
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

            var errorContent = await response.Content.ReadAsStringAsync();
            
            // Essayer de parser l'erreur structurée
            try
            {
                var errorObj = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(errorContent);
                if (errorObj != null && errorObj.ContainsKey("message"))
                {
                    return (false, errorObj["message"].ToString() ?? errorContent, null);
                }
            }
            catch
            {
                // Si le parsing échoue, utiliser le contenu brut
            }
            
            string message = response.StatusCode switch
            {
                HttpStatusCode.BadRequest => $"Fichier invalide: {errorContent}",
                HttpStatusCode.InternalServerError => $"Erreur serveur lors de l'analyse: {errorContent}",
                _ => errorContent
            };
            
            return (false, message, null);
        }
        catch (HttpRequestException httpEx)
        {
            return (false, $"Erreur de connexion: {httpEx.Message}", null);
        }
        catch (TaskCanceledException)
        {
            return (false, "Analyse trop longue. Le fichier est peut-être trop volumineux.", null);
        }
        catch (Exception ex)
        {
            return (false, $"Erreur inattendue: {ex.Message}", null);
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
            return (false, $"Erreur inattendue lors de l'import: {ex.Message}");
        }
    }
    public async Task<(bool Success, string Message)> CreateArticleAsync(ArticleDto article)
    {
        try
        {
            var response = await _http.PostAsJsonAsync("api/articles", article);

            if (response.IsSuccessStatusCode)
            {
                var createdArticle = await response.Content.ReadFromJsonAsync<ArticleDto>();
                if (createdArticle != null)
                {
                    // Update Cache if valid
                    if (_cachedArticles != null)
                    {
                        _cachedArticles.Add(createdArticle);
                    }
                    if (_cachedSummaries != null)
                    {
                        _cachedSummaries.Add(MapToSummary(createdArticle));
                    }
                }
                return (true, "Article créé avec succès !", createdArticle);
            }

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

    public async Task<(bool Success, string Message, ArticleDto? Article)> UpdateArticleAsync(ArticleDto article)
    {
        try
        {
            var response = await _http.PutAsJsonAsync($"api/articles/{article.Id}", article);

            if (response.IsSuccessStatusCode)
            {
                var updatedArticle = await response.Content.ReadFromJsonAsync<ArticleDto>();
                if (updatedArticle != null)
                {
                    // Update cache manually
                    if (_cachedArticles != null)
                    {
                        var index = _cachedArticles.FindIndex(a => a.Id == updatedArticle.Id);
                        if (index != -1) _cachedArticles[index] = updatedArticle;
                        else _cachedArticles.Add(updatedArticle);
                    }

                    if (_cachedSummaries != null)
                    {
                        var summary = MapToSummary(updatedArticle);
                        var index = _cachedSummaries.FindIndex(a => a.Id == updatedArticle.Id);
                        if (index != -1) _cachedSummaries[index] = summary;
                        else _cachedSummaries.Add(summary);
                    }
                }
                return (true, "Article mis à jour avec succès !", updatedArticle);
            }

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

    public async Task<(bool Success, string Message)> DeleteArticleAsync(int id)
    {
        try
        {
            var response = await _http.DeleteAsync($"api/articles/{id}");
            if (response.IsSuccessStatusCode) { _cachedArticles = null; _cachedSummaries = null; } // Invalidate cache
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            return (false, $"Erreur lors de la suppression: {ex.Message}");
        }
    }

    public async Task<List<WorkPost>> GetWorkPostsAsync()
    {
        return await _http.GetFromJsonAsync<List<WorkPost>>("api/WorkPosts") ?? new List<WorkPost>();
    }

}
