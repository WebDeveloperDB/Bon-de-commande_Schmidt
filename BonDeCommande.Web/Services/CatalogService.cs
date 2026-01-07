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
                Id = Guid.NewGuid(),
                Reference = "103971",
                Designation = "BOMBE LAQUE BLANC PO A0",
                Unit = "Piece",
                AvailableFrom = today.AddDays(-30),
                AvailableTo = today.AddDays(60),
                PreparationPost = "Magasin Bergheim"
            },
            new ArticleDto
            {
                Id = Guid.NewGuid(),
                Reference = "1139249",
                Designation = "BOMBE LAQUE CANEO PO MAT",
                Unit = "Piece",
                AvailableFrom = today.AddDays(-10),
                AvailableTo = today.AddDays(5),
                PreparationPost = "Magasin Bergheim"
            },
            new ArticleDto
            {
                Id = Guid.NewGuid(),
                Reference = "120045",
                Designation = "GANTS NITRILE T9",
                Unit = "Boite",
                AvailableFrom = today.AddDays(-90),
                AvailableTo = today.AddDays(-1),
                PreparationPost = "Magasin Central"
            },
            new ArticleDto
            {
                Id = Guid.NewGuid(),
                Reference = "200112",
                Designation = "LUBRIFIANT INDUSTRIEL",
                Unit = "Litre",
                AvailableFrom = today.AddDays(-120),
                AvailableTo = null,
                PreparationPost = "Magasin Central"
            },
            new ArticleDto
            {
                Id = Guid.NewGuid(),
                Reference = "330055",
                Designation = "FILM ETIRABLE",
                Unit = "Rouleau",
                AvailableFrom = today.AddDays(-15),
                AvailableTo = today.AddDays(15),
                PreparationPost = "Magasin Emballage"
            },
            new ArticleDto
            {
                Id = Guid.NewGuid(),
                Reference = "440021",
                Designation = "CABLE USB-A",
                Unit = "Piece",
                AvailableFrom = today.AddDays(-365),
                AvailableTo = null,
                PreparationPost = "Magasin IT"
            },
            new ArticleDto
            {
                Id = Guid.NewGuid(),
                Reference = "550078",
                Designation = "BOULON M8",
                Unit = "Piece",
                AvailableFrom = today.AddDays(-20),
                AvailableTo = today.AddDays(90),
                PreparationPost = "Magasin Maintenance"
            },
            new ArticleDto
            {
                Id = Guid.NewGuid(),
                Reference = "610030",
                Designation = "COLLE POLYURETHANE",
                Unit = "Cartouche",
                AvailableFrom = today.AddDays(5),
                AvailableTo = today.AddDays(120),
                PreparationPost = "Magasin Atelier"
            }
        };
    }

    public IReadOnlyList<ArticleDto> GetArticles()
    {
        return _articles;
    }
}
