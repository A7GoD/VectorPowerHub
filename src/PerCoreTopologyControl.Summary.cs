using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace VectorPowerHub {
    public partial class PerCoreTopologyControl : Control {
        private void DrawSummaryStrip(Graphics g, CpuTopology topo, int w, int sumH) {
            Rectangle sumRect = new Rectangle(0, 0, w - 1, sumH);
            using (GraphicsPath path = DarkCardPanel.GetRoundedPath(sumRect, 6)) {
                using (Brush b = new SolidBrush(Color.FromArgb(22, 25, 33))) {
                    g.FillPath(b, path);
                }
                using (Pen p = new Pen(VectorPowerHubForm.ColorBorder, 1f)) {
                    g.DrawPath(p, path);
                }
            }

            CpuCore peakCore = null;
            CpuCluster peakCluster = null;
            double peakGhz = 0.0;
            CpuCluster pCluster = null;
            CpuCluster eCluster = null;

            if (topo != null && topo.Clusters != null) {
                for (int c = 0; c < topo.Clusters.Count; c++) {
                    CpuCluster cluster = topo.Clusters[c];
                    if (cluster == null || cluster.Cores == null) continue;
                    if (cluster.EfficiencyClass > 0 && pCluster == null) pCluster = cluster;
                    else if (cluster.EfficiencyClass == 0 && eCluster == null) eCluster = cluster;

                    for (int k = 0; k < cluster.Cores.Count; k++) {
                        CpuCore core = cluster.Cores[k];
                        if (core.CurrentGhz > peakGhz) {
                            peakGhz = core.CurrentGhz;
                            peakCore = core;
                            peakCluster = cluster;
                        }
                    }
                }
            }
            if (pCluster == null && topo != null && topo.Clusters != null && topo.Clusters.Count > 0) pCluster = topo.Clusters[0];
            if (eCluster == null && topo != null && topo.Clusters != null && topo.Clusters.Count > 1) eCluster = topo.Clusters[1];

            int col1X = 14;
            int col2X = (w - 28) / 4 + 14;
            int col3X = ((w - 28) / 4) * 2 + 14;
            int col4X = ((w - 28) / 4) * 3 + 14;

            using (Font fLabel = new Font("Segoe UI", 8f, FontStyle.Bold))
            using (Font fVal = new Font("Consolas", 12f, FontStyle.Bold)) {
                // Col 1: Peak Core
                using (Brush bL = new SolidBrush(VectorPowerHubForm.ColorTextDim))
                using (Brush bV = new SolidBrush(VectorPowerHubForm.ColorAccentGold)) {
                    g.DrawString("⚡ PEAK BURST", fLabel, bL, col1X, 6);
                    string peakStr = "N/A";
                    if (peakCore != null) {
                        bool isPeakP = (peakCluster != null && peakCluster.EfficiencyClass > 0);
                        peakStr = string.Format("{0}-{1} ({2:0.00} GHz)", isPeakP ? "P" : "E", peakCore.Id, peakGhz);
                    }
                    g.DrawString(peakStr, fVal, bV, col1X, 22);
                }

                // Col 2: P-Core Cluster Avg
                using (Brush bL = new SolidBrush(VectorPowerHubForm.ColorTextDim))
                using (Brush bV = new SolidBrush(VectorPowerHubForm.ColorAccentCyan)) {
                    string lbl = "◆ P-CORES";
                    string val = "-- GHz Avg";
                    if (pCluster != null && pCluster.Cores != null && pCluster.Cores.Count > 0) {
                        double sum = 0;
                        for (int k = 0; k < pCluster.Cores.Count; k++) sum += pCluster.Cores[k].CurrentGhz;
                        lbl = string.Format("◆ {0} ({1}C)", (pCluster.EfficiencyClass > 0 ? "P-CORES" : "CORES"), pCluster.Cores.Count);
                        val = string.Format("{0:0.00} GHz Avg", sum / pCluster.Cores.Count);
                    }
                    g.DrawString(lbl, fLabel, bL, col2X, 6);
                    g.DrawString(val, fVal, bV, col2X, 22);
                }

                // Col 3: E-Core Cluster Avg
                using (Brush bL = new SolidBrush(VectorPowerHubForm.ColorTextDim))
                using (Brush bV = new SolidBrush(VectorPowerHubForm.ColorAccentGold)) {
                    string lbl = "✦ E-CORES";
                    string val = "-- GHz Avg";
                    if (eCluster != null && eCluster.Cores != null && eCluster.Cores.Count > 0) {
                        double sum = 0;
                        for (int k = 0; k < eCluster.Cores.Count; k++) sum += eCluster.Cores[k].CurrentGhz;
                        lbl = string.Format("✦ {0} ({1}C)", (eCluster.EfficiencyClass == 0 ? "E-CORES" : "CLUSTER 2"), eCluster.Cores.Count);
                        val = string.Format("{0:0.00} GHz Avg", sum / eCluster.Cores.Count);
                    }
                    g.DrawString(lbl, fLabel, bL, col3X, 6);
                    g.DrawString(val, fVal, bV, col3X, 22);
                }

                // Col 4: RAPL CPU Package Draw
                using (Brush bL = new SolidBrush(VectorPowerHubForm.ColorTextDim))
                using (Brush bV = new SolidBrush(VectorPowerHubForm.ColorAccentPurple)) {
                    g.DrawString("⚡ RAPL POWER", fLabel, bL, col4X, 6);
                    g.DrawString(string.Format("{0:0.0} W", pkgPowerW), fVal, bV, col4X, 22);
                }
            }
        }
    }
}
