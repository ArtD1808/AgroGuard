using AgroGuard.Mobile.Models;
using Microsoft.Maui.Graphics;
using GraphicsFont = Microsoft.Maui.Graphics.Font;

namespace AgroGuard.Mobile.Drawables;

public sealed class HeatGuardChartDrawable : IDrawable
{
    public IReadOnlyList<RegressionPointDto> HistoryPoints { get; set; } = [];
    public IReadOnlyList<RegressionPointDto> ForecastPoints { get; set; } = [];
    public double TMaxC { get; set; } = 30.0;
    public bool IsLearningMode { get; set; }
    public int? EtaMinutes { get; set; }
    public double FallbackWarnTempC { get; set; } = 28.0;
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

        const float padLeft = 42f;
        const float padRight = 14f;
        const float padTop = 18f;
        const float padBottom = 26f;

        var plotW = Math.Max(40f, width - padLeft - padRight);
        var plotH = Math.Max(40f, height - padTop - padBottom);
        var plotRight = padLeft + plotW;
        var plotBottom = padTop + plotH;

        var allTemps = new List<double> { TMaxC };
        if (IsLearningMode && FallbackWarnTempC > 0)
        {
            allTemps.Add(FallbackWarnTempC);
        }
        foreach (var p in HistoryPoints)
        {
            allTemps.Add(p.TempC);
        }
        if (!IsLearningMode)
        {
            foreach (var p in ForecastPoints)
            {
                allTemps.Add(p.TempC);
            }
        }

        var rawMin = allTemps.Min();
        var rawMax = allTemps.Max();
        var span = Math.Max(8.0, rawMax - rawMin);
        var minY = Math.Floor(rawMin - span * 0.18);
        var maxY = Math.Ceiling(rawMax + span * 0.18);
        if (maxY - minY < 8.0)
        {
            maxY = minY + 8.0;
        }

        float MapX(double minuteOffset)
        {
            var clamped = Math.Clamp(minuteOffset, -120.0, 120.0);
            return padLeft + (float)((clamped + 120.0) / 240.0) * plotW;
        }

        float MapY(double tempC)
        {
            var ratio = (tempC - minY) / (maxY - minY);
            return plotBottom - (float)Math.Clamp(ratio, 0.0, 1.0) * plotH;
        }

        var yMaxLine = MapY(TMaxC);
        if (yMaxLine > padTop)
        {
            canvas.FillColor = Color.FromArgb("#16D32F2F");
            canvas.FillRectangle(padLeft, padTop, plotW, yMaxLine - padTop);
        }

        canvas.StrokeSize = 1f;
        canvas.StrokeDashPattern = null;
        canvas.StrokeColor = Color.FromArgb("#E2EAE3");
        canvas.Font = GraphicsFont.Default;
        canvas.FontSize = 10f;
        canvas.FontColor = Color.FromArgb("#526056");

        for (var i = 0; i <= 3; i++)
        {
            var frac = i / 3.0;
            var val = minY + (maxY - minY) * frac;
            var y = MapY(val);
            canvas.DrawLine(padLeft, y, plotRight, y);
            canvas.DrawString(FormatAxisTemp(val), 2f, y - 8f, padLeft - 6f, 16f, HorizontalAlignment.Right, VerticalAlignment.Center);
        }

        var nowX = MapX(0);
        canvas.StrokeColor = Color.FromArgb("#8A998E");
        canvas.StrokeSize = 1.2f;
        canvas.StrokeDashPattern = [3f, 3f];
        canvas.DrawLine(nowX, padTop, nowX, plotBottom);

        canvas.StrokeColor = Color.FromArgb("#D32F2F");
        canvas.StrokeSize = 1.6f;
        canvas.StrokeDashPattern = [5f, 4f];
        canvas.DrawLine(padLeft, yMaxLine, plotRight, yMaxLine);

