using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace VectorPowerHub {
    public partial class PerCoreTopologyControl {
        private void DrawCore(Graphics g, int x, int y, int w, int height, CpuCore core, Color accent) {
            if (core == null) return;
            bool parked = core.IsParked;
            Color active = parked ? VectorPowerHubForm.ColorTextDim : accent;
            using (GraphicsPath path = DarkCardPanel.GetRoundedPath(new Rectangle(x, y, w - 1, height - 1), 5))
            using (Brush bg = new SolidBrush(parked ? Color.FromArgb(16, 18, 24) : Color.FromArgb(24, 27, 35)))
            using (Pen border = new Pen(parked ? Color.FromArgb(35, 38, 46) : Color.FromArgb(48, 52, 64)))
            using (Brush stripe = new SolidBrush(active)) {
                g.FillPath(bg, path); g.DrawPath(border, path);
                g.FillRectangle(stripe, x, y + 5, 3, height - 11);
            }
            using (Font name = HubFont.Text(-1))
            using (Font clock = HubFont.Value(2))
            using (Brush muted = new SolidBrush(VectorPowerHubForm.ColorTextDim))
            using (Brush val = new SolidBrush(VectorPowerHubForm.ColorTextWhite))
            using (Brush sb = new SolidBrush(active)) {
                g.DrawString("CPU " + core.Id, name, muted, x + 8, y + 4);
                string load = core.CurrentUtil.ToString("0") + "%";
                float right = x + w - 7 - g.MeasureString(load, name).Width;
                if (!parked && right > x + 73) g.DrawString(load, name, sb, right, y + 4);
                g.DrawString(parked ? "Parked" : core.CurrentGhz.ToString("0.00") + " GHz", parked ? name : clock, parked ? sb : val, x + 8, y + 28);
            }
            if (height >= 94 && History != null) {
                var area = new Rectangle(x + 9, y + 60, w - 18, height - 70);
                using (var grid = new Pen(VectorPowerHubForm.ColorBorder)) {
                    g.DrawLine(grid, area.Left, area.Top, area.Right, area.Top);
                    g.DrawLine(grid, area.Left, area.Bottom, area.Right, area.Bottom);
                }
                History.Plot(g, area, accent, core, 100, false);
                return;
            }
            int barW = Math.Max(1, w - 16), barY = y + height - 5;
            using (Brush bg = new SolidBrush(Color.FromArgb(13, 15, 20)))
            using (Brush fill = new SolidBrush(active)) {
                g.FillRectangle(bg, x + 8, barY, barW, 2);
                int amount = (int)(Math.Max(0, Math.Min(100, core.CurrentUtil)) * barW / 100.0);
                if (!parked && amount > 0) g.FillRectangle(fill, x + 8, barY, amount, 2);
            }
        }
    }
}
