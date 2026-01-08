using Microsoft.ML.Data;

namespace Biris_Tudor_Lab4.Controllers
{
    public class ModelInputMovie
    {
        [ColumnName("userId")]
        public float UserId { get; set; }

        [ColumnName("movieId")]
        public float MovieId { get; set; }
    }
}