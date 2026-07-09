using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Windows.UI;

namespace DevEnvironment1.DeveloperScripts;

public sealed partial class LineGraph : UserControl
{
    private HashSet<Color> _usedColors = new HashSet<Color>();
    private Random _random = new Random();
    private const int LabelRotationThreshold = 10;

    private string _graphTitle = "Graph Title";
    public string GraphTitle
    {
        get => _graphTitle;
        set
        {
            _graphTitle = value;

            // ✅ Update UI immediately when title changes
            if (TitleTextBlock != null)
                TitleTextBlock.Text = _graphTitle;
        }
    }

    public LineGraph()
    {
        this.InitializeComponent();

        //// Set larger default canvas size to handle many labels better
        //GraphCanvas.Width = 800;
        //GraphCanvas.Height = 450;
        TitleTextBlock.Text = GraphTitle;
        this.Loaded += (s, e) => Debug.WriteLine("Graph control loaded");
    }

    // -----------------------------
    // ✅ SINGLE LINE (Dictionary)
    // -----------------------------
    public void DrawGraph(Dictionary<string, double> kvp, string legendName = "Series 1")
    {
        try
        {
            Debug.WriteLine($"Attempting to draw series: {legendName}");
            var validationErrors = ValidateData(new[] { (kvp?.Values.Select(v => (float)v).ToList(), legendName) });
            if (validationErrors.Count > 0)
            {
                Debug.WriteLine("VALIDATION ERRORS:");
                foreach (var error in validationErrors) Debug.WriteLine(error);
                return;
            }

            DrawGraphInternal(new Dictionary<string, Dictionary<string, double>>
            {
                { legendName, kvp }
            });
            Debug.WriteLine("Graph drawn successfully");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"CRITICAL ERROR: {ex.Message}\n{ex.StackTrace}");
        }
    }

    // -----------------------------
    // ✅ SINGLE LINE (Array)
    // -----------------------------
    public void DrawGraph(string[] labels, double[] values, string legendName = "Series 1")
    {
        try
        {
            if (labels.Length != values.Length)
                throw new ArgumentException("Labels and values must have the same length");

            Debug.WriteLine($"Attempting to draw series: {legendName}");
            var validationErrors = ValidateData(new[] { (values.Select(v => (float)v).ToList(), legendName) });
            if (validationErrors.Count > 0)
            {
                Debug.WriteLine("VALIDATION ERRORS:");
                foreach (var error in validationErrors) Debug.WriteLine(error);
                return;
            }

            var dict = labels.Zip(values, (k, v) => new { k, v })
                             .ToDictionary(x => x.k, x => x.v);

            DrawGraphInternal(new Dictionary<string, Dictionary<string, double>>
            {
                { legendName, dict }
            });
            Debug.WriteLine("Graph drawn successfully");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"CRITICAL ERROR: {ex.Message}\n{ex.StackTrace}");
        }
    }

    // -----------------------------
    // ✅ MULTI LINE (Dictionary)
    // -----------------------------
    public void DrawMultiGraph(Dictionary<string, Dictionary<string, double>> seriesData)
    {
        try
        {
            Debug.WriteLine($"Attempting to draw {seriesData?.Count ?? 0} series");
            var validationSeries = seriesData.Select(kvp =>
                (kvp.Value.Values.Select(v => (float)v).ToList(), kvp.Key)).ToArray();

            var validationErrors = ValidateData(validationSeries);
            if (validationErrors.Count > 0)
            {
                Debug.WriteLine("VALIDATION ERRORS:");
                foreach (var error in validationErrors) Debug.WriteLine(error);
                return;
            }

            DrawGraphInternal(seriesData);
            Debug.WriteLine("Graph drawn successfully");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"CRITICAL ERROR: {ex.Message}\n{ex.StackTrace}");
        }
    }

    // -----------------------------
    // ✅ MULTI LINE (Array)
    // -----------------------------
    public void DrawMultiGraph(Dictionary<string, (string[] labels, double[] values)> seriesData)
    {
        try
        {
            Debug.WriteLine($"Attempting to draw {seriesData?.Count ?? 0} series");

            var converted = new Dictionary<string, Dictionary<string, double>>();
            var validationSeries = new List<(List<float> data, string legendName)>();

            foreach (var series in seriesData)
            {
                string legend = series.Key;
                string[] labels = series.Value.labels;
                double[] values = series.Value.values;

                if (labels.Length != values.Length)
                    throw new ArgumentException($"Series '{legend}' has mismatched labels/values length");

                converted[legend] = labels.Zip(values, (k, v) => new { k, v })
                                          .ToDictionary(x => x.k, x => x.v);

                validationSeries.Add((values.Select(v => (float)v).ToList(), legend));
            }

            var validationErrors = ValidateData(validationSeries.ToArray());
            if (validationErrors.Count > 0)
            {
                Debug.WriteLine("VALIDATION ERRORS:");
                foreach (var error in validationErrors) Debug.WriteLine(error);
                return;
            }

            DrawGraphInternal(converted);
            Debug.WriteLine("Graph drawn successfully");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"CRITICAL ERROR: {ex.Message}\n{ex.StackTrace}");
        }
    }

    // -----------------------------
    // ✅ Validation (from old code)
    // -----------------------------
    private List<string> ValidateData((List<float> data, string legendName)[] series)
    {
        var errors = new List<string>();

        if (series == null || series.Length == 0)
        {
            errors.Add("No data provided");
            return errors;
        }

        // Find most common data length
        var lengthCounts = new Dictionary<int, int>();
        foreach (var (data, legend) in series)
        {
            if (data == null)
            {
                errors.Add($"Series '{legend}' is null");
                continue;
            }

            if (data.Count == 0)
            {
                errors.Add($"Series '{legend}' is empty");
                continue;
            }

            if (lengthCounts.ContainsKey(data.Count))
                lengthCounts[data.Count]++;
            else
                lengthCounts[data.Count] = 1;
        }

        if (lengthCounts.Count == 0) return errors;

        // Initialize expectedLength with first key in dictionary
        int expectedLength = lengthCounts.Keys.First();

        // Determine expected length (most common)
        foreach (var kvp in lengthCounts)
        {
            if (kvp.Value > lengthCounts[expectedLength])
                expectedLength = kvp.Key;
        }

        // Validate lengths
        foreach (var (data, legend) in series)
        {
            if (data != null && data.Count > 0 && data.Count != expectedLength)
            {
                errors.Add($"Series '{legend}' has {data.Count} values (expected {expectedLength})");
            }
        }

        return errors;
    }

    // -----------------------------
    // ✅ Core drawing logic
    // -----------------------------
    private void DrawGraphInternal(Dictionary<string, Dictionary<string, double>> seriesData)
    {
        GraphCanvas.Children.Clear();
        LegendPanel.Children.Clear();
        _usedColors.Clear();

        float canvasWidth = (float)GraphCanvas.Width;
        float canvasHeight = (float)GraphCanvas.Height;
        float padding = 40;
        float graphWidth = canvasWidth - 2 * padding;
        float graphHeight = canvasHeight - 2 * padding;

        // Find min and max values
        double minValue = seriesData.Values.SelectMany(v => v.Values).Min();
        double maxValue = seriesData.Values.SelectMany(v => v.Values).Max();

        // Calculate Y-axis range (one 20-step before min and after max)
        double yMin = (Math.Floor(minValue / 20) * 20) - 20;
        double yMax = (Math.Ceiling(maxValue / 20) * 20) + 20;

        // Ensure we have at least some range
        if (yMin == yMax)
        {
            yMin -= 20;
            yMax += 20;
        }

        float yRange = (float)(yMax - yMin);

        // Get the number of labels from the first series
        int labelCount = seriesData.Values.First().Count;
        bool shouldRotateLabels = labelCount > LabelRotationThreshold;

        // Draw grid lines and axes
        DrawGridLines(padding, canvasWidth, canvasHeight, yRange, graphHeight, yMin);
        DrawAxes(padding, canvasWidth, canvasHeight, yRange, graphHeight, yMin);

        int seriesIndex = 0;
        foreach (var series in seriesData)
        {
            string legendName = series.Key;
            var labels = series.Value.Keys.ToList();
            var values = series.Value.Values.Select(v => (float)v).ToList();

            var points = new List<PointF>();
            for (int i = 0; i < values.Count; i++)
            {
                float x = padding + (i * graphWidth / Math.Max(1, values.Count - 1));
                float y = padding + graphHeight - ((values[i] - (float)yMin) / yRange * graphHeight);
                points.Add(new PointF(x, y));

                if (seriesIndex == 0) // draw labels only once
                {
                    var label = new TextBlock
                    {
                        Text = labels[i],
                        FontSize = 10
                    };

                    // Rotate labels only if there are more than threshold labels
                    if (shouldRotateLabels)
                    {
                        label.RenderTransform = new RotateTransform { Angle = -45 };
                        label.RenderTransformOrigin = new Windows.Foundation.Point(0.5, 0.5);
                        Canvas.SetLeft(label, x - 15);
                        Canvas.SetTop(label, canvasHeight - padding + 5);
                    }
                    else
                    {
                        Canvas.SetLeft(label, x - 10);
                        Canvas.SetTop(label, canvasHeight - padding + 5);
                    }

                    GraphCanvas.Children.Add(label);
                }
            }

            // Unique color
            var color = GenerateUniqueColor();

            // Draw line
            for (int i = 0; i < points.Count - 1; i++)
            {
                GraphCanvas.Children.Add(new Line
                {
                    X1 = points[i].X,
                    Y1 = points[i].Y,
                    X2 = points[i + 1].X,
                    Y2 = points[i + 1].Y,
                    Stroke = new SolidColorBrush(color),
                    StrokeThickness = 2,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                });
            }

            // Draw points
            foreach (var p in points)
            {
                var ellipse = new Ellipse
                {
                    Width = 8,
                    Height = 8,
                    Fill = new SolidColorBrush(color),
                    Stroke = new SolidColorBrush(Colors.Black),
                    StrokeThickness = 1
                };
                Canvas.SetLeft(ellipse, p.X - 4);
                Canvas.SetTop(ellipse, p.Y - 4);
                GraphCanvas.Children.Add(ellipse);
            }

            // Legend
            var legendItem = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 5, 0, 5) };
            legendItem.Children.Add(new Rectangle
            {
                Width = 15,
                Height = 15,
                Fill = new SolidColorBrush(color),
                Margin = new Thickness(0, 0, 5, 0)
            });
            legendItem.Children.Add(new TextBlock { Text = legendName });
            LegendPanel.Children.Add(legendItem);

            seriesIndex++;
        }
    }

    // -----------------------------
    // ✅ Grid + Axes (Updated for dynamic Y-range)
    // -----------------------------
    private void DrawGridLines(float padding, float canvasWidth, float canvasHeight, float yRange, float graphHeight, double yMin)
    {
        var gridColor = Application.Current.RequestedTheme == ApplicationTheme.Dark
            ? Color.FromArgb(50, 255, 255, 255)
            : Color.FromArgb(30, 0, 0, 0);

        int intervals = (int)(yRange / 20);
        for (int i = 0; i <= intervals; i++)
        {
            double yValue = yMin + (i * 20);
            float y = canvasHeight - padding - ((float)(yValue - yMin) / yRange * graphHeight);

            GraphCanvas.Children.Add(new Line
            {
                X1 = padding,
                Y1 = y,
                X2 = canvasWidth - padding,
                Y2 = y,
                Stroke = new SolidColorBrush(gridColor),
                StrokeThickness = 1
            });
        }
    }

    private void DrawAxes(float padding, float canvasWidth, float canvasHeight, float yRange, float graphHeight, double yMin)
    {
        var axisColor = Application.Current.RequestedTheme == ApplicationTheme.Dark
            ? Colors.White
            : Colors.Black;

        // X-axis
        GraphCanvas.Children.Add(new Line
        {
            X1 = padding,
            Y1 = canvasHeight - padding,
            X2 = canvasWidth - padding,
            Y2 = canvasHeight - padding,
            Stroke = new SolidColorBrush(axisColor),
            StrokeThickness = 2
        });

        // Y-axis
        float yTop = padding - (0.05f * graphHeight);
        GraphCanvas.Children.Add(new Line
        {
            X1 = padding,
            Y1 = yTop,
            X2 = padding,
            Y2 = canvasHeight - padding,
            Stroke = new SolidColorBrush(axisColor),
            StrokeThickness = 2
        });

        // Y-axis labels
        int intervals = (int)(yRange / 20);
        for (int i = 0; i <= intervals; i++)
        {
            double yValue = yMin + (i * 20);
            float yPos = canvasHeight - padding - ((float)(yValue - yMin) / yRange * graphHeight);

            var label = new TextBlock
            {
                Text = $"{yValue}",
                FontSize = 10,
                Foreground = new SolidColorBrush(axisColor)
            };
            Canvas.SetLeft(label, padding - 30);
            Canvas.SetTop(label, yPos - 8);
            GraphCanvas.Children.Add(label);
        }
    }

    // -----------------------------
    // ✅ Helpers
    // -----------------------------
    private Color GenerateUniqueColor()
    {
        for (int i = 0; i < 100; i++)
        {
            var color = Color.FromArgb(
                255,
                (byte)(_random.Next(50, 200)),
                (byte)(_random.Next(50, 200)),
                (byte)(_random.Next(50, 200)));

            if (!_usedColors.Contains(color))
            {
                _usedColors.Add(color);
                return color;
            }
        }
        return Colors.Blue;
    }

    public class PointF
    {
        public float X { get; set; }
        public float Y { get; set; }
        public PointF(float x, float y) => (X, Y) = (x, y);
    }
}