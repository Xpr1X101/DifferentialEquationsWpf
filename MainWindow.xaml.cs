using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace DifferentialEquationsWpf;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<SolutionPoint> _points = [];

    public MainWindow()
    {
        InitializeComponent();
        ResultsGrid.ItemsSource = _points;
        UpdateMethodFields();
    }

    private void CalculateButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var request = ReadRequest();
            var points = DifferentialEquationSolver.Solve(request);

            _points.Clear();
            foreach (var point in points)
            {
                _points.Add(point);
            }

            DrawPlot();
            var last = points[^1];
            StatusTextBlock.Text = $"Готово: x = {FormatNumber(last.X)}, y = {FormatNumber(last.Y)}";
        }
        catch (Exception exception)
        {
            StatusTextBlock.Text = exception.Message;
            MessageBox.Show(exception.Message, "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        _points.Clear();
        PlotCanvas.Children.Clear();
        StatusTextBlock.Text = "Готово";
    }

    private void MethodComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IsLoaded)
        {
            UpdateMethodFields();
        }
    }

    private void PlotCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        DrawPlot();
    }

    private SolverRequest ReadRequest()
    {
        var method = ReadSelectedMethod();
        var maxIterations = 20;
        var tolerance = 1e-6;

        if (method == NumericalMethod.IterativeEuler)
        {
            maxIterations = ReadInt(IterativeIterationsTextBox, "максимум итераций");
            tolerance = ReadDouble(IterativeToleranceTextBox, "точность");
        }
        else if (method == NumericalMethod.AdamsMoulton)
        {
            maxIterations = ReadInt(AdamsMoultonIterationsTextBox, "максимум итераций");
            tolerance = ReadDouble(AdamsMoultonToleranceTextBox, "точность");
        }

        return new SolverRequest
        {
            Method = method,
            FunctionText = FunctionTextBox.Text,
            X0 = ReadDouble(X0TextBox, "x0"),
            Y0 = ReadDouble(Y0TextBox, "y0"),
            H = ReadDouble(StepTextBox, "шаг h"),
            Steps = ReadInt(StepsTextBox, "количество шагов"),
            MaxIterations = maxIterations,
            Tolerance = tolerance,
            AdamsBashforthOrder = ReadComboBoxInt(AdamsBashforthOrderComboBox, 4),
            AdamsMoultonOrder = ReadComboBoxInt(AdamsMoultonOrderComboBox, 4)
        };
    }

    private NumericalMethod ReadSelectedMethod()
    {
        if (MethodComboBox.SelectedItem is ComboBoxItem item &&
            item.Tag is string tag &&
            Enum.TryParse(tag, out NumericalMethod method))
        {
            return method;
        }

        return NumericalMethod.ExplicitEuler;
    }

    private void UpdateMethodFields()
    {
        var method = ReadSelectedMethod();

        NoExtraFieldsPanel.Visibility = Visibility.Collapsed;
        IterativeEulerPanel.Visibility = Visibility.Collapsed;
        AdamsBashforthPanel.Visibility = Visibility.Collapsed;
        AdamsMoultonPanel.Visibility = Visibility.Collapsed;

        switch (method)
        {
            case NumericalMethod.IterativeEuler:
                IterativeEulerPanel.Visibility = Visibility.Visible;
                break;
            case NumericalMethod.AdamsBashforth:
                AdamsBashforthPanel.Visibility = Visibility.Visible;
                break;
            case NumericalMethod.AdamsMoulton:
                AdamsMoultonPanel.Visibility = Visibility.Visible;
                break;
            default:
                NoExtraFieldsPanel.Visibility = Visibility.Visible;
                break;
        }
    }

    private static double ReadDouble(TextBox textBox, string fieldName)
    {
        var text = textBox.Text.Trim();
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out var value) ||
            double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value))
        {
            return value;
        }

        throw new InvalidOperationException($"Поле \"{fieldName}\" должно быть числом.");
    }

    private static int ReadInt(TextBox textBox, string fieldName)
    {
        if (int.TryParse(textBox.Text.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out var value))
        {
            return value;
        }

        throw new InvalidOperationException($"Поле \"{fieldName}\" должно быть целым числом.");
    }

    private static int ReadComboBoxInt(ComboBox comboBox, int fallback)
    {
        if (comboBox.SelectedItem is ComboBoxItem item &&
            item.Tag is string tag &&
            int.TryParse(tag, out var value))
        {
            return value;
        }

        return fallback;
    }

    private void DrawPlot()
    {
        PlotCanvas.Children.Clear();

        if (_points.Count == 0 || PlotCanvas.ActualWidth <= 20 || PlotCanvas.ActualHeight <= 20)
        {
            return;
        }

        const double padding = 32;
        var width = PlotCanvas.ActualWidth;
        var height = PlotCanvas.ActualHeight;
        var plotWidth = Math.Max(1, width - padding * 2);
        var plotHeight = Math.Max(1, height - padding * 2);

        var minX = _points.Min(point => point.X);
        var maxX = _points.Max(point => point.X);
        var minY = _points.Min(point => point.Y);
        var maxY = _points.Max(point => point.Y);

        if (Math.Abs(maxX - minX) < 1e-12)
        {
            maxX += 1;
            minX -= 1;
        }

        if (Math.Abs(maxY - minY) < 1e-12)
        {
            maxY += 1;
            minY -= 1;
        }

        DrawAxis(padding, width, height, minX, maxX, minY, maxY);

        var line = new Polyline
        {
            Stroke = new SolidColorBrush(Color.FromRgb(37, 99, 235)),
            StrokeThickness = 2.4
        };

        foreach (var point in _points)
        {
            var x = padding + (point.X - minX) / (maxX - minX) * plotWidth;
            var y = height - padding - (point.Y - minY) / (maxY - minY) * plotHeight;
            line.Points.Add(new Point(x, y));
        }

        PlotCanvas.Children.Add(line);

        foreach (var point in line.Points)
        {
            var marker = new Ellipse
            {
                Width = 5,
                Height = 5,
                Fill = new SolidColorBrush(Color.FromRgb(37, 99, 235))
            };
            Canvas.SetLeft(marker, point.X - 2.5);
            Canvas.SetTop(marker, point.Y - 2.5);
            PlotCanvas.Children.Add(marker);
        }
    }

    private void DrawAxis(double padding, double width, double height, double minX, double maxX, double minY, double maxY)
    {
        var axisBrush = new SolidColorBrush(Color.FromRgb(148, 163, 184));
        var textBrush = new SolidColorBrush(Color.FromRgb(71, 85, 105));

        var xAxisY = height - padding;
        var yAxisX = padding;

        if (minY < 0 && maxY > 0)
        {
            xAxisY = height - padding - (0 - minY) / (maxY - minY) * (height - padding * 2);
        }

        if (minX < 0 && maxX > 0)
        {
            yAxisX = padding + (0 - minX) / (maxX - minX) * (width - padding * 2);
        }

        PlotCanvas.Children.Add(new Line
        {
            X1 = padding,
            X2 = width - padding,
            Y1 = xAxisY,
            Y2 = xAxisY,
            Stroke = axisBrush,
            StrokeThickness = 1
        });

        PlotCanvas.Children.Add(new Line
        {
            X1 = yAxisX,
            X2 = yAxisX,
            Y1 = padding,
            Y2 = height - padding,
            Stroke = axisBrush,
            StrokeThickness = 1
        });

        AddPlotLabel($"x: {FormatNumber(minX)} ... {FormatNumber(maxX)}", padding, height - 22, textBrush);
        AddPlotLabel($"y: {FormatNumber(minY)} ... {FormatNumber(maxY)}", padding, 8, textBrush);
    }

    private void AddPlotLabel(string text, double left, double top, Brush brush)
    {
        var label = new TextBlock
        {
            Text = text,
            Foreground = brush,
            FontSize = 12
        };
        Canvas.SetLeft(label, left);
        Canvas.SetTop(label, top);
        PlotCanvas.Children.Add(label);
    }

    private static string FormatNumber(double value)
    {
        return value.ToString("0.######", CultureInfo.CurrentCulture);
    }
}
