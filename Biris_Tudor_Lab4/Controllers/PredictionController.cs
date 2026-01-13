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
        public async Task<IActionResult> Dashboard(DateTime? fromDate, DateTime? toDate)
        {
            var query = _context.PredictionHistories.AsQueryable();
            if (fromDate.HasValue)
                query = query.Where(p => p.CreatedAt.Date >= fromDate.Value.Date);
            if (toDate.HasValue)
                query = query.Where(p => p.CreatedAt.Date <= toDate.Value.Date);
            // 1. Numărul total de predicții
            var totalPredictions = await query.CountAsync();
            // 2. Preț mediu per tip de plată + număr de predicții per tip
            var paymentTypeStats = await query
            .GroupBy(p => p.PaymentType)
            .Select(g => new PaymentTypeStat
            {
                PaymentType = g.Key,
                AveragePrice = g.Average(x => x.PredictedPrice),
                Count = g.Count()
            })
            .ToListAsync();
            // 3. Distribuția prețurilor pe intervale (buckets)
            // Definim intervalele: 0-10, 10-20, 20-30, 30-50, >50 (exemplu)
            var allPredictions = await query
            .Select(p => p.PredictedPrice)
            .ToListAsync();
            var buckets = new List<PriceBucketStat>
 {
 new PriceBucketStat { Label = "0 - 10" },
 new PriceBucketStat { Label = "10 - 20" },
 new PriceBucketStat { Label = "20 - 30" },
 new PriceBucketStat { Label = "30 - 50" },
 new PriceBucketStat { Label = "> 50" }
 };
            foreach (var price in allPredictions)
            {
                if (price < 10)
                    buckets[0].Count++;
                else if (price < 20)
                    buckets[1].Count++;
                else if (price < 30)
                    buckets[2].Count++;
                else if (price < 50)
                    buckets[3].Count++;
                else
                    buckets[4].Count++;
            }
            // 4. Construim ViewModel-ul
            var vm = new DashboardViewModel
            {
                TotalPredictions = totalPredictions,
                PaymentTypeStats = paymentTypeStats,
                PriceBuckets = buckets
            };
            return View(vm);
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
