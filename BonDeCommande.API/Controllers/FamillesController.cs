using BonDeCommande.API.Context;
using BonDeCommande.API.Models;
using BonDeCommande.Shared.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BonDeCommande.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class FamillesController : ControllerBase
    {
        private readonly MESDbContext _context;

        public FamillesController(MESDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<FamilleDto>>> GetFamilles()
        {
            return await _context.Familles
                .Select(f => new FamilleDto { Id = f.Id, Nom = f.Nom })
                .OrderBy(f => f.Nom)
                .ToListAsync();
        }

        [HttpPost]
        public async Task<ActionResult<FamilleDto>> PostFamille(FamilleDto familleDto)
        {
            if (await _context.Familles.AnyAsync(f => f.Nom == familleDto.Nom))
            {
                return BadRequest("Une famille avec ce nom existe déjà.");
            }

            var famille = new Familles
            {
                Nom = familleDto.Nom,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Familles.Add(famille);
            await _context.SaveChangesAsync();

            familleDto.Id = famille.Id;
            return CreatedAtAction("GetFamilles", new { id = famille.Id }, familleDto);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutFamille(int id, FamilleDto familleDto)
        {
            if (id != familleDto.Id) return BadRequest();

            var famille = await _context.Familles.FindAsync(id);
            if (famille == null) return NotFound();

            famille.Nom = familleDto.Nom;
            famille.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteFamille(int id)
        {
            var famille = await _context.Familles.FindAsync(id);
            if (famille == null) return NotFound();

            if (await _context.Articles.AnyAsync(a => a.FamilleId == id))
            {
                return BadRequest("Impossible de supprimer une famille liée à des articles.");
            }

            _context.Familles.Remove(famille);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
