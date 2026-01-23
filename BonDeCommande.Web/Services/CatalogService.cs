using BonDeCommande.Shared.Models;
using System.Net.Http.Json;

namespace BonDeCommande.Web.Services;

public sealed class CatalogService
{
    private readonly HttpClient _http;

    public CatalogService()
    {
        // Création interne du HttpClient pour éviter les problèmes d'injection
        _http = new HttpClient
        {
            BaseAddress = new Uri("https://localhost:7070")
        };
    }

    public async Task<List<ArticleDto>> GetArticlesAsync()
    {
        try
        {
            var articles = await _http.GetFromJsonAsync<List<ArticleDto>>("api/articles");
            return articles ?? new List<ArticleDto>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erreur API: {ex.Message}");
            // En cas d'erreur, retourner une liste vide
            return new List<ArticleDto>();
        }
    }
    public async Task<bool> UpdateArticleAsync(ArticleDto article)
    {
        try
        {
            var response = await _http.PutAsJsonAsync($"api/articles/{article.Id}", article);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erreur UpdateArticle: {ex.Message}");
            return false;
        }
    }
}
