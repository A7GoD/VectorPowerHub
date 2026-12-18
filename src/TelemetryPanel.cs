using System;
using System.Drawing;
using System.Windows.Forms;
using Hub = VectorPowerHub.VectorPowerHubForm;

namespace VectorPowerHub {
    // Paint one immutable view of the latest sample. No hardware calls during resize.
    internal sealed class TelemetryPanel : Control {
        private HubTelemetrySnapshot data;
        private CpuTopology topology;
        private int ceiling;
        private bool enforced;
        private readonly Font label = HubFont.Text();
        private readonly Font heading = HubFont.Text(2, true);
        private readonly Font number = HubFont.Value(8);
        private readonly Font compact = HubFont.Value(1);

        public TelemetryPanel() {
            DoubleBuffered = ResizeRedraw = true;
            BackColor = Hub.ColorCardBg;
            AccessibleName = "Live telemetry";
        }

        protected override void Dispose(bool disposing) {
            if (disposing) {
                label.Dispose();
                heading.Dispose();
                number.Dispose();
                compact.Dispose();
            }
            base.Dispose(disposing);
        }

        public void UpdateData(HubTelemetrySnapshot sample, CpuTopology cpu, int watts, bool enforce) {
            data = sample;
            topology = cpu;
            ceiling = watts;
            enforced = enforce;
            Invalidate();
        }

        private static void Write(Graphics g, string text, Font font, Color color, int x, int y, int width) {
            TextRenderer.DrawText(g, text, font, new Rectangle(x, y, width, 26), color,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding |
                TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
        }

        private void Metric(Graphics g, int x, int width, string caption, string value, Color color) {
            Write(g, value, width < 128 ? compact : number, color, x, 115, width - 4);
            Write(g, caption, label, Hub.ColorTextDim, x, 143, width - 4);
        }

        protected override void OnPaint(PaintEventArgs e) {
            Graphics g = e.Graphics;
            if (data == null) {
                Write(g, "Waiting for telemetry", label, Hub.ColorTextDim, 16, 12, Width - 32);
                return;
            }
            Color white = Hub.ColorTextWhite, muted = Hub.ColorTextDim;
            Color cpu = Hub.ColorAccentGold, gpu = Hub.ColorAccentBlue;
            int split = Width * 44 / 100;
            int right = split + 16, rw = Width - right - 16, lw = split - 32;
            using (var line = new Pen(Hub.ColorBorder)) {
                g.DrawLine(line, 0, 79, Width, 79);
                g.DrawLine(line, split, 0, split, Height);
            }
            string game = data.IsGameMode ? data.ActiveGameName : "Desktop";
            string detail = data.IsGameMode
                ? "PID " + data.ActiveGamePid + "    " + (data.Fps > 0 ? data.Fps.ToString("0.0") + " FPS" : "FPS unavailable")
                : "No game in focus";
            Write(g, game, heading, white, 16, 10, lw);
            Write(g, detail, label, muted, 16, 39, lw);

            double total = data.TotalPlatformPowerW;
            double limit = Math.Max(1, ceiling);
            int used = (int)(rw * Math.Min(1, total / limit));
            int cpuWidth = total > 0 ? (int)(used * data.CpuPowerW / total) : 0;
            string power = string.Format("CPU + GPU    {0:0.0} W / {1} W", total, ceiling);
            Write(g, power, heading, total > limit ? Hub.ColorAccentRed : white, right, 4, rw);
            using (var track = new SolidBrush(Hub.ColorBorder)) g.FillRectangle(track, right, 34, rw, 6);
            using (var b = new SolidBrush(cpu)) g.FillRectangle(b, right, 34, cpuWidth, 6);
            using (var b = new SolidBrush(gpu)) g.FillRectangle(b, right + cpuWidth, 34, used - cpuWidth, 6);
            string margin = Math.Abs(limit - total).ToString("0.0") + (total > limit ? " W over limit" : " W available");
            Write(g, margin + (enforced ? "    \u00b7    Ceiling enforced" : ""), label, muted, right, 44, rw);

            int count = topology == null ? 0 : topology.TotalCores;
            bool hybrid = topology != null && topology.Clusters.Count > 1;
            Write(g, "CPU" + (count > 0 ? "    \u00b7    " + count + " cores" : ""), heading, white, 16, 85, lw);
            int col = lw / (hybrid ? 3 : 2);
            Metric(g, 16, col, "Package", data.CpuPowerW.ToString("0.0") + " W", cpu);
            double avg = hybrid ? data.PCoreGhz : Math.Max(data.PCoreGhz, data.ECoreGhz);
            Metric(g, 16 + col, col, hybrid ? (col < 108 ? "P-core" : "P-core avg") : "Core avg", avg.ToString("0.00") + " GHz", white);
            if (hybrid) Metric(g, 16 + col * 2, col, col < 108 ? "E-core" : "E-core avg", data.ECoreGhz.ToString("0.00") + " GHz", white);

            string status = data.IsNvidiaDisplayAttached && !string.IsNullOrEmpty(data.NvidiaMonitorName)
                ? data.NvidiaMonitorName : data.GpuStatus;
            Write(g, "GPU", heading, white, right, 85, 48);
            Write(g, status, label, muted, right + 50, 85, rw - 50);
            bool idle = data.GpuPowerW < 0.1 && data.GpuClockMhz < 10;
            col = rw / 4;
            Metric(g, right, col, "Power", data.GpuPowerW.ToString("0.0") + " W", gpu);
            Metric(g, right + col, col, "Clock", idle ? "\u2014" : data.GpuClockMhz + " MHz", white);
            Metric(g, right + col * 2, col, "Temp", data.GpuTempC > 0 ? data.GpuTempC + " \u00b0C" : "\u2014", white);
            Metric(g, right + col * 3, col, "Load", idle ? "\u2014" : data.GpuUtilPct + "%", white);
        }
    }
}
