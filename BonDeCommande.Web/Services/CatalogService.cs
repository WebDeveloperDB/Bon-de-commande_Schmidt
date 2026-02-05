using BonDeCommande.Shared.Models;
using System.Net.Http.Json;
using System.Net;

namespace BonDeCommande.Web.Services;

public sealed class CatalogService
{
    private readonly HttpClient _http;
    private List<ArticleDto>? _cachedArticles; // Cache

    public CatalogService(HttpClient httpClient)
    {
        _http = httpClient;
    }

    public async Task<(bool Success, string Message, List<ArticleDto>? Data)> GetArticlesAsync(bool forceReload = false, bool includeArchived = false)
    {
        try
        {
            if (forceReload || _cachedArticles == null)
            {
                var response = await _http.GetAsync("api/articles?includeArchived=true");
                
                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    var statusCode = response.StatusCode;
                    
                    string message = statusCode switch
                    {
                        HttpStatusCode.NotFound => "La ressource des articles n'a pas été trouvée sur le serveur. Contactez l'administrateur.",
                        HttpStatusCode.Unauthorized => "Vous n'êtes pas autorisé à accéder aux articles. Veuillez vous reconnecter.",
                        HttpStatusCode.Forbidden => "Vous n'avez pas les droits nécessaires pour consulter les articles.",
                        HttpStatusCode.ServiceUnavailable => "Le serveur est temporairement indisponible. Veuillez réessayer dans quelques instants.",
                        HttpStatusCode.InternalServerError => $"Erreur serveur lors du chargement des articles: {errorContent}",
                        _ => $"Erreur {(int)statusCode}: {errorContent}"
                    };
                    
                    return (false, message, null);
                }
                
                var articles = await response.Content.ReadFromJsonAsync<List<ArticleDto>>();
                _cachedArticles = articles ?? new List<ArticleDto>();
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
                _cachedArticles = null; // Invalidate cache
                
                // Parser le résultat pour un message plus clair
                try
                {
                    var result = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(contentStr);
                    if (result != null && result.ContainsKey("Message"))
                    {
                        return (true, result["Message"].ToString() ?? "Import réussi");
                    }
                }
                catch { }
                
                return (true, contentStr.Length > 200 ? "Articles importés avec succès!" : contentStr);
            }

            // Parser l'erreur structurée
            try
            {
                var errorObj = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(contentStr);
                if (errorObj != null && errorObj.ContainsKey("message"))
                {
                    var msg = errorObj["message"].ToString() ?? contentStr;
                    
                    // Ajouter suggestion si disponible
                    if (errorObj.ContainsKey("suggestion"))
                    {
                        msg += $"\n\n💡 {errorObj["suggestion"]}";
                    }
                    
                    return (false, msg);
                }
            }
            catch { }
            
            return (false, contentStr.Length > 300 ? "Erreur d'import. Consultez les logs." : contentStr);
        }
        catch (HttpRequestException httpEx)
        {
            return (false, $"Erreur de connexion lors de l'import: {httpEx.Message}");
        }
        catch (TaskCanceledException)
        {
            return (false, "Import annulé. Le fichier est trop volumineux ou le serveur ne répond pas.");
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
            var contentStr = await response.Content.ReadAsStringAsync();
            
            if (response.IsSuccessStatusCode)
            {
                _cachedArticles = null; // Invalidate cache
                
                // Parser le message de succès
                try
                {
                    var result = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(contentStr);
                    if (result != null && result.ContainsKey("message"))
                    {
                        return (true, result["message"].ToString() ?? "Article créé avec succès");
                    }
                }
                catch { }
                
                return (true, "Article créé avec succès");
            }

            // Parser l'erreur
            try
            {
                var errorObj = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(contentStr);
                if (errorObj != null && errorObj.ContainsKey("message"))
                {
                    return (false, errorObj["message"].ToString() ?? contentStr);
                }
            }
            catch { }
            
            return (false, contentStr);
        }
        catch (HttpRequestException httpEx)
        {
            return (false, $"Erreur de connexion: {httpEx.Message}");
        }
        catch (Exception ex)
        {
            return (false, $"Erreur lors de la création: {ex.Message}");
        }
    }

    public async Task<(bool Success, string Message)> UpdateArticleAsync(ArticleDto article)
    {
        try
        {
            var response = await _http.PutAsJsonAsync($"api/articles/{article.Id}", article);
            var contentStr = await response.Content.ReadAsStringAsync();
            
            if (response.IsSuccessStatusCode)
            {
                _cachedArticles = null; // Invalidate cache
                
                try
                {
                    var result = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(contentStr);
                    if (result != null && result.ContainsKey("message"))
                    {
                        return (true, result["message"].ToString() ?? "Article mis à jour");
                    }
                }
                catch { }
                
                return (true, "Article mis à jour avec succès");
            }

            // Parser l'erreur
            try
            {
                var errorObj = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(contentStr);
                if (errorObj != null && errorObj.ContainsKey("message"))
                {
                    return (false, errorObj["message"].ToString() ?? contentStr);
                }
            }
            catch { }
            
            string message = response.StatusCode switch
            {
                HttpStatusCode.NotFound => "L'article n'existe plus ou a été supprimé.",
                HttpStatusCode.Conflict => $"Conflit de modification: {contentStr}",
                HttpStatusCode.BadRequest => $"Données invalides: {contentStr}",
                _ => contentStr
            };
            
            return (false, message);
        }
        catch (HttpRequestException httpEx)
        {
            return (false, $"Erreur de connexion: {httpEx.Message}");
        }
        catch (Exception ex)
        {
            return (false, $"Erreur lors de la mise à jour: {ex.Message}");
        }
    }

    public async Task<(bool Success, string Message)> DeleteArticleAsync(int id)
    {
        try
        {
            var response = await _http.DeleteAsync($"api/articles/{id}");
            
            if (response.IsSuccessStatusCode)
            {
                _cachedArticles = null; // Invalidate cache
                
                var contentStr = await response.Content.ReadAsStringAsync();
                try
                {
                    var result = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(contentStr);
                    if (result != null && result.ContainsKey("message"))
                    {
                        return (true, result["message"].ToString() ?? "Article supprimé");
                    }
                }
                catch { }
                
                return (true, "Article supprimé avec succès");
            }

            var errorContent = await response.Content.ReadAsStringAsync();
            
            // Parser l'erreur structurée
            try
            {
                var errorObj = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(errorContent);
                if (errorObj != null && errorObj.ContainsKey("message"))
                {
                    var msg = errorObj["message"].ToString() ?? errorContent;
                    
                    // Ajouter suggestion
                    if (errorObj.ContainsKey("suggestion"))
                    {
                        msg += $"\n\n💡 {errorObj["suggestion"]}";
                    }
                    
                    return (false, msg);
                }
            }
            catch { }
            
            string message = response.StatusCode switch
            {
                HttpStatusCode.NotFound => "L'article n'existe pas ou a déjà été supprimé.",
                HttpStatusCode.BadRequest => $"Suppression impossible: {errorContent}",
                _ => errorContent
            };
            
            return (false, message);
        }
        catch (HttpRequestException httpEx)
        {
            return (false, $"Erreur de connexion: {httpEx.Message}");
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
