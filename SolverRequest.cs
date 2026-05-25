namespace DifferentialEquationsWpf;

public sealed class SolverRequest
{
    public NumericalMethod Method { get; init; }

    public string FunctionText { get; init; } = string.Empty;

    public double X0 { get; init; }

    public double Y0 { get; init; }

    public double H { get; init; }

    public int Steps { get; init; }

    public int MaxIterations { get; init; } = 20;

    public double Tolerance { get; init; } = 1e-6;

    public int AdamsBashforthOrder { get; init; } = 4;

    public int AdamsMoultonOrder { get; init; } = 4;
}
