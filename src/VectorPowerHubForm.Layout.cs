using System;
using System.Drawing;
using System.Windows.Forms;

namespace VectorPowerHub {
    public partial class VectorPowerHubForm {
        private bool drawerOpen;
        private CpuTopology displayedTopology;

        private void PerformResponsiveLayout() {
            int w = ClientSize.Width, h = ClientSize.Height;
            if (w < 600 || h < 400 || WindowState == FormWindowState.Minimized) return;
            SuspendLayout();
            viewport.SuspendLayout();
            try {
                int pad = w < 900 ? 10 : 18;
                int width = w - 2 * pad;
                lblSubtitle.SetBounds(pad, 0, width - 332, 44);
                lblProfileBadge.SetBounds(w - pad - 322, 6, 322, 32);
                telemetry.SetBounds(pad, 44, width, 176);
                panelTabStrip.SetBounds(pad, 230, width, 38);
                int step = Math.Min(142, (width - 156) / 5);
                btnTabTopology.Text = step < 132 ? "Topology" : "CPU topology";
                for (int i = 0; i < tabs.Length; i++) tabs[i].SetBounds(i * step, 0, step - 4, 38);
                btnTabOptimizations.SetBounds(width - 148 - 2 * step, 1, step - 6, 36);
                btnTabTrends.SetBounds(width - 148 - step, 1, step - 6, 36);
                btnToggleAutoSwitch.SetBounds(width - 148, 1, 148, 36);

                int height = h - 278 - panelFooter.Height - 10;
                int target = currentTabIndex == 2 ? topologyControl.ContentHeight(width) + 38 +
                    (drawerOpen ? 196 : 0) : 484;
                int extra = height - target;
                int historyHeight = extra >= 192 ? extra - 10 : 0;
                if (currentTabIndex == 2 && historyHeight > 240)
                    historyHeight -= Math.Min(historyHeight - 190, Math.Min(280, extra / 2));
                int pageHeight = historyHeight > 0 ? height - historyHeight - 10 : height;
                history.Visible = historyHeight > 0;
                if (historyHeight > 0) history.SetBounds(pad, 288 + pageHeight, width, historyHeight);
                bool profiles = currentTabIndex == 0;
                profileHeading.Visible = gamingHeading.Visible = idleHeading.Visible = profiles;
                if (profiles) {
                    pageHeight -= ProfileHeaderHeight;
                    int right = pad + width - (pageHeight < 354 ? SystemInformation.VerticalScrollBarWidth : 0);
                    profileHeading.SetBounds(pad + 18, 278, 200, ProfileHeaderHeight);
                    gamingHeading.SetBounds(right - ProfileCard.GamingOffset - 50, 278, 100, ProfileHeaderHeight);
                    idleHeading.SetBounds(right - ProfileCard.IdleOffset - 50, 278, 100, ProfileHeaderHeight);
                }
                viewport.SetBounds(pad, profiles ? 278 + ProfileHeaderHeight : 278, width, pageHeight);
                LayoutPage(width, pageHeight);
                btnFooterExit.SetBounds(w - pad - 68, 9, 68, 34);
                btnFooterTray.SetBounds(btnFooterExit.Left - 122, 9, 114, 34);
                btnOpenTuner.SetBounds(btnFooterTray.Left - 170, 9, 162, 34);
                lblFooterStatus.SetBounds(pad, 0, btnOpenTuner.Left - 2 * pad, 52);
                LayoutTuner(w, h);
            } finally {
                viewport.ResumeLayout(true);
                ResumeLayout(true);
            }
        }

        private void LayoutPage(int width, int height) {
            int drawerHeight = drawerOpen ? 196 : 0;
            int top = 38 + drawerHeight;
            int minimum = currentTabIndex == 0 ? 354 : currentTabIndex == 1 ? 345 :
                top + topologyControl.ContentHeight(width);
            int pageWidth = width - (minimum > height ? SystemInformation.VerticalScrollBarWidth : 0);
            if (currentTabIndex == 2) minimum = top + topologyControl.ContentHeight(pageWidth);
            int pageHeight = Math.Max(height, minimum);
            Panel page = currentTabIndex == 0 ? panelProfilesView :
                currentTabIndex == 1 ? panelBenchmarkView : panelTopologyView;
            page.SuspendLayout();
            try {
                page.Bounds = new Rectangle(viewport.AutoScrollPosition, new Size(pageWidth, pageHeight));
                if (currentTabIndex == 0) {
                    int row = Math.Min(98, (pageHeight + 6) / 5);
                    for (int i = 0; i < page.Controls.Count; i++)
                        page.Controls[i].SetBounds(0, row * i, pageWidth, row - 6);
                } else if (currentTabIndex == 1) {
                    int extra = pageWidth < 960 ? 28 : 0;
                    chkFilterOutliers.Text = pageWidth < 760 ? "Exclude outliers" : "Exclude power drops and loading freezes";
                    lblBenchHeader.Top = 1;
                    lblBenchSub.Top = 30;
                    lblOutlierAlertPill.Top = 149 + extra;
                    lblBenchStatus.SetBounds(extra == 0 ? 490 : 14, extra == 0 ? 96 : 128,
                        pageWidth - (extra == 0 ? 504 : 28), 26);
                    benchProgressBar.SetBounds(14, 132 + extra, pageWidth - 28, 12);
                    benchResultsGrid.SetBounds(14, 182 + extra, pageWidth - 28, pageHeight - 182 - extra);
                } else {
                    btnToggleTopologyTuning.Width = pageWidth;
                    panelTopologyTuningDrawer.Width = pageWidth;
                    if (drawerOpen) LayoutDrawer(pageWidth);
                    topologyControl.SetBounds(0, top, pageWidth, pageHeight - top);
                }
            } finally { page.ResumeLayout(true); }
        }

        private void LayoutDrawer(int width) {
            int step = (width - 20) / 3;
            var labels = new[] { lblDrawerPcoreVal, lblDrawerEcoreVal, lblDrawerEppVal, lblDrawerBoostVal, lblDrawerGpuVal };
            Control[] fields = { trackDrawerPcore, trackDrawerEcore, trackDrawerEpp, comboDrawerBoost, trackDrawerGpu };
            for (int i = 0; i < labels.Length; i++) {
                int x = 12 + step * (i % 3);
                labels[i].AutoSize = false;
                labels[i].AutoEllipsis = true;
                labels[i].SetBounds(x, i < 3 ? 6 : 94, step - 12, 24);
                fields[i].SetBounds(x, i < 3 ? 32 : 120, step - 12, fields[i].Height);
            }
            btnDrawerApply.SetBounds(12 + 2 * step, 118, step - 12, 36);
        }

        private void LayoutTuner(int w, int h) {
            int width = Math.Min(920, w - 24);
            panelCustomTuner.SetBounds((w - width) / 2, (h - 500) / 2, width, 500);
            int col = (width - 76) / 2;
            lblTunerTitle.Width = width - 340;
            comboTunerTarget.Left = width - 300;
            btnResetTunerTarget.Left = width - 110;
            lblPcoreVal.Width = trackPcore.Width = lblEppVal.Width = trackEpp.Width = col;
            foreach (Control c in new Control[] { lblEcoreVal, trackEcore, lblBoostModeVal, comboBoostMode }) {
                c.Left = width / 2 + 10;
                c.Width = col;
            }
            lblGpuClockLimitVal.Width = trackGpuClock.Width = lblCustomTunerHint.Width = width - 56;
        }
    }
}
