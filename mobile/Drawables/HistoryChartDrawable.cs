using AgroGuard.Mobile.Models;
using Microsoft.Maui.Graphics;
using GraphicsFont = Microsoft.Maui.Graphics.Font;

namespace AgroGuard.Mobile.Drawables;

public sealed class HistoryChartDrawable : IDrawable
{
    public IReadOnlyList<HistoryPointDto> Points { get; set; } = [];
    public bool IsSoilChart { get; set; }
    public double ThresholdValue { get; set; }
    public string TempUnit { get; set; } = "C";

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var width = dirtyRect.Width;
        var height = dirtyRect.Height;
        if (width <= 20 || height <= 20)
        {
            return;
        }

        canvas.SaveState();

        canvas.FillColor = Color.FromArgb("#F8FAF7");
        canvas.FillRoundedRectangle(0, 0, width, height, 12);

        if (Points.Count == 0)
        {
            canvas.Font = GraphicsFont.DefaultBold;
            canvas.FontSize = 12f;
            canvas.FontColor = Color.FromArgb("#526056");
            canvas.DrawString("Нет данных за выбранный период", 0, 0, width, height, HorizontalAlignment.Center, VerticalAlignment.Center);
            canvas.RestoreState();
            return;
        }

        const float padLeft = 40f;
        const float padRight = 14f;
        const float padTop = 24f;
        const float padBottom = 26f;

        var plotW = Math.Max(40f, width - padLeft - padRight);
        var plotH = Math.Max(40f, height - padTop - padBottom);
        var plotRight = padLeft + plotW;
        var plotBottom = padTop + plotH;

        var values = Points.Select(p => IsSoilChart ? p.SoilMoisturePct : p.AirTempC).ToList();
        var rawMin = Math.Min(values.Min(), ThresholdValue);
        var rawMax = Math.Max(values.Max(), ThresholdValue);

        double minY;
        double maxY;
        if (IsSoilChart)
        {
            minY = Math.Max(0.0, Math.Floor((rawMin - 6.0) / 5.0) * 5.0);
            maxY = Math.Min(100.0, Math.Ceiling((rawMax + 6.0) / 5.0) * 5.0);
            if (maxY - minY < 25.0)
            {
                minY = Math.Max(0.0, minY - 10.0);
                maxY = Math.Min(100.0, maxY + 10.0);
            }
        }
        else
        {
            minY = Math.Floor(rawMin - 3.0);
            maxY = Math.Ceiling(rawMax + 3.0);
            if (maxY - minY < 8.0)
            {
                maxY = minY + 8.0;
            }
        }

        float MapX(int index)
        {
            if (Points.Count <= 1)
            {
                return padLeft + plotW / 2f;
            }
            return padLeft + (float)index / (Points.Count - 1) * plotW;
        }

        float MapY(double value)
        {
            var ratio = (value - minY) / (maxY - minY);
            return plotBottom - (float)Math.Clamp(ratio, 0.0, 1.0) * plotH;
        }

        if (IsSoilChart)
        {
            var bands = FindDrySoilBands();
            var firstBadgeDrawn = false;
            foreach (var (startIdx, endIdx) in bands)
            {
                var x1 = MapX(startIdx);
                var x2 = MapX(endIdx);
                var step = Points.Count > 1 ? plotW / (Points.Count - 1) : 18f;
                var halfStep = Math.Max(6f, step * 0.45f);
                var rectX = Math.Max(padLeft, x1 - halfStep);
                var rectRight = Math.Min(plotRight, x2 + halfStep);
                var rectW = Math.Max(10f, rectRight - rectX);

                canvas.FillColor = Color.FromArgb("#24D32F2F");
                canvas.FillRectangle(rectX, padTop, rectW, plotH);

                if (!firstBadgeDrawn)
                {
                    firstBadgeDrawn = true;
                    const float badgeW = 94f;
                    var badgeX = Math.Clamp(rectX + rectW / 2f - badgeW / 2f, padLeft, plotRight - badgeW);
                    canvas.FillColor = Color.FromArgb("#D32F2F");
                    canvas.FillRoundedRectangle(badgeX, 4f, badgeW, 17f, 4f);
                    canvas.Font = GraphicsFont.DefaultBold;
                    canvas.FontSize = 9f;
                    canvas.FontColor = Colors.White;
                    canvas.DrawString("Нехватка воды", badgeX, 4f, badgeW, 17f, HorizontalAlignment.Center, VerticalAlignment.Center);
                }
            }
        }
        else
        {
            var yThresh = MapY(ThresholdValue);
            if (values.Max() > ThresholdValue && yThresh > padTop)
            {
                canvas.FillColor = Color.FromArgb("#14D32F2F");
                canvas.FillRectangle(padLeft, padTop, plotW, yThresh - padTop);
            }
        }

