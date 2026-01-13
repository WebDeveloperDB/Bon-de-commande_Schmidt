using BonDeCommande.Shared.Models;

namespace BonDeCommande.Web.Services;

public sealed class CatalogService
{
    private readonly List<ArticleDto> _articles;

    public CatalogService()
    {
        var today = DateTime.Today;
        _articles = new List<ArticleDto>
        {
            new ArticleDto
            {
                Id = 1,
                Reference = "103971",
                Designation = "BOMBE LAQUE BLANC PO A0",
                Unit = "Piece",
                AvailableFrom = today.AddDays(-30),
                AvailableTo = today.AddDays(60),
                PreparationPost = "Magasin Bergheim",
                ProductionSite = "Bergheim"
            },
            new ArticleDto
            {
                Id = 2,
                Reference = "1139249",
                Designation = "BOMBE LAQUE CANEO PO MAT",
                Unit = "Piece",
                AvailableFrom = today.AddDays(-10),
                AvailableTo = today.AddDays(5),
                PreparationPost = "Magasin Bergheim",
                ProductionSite = "Bergheim"
            },
            new ArticleDto
            {
                Id = 3,
                Reference = "120045",
                Designation = "GANTS NITRILE T9",
                Unit = "Boite",
                AvailableFrom = today.AddDays(-90),
                AvailableTo = today.AddDays(-1),
                PreparationPost = "Magasin Central",
                ProductionSite = "Selestat"
            },
            new ArticleDto
            {
                Id = 4,
                Reference = "200112",
                Designation = "LUBRIFIANT INDUSTRIEL",
                Unit = "Litre",
                AvailableFrom = today.AddDays(-120),
                AvailableTo = null,
                PreparationPost = "Magasin Central",
                ProductionSite = "Selestat"
            },
            new ArticleDto
            {
                Id = 5,
                Reference = "330055",
                Designation = "FILM ETIRABLE",
                Unit = "Rouleau",
                AvailableFrom = today.AddDays(-15),
                AvailableTo = today.AddDays(15),
                PreparationPost = "Magasin Emballage",
                ProductionSite = "Liepvre"
            },
            new ArticleDto
            {
                Id = 6,
                Reference = "440021",
                Designation = "CABLE USB-A",
                Unit = "Piece",
                AvailableFrom = today.AddDays(-365),
                AvailableTo = null,
                PreparationPost = "Magasin IT",
                ProductionSite = "Selestat"
            },
            new ArticleDto
            {
                Id = 7,
                Reference = "550078",
                Designation = "BOULON M8",
                Unit = "Piece",
                AvailableFrom = today.AddDays(-20),
                AvailableTo = today.AddDays(90),
                PreparationPost = "Magasin Maintenance",
                ProductionSite = "Liepvre"
            },
            new ArticleDto
            {
                Id = 8,
                Reference = "610030",
                Designation = "COLLE POLYURETHANE",
                Unit = "Cartouche",
                AvailableFrom = today.AddDays(5),
                AvailableTo = today.AddDays(120),
                PreparationPost = "Magasin Atelier",
                ProductionSite = "Bergheim"
            }
        };
    }

    public IReadOnlyList<ArticleDto> GetArticles()
    {
        return _articles;
    }
}
