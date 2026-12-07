using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace VectorPowerHub {
    public partial class VectorPowerHubForm : Form {
        private void BuildProfilesView() {
            // 5. VIEW 1: PROFILE SELECTION CARDS
            // =========================================================================
            panelProfilesView = new Panel();
            panelProfilesView.BackColor = ColorBgMain;

            cardProfileSnappy = new ProfileCard(
                "⚡ Snappy-Pacing",
                "COMPETITIVE MAX FPS (DEFAULT)",
                ColorAccentCyan,
                new string[] {
                    "• Boost Mode 4 (Eff. Aggressive)",
                    "• Unbounded Freq (Uncapped Peak)",
                    "• EPP 30% (Eager GPU Power)",
                    "• Full 100% Dynamic Headroom",
                    "• Instant draw-call response",
                    "• Default competitive esports"
                },
                "ACTIVE",
                true
            );
            cardProfileSnappy.GamingTargetClicked += (s, e) => SelectProfile("snappy");
            cardProfileSnappy.IdleTargetClicked += (s, e) => SelectDesktopProfile("desktop");
            cardProfileSnappy.ProfileClicked += (s, e) => SelectProfile("snappy");

            cardProfileEfficiency = new ProfileCard(
                "✦ Sweet-Spot Efficiency",
                "CLAMPED High Efficiency (OPTIMAL CEILING)",
                ColorAccentGold,
                new string[] {
                    "• P-Core Efficiency Clamp (85%)",
                    "• E-Core Efficiency Clamp (70%)",
                    "• Optimal CPU Ceiling (Zero Starve)",
                    "• 100% Guaranteed GPU Headroom",
                    "• Rock-solid frame pacing",
                    "• Ideal for heavy AAA titles"
                },
                "APPLY PROFILE",
                false
            );
            cardProfileEfficiency.GamingTargetClicked += (s, e) => SelectProfile("clamped");
            cardProfileEfficiency.IdleTargetClicked += (s, e) => SelectDesktopProfile("powersaver");
            cardProfileEfficiency.ProfileClicked += (s, e) => SelectProfile("clamped");

            cardProfileCold = new ProfileCard(
                "❄ Cold & Quiet",
                "GPU-SHIFT 2100 MHz (74°C)",
                ColorAccentBlue,
                new string[] {
                    "• GPU Clamped (High Acoustic Efficiency)",
                    "• Boost Mode 3 (Efficient Enabled)",
                    "• EPP: 65% (Relaxed Ramp / Silent)",
                    "• Sub-74°C Sustained GPU Temp",
                    "• Ultra-Quiet Acoustic Profile",
                    "• Perfect for stealth sessions"
                },
                "APPLY PROFILE",
                false
            );
            cardProfileCold.GamingTargetClicked += (s, e) => SelectProfile("cold");
            cardProfileCold.IdleTargetClicked += (s, e) => SelectDesktopProfile("cold");
            cardProfileCold.ProfileClicked += (s, e) => SelectProfile("cold");

            cardProfileGuaranteed = new ProfileCard(
                "★ Efficient Guaranteed",
                "MODE 6 AT GUARANTEED (PEAK IPC)",
                ColorAccentPurple,
                new string[] {
                    "• Boost Mode 6 (Efficient Guaranteed)",
                    "• Unbounded Freq (Uncapped Peak)",
                    "• EPP 25% (Ultra-Responsive Bias)",
                    "• Full 100% Dynamic Headroom",
                    "• Sustained peak IPC headroom",
                    "• Benchmark validated profile"
                },
                "APPLY PROFILE",
                false
            );
            cardProfileGuaranteed.GamingTargetClicked += (s, e) => SelectProfile("guaranteed");
            cardProfileGuaranteed.IdleTargetClicked += (s, e) => SelectDesktopProfile("guaranteed");
            cardProfileGuaranteed.ProfileClicked += (s, e) => SelectProfile("guaranteed");

            cardProfileBattery = new ProfileCard(
                "🔋 Eco Battery",
                "E-CORES ONLY • NO BOOST • GPU 1200 MHz",
                ColorAccentGreen,
                new string[] {
                    "• Boost Mode 0 (Turbo Disabled)",
                    "• P-Cores Parked (Work -> E-Cores)",
                    "• EPP 100% (Max Energy Saving)",
                    "• GPU Clamped (300–1200 MHz)",
                    "• D3cold Safe + Deep C-States",
                    "• Ideal for battery & video"
                },
                "APPLY PROFILE",
                false
            );
            cardProfileBattery.GamingTargetClicked += (s, e) => SelectProfile("battery");
            cardProfileBattery.IdleTargetClicked += (s, e) => SelectDesktopProfile("battery");
            cardProfileBattery.ProfileClicked += (s, e) => SelectProfile("battery");

            panelProfilesView.Controls.Add(cardProfileSnappy);
            panelProfilesView.Controls.Add(cardProfileEfficiency);
            panelProfilesView.Controls.Add(cardProfileCold);
            panelProfilesView.Controls.Add(cardProfileGuaranteed);
            panelProfilesView.Controls.Add(cardProfileBattery);
            this.Controls.Add(panelProfilesView);

            // Custom Tuner Overlay
            InitializeCustomTunerPanel();

            // =========================================================================

        }

        private void BuildViewsAndFooter() {
            // 6. VIEW 2: AUTOMATED BENCHMARK PANEL
            // =========================================================================
            InitializeBenchmarkPanel();

            // =========================================================================
            // 7. VIEW 3: PER-CORE TOPOLOGY & INTEGRATED HARDWARE TUNER
            // =========================================================================
            InitializeTopologyPanel();

            // =========================================================================
            // 8. FOOTER PANEL (Bottom 46px)
            // =========================================================================
            panelFooter = new Panel();
            panelFooter.Dock = DockStyle.Bottom;
            panelFooter.Height = 52;
            panelFooter.BackColor = Color.FromArgb(14, 15, 20);

            lblFooterStatus = new Label();
            lblFooterStatus.Text = "v1.3.5  |  Passive Game Detection Active  |  Telemetry: 750ms  |  D3cold Safe Architecture  |  External Display Aware";
            lblFooterStatus.Font = new Font("Segoe UI", 8.25f, FontStyle.Regular);
            lblFooterStatus.ForeColor = ColorTextDim;
            lblFooterStatus.Location = new Point(16, 17);
            lblFooterStatus.AutoSize = true;

            btnOpenTuner = new GlowButton();
            btnOpenTuner.Text = "⚙ Hardware Tuner";
            btnOpenTuner.Size = new Size(180, 34);
            btnOpenTuner.ButtonColor = ColorCardBg;
            btnOpenTuner.BorderColor = ColorAccentPurple;
            btnOpenTuner.TextColor = ColorAccentPurple;
            btnOpenTuner.Click += (s, e) => ToggleCustomTuner();

            btnFooterTray = new GlowButton();
            btnFooterTray.Text = "▼ Tray";
            btnFooterTray.Size = new Size(95, 34);
            btnFooterTray.ButtonColor = ColorCardBg;
            btnFooterTray.BorderColor = ColorBorder;
            btnFooterTray.TextColor = ColorTextWhite;
            btnFooterTray.Click += (s, e) => MinimizeToTray();

            btnFooterExit = new GlowButton();
            btnFooterExit.Text = "✕ Exit";
            btnFooterExit.Size = new Size(80, 34);
            btnFooterExit.ButtonColor = ColorCardBg;
            btnFooterExit.BorderColor = ColorAccentRed;
            btnFooterExit.TextColor = ColorAccentRed;
            btnFooterExit.Click += (s, e) => ExitApplication();

            panelFooter.Controls.Add(lblFooterStatus);
            panelFooter.Controls.Add(btnOpenTuner);
            panelFooter.Controls.Add(btnFooterTray);
            panelFooter.Controls.Add(btnFooterExit);
            this.Controls.Add(panelFooter);

        }
    }
}


