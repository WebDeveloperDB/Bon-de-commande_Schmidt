using System.Net.Http.Json;
using BonDeCommande.Shared.Models;

namespace BonDeCommande.Web.Services
{
    public class RoleService
    {
        private readonly HttpClient _httpClient;

        public RoleService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<List<Role>> GetRolesAsync()
        {
            return await _httpClient.GetFromJsonAsync<List<Role>>("api/Roles") ?? new List<Role>();
        }

        public async Task<Role?> GetRoleAsync(int id)
        {
             return await _httpClient.GetFromJsonAsync<Role>($"api/Roles/{id}");
        }

        public async Task<bool> CreateRoleAsync(Role role)
        {
            var response = await _httpClient.PostAsJsonAsync("api/Roles", role);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> UpdateRoleAsync(Role role)
        {
            var response = await _httpClient.PutAsJsonAsync($"api/Roles/{role.Id}", role);
            return response.IsSuccessStatusCode;
        }

        public async Task<(bool Success, string Message)> DeleteRoleAsync(int id)
        {
            var response = await _httpClient.DeleteAsync($"api/Roles/{id}");
            if (response.IsSuccessStatusCode)
            {
                return (true, string.Empty);
            }
            var message = await response.Content.ReadAsStringAsync();
            return (false, message);
        }


    }
}
