using BonDeCommande.Shared.Models;
using System.Net.Http.Json;
using System.Net;

namespace BonDeCommande.Web.Services
{
    public class UserService
    {
        private readonly HttpClient _httpClient;
        private List<User>? _cachedUsers;
        private List<WorkPost>? _cachedWorkPosts;

        public UserService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<List<User>> GetUsersAsync(bool forceReload = false)
        {
            try
            {
                if (!forceReload && _cachedUsers != null)
                {
                    return _cachedUsers;
                }
                var result = await _httpClient.GetFromJsonAsync<List<User>>("api/Users");
                _cachedUsers = result ?? new List<User>();
                return _cachedUsers;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching users: {ex.Message}");
                return new List<User>();
            }
        }

        public async Task<List<Role>> GetRolesAsync()
        {
            try
            {
                var result = await _httpClient.GetFromJsonAsync<List<Role>>("api/Roles");
                return result ?? new List<Role>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching roles: {ex.Message}");
                return new List<Role>();
            }
        }

        public async Task<(bool Success, string Message, List<WorkPost>? Data)> GetWorkPostsAsync(bool forceReload = false)
        {
            try
            {
                if (!forceReload && _cachedWorkPosts != null)
                {
                    return (true, string.Empty, _cachedWorkPosts);
                }
                
                var result = await _httpClient.GetFromJsonAsync<List<WorkPost>>("api/WorkPosts");
                _cachedWorkPosts = result ?? new List<WorkPost>();
                return (true, string.Empty, _cachedWorkPosts);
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
                Console.WriteLine($"Error fetching workposts: {ex.Message}");
                return (false, $"Erreur inattendue lors du chargement des postes: {ex.Message}", null);
            }
        }

