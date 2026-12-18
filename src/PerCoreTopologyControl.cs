using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace VectorPowerHub {
    public partial class PerCoreTopologyControl : Control {
        private CpuTopology topology;
        private double pkgPowerW;
        private const int Pad = 10, Header = 29, MinCardHeight = 60, Gap = 6;
        internal TelemetryHistory History { get; set; }

        public PerCoreTopologyControl() {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Color.FromArgb(18, 19, 24);
            ResizeRedraw = true;
        }
        protected override void OnPaintBackground(PaintEventArgs e) { }
        public void SetCoreData(CpuTopology value, double power) {
            topology = value; pkgPowerW = power; Invalidate();
        }
        private int Columns(int width, int count) {
            int max = Math.Max(1, (width - Pad * 2 + Gap) / 124);
            int rows = (count + max - 1) / max;
            return (count + rows - 1) / rows;
        }
        public int ContentHeight(int width) {
            CpuTopology t = topology;
            int height = 62;
            if (t == null || t.Clusters == null) return height;
            for (int i = 0; i < t.Clusters.Count; i++) {
                CpuCluster c = t.Clusters[i];
                if (c == null || c.Cores == null || c.Cores.Count == 0) continue;
                int cols = Columns(width, c.Cores.Count);
                height += Header + ((c.Cores.Count + cols - 1) / cols) * (MinCardHeight + Gap) + 8;
            }
            return height;
        }
        protected override void OnPaint(PaintEventArgs e) {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(BackColor);
            CpuTopology t = topology;
            DrawSummary(g, t, Width);
            if (t == null || t.Clusters == null) return;
            int rows = 0;
            foreach (var cluster in t.Clusters) {
                if (cluster == null || cluster.Cores == null || cluster.Cores.Count == 0) continue;
                int columns = Columns(Width, cluster.Cores.Count);
                rows += (cluster.Cores.Count + columns - 1) / columns;
            }
            int cardHeight = MinCardHeight + Math.Max(0, Height - ContentHeight(Width)) / Math.Max(1, rows);
            int y = 66;
            for (int i = 0; i < t.Clusters.Count; i++) {
                CpuCluster c = t.Clusters[i];
                if (c == null || c.Cores == null || c.Cores.Count == 0) continue;
                Color accent = t.Clusters.Count == 1 ? Color.FromArgb(165, 170, 184) :
                    (i == 0 ? VectorPowerHubForm.ColorAccentCyan : VectorPowerHubForm.ColorAccentGold);
                int awake = 0;
                double load = 0;
                foreach (var core in c.Cores) {
                    if (core.IsParked) continue;
                    awake++;
                    load += core.CurrentUtil;
                }
                using (Font f = HubFont.Text(0, true))
                using (Brush b = new SolidBrush(accent)) {
                    g.DrawString((c.Name ?? "CPU Cluster") + "  ·  " + c.Cores.Count + " cores", f, b, Pad, y);
                    string detail = string.Format("{0} unparked    ·    {1:0}% load", awake, load / c.Cores.Count);
                    if (cardHeight >= 94 && Width > 850) detail += "    ·    60 s history";
                    g.DrawString(detail, f, Brushes.LightGray, Width - Pad - g.MeasureString(detail, f).Width, y);
                }
                y += Header;
                int cols = Columns(Width, c.Cores.Count);
                int cardW = Math.Max(1, (Width - Pad * 2 - (cols - 1) * Gap) / cols);
                for (int k = 0; k < c.Cores.Count; k++)
                    DrawCore(g, Pad + (k % cols) * (cardW + Gap), y + (k / cols) * (cardHeight + Gap),
                        cardW, cardHeight, c.Cores[k], accent);
                y += ((c.Cores.Count + cols - 1) / cols) * (cardHeight + Gap) + 8;
            }
        }
    }
}
