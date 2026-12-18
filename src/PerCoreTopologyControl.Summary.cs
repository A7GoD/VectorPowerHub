using System;
using System.Drawing;

namespace VectorPowerHub {
    public partial class PerCoreTopologyControl {
        private void DrawSummary(Graphics g, CpuTopology t, int width) {
            int count = t == null ? 0 : t.TotalCores;
            int parked = 0;
            double sum = 0, peak = 0;
            if (t != null && t.Clusters != null)
                for (int i = 0; i < t.Clusters.Count; i++) {
                    CpuCluster c = t.Clusters[i];
                    if (c == null || c.Cores == null) continue;
                    for (int k = 0; k < c.Cores.Count; k++) {
                        CpuCore core = c.Cores[k];
                        if (core == null) continue;
                        if (core.IsParked) parked++;
                        sum += core.CurrentGhz;
                        if (core.CurrentGhz > peak) peak = core.CurrentGhz;
                    }
                }
            using (Brush bg = new SolidBrush(Color.FromArgb(22, 25, 33)))
            using (Pen border = new Pen(VectorPowerHubForm.ColorBorder))
            using (Font label = HubFont.Text(-1))
            using (Font value = HubFont.Value(2)) {
                g.FillRectangle(bg, 0, 0, width - 1, 58);
                g.DrawRectangle(border, 0, 0, width - 1, 57);
                int col = Math.Max(150, (width - 20) / 4);
                string[] labels = { "Processor", "Average clock", "Peak clock", "Parked / package" };
                string[] vals = { count + " cores", count == 0 ? "—" : (sum / count).ToString("0.00") + " GHz",
                    peak.ToString("0.00") + " GHz", parked + " · " + pkgPowerW.ToString("0.0") + " W" };
                for (int i = 0; i < 4; i++) {
                    int x = 10 + i * col;
                    using (Brush lb = new SolidBrush(VectorPowerHubForm.ColorTextDim))
                    using (Brush vb = new SolidBrush(i == 3 && parked > 0 ? VectorPowerHubForm.ColorAccentGold : VectorPowerHubForm.ColorTextWhite)) {
                        g.DrawString(labels[i], label, lb, x, 2);
                        g.DrawString(vals[i], value, vb, x, 28);
                    }
                }
            }
        }
    }
}