        public async Task<WorkPost?> GetWorkPostByIdAsync(int id)
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<WorkPost>($"api/WorkPosts/{id}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching workpost {id}: {ex.Message}");
                return null;
            }
        }

        public async Task<(bool Success, string Message)> CreateWorkPostAsync(WorkPost post)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync("api/WorkPosts", post);
                var contentStr = await response.Content.ReadAsStringAsync();
                
                if (response.IsSuccessStatusCode)
                {
                    _cachedWorkPosts = null;
                    
                    try
                    {
                        var result = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(contentStr);
                        if (result != null && result.ContainsKey("message"))
                        {
                            return (true, result["message"].ToString() ?? "Poste créé avec succès");
                        }
                    }
                    catch { }
                    
                    return (true, "Poste créé avec succès");
                }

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
                Console.WriteLine($"Error creating workpost: {ex.Message}");
                return (false, $"Erreur lors de la création du poste: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message)> UpdateWorkPostAsync(WorkPost post)
        {
            try
            {
                var response = await _httpClient.PutAsJsonAsync($"api/WorkPosts/{post.Id}", post);
                var contentStr = await response.Content.ReadAsStringAsync();
                
                if (response.IsSuccessStatusCode)
                {
                    _cachedWorkPosts = null;
                    
                    try
                    {
                        var result = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(contentStr);
                        if (result != null && result.ContainsKey("message"))
                        {
                            return (true, result["message"].ToString() ?? "Poste mis à jour");
                        }
                    }
                    catch { }
                    
                    return (true, "Poste mis à jour avec succès");
                }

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
                    HttpStatusCode.NotFound => "Le poste n'existe plus ou a été supprimé.",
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
                Console.WriteLine($"Error updating workpost: {ex.Message}");
                return (false, $"Erreur lors de la mise à jour: {ex.Message}");
            }
        }

        public async Task<List<Site>> GetSitesAsync()
        {
            try
            {
                var result = await _httpClient.GetFromJsonAsync<List<Site>>("api/Sites");
                return result ?? new List<Site>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching sites: {ex.Message}");
                return new List<Site>();
            }
        }

        public async Task<bool> CreateUserAsync(User user)
        {
            try
            {
                var userToSend = new User
                {
                    Id = user.Id,
                    Name = user.Name,
                    Email = user.Email,
                    RoleId = user.RoleId,
                    WorkPostId = user.WorkPostId,
                    SiteId = user.SiteId,
                    IsActive = user.IsActive,
                    CreatedAt = user.CreatedAt,
                    UpdatedAt = user.UpdatedAt,
                    Role = null,
                    WorkPost = null,
                    Site = null
                };

                var response = await _httpClient.PostAsJsonAsync("api/Users", userToSend);
                if (response.IsSuccessStatusCode) _cachedUsers = null;
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating user: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> UpdateUserAsync(User user)
        {
            try
            {
                var userToSend = new User
                {
                    Id = user.Id,
                    Name = user.Name,
                    Email = user.Email,
                    RoleId = user.RoleId,
                    WorkPostId = user.WorkPostId,
                    SiteId = user.SiteId,
                    IsActive = user.IsActive,
                    CreatedAt = user.CreatedAt,
                    UpdatedAt = user.UpdatedAt,
                    Role = null,
                    WorkPost = null,
                    Site = null
                };

                var response = await _httpClient.PutAsJsonAsync($"api/Users/{user.Id}", userToSend);
                if (response.IsSuccessStatusCode) _cachedUsers = null;
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating user: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> DeleteUserAsync(int userId)
        {
            try
            {
                var response = await _httpClient.DeleteAsync($"api/users/{userId}");
                if (response.IsSuccessStatusCode) _cachedUsers = null;
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<(bool Success, string Message)> DeleteWorkPostAsync(int id)
        {
            try
            {
                var response = await _httpClient.DeleteAsync($"api/WorkPosts/{id}");
                
                if (response.IsSuccessStatusCode)
                {
                    _cachedWorkPosts = null;
                    
                    var contentStr = await response.Content.ReadAsStringAsync();
                    try
                    {
                        var result = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(contentStr);
                        if (result != null && result.ContainsKey("message"))
                        {
                            return (true, result["message"].ToString() ?? "Poste supprimé");
                        }
                    }
                    catch { }
                    
                    return (true, "Poste supprimé avec succès");
                }

                var errorContent = await response.Content.ReadAsStringAsync();
                
                try
                {
                    var errorObj = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(errorContent);
                    if (errorObj != null && errorObj.ContainsKey("message"))
                    {
                        var msg = errorObj["message"].ToString() ?? errorContent;
                        
                        if (errorObj.ContainsKey("suggestion"))
                        {
                            msg += $"\n\n?? {errorObj["suggestion"]}";
                        }
                        
                        return (false, msg);
                    }
                }
                catch { }
                
                string message = response.StatusCode switch
                {
                    HttpStatusCode.NotFound => "Le poste n'existe pas ou a déjà été supprimé.",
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
                Console.WriteLine($"Error deleting workpost: {ex.Message}");
                return (false, $"Erreur lors de la suppression: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Message, ImportPreviewDto? Preview)> GetWorkPostImportPreviewAsync(MultipartFormDataContent content)
        {
            try
            {
                var response = await _httpClient.PostAsync("api/WorkPosts/import-preview", content);
                
                if (response.IsSuccessStatusCode)
                {
                    var preview = await response.Content.ReadFromJsonAsync<ImportPreviewDto>();
                    return (true, string.Empty, preview);
                }

                var errorContent = await response.Content.ReadAsStringAsync();
                
                try
                {
                    var errorObj = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(errorContent);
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
                Console.WriteLine($"Error analyzing workpost import: {ex.Message}");
                return (false, $"Erreur inattendue: {ex.Message}", null);
            }
        }

        public async Task<(bool Success, string Message)> ImportWorkPostsAsync(MultipartFormDataContent content)
        {
            try
            {
                var response = await _httpClient.PostAsync("api/WorkPosts/import", content);
                var contentStr = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    _cachedWorkPosts = null;
                    
                    try
                    {
                        var result = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(contentStr);
                        if (result != null && result.ContainsKey("Message"))
                        {
                            return (true, result["Message"].ToString() ?? "Import réussi");
                        }
                    }
                    catch { }
                    
                    return (true, contentStr.Length > 200 ? "Postes importés avec succès!" : contentStr);
                }

                try
                {
                    var errorObj = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(contentStr);
                    if (errorObj != null && errorObj.ContainsKey("message"))
                    {
                        var msg = errorObj["message"].ToString() ?? contentStr;
                        
                        if (errorObj.ContainsKey("suggestion"))
                        {
                            msg += $"\n\n?? {errorObj["suggestion"]}";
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
                Console.WriteLine($"Error importing workposts: {ex.Message}");
                return (false, $"Erreur inattendue lors de l'import: {ex.Message}");
            }
        }
    }
}
