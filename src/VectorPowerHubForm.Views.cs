using System;
using System.Drawing;
using System.Windows.Forms;

namespace VectorPowerHub {
    public partial class VectorPowerHubForm {
        private Label profileHeading, gamingHeading, idleHeading;
        private const int ProfileHeaderHeight = 34;

        private Label ProfileHeading(string text, ContentAlignment align) {
            var label = new Label { Text = text, TextAlign = align,
                ForeColor = ColorTextDim, Font = HubFont.Text(-1, true) };
            Controls.Add(label);
            return label;
        }

        private void BuildProfilesView() {
            profileHeading = ProfileHeading("Profile", ContentAlignment.MiddleLeft);
            gamingHeading = ProfileHeading("Gaming", ContentAlignment.MiddleCenter);
            idleHeading = ProfileHeading("Idle", ContentAlignment.MiddleCenter);
            panelProfilesView = new Panel { BackColor = ColorBgMain };
            cardProfileSnappy = new ProfileCard("Snappy-Pacing", "Uncapped CPU clocks, EPP 30%",
                ColorAccentCyan, "Balanced", (s,e) => SelectProfile("snappy"), (s,e) => SelectDesktopProfile("desktop"));
            cardProfileEfficiency = new ProfileCard("Sweet-Spot Efficiency",
                string.Format("P-core {0} MHz, E-core {1} MHz", PowerCoreEngine.ClampedPCoreMhz, PowerCoreEngine.ClampedECoreMhz),
                ColorAccentGold, "Power saver", (s,e) => SelectProfile("clamped"), (s,e) => SelectDesktopProfile("powersaver"));
            cardProfileCold = new ProfileCard("Cold & Quiet", "GPU limit 2100 MHz, EPP 65%",
                ColorAccentBlue, "Cold & Quiet", (s,e) => SelectProfile("cold"), (s,e) => SelectDesktopProfile("cold"));
            cardProfileGuaranteed = new ProfileCard("Efficient Guaranteed", "Boost mode 6, EPP 25%",
                ColorAccentPurple, "Efficient Guaranteed", (s,e) => SelectProfile("guaranteed"), (s,e) => SelectDesktopProfile("guaranteed"));
            cardProfileBattery = new ProfileCard("Eco Battery", "Boost off, EPP 100%, GPU 1200 MHz",
                ColorAccentGreen, "Eco Battery", (s,e) => SelectProfile("battery"), (s,e) => SelectDesktopProfile("battery"));
            panelProfilesView.Controls.AddRange(new Control[] { cardProfileSnappy, cardProfileEfficiency,
                cardProfileCold, cardProfileGuaranteed, cardProfileBattery });
            InitializeCustomTunerPanel();
        }

        private void BuildViewsAndFooter() {
            InitializeBenchmarkPanel();
            InitializeTopologyPanel();
            panelFooter = new Panel { Dock = DockStyle.Bottom, Height = 52, BackColor = Color.FromArgb(14, 15, 20) };
            lblFooterStatus = new Label {
                Font = HubFont.Text(-1), ForeColor = ColorTextDim,
                AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft
            };
            btnOpenTuner = new GlowButton { Text = "Hardware tuner" };
            btnOpenTuner.Click += (s, e) => ToggleCustomTuner();
            btnFooterTray = new GlowButton { Text = "Hide to tray" };
            btnFooterTray.Click += (s, e) => MinimizeToTray();
            btnFooterExit = new GlowButton { Text = "Exit" };
            btnFooterExit.Click += (s, e) => ExitApplication();
            panelFooter.Controls.AddRange(new Control[] { lblFooterStatus, btnOpenTuner, btnFooterTray, btnFooterExit });
            Controls.Add(panelFooter);
        }
    }
}
