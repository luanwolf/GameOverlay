using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;

namespace GameOverlay
{
    /// <summary>The overlay's look (box, text, mini graphs). Used by the real overlay and by the preview in the settings window.</summary>
    public class OverlayView : Border
    {
        readonly TextBlock text = new() { FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center };
        // One inline mini graph per metric, right after its value (like Steam); instances are reused every tick
        readonly Sparkline ftGraph = new(), cpuGraph = new(), gpuGraph = new();
        readonly History cpuHist = new(), gpuHist = new();

        public OverlayView()
        {
            CornerRadius = new CornerRadius(4);
            Padding = new Thickness(8, 4, 8, 4);
            Child = text;
        }

        internal void Render(Snapshot d, float? fps, double[] frameTimes, Settings s)
        {
            SolidColorBrush label = BrushOf(s.LabelColor, Colors.DeepSkyBlue), value = BrushOf(s.ValueColor, Colors.White), warn = BrushOf(s.WarnColor, Colors.Red);
            var sep = label.Clone(); sep.Opacity = 0.45;
            var bg = BrushOf(s.BackgroundColor, Colors.Black); bg.Opacity = s.BackgroundOpacity;
            Background = bg;
            Opacity = s.Opacity;
            text.FontSize = s.FontSize;
            text.FontFamily = new System.Windows.Media.FontFamily(string.IsNullOrWhiteSpace(s.FontFamily) ? "Consolas" : s.FontFamily);
            text.Inlines.Clear();

            void Add(string name, params (string text, bool hot)[] parts)
            {
                if (text.Inlines.Count > 0) text.Inlines.Add(s.Vertical ? new LineBreak() : new Run(" | ") { Foreground = sep });
                if (name.Length > 0) text.Inlines.Add(new Run(name + " ") { Foreground = label });
                bool first = true;
                foreach (var (t, hot) in parts)
                {
                    if (t.Length == 0) continue;
                    text.Inlines.Add(new Run((first ? "" : " ") + t) { Foreground = hot ? warn : value });
                    first = false;
                }
            }
            static string Num(float? v, string fmt) => v.HasValue ? v.Value.ToString(fmt) : "--";
            static bool Hot(float? temp) => temp >= 85;
            static (string, bool) Part(bool on, string text, bool hot = false) => on ? (text, hot) : ("", false);

            void Graph(Sparkline g, double[] values, double? fixedMax)
            {
                if (g.Draw(values, fixedMax, s.FontSize, label)) text.Inlines.Add(g.Inline);
            }

            if (s.ShowFps || s.ShowFrameTime)
            {
                Add("QPS", Part(s.ShowFps, Num(fps, "0").PadLeft(3)),
                           Part(s.ShowFrameTime, (fps > 0 ? (1000f / fps.Value).ToString("0.0") : "--") + " ms"));
                if (s.ShowGraph) Graph(ftGraph, frameTimes, null);
            }
            if (s.ShowCpu || s.ShowCpuTemp)
            {
                Add("CPU", Part(s.ShowCpu, Num(d.CpuLoad, "0").PadLeft(3) + "%"), Part(s.ShowCpuTemp, Num(d.CpuTemp, "0") + "°C", Hot(d.CpuTemp)));
                if (s.ShowCpuGraph) Graph(cpuGraph, cpuHist.Push(d.CpuLoad), 100);
            }
            if (s.ShowGpu || s.ShowGpuTemp)
            {
                Add("GPU", Part(s.ShowGpu, Num(d.GpuLoad, "0").PadLeft(3) + "%"), Part(s.ShowGpuTemp, Num(d.GpuTemp, "0") + "°C", Hot(d.GpuTemp)));
                if (s.ShowGpuGraph) Graph(gpuGraph, gpuHist.Push(d.GpuLoad), 100);
            }
            if (s.ShowVram) Add("VRAM", (d.VramUsedMb.HasValue
                ? (d.VramUsedMb.Value / 1024f).ToString("0.0") + (d.VramTotalMb > 0 ? "/" + (d.VramTotalMb.Value / 1024f).ToString("0") : "") + " GB"
                : "--", false));
            if (s.ShowRam) Add("RAM", ($"{d.RamUsedGb:0.0}/{d.RamTotalGb:0} GB", false));
            if (s.ShowBattery && d.BatteryPct.HasValue) Add("BAT", ($"{d.BatteryPct}%{(d.Charging ? " ⚡" : "")}", d.BatteryPct <= 20 && !d.Charging));
            if (s.ShowClock) Add("", (DateTime.Now.ToString("HH:mm"), false));

        }

        static SolidColorBrush BrushOf(string hex, Color fallback)
        {
            try { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); }
            catch { return new SolidColorBrush(fallback); }
        }
    }

    /// <summary>Last samples of a load metric (0–100%), one per overlay tick.</summary>
    class History
    {
        const int Max = 40;
        readonly System.Collections.Generic.Queue<double> q = new();

        public double[] Push(float? v)
        {
            if (v.HasValue) { q.Enqueue(v.Value); if (q.Count > Max) q.Dequeue(); }
            return q.ToArray();
        }
    }

    /// <summary>Small inline line chart that sits inside the overlay text.</summary>
    class Sparkline
    {
        readonly Polyline line = new() { StrokeThickness = 1.5, StrokeLineJoin = PenLineJoin.Round };
        readonly Canvas box = new() { ClipToBounds = true };
        readonly Border frame = new() { CornerRadius = new CornerRadius(2), Margin = new Thickness(6, 0, 0, 0) };
        public readonly InlineUIContainer Inline;

        public Sparkline()
        {
            box.Children.Add(line);
            frame.Child = box;
            Inline = new InlineUIContainer(frame) { BaselineAlignment = BaselineAlignment.Center };
        }

        /// <param name="fixedMax">fixed scale (100 for %); null = auto, so a steady line sits mid-height and spikes reach the top</param>
        /// <returns>false when there is not enough data to draw</returns>
        public bool Draw(double[] values, double? fixedMax, double fontSize, SolidColorBrush stroke)
        {
            if (values == null || values.Length < 2) return false;
            double w = fontSize * 5, h = fontSize * 1.1;
            box.Width = w; box.Height = h;
            var tint = stroke.Clone(); tint.Opacity = 0.15;
            frame.Background = tint;
            double max = 0, sum = 0;
            foreach (var v in values) { max = Math.Max(max, v); sum += v; }
            double scale = fixedMax ?? Math.Max(max * 1.1, 2 * sum / values.Length);
            var pts = new PointCollection(values.Length);
            for (int i = 0; i < values.Length; i++)
                pts.Add(new Point(i * w / (values.Length - 1), h - 1 - Math.Min(values[i] / scale, 1) * (h - 2)));
            line.Points = pts;
            line.Stroke = stroke;
            return true;
        }
    }
}
