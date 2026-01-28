using BonDeCommande.Shared.Models;
using System.Net.Http.Json;

namespace BonDeCommande.Web.Services
{
    public class UnitesService
    {
        private readonly HttpClient _http;

        public UnitesService(HttpClient http)
        {
            _http = http;
        }

        public async Task<List<UnitesDto>> GetUnitesAsync()
        {
            return await _http.GetFromJsonAsync<List<UnitesDto>>("api/Unites") ?? new List<UnitesDto>();
        }

        public async Task<bool> CreateUnitesAsync(UnitesDto unites)
        {
            var response = await _http.PostAsJsonAsync("api/Unites", unites);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> UpdateUnitesAsync(UnitesDto unites)
        {
            var response = await _http.PutAsJsonAsync($"api/Unites/{unites.Id}", unites);
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> DeleteUnitesAsync(int id)
        {
            var response = await _http.DeleteAsync($"api/Unites/{id}");
            return response.IsSuccessStatusCode;
        }
    }
}

