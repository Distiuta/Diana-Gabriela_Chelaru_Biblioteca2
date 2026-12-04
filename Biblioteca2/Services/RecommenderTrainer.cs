using Biblioteca2.Data;
using Biblioteca2.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using Microsoft.ML.Trainers;

namespace Biblioteca2.Services;

public class RecommenderTrainer(LibraryContext db, IWebHostEnvironment env)
{
    public async Task<(double Rmse, int Count)> TrainAsync()
    {
        var dataList = await db.Rating.AsNoTracking()
            .Select(r => new BookRating
            {
                UserId = r.ReaderId,
                BookId = r.BookID,
                Label = r.Stars
            })
            .ToListAsync();

        var ml = new MLContext(seed: 42);
        var data = ml.Data.LoadFromEnumerable(dataList);
        var split = ml.Data.TrainTestSplit(data, testFraction: 0.2);

        var pipeline = ml.Transforms.Conversion
            .MapValueToKey("UserIdEncoded", nameof(BookRating.UserId))
            .Append(ml.Transforms.Conversion
                .MapValueToKey("BookIdEncoded", nameof(BookRating.BookId)))
            .Append(ml.Recommendation().Trainers.MatrixFactorization(
                new MatrixFactorizationTrainer.Options
                {
                    MatrixColumnIndexColumnName = "UserIdEncoded",
                    MatrixRowIndexColumnName = "BookIdEncoded",
                    LabelColumnName = nameof(BookRating.Label),
                    NumberOfIterations = 20,
                    ApproximationRank = 100
                }));

        var model = pipeline.Fit(split.TrainSet);
        var predictions = model.Transform(split.TestSet);
        var metrics = ml.Regression.Evaluate(predictions);

        var modelDir = Path.Combine(env.ContentRootPath, "MLModels");
        Directory.CreateDirectory(modelDir);
        var modelPath = Path.Combine(modelDir, "BookRecommender.zip");
        ml.Model.Save(model, data.Schema, modelPath);

        return (metrics.RootMeanSquaredError, dataList.Count);
    }
}