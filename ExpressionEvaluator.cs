using System.Globalization;
using NCalc;

namespace DifferentialEquationsWpf;

public sealed class ExpressionEvaluator
{
    private readonly string _expressionText;

    // Проверяет, что пользователь ввел функцию, и сохраняет ее без дополнительной обработки.
    public ExpressionEvaluator(string expressionText)
    {
        if (string.IsNullOrWhiteSpace(expressionText))
        {
            throw new InvalidOperationException("Введите функцию f(x, y).");
        }

        _expressionText = expressionText.Trim();
    }

    // Вычисляет значение введенной функции через библиотеку NCalc.
    public double Calculate(double x, double y)
    {
        var expression = new Expression(_expressionText, EvaluateOptions.IgnoreCase);
        expression.Parameters["x"] = x;
        expression.Parameters["y"] = y;
        expression.Parameters["pi"] = Math.PI;
        expression.Parameters["e"] = Math.E;

        try
        {
            var rawResult = expression.Evaluate();
            var result = Convert.ToDouble(rawResult, CultureInfo.InvariantCulture);

            if (double.IsNaN(result) || double.IsInfinity(result))
            {
                throw new InvalidOperationException("Значение функции стало бесконечным или неопределенным.");
            }

            return result;
        }
        catch (Exception exception) when (exception is not InvalidOperationException)
        {
            throw new InvalidOperationException($"Не удалось вычислить f(x, y): {exception.Message}");
        }
    }
}
