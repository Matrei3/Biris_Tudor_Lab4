using Biris_Tudor_Lab4.Data;
using Biris_Tudor_Lab4.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Biris_Tudor_Lab4.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PredictionApiController : ControllerBase
    {
        private readonly AppDbContext _context;

        public PredictionApiController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<PredictionHistory>>> GetAll()
        {
            var predictions = await _context.PredictionHistories.ToListAsync();
            return Ok(predictions);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var prediction = await _context.PredictionHistories.FindAsync(id);
            if (prediction == null)
            {
                return NotFound();
            }

            _context.PredictionHistories.Remove(prediction);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