        canvas.StrokeColor = Color.FromArgb("#E2EAE3");
        canvas.StrokeSize = 1f;
        canvas.StrokeDashPattern = null;
        canvas.Font = GraphicsFont.Default;
        canvas.FontSize = 9.5f;
        canvas.FontColor = Color.FromArgb("#526056");

        for (var i = 0; i <= 3; i++)
        {
            var val = minY + (maxY - minY) * (i / 3.0);
            var y = MapY(val);
            canvas.DrawLine(padLeft, y, plotRight, y);
            var axisText = IsSoilChart ? $"{val:0}%" : FormatAxisTemp(val);
            canvas.DrawString(axisText, 2f, y - 8f, padLeft - 6f, 16f, HorizontalAlignment.Right, VerticalAlignment.Center);
        }

        var threshY = MapY(ThresholdValue);
        canvas.StrokeColor = Color.FromArgb("#D32F2F");
        canvas.StrokeSize = 1.5f;
        canvas.StrokeDashPattern = [5f, 4f];
        canvas.DrawLine(padLeft, threshY, plotRight, threshY);
        canvas.StrokeDashPattern = null;

        canvas.Font = GraphicsFont.DefaultBold;
        canvas.FontSize = 9.5f;
        canvas.FontColor = Color.FromArgb("#D32F2F");
        var threshLabel = IsSoilChart ? $"Мин. {ThresholdValue:0}%" : $"Порог {FormatShortTemp(ThresholdValue)}";
        var threshLabelY = threshY >= padTop + 16f ? threshY - 15f : threshY + 2f;
        canvas.DrawString(threshLabel, plotRight - 110f, threshLabelY, 108f, 14f, HorizontalAlignment.Right, VerticalAlignment.Center);

        var lineColor = IsSoilChart ? Color.FromArgb("#1B5E20") : Color.FromArgb("#E67E22");
        if (Points.Count >= 2)
        {
            var path = new PathF();
            for (var i = 0; i < Points.Count; i++)
            {
                var px = MapX(i);
                var py = MapY(values[i]);
                if (i == 0)
                {
                    path.MoveTo(px, py);
                }
                else
                {
                    path.LineTo(px, py);
                }
            }
            canvas.StrokeColor = lineColor;
            canvas.StrokeSize = 2.6f;
            canvas.DrawPath(path);
        }

        if (IsSoilChart)
        {
            var minIdx = 0;
            for (var i = 1; i < values.Count; i++)
            {
                if (values[i] < values[minIdx])
                {
                    minIdx = i;
                }
            }

            if (Points.Count <= 24)
            {
                for (var i = 0; i < Points.Count; i++)
                {
                    if (Points[i].IsDrySoil || values[i] < ThresholdValue)
                    {
                        var dx = MapX(i);
                        var dy = MapY(values[i]);
                        canvas.FillColor = Colors.White;
                        canvas.FillCircle(dx, dy, 4.5f);
                        canvas.FillColor = Color.FromArgb("#D32F2F");
                        canvas.FillCircle(dx, dy, 3.2f);
                    }
                }
            }

            var mx = MapX(minIdx);
            var my = MapY(values[minIdx]);
            var minIsDry = Points[minIdx].IsDrySoil || values[minIdx] < ThresholdValue;
            var markerColor = minIsDry ? Color.FromArgb("#D32F2F") : Color.FromArgb("#1B5E20");
            canvas.FillColor = Colors.White;
            canvas.FillCircle(mx, my, 5.5f);
            canvas.FillColor = markerColor;
            canvas.FillCircle(mx, my, 4f);

            canvas.Font = GraphicsFont.DefaultBold;
            canvas.FontSize = 9.5f;
            canvas.FontColor = markerColor;
            var lblX = Math.Clamp(mx - 22f, padLeft, plotRight - 44f);
            var lblY = my + 16f <= plotBottom ? my + 6f : my - 18f;
            canvas.DrawString($"{values[minIdx]:0}%", lblX, lblY, 44f, 14f, HorizontalAlignment.Center, VerticalAlignment.Center);
        }
        else
        {
            var maxIdx = 0;
            for (var i = 1; i < values.Count; i++)
            {
                if (values[i] > values[maxIdx])
                {
                    maxIdx = i;
                }
            }

            var px = MapX(maxIdx);
            var py = MapY(values[maxIdx]);
            var isHot = Points[maxIdx].IsOverheat || values[maxIdx] > ThresholdValue;
            var peakColor = isHot ? Color.FromArgb("#D32F2F") : Color.FromArgb("#A04D05");
            canvas.FillColor = Colors.White;
            canvas.FillCircle(px, py, 5.5f);
            canvas.FillColor = peakColor;
            canvas.FillCircle(px, py, 4f);

            canvas.Font = GraphicsFont.DefaultBold;
            canvas.FontSize = 9.5f;
            canvas.FontColor = peakColor;
            var lblX = Math.Clamp(px - 28f, padLeft, plotRight - 56f);
            var lblY = py - 18f >= padTop ? py - 18f : py + 6f;
            canvas.DrawString(FormatShortTemp(values[maxIdx]), lblX, lblY, 56f, 14f, HorizontalAlignment.Center, VerticalAlignment.Center);
        }

