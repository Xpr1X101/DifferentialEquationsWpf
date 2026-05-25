namespace DifferentialEquationsWpf;

public static class DifferentialEquationSolver
{
    // Массив коэффициентов Адамса-Башфорта.
    // Каждая внутренняя строка соответствует своему порядку метода:
    // 1-я строка - порядок 1, 2-я строка - порядок 2 и так далее до 5-го порядка.
    // Эти коэффициенты умножаются на предыдущие значения производной f(x, y).
    private static readonly double[][] AdamsBashforthCoefficients =
    [
        [1],
        [3.0 / 2, -1.0 / 2],
        [23.0 / 12, -16.0 / 12, 5.0 / 12],
        [55.0 / 24, -59.0 / 24, 37.0 / 24, -9.0 / 24],
        [1901.0 / 720, -2774.0 / 720, 2616.0 / 720, -1274.0 / 720, 251.0 / 720]
    ];

    // Массив коэффициентов Адамса-Мультона.
    // Здесь тоже каждая внутренняя строка соответствует порядку метода от 1 до 5.
    // Первый коэффициент относится к новой точке f(x(i+1), y(i+1)),
    // остальные коэффициенты относятся к уже найденным предыдущим точкам.
    private static readonly double[][] AdamsMoultonCoefficients =
    [
        [1],
        [1.0 / 2, 1.0 / 2],
        [5.0 / 12, 2.0 / 3, -1.0 / 12],
        [3.0 / 8, 19.0 / 24, -5.0 / 24, 1.0 / 24],
        [251.0 / 720, 646.0 / 720, -264.0 / 720, 106.0 / 720, -19.0 / 720]
    ];

    // Возвращает IReadOnlyList, то есть список только для чтения.
    // Снаружи программа может показать точки в таблице и на графике, но не должна менять их в решателе.
    public static IReadOnlyList<SolutionPoint> Solve(SolverRequest request)
    {
        ValidateRequest(request);
        var evaluator = new ExpressionEvaluator(request.FunctionText);

        return request.Method switch
        {
            NumericalMethod.ExplicitEuler => SolveOneStepMethod(request, evaluator, ExplicitEulerStep, "Эйлер"),
            NumericalMethod.RecalculatedEuler => SolveOneStepMethod(request, evaluator, RecalculatedEulerStep, "Пересчет"),
            NumericalMethod.IterativeEuler => SolveOneStepMethod(request, evaluator, IterativeEulerStep, "Итерации"),
            NumericalMethod.ImprovedEuler => SolveOneStepMethod(request, evaluator, ImprovedEulerStep, "Улучшенный Эйлер"),
            NumericalMethod.RungeKutta3 => SolveOneStepMethod(request, evaluator, RungeKutta3Step, "РК3"),
            NumericalMethod.RungeKutta4 => SolveOneStepMethod(request, evaluator, RungeKutta4Step, "РК4"),
            NumericalMethod.AdamsBashforth => SolveAdamsBashforth(request, evaluator),
            NumericalMethod.AdamsMoulton => SolveAdamsMoulton(request, evaluator),
            _ => throw new InvalidOperationException("Выбран неизвестный метод.")
        };
    }

    // Возвращает список точек для одношаговых методов.
    // IReadOnlyList используется как результат, потому что после расчета список уже не нужно изменять снаружи.
    private static IReadOnlyList<SolutionPoint> SolveOneStepMethod(
        SolverRequest request,
        ExpressionEvaluator evaluator,
        Func<SolverRequest, ExpressionEvaluator, double, double, double> step,
        string note)
    {
        // points - основной список рассчитанных точек решения.
        // В него последовательно добавляются начальная точка и все точки y1, y2, ..., yn.
        var points = new List<SolutionPoint>();
        var x = request.X0;
        var y = request.Y0;
        AddPoint(points, evaluator, 0, x, y, "Начальная точка");

        for (var index = 1; index <= request.Steps; index++)
        {
            y = step(request, evaluator, x, y);
            x = request.X0 + index * request.H;
            AddPoint(points, evaluator, index, x, y, note);
        }

        return points;
    }

