using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace VectorPowerHub {
    // Bounded to one minute of visible HUD samples. Gaps in sampling stay blank.
    internal sealed class TelemetryHistory : Control {
        private const int Seconds = 60;
        private readonly List<Sample> samples = new List<Sample>();
        private readonly Stopwatch timer = Stopwatch.StartNew();
        private CpuTopology source;

        private sealed class Sample {
            public double Time;
            public float Cpu, Gpu;
            public readonly Dictionary<CpuCore, float> Load = new Dictionary<CpuCore, float>();
        }

        internal TelemetryHistory() {
            DoubleBuffered = ResizeRedraw = true;
            BackColor = VectorPowerHubForm.ColorCardBg;
            AccessibleName = "Power history over the last minute";
        }

        internal void Record(HubTelemetrySnapshot data, CpuTopology topology) {
            Record(data, topology, timer.Elapsed.TotalSeconds);
        }

        internal void Record(HubTelemetrySnapshot data, CpuTopology topology, double now) {
            if (source != topology || (samples.Count > 0 && now < samples[samples.Count - 1].Time))
                samples.Clear();
            source = topology;
            while (samples.Count > 0 && samples[0].Time < now - Seconds) samples.RemoveAt(0);
            var point = new Sample { Time = now, Cpu = (float)data.CpuPowerW, Gpu = (float)data.GpuPowerW };
            if (topology != null) foreach (var cluster in topology.Clusters)
                foreach (var core in cluster.Cores)
                    point.Load[core] = core.IsParked ? 0 : (float)core.CurrentUtil;
            samples.Add(point);
            if (Visible) Invalidate();
        }

        internal void Plot(Graphics g, Rectangle area, Color color, CpuCore core, float scale, bool gpu) {
            if (samples.Count < 2 || area.Height < 2) return;
            double now = samples[samples.Count - 1].Time;
            PointF last = PointF.Empty;
            double previous = double.NegativeInfinity;
            using (var pen = new Pen(color, 2)) {
                foreach (var sample in samples) {
                    float value = gpu ? sample.Gpu : sample.Cpu;
                    if (core != null && !sample.Load.TryGetValue(core, out value)) continue;
                    var p = new PointF(area.Right - (float)((now - sample.Time) / Seconds * area.Width),
                        area.Bottom - area.Height * Math.Max(0, Math.Min(1, value / scale)));
                    if (sample.Time - previous < 2.5) g.DrawLine(pen, last, p);
                    last = p;
                    previous = sample.Time;
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e) {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var heading = HubFont.Text(0, true))
            using (var text = HubFont.Text(-1))
            using (var grid = new Pen(VectorPowerHubForm.ColorBorder)) {
                g.DrawString("Power history", heading, Brushes.White, 16, 9);
                g.DrawString("Last 60 seconds", text, Brushes.LightGray, Width - 155, 10);
                if (samples.Count == 0) return;
                bool stacked = Height >= 300;
                for (int i = 0; i < 2; i++) {
                    int w = stacked ? Width : Width / 2;
                    int h = (Height - 44) / (stacked ? 2 : 1);
                    int x = stacked ? 16 : 16 + w * i, y = 42 + (stacked ? i * h : 0);
                    Color color = i == 0 ? VectorPowerHubForm.ColorAccentGold : VectorPowerHubForm.ColorAccentBlue;
                    float peak = 0, latest = 0;
                    foreach (var sample in samples) {
                        latest = i == 0 ? sample.Cpu : sample.Gpu;
                        peak = Math.Max(peak, latest);
                    }
                    float scale = Math.Max(5, (float)Math.Ceiling(peak / 5) * 5);
                    var area = new Rectangle(x, y + 36, w - 100, h - 55);
                    using (var brush = new SolidBrush(color))
                        g.DrawString(string.Format("{0}    {1:0.0} W", i == 0 ? "CPU" : "GPU", latest), heading, brush, x, y);
                    g.DrawString("Peak " + peak.ToString("0.0") + " W", text, Brushes.LightGray, x + 170, y + 1);
                    for (int j = 0; j <= 4; j++) {
                        int xx = x + j * area.Width / 4;
                        g.DrawLine(grid, xx, area.Top, xx, area.Bottom);
                    }
                    for (int j = 0; j <= 2; j++) {
                        int yy = area.Top + j * area.Height / 2;
                        g.DrawLine(grid, x, yy, area.Right, yy);
                        if (j != 1 || area.Height > 70)
                            g.DrawString((scale * (2 - j) / 2).ToString("0.#") + " W", text, Brushes.LightGray, area.Right + 6, yy - 11);
                    }
                    Plot(g, area, color, null, scale, i == 1);
                }
            }
        }
    }
}
