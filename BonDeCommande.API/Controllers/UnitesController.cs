using BonDeCommande.API.Context;
using BonDeCommande.API.Models;
using BonDeCommande.Shared.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BonDeCommande.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UnitesController : ControllerBase
    {
        private readonly MESDbContext _context;

        public UnitesController(MESDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<UnitesDto>>> GetUnites()
        {
            return await _context.Unites
                .Select(u => new UnitesDto { Id = u.Id, Nom_unites = u.Nom_unites })
                .OrderBy(u => u.Nom_unites)
                .ToListAsync();
        }

        [HttpPost]
        public async Task<ActionResult<UnitesDto>> PostUnites(UnitesDto UnitesDto)
        {
            if (await _context.Unites.AnyAsync(u => u.Nom_unites == UnitesDto.Nom_unites))
            {
                return BadRequest("Une unites avec ce nom existe déjà.");
            }

            var unites = new Unites
            {
                Nom_unites = UnitesDto.Nom_unites,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Unites.Add(unites);
            await _context.SaveChangesAsync();

            UnitesDto.Id = unites.Id;
            return CreatedAtAction("GetUnites", new { id = unites.Id }, UnitesDto);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutUnites(int id, UnitesDto UnitesDto)
        {
            if (id != UnitesDto.Id) return BadRequest();

            var unites
                = await _context.Unites.FindAsync(id);
            if (unites == null) return NotFound();

            unites.Nom_unites = UnitesDto.Nom_unites;
            unites.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUnites(int id)
        {
            var unites = await _context.Unites.FindAsync(id);
            if (unites == null) return NotFound();

            if (await _context.Articles.AnyAsync(a => a.UniteId == id))
            {
                return BadRequest("Impossible de supprimer l'unité liée à des articles.");
            }

            _context.Unites.Remove(unites);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