    // Метод использует только текущую точку (x, y) и значение производной f(x, y).
    // request.H - шаг h, evaluator.Calculate(x, y) - вычисление правой части уравнения y' = f(x, y).
    // Формула: y(i+1) = y(i) + h * f(x(i), y(i)).
    // Возвращает только новое значение y, а новое x считается в SolveOneStepMethod.
    private static double ExplicitEulerStep(SolverRequest request, ExpressionEvaluator evaluator, double x, double y)
    {
        return y + request.H * evaluator.Calculate(x, y);
    }

    // Метод Эйлера с пересчетом.
    // Формула: y(i+1) = y(i) + h * (k1 + k2) / 2,
    // где k1 = f(x(i), y(i)), k2 = f(x(i+1), predictor).
    private static double RecalculatedEulerStep(SolverRequest request, ExpressionEvaluator evaluator, double x, double y)
    {
        // h - шаг интегрирования.
        var h = request.H;

        // k1 - производная в текущей точке.
        var k1 = evaluator.Calculate(x, y);

        // predictor - предварительное значение y(i+1), найденное явным методом Эйлера.
        var predictor = y + h * k1;

        // k2 - производная в конце интервала, но с использованием прогнозного значения y.
        var k2 = evaluator.Calculate(x + h, predictor);

        return y + h * (k1 + k2) / 2;
    }

    // Итерационный метод Эйлера.
    // Сначала строится начальное приближение next через явный метод Эйлера.
    private static double IterativeEulerStep(SolverRequest request, ExpressionEvaluator evaluator, double x, double y)
    {
        // h - шаг интегрирования.
        var h = request.H;

        // k1 - производная в текущей точке (x_i, y_i).
        var k1 = evaluator.Calculate(x, y);

        // next - начальное приближение y(i+1), полученное явным методом Эйлера.
        var next = y + h * k1;

        for (var iteration = 0; iteration < request.MaxIterations; iteration++)
        {
            // corrected - новое уточненное значение y(i+1).
            // Здесь используется среднее между производной в текущей точке и производной в новой точке.
            var corrected = y + h * (k1 + evaluator.Calculate(x + h, next)) / 2;

            // Если изменение стало достаточно маленьким, считаем, что значение сошлось.
            if (Math.Abs(corrected - next) <= request.Tolerance)
            {
                return corrected;
            }

            // Если точность еще не достигнута, используем corrected как новое приближение.
            next = corrected;
        }

        // Если лимит итераций закончился, возвращается последнее найденное приближение.
        return next;
    }

    // Улучшенный метод Эйлера.
    // Формула: y(i+1) = y(i) + h * f(x(i) + h/2, y(i) + h*k1/2).
    private static double ImprovedEulerStep(SolverRequest request, ExpressionEvaluator evaluator, double x, double y)
    {
        // h - шаг интегрирования.
        var h = request.H;

        // k1 - производная в начале интервала.
        var k1 = evaluator.Calculate(x, y);

        return y + h * evaluator.Calculate(x + h / 2, y + h * k1 / 2);
    }

    // Метод Рунге-Кутты третьего порядка.
    // Итоговая формула использует взвешенную сумму: y(i+1) = y(i) + h * (k1 + 4*k2 + k3) / 6.
    private static double RungeKutta3Step(SolverRequest request, ExpressionEvaluator evaluator, double x, double y)
    {
        // h - шаг интегрирования.
        var h = request.H;

        // k1 - производная в начале шага.
        var k1 = evaluator.Calculate(x, y);

        // k2 - производная в середине шага.
        var k2 = evaluator.Calculate(x + h / 2, y + h * k1 / 2);

        // k3 - производная в конце шага с поправкой через k1 и k2.
        var k3 = evaluator.Calculate(x + h, y - h * k1 + 2 * h * k2);

        return y + h * (k1 + 4 * k2 + k3) / 6;
    }

