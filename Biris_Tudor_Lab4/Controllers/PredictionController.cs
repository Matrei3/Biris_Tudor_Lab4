using Biris_Tudor_Lab4.Data; // Add this using
using Biris_Tudor_Lab4.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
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
        public async Task<IActionResult> History(
            string? paymentType,
            float? minPrice,
            float? maxPrice,
            string? sortOrder,
            DateTime? startDate,
            DateTime? endDate)
        {
            var query = _context.PredictionHistories.AsQueryable();

            if (!string.IsNullOrEmpty(paymentType))
                query = query.Where(p => p.PaymentType == paymentType);

            if (minPrice.HasValue)
                query = query.Where(p => p.PredictedPrice >= minPrice.Value);

            if (maxPrice.HasValue)
                query = query.Where(p => p.PredictedPrice <= maxPrice.Value);

            if (startDate.HasValue)
                query = query.Where(p => p.CreatedAt >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(p => p.CreatedAt <= endDate.Value);

            query = sortOrder switch
            {
                "price_asc" => query.OrderBy(p => p.PredictedPrice),
                "price_desc" => query.OrderByDescending(p => p.PredictedPrice),
                "date_asc" => query.OrderBy(p => p.CreatedAt),
                "date_desc" => query.OrderByDescending(p => p.CreatedAt),
                _ => query.OrderByDescending(p => p.CreatedAt)
            };

            ViewBag.CurrentPaymentType = paymentType;
            ViewBag.CurrentMinPrice = minPrice;
            ViewBag.CurrentMaxPrice = maxPrice;
            ViewBag.CurrentSortOrder = sortOrder;
            ViewBag.CurrentStartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.CurrentEndDate = endDate?.ToString("yyyy-MM-dd");

            var result = await query.ToListAsync();
            return View(result);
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

        [HttpGet]
        public IActionResult Recommend()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Recommend(float userId, float movieId)
        {
            // Încarcă modelul ML.NET
            MLContext mlContext = new MLContext();
            ITransformer mlModel = mlContext.Model.Load(@"MovieRecommenderModel.mlnet", out var modelInputSchema);
            var predEngine = mlContext.Model.CreatePredictionEngine<ModelInputMovie, ModelOutput>(mlModel);

            // Creează inputul pentru model
            var input = new ModelInputMovie
            {
                UserId = userId,
                MovieId = movieId
            };

            // Obține scorul
            ModelOutput result = predEngine.Predict(input);

            ViewBag.Score = result.Score;
            ViewBag.Recommendation = result.Score > 3.5f ? "Recomandat" : "Nu este recomandat";

            return View();
        }
    }
}
