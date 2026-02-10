using BonDeCommande.Shared.Models;
using System.Net.Http.Json;
using System.Net;
using System.Text.Json;

namespace BonDeCommande.Web.Services;

public sealed class CatalogService
{
    private readonly HttpClient _http;
    private List<ArticleDto>? _cachedArticles;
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
            if (forceReload || _cachedArticles == null || (includeArchived && !_cacheIncludesArchived))
            {
                var url = $"api/articles?includeArchived={includeArchived}";
                var articles = await _http.GetFromJsonAsync<List<ArticleDto>>(url);
                _cachedArticles = articles ?? new List<ArticleDto>();
                _cacheIncludesArchived = includeArchived;
            }

            var result = includeArchived 
                ? _cachedArticles 
                : _cachedArticles.Where(a => !a.IsArchived).ToList();
                
            return result;
        }
        catch (HttpRequestException httpEx)
        {
            Console.WriteLine($"[ERROR] Erreur de connexion lors du chargement des articles: {httpEx.Message}");
            return new List<ArticleDto>();
        }
        catch (TaskCanceledException)
        {
            Console.WriteLine($"[ERROR] Le chargement des articles a expiré.");
            return new List<ArticleDto>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERROR] Erreur inattendue lors du chargement des articles: {ex.Message}");
            return new List<ArticleDto>();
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
            var response = await _http.GetAsync($"api/articles/{id}");
            
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<ArticleDto>();
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                
                // Tenter de parser l'erreur structurée
                try
                {
                    var errorObj = JsonSerializer.Deserialize<Dictionary<string, object>>(errorContent);
                    if (errorObj != null && errorObj.ContainsKey("detail"))
                    {
                        Console.WriteLine($"[ERROR] Erreur lors de la récupération de l'article {id}: {errorObj["detail"]}");
                        return null;
                    }
                }
                catch { }
                
                string message = response.StatusCode switch
                {
                    HttpStatusCode.NotFound => $"L'article avec l'ID {id} n'existe pas ou a été supprimé.",
                    HttpStatusCode.InternalServerError => $"Erreur serveur lors du chargement de l'article {id}: {errorContent}",
                    _ => $"Erreur lors du chargement de l'article {id} (Code: {response.StatusCode}): {errorContent}"
                };
                
                Console.WriteLine($"[ERROR] {message}");
                return null;
            }
        }
        catch (HttpRequestException httpEx)
        {
            Console.WriteLine($"[ERROR] Erreur de connexion lors de GetArticleById: {httpEx.Message}");
            return null;
        }
        catch (TaskCanceledException)
        {
            Console.WriteLine($"[ERROR] La requête GetArticleById a expiré.");
            return null;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERROR] Erreur GetArticleById: {ex.Message}");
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
                var errorObj = JsonSerializer.Deserialize<Dictionary<string, object>>(errorContent);
                if (errorObj != null && errorObj.ContainsKey("message"))
                {
                    return (false, errorObj["message"].ToString() ?? errorContent, null);
                }
            }
            catch { }
            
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
                _cachedSummaries = null;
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
                    if (_cachedArticles != null)
                    {
                        _cachedArticles.Add(createdArticle);
                    }
                    if (_cachedSummaries != null)
                    {
                        _cachedSummaries.Add(MapToSummary(createdArticle));
                    }
                }
                return (true, "Article créé avec succès !");
            }

            var contentStr = await response.Content.ReadAsStringAsync();
            return (false, contentStr);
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
                var contentStr = await response.Content.ReadAsStringAsync();
                
                // Try to parse as ArticleDto first (if API returns it)
                ArticleDto? updatedArticle = null;
                try
                {
                    updatedArticle = JsonSerializer.Deserialize<ArticleDto>(contentStr, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                }
                catch
                {
                    // If not ArticleDto, it's probably just a message - use the input article
                    updatedArticle = article;
                }

                if (updatedArticle != null)
                {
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
                
                return (true, contentStr, updatedArticle);
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                
                // Tenter de parser l'erreur structurée
                try
                {
                    var errorObj = JsonSerializer.Deserialize<Dictionary<string, object>>(errorContent);
                    if (errorObj != null && errorObj.ContainsKey("detail"))
                    {
                        return (false, errorObj["detail"].ToString() ?? errorContent, null);
                    }
                    else if (errorObj != null && errorObj.ContainsKey("message"))
                    {
                        return (false, errorObj["message"].ToString() ?? errorContent, null);
                    }
                }
                catch { }
                
                string message = response.StatusCode switch
                {
                    HttpStatusCode.NotFound => $"L'article avec l'ID {article.Id} n'existe pas.",
                    HttpStatusCode.BadRequest => $"Données invalides: {errorContent}",
                    HttpStatusCode.InternalServerError => $"Erreur serveur lors de la mise à jour: {errorContent}",
                    _ => $"Erreur lors de la mise à jour (Code: {response.StatusCode}): {errorContent}"
                };
                
                return (false, message, null);
            }
        }
        catch (HttpRequestException httpEx)
        {
            return (false, $"Erreur de connexion lors de la mise à jour: {httpEx.Message}", null);
        }
        catch (TaskCanceledException)
        {
            return (false, "La mise à jour a expiré.", null);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erreur mise à jour article: {ex.Message}");
            return (false, $"Erreur inattendue: {ex.Message}", null);
        }
    }

    public async Task<(bool Success, string Message)> DeleteArticleAsync(int id)
    {
        try
        {
            var response = await _http.DeleteAsync($"api/articles/{id}");
            
            if (response.IsSuccessStatusCode)
            {
                _cachedArticles = null;
                _cachedSummaries = null;
                return (true, "Article supprimé avec succès.");
            }
            
            var errorContent = await response.Content.ReadAsStringAsync();
            
            try
            {
                var errorObj = JsonSerializer.Deserialize<Dictionary<string, object>>(errorContent);
                if (errorObj != null && errorObj.ContainsKey("message"))
                {
                    return (false, errorObj["message"].ToString() ?? errorContent);
                }
            }
            catch { }
            
            return (false, errorContent);
        }
        catch (HttpRequestException httpEx)
        {
            return (false, $"Erreur de connexion: {httpEx.Message}");
        }
        catch (TaskCanceledException)
        {
            return (false, "La suppression a expiré.");
        }
        catch (Exception ex)
        {
            return (false, $"Erreur lors de la suppression: {ex.Message}");
        }
    }

    public async Task<List<WorkPost>> GetWorkPostsAsync()
    {
        try
        {
            return await _http.GetFromJsonAsync<List<WorkPost>>("api/WorkPosts") ?? new List<WorkPost>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERROR] Erreur lors du chargement des postes: {ex.Message}");
            return new List<WorkPost>();
        }
    }

    private static ArticleSummaryDto MapToSummary(ArticleDto article)
    {
        return new ArticleSummaryDto
        {
<<<<<<< HEAD
            Id = article.Id,
            Reference = article.Reference,
            Designation = article.Designation,
            Famille = article.Famille,
            Unit = article.Unit,
            Pdc = article.Pdc,
            AvailableFrom = article.AvailableFrom,
            AvailableTo = article.AvailableTo,
            Quantite = article.Quantite,
            DepotPourU1 = article.DepotPourU1,
            DepotPourU2 = article.DepotPourU2,
            DepotOrigine = article.DepotOrigine,
            IsArchived = article.IsArchived,
            PreparationPost = article.PreparationPost
=======
            Id = dto.Id,
            Reference = dto.Reference,
            Designation = dto.Designation,
            Unit = dto.Unit,
            Quantite = dto.Quantite,
            AvailableFrom = dto.AvailableFrom,
            AvailableTo = dto.AvailableTo,
            IsArchived = dto.IsArchived,
            PreparationPost = dto.PreparationPost ?? string.Empty,
            Famille = dto.Famille,
            Pdc = dto.Pdc,
            DepotPourU1 = dto.DepotPourU1,
            DepotPourU2 = dto.DepotPourU2,
            DepotPourU3 = dto.DepotPourU3,
            DepotPourLvr = dto.DepotPourLvr,
            DepotPourCls = dto.DepotPourCls,
            DepotOrigine = dto.DepotOrigine
>>>>>>> f2496a41eb6622bd748f659c4636f38659389570
        };
    }
}