    // Метод Рунге-Кутты четвертого порядка.
    // Итоговая формула: y(i+1) = y(i) + h * (k1 + 2*k2 + 2*k3 + k4) / 6.
    private static double RungeKutta4Step(SolverRequest request, ExpressionEvaluator evaluator, double x, double y)
    {
        // h - шаг интегрирования.
        var h = request.H;

        // k1 - производная в текущей точке.
        var k1 = evaluator.Calculate(x, y);

        // k2 - производная в середине интервала с использованием k1.
        var k2 = evaluator.Calculate(x + h / 2, y + h * k1 / 2);

        // k3 - еще одна производная в середине интервала, но уже с использованием k2.
        var k3 = evaluator.Calculate(x + h / 2, y + h * k2 / 2);

        // k4 - производная в конце интервала с использованием k3.
        var k4 = evaluator.Calculate(x + h, y + h * k3);

        return y + h * (k1 + 2 * k2 + 2 * k3 + k4) / 6;
    }

    // Возвращает список точек, найденных многошаговым методом Адамса-Башфорта.
    // Внутри список изменяется, но наружу отдается как IReadOnlyList.
    private static IReadOnlyList<SolutionPoint> SolveAdamsBashforth(SolverRequest request, ExpressionEvaluator evaluator)
    {
        var order = Math.Clamp(request.AdamsBashforthOrder, 1, 5);
        // points содержит стартовые точки, найденные методом РК4.
        // Потом в этот же список добавляются новые точки, рассчитанные методом Адамса-Башфорта.
        var points = BootstrapWithRungeKutta4(request, evaluator, Math.Min(order - 1, request.Steps));

        for (var index = points.Count; index <= request.Steps; index++)
        {
            var current = points[^1];
            // coefficients - список коэффициентов для выбранного порядка метода.
            // Например, для порядка 3 берутся коэффициенты 23/12, -16/12, 5/12.
            var coefficients = AdamsBashforthCoefficients[order - 1];
            var sum = 0.0;

            for (var coefficientIndex = 0; coefficientIndex < coefficients.Length; coefficientIndex++)
            {
                // Берется нужная предыдущая точка из списка points:
                // при coefficientIndex = 0 берется последняя точка, затем предпоследняя и так далее.
                var point = points[^(coefficientIndex + 1)];
                sum += coefficients[coefficientIndex] * evaluator.Calculate(point.X, point.Y);
            }

            var x = request.X0 + index * request.H;
            var y = current.Y + request.H * sum;
            AddPoint(points, evaluator, index, x, y, $"Адамс-Башфорт {order}");
        }

        return points;
    }

    // Возвращает список точек, найденных многошаговым методом Адамса-Мультона.
    // Список нужен, потому что для каждого нового шага метод использует несколько предыдущих точек.
    private static IReadOnlyList<SolutionPoint> SolveAdamsMoulton(SolverRequest request, ExpressionEvaluator evaluator)
    {
        var order = Math.Clamp(request.AdamsMoultonOrder, 1, 5);
        // points сначала заполняется стартовыми точками РК4.
        // Затем в него добавляются точки, уточненные методом Адамса-Мультона.
        var points = BootstrapWithRungeKutta4(request, evaluator, Math.Min(order - 1, request.Steps));

        for (var index = points.Count; index <= request.Steps; index++)
        {
            var current = points[^1];
            var xNext = request.X0 + index * request.H;
            var predictor = PredictAdamsBashforth(points, request, evaluator, Math.Min(order, points.Count));
            // coefficients - коэффициенты выбранного порядка Адамса-Мультона.
            // Нулевой коэффициент используется для новой точки, остальные - для предыдущих точек.
            var coefficients = AdamsMoultonCoefficients[order - 1];
            var next = predictor;

            for (var iteration = 0; iteration < request.MaxIterations; iteration++)
            {
                var sum = coefficients[0] * evaluator.Calculate(xNext, next);
                for (var coefficientIndex = 1; coefficientIndex < coefficients.Length; coefficientIndex++)
                {
                    // points[^coefficientIndex] читает предыдущие найденные точки:
                    // последнюю, предпоследнюю и далее по мере роста порядка метода.
                    var point = points[^coefficientIndex];
                    sum += coefficients[coefficientIndex] * evaluator.Calculate(point.X, point.Y);
                }

                var corrected = current.Y + request.H * sum;
                if (Math.Abs(corrected - next) <= request.Tolerance)
                {
                    next = corrected;
                    break;
                }

                next = corrected;
            }

            AddPoint(points, evaluator, index, xNext, next, $"Адамс-Мультон {order}");
        }

        return points;
    }

