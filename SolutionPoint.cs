namespace DifferentialEquationsWpf;

public sealed class SolutionPoint
{
    public int Index { get; init; }

    public double X { get; init; }

    public double Y { get; init; }

    public double Derivative { get; init; }

    public string Note { get; init; } = string.Empty;
}
