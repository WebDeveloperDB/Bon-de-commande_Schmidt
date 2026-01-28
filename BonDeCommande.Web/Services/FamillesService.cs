using BonDeCommande.Shared.Models;
using System.Net.Http.Json;

namespace BonDeCommande.Web.Services
{
    public class FamillesService
    {
        private readonly HttpClient _http;
        private List<FamilleDto>? _cachedFamilles;

        public FamillesService(HttpClient http)
        {
            _http = http;
        }

        public async Task<List<FamilleDto>> GetFamillesAsync(bool forceReload = false)
        {
            if (!forceReload && _cachedFamilles != null)
            {
                return _cachedFamilles;
            }
            var result = await _http.GetFromJsonAsync<List<FamilleDto>>("api/Familles");
            _cachedFamilles = result ?? new List<FamilleDto>();
            return _cachedFamilles;
        }

        public async Task<bool> CreateFamilleAsync(FamilleDto famille)
        {
            var response = await _http.PostAsJsonAsync("api/Familles", famille);
            if (response.IsSuccessStatusCode) _cachedFamilles = null;
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> UpdateFamilleAsync(FamilleDto famille)
        {
            var response = await _http.PutAsJsonAsync($"api/Familles/{famille.Id}", famille);
            if (response.IsSuccessStatusCode) _cachedFamilles = null;
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> DeleteFamilleAsync(int id)
        {
            var response = await _http.DeleteAsync($"api/Familles/{id}");
            if (response.IsSuccessStatusCode) _cachedFamilles = null;
            return response.IsSuccessStatusCode;
        }
    }
}
