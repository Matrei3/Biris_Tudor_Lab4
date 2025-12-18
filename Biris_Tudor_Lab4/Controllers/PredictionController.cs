using Biris_Tudor_Lab4.Models;
using Biris_Tudor_Lab4.Data; // Add this using
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using static Biris_Tudor_Lab4.PricePredictionModel;

namespace Biris_Tudor_Lab4.Controllers
{
    public class PredictionController : Controller
    {
        private readonly AppDbContext _context; // Add this field

        public PredictionController(AppDbContext context) // Add this constructor
        {
            _context = context;
        }
        [HttpGet]
        public IActionResult Price()
        {
            return View(new ModelInput());
        }
        [HttpGet]
        public async Task<IActionResult> History()
        {
            var history = await _context.PredictionHistories
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();
            return View(history);
        }

        [HttpPost]
        public async Task<IActionResult> Price(ModelInput input) // Make this async
        {
            // Load the model
            MLContext mlContext = new MLContext();
            ITransformer mlModel = mlContext.Model.Load(@"PricePredictionModel.mlnet", out var modelInputSchema);
            var predEngine = mlContext.Model.CreatePredictionEngine<ModelInput, ModelOutput>(mlModel);
            ModelOutput result = predEngine.Predict(input);
            ViewBag.Price = result.Score;
            var history = new PredictionHistory
            {
                PassengerCount = input.Passenger_count,
                TripTimeInSecs = input.Trip_time_in_secs,
                TripDistance = input.Trip_distance,
                PaymentType = input.Payment_type,
                PredictedPrice = result.Score,
                CreatedAt = DateTime.Now
            };
            _context.PredictionHistories.Add(history);
            await _context.SaveChangesAsync();
            return View(input);
        }
    }
}