        canvas.Font = GraphicsFont.DefaultBold;
        canvas.FontSize = 10f;
        canvas.FontColor = Color.FromArgb("#D32F2F");
        canvas.DrawString($"T_max = {FormatShortTemp(TMaxC)}", padLeft + 4f, Math.Max(2f, yMaxLine - 16f), 140f, 14f, HorizontalAlignment.Left, VerticalAlignment.Center);

        if (IsLearningMode && FallbackWarnTempC > 0 && FallbackWarnTempC < TMaxC)
        {
            var yFallback = MapY(FallbackWarnTempC);
            canvas.StrokeColor = Color.FromArgb("#E67E22");
            canvas.StrokeSize = 1.4f;
            canvas.StrokeDashPattern = [4f, 4f];
            canvas.DrawLine(padLeft, yFallback, plotRight, yFallback);

            canvas.FontColor = Color.FromArgb("#A04D05");
            canvas.DrawString($"Резерв: {FormatShortTemp(FallbackWarnTempC)}", padLeft + 4f, Math.Min(plotBottom - 16f, yFallback + 2f), 150f, 14f, HorizontalAlignment.Left, VerticalAlignment.Center);
        }

        canvas.StrokeDashPattern = null;

        if (HistoryPoints.Count >= 1)
        {
            var orderedHist = HistoryPoints.OrderBy(p => p.MinuteOffset).ToList();
            if (orderedHist.Count >= 2)
            {
                var histPath = new PathF();
                for (var i = 0; i < orderedHist.Count; i++)
                {
                    var px = MapX(orderedHist[i].MinuteOffset);
                    var py = MapY(orderedHist[i].TempC);
                    if (i == 0)
                    {
                        histPath.MoveTo(px, py);
                    }
                    else
                    {
                        histPath.LineTo(px, py);
                    }
                }
                canvas.StrokeColor = Color.FromArgb("#1B5E20");
                canvas.StrokeSize = 3f;
                canvas.DrawPath(histPath);
            }

            foreach (var pt in orderedHist)
            {
                var px = MapX(pt.MinuteOffset);
                var py = MapY(pt.TempC);
                canvas.FillColor = Color.FromArgb("#1B5E20");
                canvas.FillCircle(px, py, 3f);
            }

            var currentPt = orderedHist[^1];
            var curX = MapX(currentPt.MinuteOffset);
            var curY = MapY(currentPt.TempC);
            canvas.FillColor = Colors.White;
            canvas.FillCircle(curX, curY, 5.5f);
            canvas.FillColor = Color.FromArgb("#1B5E20");
            canvas.FillCircle(curX, curY, 4f);

            canvas.Font = GraphicsFont.DefaultBold;
            canvas.FontSize = 10f;
            canvas.FontColor = Color.FromArgb("#1B5E20");
            canvas.DrawString(FormatShortTemp(currentPt.TempC), Math.Max(padLeft, curX - 58f), Math.Min(plotBottom - 16f, curY + 7f), 54f, 14f, HorizontalAlignment.Right, VerticalAlignment.Center);
        }

