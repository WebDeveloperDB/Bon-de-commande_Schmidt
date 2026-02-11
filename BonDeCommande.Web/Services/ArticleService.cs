using BonDeCommande.Shared.Models;
using System.Net.Http.Json;
using Microsoft.JSInterop;
using System.Net;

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

        public async Task<(bool Success, string Message)> ArchiveArticleAsync(int id)
        {
            try
            {
                var response = await _httpClient.PatchAsJsonAsync($"api/Articles/{id}/archive", new { });
                
                if (response.IsSuccessStatusCode)
                {
                    var contentStr = await response.Content.ReadAsStringAsync();
                    
                    try
                    {
                        var result = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(contentStr);
                        if (result != null && result.ContainsKey("message"))
                        {
                            return (true, result["message"].ToString() ?? "Article archivé avec succès");
                        }
                    }
                    catch { }
                    
                    return (true, "Article archivé avec succès");
                }

                var errorContent = await response.Content.ReadAsStringAsync();
                
                try
                {
                    var errorObj = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(errorContent);
                    if (errorObj != null && errorObj.ContainsKey("message"))
                    {
                        return (false, errorObj["message"].ToString() ?? errorContent);
                    }
                }
                catch { }
                
                string message = response.StatusCode switch
                {
                    HttpStatusCode.NotFound => "L'article n'existe pas ou a déjà été supprimé.",
                    HttpStatusCode.BadRequest => $"Impossible d'archiver: {errorContent}",
                    _ => $"Erreur lors de l'archivage: {errorContent}"
                };
                
                return (false, message);
            }
            catch (HttpRequestException httpEx)
            {
                return (false, $"Erreur de connexion: {httpEx.Message}. Vérifiez votre réseau.");
            }
            catch (TaskCanceledException)
            {
                return (false, "La requête a expiré. Le serveur ne répond pas.");
            }
            catch (Exception ex)
            {
                return (false, $"Erreur inattendue lors de l'archivage: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> UnarchiveArticleAsync(int id)
        {
            try
            {
                var response = await _httpClient.PatchAsJsonAsync($"api/Articles/{id}/unarchive", new { });
                
                if (response.IsSuccessStatusCode)
                {
                    var contentStr = await response.Content.ReadAsStringAsync();
                    
                    try
                    {
                        var result = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(contentStr);
                        if (result != null && result.ContainsKey("message"))
                        {
                            return (true, result["message"].ToString() ?? "Article désarchivé avec succès");
                        }
                    }
                    catch { }
                    
                    return (true, "Article désarchivé avec succès");
                }

                var errorContent = await response.Content.ReadAsStringAsync();
                
                try
                {
                    var errorObj = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(errorContent);
                    if (errorObj != null && errorObj.ContainsKey("message"))
                    {
                        return (false, errorObj["message"].ToString() ?? errorContent);
                    }
                }
                catch { }
                
                string message = response.StatusCode switch
                {
                    HttpStatusCode.NotFound => "L'article n'existe pas.",
                    HttpStatusCode.BadRequest => $"Impossible de désarchiver: {errorContent}",
                    _ => $"Erreur lors du désarchivage: {errorContent}"
                };
                
                return (false, message);
            }
            catch (HttpRequestException httpEx)
            {
                return (false, $"Erreur de connexion: {httpEx.Message}");
            }
            catch (TaskCanceledException)
            {
                return (false, "La requête a expiré.");
            }
            catch (Exception ex)
            {
                return (false, $"Erreur inattendue lors du désarchivage: {ex.Message}");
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
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"Error downloading template: {response.StatusCode} - {errorContent}");
                    
                    // On pourrait afficher une notification ici si on avait accès au NotificationService
                    throw new Exception($"Impossible de télécharger le modèle: {errorContent}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error downloading template: {ex.Message}");
                throw; // Rethrow pour que la page puisse afficher l'erreur
            }
        }
    }
}
