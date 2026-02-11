using BonDeCommande.Shared.Models;
using System.Net.Http.Json;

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
                // Fallback or empty if API missing
                return new List<Role>();
            }
        }

        public async Task<List<WorkPost>> GetWorkPostsAsync(bool forceReload = false)
        {
            try
            {
                if (!forceReload && _cachedWorkPosts != null)
                {
                    return _cachedWorkPosts;
                }
                var result = await _httpClient.GetFromJsonAsync<List<WorkPost>>("api/WorkPosts");
                _cachedWorkPosts = result ?? new List<WorkPost>();
                return _cachedWorkPosts;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching workposts: {ex.Message}");
                return new List<WorkPost>();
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

        public async Task<bool> CreateWorkPostAsync(WorkPost post)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync("api/WorkPosts", post);
                if (response.IsSuccessStatusCode) _cachedWorkPosts = null;
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating workpost: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> UpdateWorkPostAsync(WorkPost post)
        {
            try
            {
                var response = await _httpClient.PutAsJsonAsync($"api/WorkPosts/{post.Id}", post);
                if (response.IsSuccessStatusCode) _cachedWorkPosts = null;
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating workpost: {ex.Message}");
                return false;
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
                // Sanitize user object to avoid sending navigation properties that might cause conflicts or circular references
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
                    // Ensure navigation properties are null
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
                // Sanitize user object to avoid sending navigation properties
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
                    // Ensure navigation properties are null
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

        public async Task<bool> DeleteWorkPostAsync(int id)
        {
            try
            {
                var response = await _httpClient.DeleteAsync($"api/WorkPosts/{id}");
                if (response.IsSuccessStatusCode) _cachedWorkPosts = null;
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting workpost: {ex.Message}");
                return false;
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
                var errorMsg = await response.Content.ReadAsStringAsync();
                return (false, string.IsNullOrWhiteSpace(errorMsg) ? "Erreur lors de l'analyse du fichier." : errorMsg, null);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error analyzing workpost import: {ex.Message}");
                return (false, ex.Message, null);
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
                    return (true, contentStr);
                }
                return (false, contentStr);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error importing workposts: {ex.Message}");
                return (false, ex.Message);
            }
        }
    }
}