        if (!IsLearningMode && ForecastPoints.Count >= 2)
        {
            var orderedForecast = ForecastPoints.OrderBy(p => p.MinuteOffset).ToList();
            var lastForecast = orderedForecast[^1];
            var isRisk = lastForecast.TempC >= TMaxC || EtaMinutes is not null;
            var forecastColor = isRisk ? Color.FromArgb("#D32F2F") : Color.FromArgb("#E67E22");

            var fPath = new PathF();
            for (var i = 0; i < orderedForecast.Count; i++)
            {
                var px = MapX(orderedForecast[i].MinuteOffset);
                var py = MapY(orderedForecast[i].TempC);
                if (i == 0)
                {
                    fPath.MoveTo(px, py);
                }
                else
                {
                    fPath.LineTo(px, py);
                }
            }

            canvas.StrokeColor = forecastColor;
            canvas.StrokeSize = 2.8f;
            canvas.StrokeDashPattern = [6f, 4f];
            canvas.DrawPath(fPath);
            canvas.StrokeDashPattern = null;

            var endX = MapX(lastForecast.MinuteOffset);
            var endY = MapY(lastForecast.TempC);
            canvas.FillColor = forecastColor;
            canvas.FillCircle(endX, endY, 4f);

            canvas.Font = GraphicsFont.DefaultBold;
            canvas.FontSize = 10f;
            canvas.FontColor = forecastColor;
            var labelY = endY > padTop + 18f ? endY - 17f : endY + 6f;
            canvas.DrawString(FormatShortTemp(lastForecast.TempC), endX - 58f, labelY, 56f, 14f, HorizontalAlignment.Right, VerticalAlignment.Center);

            if (EtaMinutes is > 0 and <= 120)
            {
                var etaX = MapX(EtaMinutes.Value);
                canvas.FillColor = Colors.White;
                canvas.FillCircle(etaX, yMaxLine, 6f);
                canvas.FillColor = Color.FromArgb("#D32F2F");
                canvas.FillCircle(etaX, yMaxLine, 4.5f);

                var badgeW = 78f;
                var badgeX = Math.Min(plotRight - badgeW, Math.Max(nowX + 4f, etaX + 6f));
                var badgeY = Math.Min(plotBottom - 24f, yMaxLine + 8f);
                canvas.FillColor = Color.FromArgb("#D32F2F");
                canvas.FillRoundedRectangle(badgeX, badgeY, badgeW, 20f, 6f);
                canvas.Font = GraphicsFont.DefaultBold;
                canvas.FontSize = 9.5f;
                canvas.FontColor = Colors.White;
                canvas.DrawString($"ETA: {EtaMinutes.Value} мин", badgeX, badgeY, badgeW, 20f, HorizontalAlignment.Center, VerticalAlignment.Center);
            }
        }
        else if (IsLearningMode)
        {
            var pillW = Math.Min(plotW - 12f, 204f);
            var pillX = padLeft + (plotW - pillW) / 2f;
            var pillY = padTop + (plotH - 26f) / 2f;
            canvas.FillColor = Color.FromArgb("#E8FDF2E6");
            canvas.FillRoundedRectangle(pillX, pillY, pillW, 26f, 8f);
            canvas.StrokeColor = Color.FromArgb("#E67E22");
            canvas.StrokeSize = 1.2f;
            canvas.DrawRoundedRectangle(pillX, pillY, pillW, 26f, 8f);
            canvas.Font = GraphicsFont.DefaultBold;
            canvas.FontSize = 10f;
            canvas.FontColor = Color.FromArgb("#9A4D06");
            canvas.DrawString("Learning mode: сбор 2-ч окна", pillX, pillY, pillW, 26f, HorizontalAlignment.Center, VerticalAlignment.Center);
        }

        canvas.Font = GraphicsFont.Default;
        canvas.FontSize = 9.5f;
        canvas.FontColor = Color.FromArgb("#526056");
        var tickY = plotBottom + 4f;
        canvas.DrawString("-2 ч", padLeft, tickY, 34f, 16f, HorizontalAlignment.Left, VerticalAlignment.Center);
        canvas.DrawString("-1 ч", MapX(-60) - 18f, tickY, 36f, 16f, HorizontalAlignment.Center, VerticalAlignment.Center);

        canvas.Font = GraphicsFont.DefaultBold;
        canvas.FontColor = Color.FromArgb("#1A1F1C");
        canvas.DrawString("Сейчас", nowX - 24f, tickY, 48f, 16f, HorizontalAlignment.Center, VerticalAlignment.Center);

        canvas.Font = GraphicsFont.Default;
        canvas.FontColor = Color.FromArgb("#E67E22");
        canvas.DrawString("+1 ч", MapX(60) - 18f, tickY, 36f, 16f, HorizontalAlignment.Center, VerticalAlignment.Center);

        canvas.FontColor = Color.FromArgb("#D32F2F");
        canvas.DrawString("+2 ч", plotRight - 36f, tickY, 36f, 16f, HorizontalAlignment.Right, VerticalAlignment.Center);

        canvas.RestoreState();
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