        DrawXAxisLabels(canvas, padLeft, plotW, plotBottom);

        canvas.RestoreState();
    }

    private List<(int Start, int End)> FindDrySoilBands()
    {
        var bands = new List<(int Start, int End)>();
        int? curStart = null;
        for (var i = 0; i < Points.Count; i++)
        {
            var isDry = Points[i].IsDrySoil || Points[i].SoilMoisturePct < ThresholdValue;
            if (isDry)
            {
                curStart ??= i;
            }
            else if (curStart.HasValue)
            {
                bands.Add((curStart.Value, i - 1));
                curStart = null;
            }
        }
        if (curStart.HasValue)
        {
            bands.Add((curStart.Value, Points.Count - 1));
        }
        return bands;
    }

    private void DrawXAxisLabels(ICanvas canvas, float padLeft, float plotW, float plotBottom)
    {
        var count = Points.Count;
        var indices = new List<int>();
        if (count <= 5)
        {
            for (var i = 0; i < count; i++)
            {
                indices.Add(i);
            }
        }
        else
        {
            const int tickCount = 5;
            for (var t = 0; t < tickCount; t++)
            {
                var idx = (int)Math.Round(t * (count - 1) / (double)(tickCount - 1));
                if (indices.Count == 0 || indices[^1] != idx)
                {
                    indices.Add(idx);
                }
            }
        }

        canvas.Font = GraphicsFont.Default;
        canvas.FontSize = 9f;
        canvas.FontColor = Color.FromArgb("#526056");

        for (var i = 0; i < indices.Count; i++)
        {
            var ptIdx = indices[i];
            var x = count <= 1 ? padLeft + plotW / 2f : padLeft + (float)ptIdx / (count - 1) * plotW;
            var lbl = Points[ptIdx].Label;
            if (i == 0)
            {
                canvas.DrawString(lbl, padLeft, plotBottom + 4f, 64f, 16f, HorizontalAlignment.Left, VerticalAlignment.Center);
            }
            else if (i == indices.Count - 1)
            {
                canvas.DrawString(lbl, padLeft + plotW - 64f, plotBottom + 4f, 64f, 16f, HorizontalAlignment.Right, VerticalAlignment.Center);
            }
            else
            {
                canvas.DrawString(lbl, x - 32f, plotBottom + 4f, 64f, 16f, HorizontalAlignment.Center, VerticalAlignment.Center);
            }
        }
    }

    private string FormatAxisTemp(double celsius)
    {
        var val = TempUnit == "F" ? celsius * 9.0 / 5.0 + 32.0 : celsius;
        return $"{val:0}";
    }

    private string FormatShortTemp(double celsius)
    {
        if (TempUnit == "F")
        {
            var f = celsius * 9.0 / 5.0 + 32.0;
            return $"{f:0.0} °F";
        }
        return $"{celsius:0.0} °C";
    }
}
