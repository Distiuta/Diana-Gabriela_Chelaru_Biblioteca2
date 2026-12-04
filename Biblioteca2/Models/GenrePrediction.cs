using Microsoft.ML.Data;

namespace Biblioteca2.Models;

public class GenrePrediction
{
    [ColumnName("PredictedLabel")]
    public string Genre { get; set; } = "";

    public float[] Score { get; set; } = [];
}