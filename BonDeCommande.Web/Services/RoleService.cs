using System.Net.Http.Json;
using BonDeCommande.Shared.Models;

namespace BonDeCommande.Web.Services
{
    public class RoleService
    {
        private readonly HttpClient _httpClient;
        private List<Role>? _cachedRoles;

        public RoleService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<List<Role>> GetRolesAsync(bool forceReload = false)
        {
            if (!forceReload && _cachedRoles != null)
            {
                return _cachedRoles;
            }
            var roles = await _httpClient.GetFromJsonAsync<List<Role>>("api/Roles");
            _cachedRoles = roles ?? new List<Role>();
            return _cachedRoles;
        }

        public async Task<Role?> GetRoleAsync(int id)
        {
            return await _httpClient.GetFromJsonAsync<Role>($"api/Roles/{id}");
        }

        public async Task<bool> CreateRoleAsync(Role role)
        {
            var response = await _httpClient.PostAsJsonAsync("api/Roles", role);
            if (response.IsSuccessStatusCode) _cachedRoles = null;
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> UpdateRoleAsync(Role role)
        {
            var response = await _httpClient.PutAsJsonAsync($"api/Roles/{role.Id}", role);
            if (response.IsSuccessStatusCode) _cachedRoles = null;
            return response.IsSuccessStatusCode;
        }

        public async Task<(bool Success, string Message)> DeleteRoleAsync(int id)
        {
            var response = await _httpClient.DeleteAsync($"api/Roles/{id}");
            if (response.IsSuccessStatusCode)
            {
                _cachedRoles = null;
                return (true, string.Empty);
            }
            var message = await response.Content.ReadAsStringAsync();
            return (false, message);
        }
    }
}