    // Возвращает изменяемый List<SolutionPoint>, потому что после старта методы Адамса
    // продолжают добавлять в него новые точки.
    private static List<SolutionPoint> BootstrapWithRungeKutta4(
        SolverRequest request,
        ExpressionEvaluator evaluator,
        int bootstrapSteps)
    {
        // points - список стартовых точек.
        // Первая точка берется из начальных условий, остальные считаются методом РК4.
        var points = new List<SolutionPoint>();
        var x = request.X0;
        var y = request.Y0;
        AddPoint(points, evaluator, 0, x, y, "Начальная точка");

        for (var index = 1; index <= bootstrapSteps; index++)
        {
            y = RungeKutta4Step(request, evaluator, x, y);
            x = request.X0 + index * request.H;
            AddPoint(points, evaluator, index, x, y, "Старт РК4");
        }

        return points;
    }

    // Использует список уже найденных точек только для чтения.
    // Поэтому параметр имеет тип IReadOnlyList<SolutionPoint>: метод не добавляет и не удаляет точки.
    private static double PredictAdamsBashforth(
        IReadOnlyList<SolutionPoint> points,
        SolverRequest request,
        ExpressionEvaluator evaluator,
        int order)
    {
        // coefficients - коэффициенты Адамса-Башфорта для прогноза новой точки.
        var coefficients = AdamsBashforthCoefficients[order - 1];
        var sum = 0.0;

        for (var coefficientIndex = 0; coefficientIndex < coefficients.Length; coefficientIndex++)
        {
            // Из списка points берутся последние найденные точки, которые участвуют в многошаговой формуле.
            var point = points[^(coefficientIndex + 1)];
            sum += coefficients[coefficientIndex] * evaluator.Calculate(point.X, point.Y);
        }

        return points[^1].Y + request.H * sum;
    }

    // Добавляет новую точку в коллекцию points.
    // Тип ICollection выбран потому, что методу достаточно уметь добавлять элемент,
    // а конкретная коллекция может быть List<SolutionPoint> или другой подходящий тип.
    private static void AddPoint(
        ICollection<SolutionPoint> points,
        ExpressionEvaluator evaluator,
        int index,
        double x,
        double y,
        string note)
    {
        points.Add(new SolutionPoint
        {
            Index = index,
            X = x,
            Y = y,
            Derivative = evaluator.Calculate(x, y),
            Note = note
        });
    }

    private static void ValidateRequest(SolverRequest request)
    {
        if (Math.Abs(request.H) < 1e-14)
        {
            throw new InvalidOperationException("Шаг h не должен быть равен нулю.");
        }

        if (request.Steps < 1)
        {
            throw new InvalidOperationException("Количество шагов должно быть положительным.");
        }

        if (request.MaxIterations < 1)
        {
            throw new InvalidOperationException("Максимум итераций должен быть положительным.");
        }

        if (request.Tolerance <= 0)
        {
            throw new InvalidOperationException("Точность должна быть положительной.");
        }
    }
}
