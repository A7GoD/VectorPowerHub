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
        private void SelectProfile(string profileId) {
            currentSelectedGamingProfile = profileId;
            bridge.SetGamingProfile(profileId);
            if (currentSnapshot != null && currentSnapshot.IsGameMode) {
                currentSelectedProfile = profileId;
            } else if (!isAutoProfileSwitchingEnabled) {
                bridge.ApplyProfile(profileId);
                currentSelectedProfile = profileId;
            }
            UpdateProfileCardsVisualState();

            string name = "Snappy-Pacing";
            if (profileId == "clamped") name = "Sweet-Spot Efficiency (Optimal)";
            if (profileId == "cold") name = "Cold & Quiet (GPU 2100 MHz)";
            if (profileId == "guaranteed") name = "Efficient Guaranteed (Mode 6)";
            if (profileId == "battery") name = "Eco Battery (E-Cores + GPU 1200 MHz)";

            trayIcon.Text = string.Format("Vector Power Hub - {0} Active", name);

            if (currentSnapshot != null && currentSnapshot.IsGameMode) {
                ShowNotificationBalloon("In-Game Profile Switched", string.Format("Switched in-game profile to: {0}", name));
            } else if (isAutoProfileSwitchingEnabled) {
                ShowNotificationBalloon("Gaming Target Configured", string.Format("Selected '{0}' as designated gaming profile (Auto-Engages on Game Launch).", name));
            } else {
                ShowNotificationBalloon("Profile Switched", string.Format("Activated profile: {0}", name));
            }
        }

        private void SelectDesktopProfile(string profileId) {
            currentSelectedDesktopProfile = profileId;
            bridge.SetDesktopProfile(profileId);
            if (currentSnapshot != null && !currentSnapshot.IsGameMode && isAutoProfileSwitchingEnabled) {
                currentSelectedProfile = profileId;
            }
            UpdateAutoSwitchVisuals();
            UpdateProfileCardsVisualState();

            string desc = "Balanced Standby (EPP 50%, D3cold)";
            if (profileId == "powersaver" || profileId == "silent") desc = "Silent Power Saver (EPP 80%, No Boost, D3cold)";
            if (profileId == "cold") desc = "Cold & Quiet (GPU Clamped 2100 MHz)";
            if (profileId == "guaranteed") desc = "Efficient Guaranteed (EPP 25%, Boost Mode 6)";
            if (profileId == "battery") desc = "Eco Battery (E-Cores Only, No Boost, GPU 1200 MHz)";
            ShowNotificationBalloon("Game OFF Profile Changed", string.Format("Set Game OFF profile to: {0}", desc));
        }

        private void ToggleAutoProfileSwitching() {
            isAutoProfileSwitchingEnabled = !isAutoProfileSwitchingEnabled;
            bridge.SetAutoProfileSwitching(isAutoProfileSwitchingEnabled);
            UpdateAutoSwitchVisuals();

            if (isAutoProfileSwitchingEnabled) {
                string standbyDesc = (currentSelectedDesktopProfile == "powersaver" || currentSelectedDesktopProfile == "silent") ? "Silent Eco" : (currentSelectedDesktopProfile == "battery" ? "Eco Battery" : (currentSelectedDesktopProfile == "cold" ? "Cold" : (currentSelectedDesktopProfile == "guaranteed" ? "Eff Guaranteed" : "Balanced")));
                ShowNotificationBalloon("Auto-Profiles Enabled", string.Format("Game ON ➔ {0} | Game OFF ➔ {1} (D3cold)", currentSelectedGamingProfile.ToUpper(), standbyDesc));
            } else {
                ShowNotificationBalloon("Auto-Profiles Disabled", "Manual profile lock engaged. Auto-switching suspended.");
            }
        }

        private void UpdateAutoSwitchVisuals() {
            if (btnToggleAutoSwitch != null) {
                if (isAutoProfileSwitchingEnabled) {
                    btnToggleAutoSwitch.Text = "⚡ AUTO-SYNC: ON";
                    btnToggleAutoSwitch.ButtonColor = Color.FromArgb(14, 38, 26);
                    btnToggleAutoSwitch.BorderColor = ColorAccentGreen;
                    btnToggleAutoSwitch.TextColor = ColorAccentGreen;
                } else {
                    btnToggleAutoSwitch.Text = "⏸ AUTO-SYNC: OFF";
                    btnToggleAutoSwitch.ButtonColor = Color.FromArgb(32, 28, 16);
                    btnToggleAutoSwitch.BorderColor = ColorAccentGold;
                    btnToggleAutoSwitch.TextColor = ColorAccentGold;
                }
            }
            if (trayMenuAutoSwitch != null) {
                trayMenuAutoSwitch.Checked = isAutoProfileSwitchingEnabled;
            }

            if (trayMenuDesktopBalanced != null) trayMenuDesktopBalanced.Checked = (currentSelectedDesktopProfile == "desktop");
            if (trayMenuDesktopSilent != null) trayMenuDesktopSilent.Checked = (currentSelectedDesktopProfile == "powersaver" || currentSelectedDesktopProfile == "silent");
            if (trayMenuDesktopCold != null) trayMenuDesktopCold.Checked = (currentSelectedDesktopProfile == "cold");
            if (trayMenuDesktopGuaranteed != null) trayMenuDesktopGuaranteed.Checked = (currentSelectedDesktopProfile == "guaranteed");
            if (trayMenuDesktopBattery != null) trayMenuDesktopBattery.Checked = (currentSelectedDesktopProfile == "battery");

            if (lblFooterStatus != null) {
    bool onBattery = (SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline);
    string autoText = isAutoProfileSwitchingEnabled ? "Auto-Profiles: Active (Game Sync)" : "Auto-Profiles: Off (Manual Lock)";
    string warn = onBattery ? " | [WARNING] Background Polling Active on Battery (15W+ draw)!" : "";
    lblFooterStatus.Text = "v1.3.5 | Passive Game Detection Active | " + autoText + " | D3cold Safe Architecture" + warn;
    lblFooterStatus.ForeColor = onBattery ? Color.Orange : ColorTextDim;
}

            UpdateStartupVisuals();
        }

        private const string RunRegistryKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "VectorPowerHub";
    }
}


