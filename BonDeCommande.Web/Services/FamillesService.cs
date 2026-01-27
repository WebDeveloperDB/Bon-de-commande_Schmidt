using BonDeCommande.Shared.Models;
using System.Net.Http.Json;

namespace BonDeCommande.Web.Services
{
    public class FamillesService
    {
        private readonly HttpClient _http;

        public FamillesService(HttpClient http)
        {
            _http = http;
        }

        public async Task<List<FamilleDto>> GetFamillesAsync()
        {
            return await _http.GetFromJsonAsync<List<FamilleDto>>("api/Familles") ?? new List<FamilleDto>();
        }

        public async Task<bool> CreateFamilleAsync(FamilleDto famille)
        {
            var response = await _http.PostAsJsonAsync("api/Familles", famille);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> UpdateFamilleAsync(FamilleDto famille)
        {
            var response = await _http.PutAsJsonAsync($"api/Familles/{famille.Id}", famille);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> DeleteFamilleAsync(int id)
        {
            var response = await _http.DeleteAsync($"api/Familles/{id}");
            return response.IsSuccessStatusCode;
        }
    }
}
