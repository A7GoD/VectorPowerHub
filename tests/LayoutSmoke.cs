// Compile with src\*.cs /unsafe /main:VectorPowerHub.LayoutSmoke. Never show a window
// or run the production constructor: that starts telemetry and applies OS settings.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.IO;

namespace VectorPowerHub {
    internal static class LayoutSmoke {
        [STAThread]
        static void Main(string[] args) {
            VectorPowerHubForm.EnableTestDpi();
            CheckGameEvidence();
            CheckStartup();
            Application.EnableVisualStyles();
            using (var form = new VectorPowerHubForm(args[0])) { }
        }

        private static void CheckStartup() {
            dynamic scheduler = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", true));
            scheduler.Connect();
            string sid = System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
            dynamic task = StartupTask.CreateDefinition(scheduler, sid, Application.ExecutablePath);
            if (task.Settings.DisallowStartIfOnBatteries || task.Settings.StopIfGoingOnBatteries ||
                task.Settings.ExecutionTimeLimit != "PT0S" || task.Triggers[1].Delay != "PT10S" ||
                task.Actions[1].Arguments != "/minimized" || task.Actions[1].Path != Application.ExecutablePath ||
                task.Principal.RunLevel != 1) throw new Exception("Startup definition invalid");
            Console.WriteLine("Startup definition passed (not registered).");
        }

        private static void CheckGameEvidence() {
            const string store = @"C:\Program Files\WindowsApps\";
            if (GameEvidence.Matches("ChatGPT", store + @"OpenAI.ChatGPT\app\ChatGPT.exe", false) ||
                GameEvidence.Matches("chatgpt", store + @"OpenAI.ChatGPT\app\ChatGPT.exe", true) ||
                GameEvidence.Matches("Reader", store + @"Reader\Reader.exe", false) ||
                GameEvidence.Matches("DiscoveryTool", @"C:\Tools\DiscoveryTool.exe", false) ||
                GameEvidence.Matches("Client", @"C:\Tools\SteamLibraryManager\Client.exe", false) ||
                !GameEvidence.Matches("Discovery-d", @"D:\SteamLibrary\steamapps\common\The Finals\Discovery\Binaries\Win64\Discovery-d.exe", false) ||
                !GameEvidence.Matches("Example", store + @"Example\Example.exe", true) ||
                !GameEvidence.Matches("Example-Win64-Shipping", @"D:\Example\Example-Win64-Shipping.exe", false))
                throw new Exception("Game evidence regression");
            Console.WriteLine("8 game evidence cases passed.");
        }
    }

    public partial class VectorPowerHubForm {
        internal static void EnableTestDpi() { SetProcessDPIAware(); }
        internal VectorPowerHubForm(string output) {
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(1160, 760);
            BackColor = ColorBgMain;
            sysCpu = "Test processor";
            sysGpu = "Test graphics adapter";
            InitializeInterface();
            currentSelectedGamingProfile = "clamped";
            currentSelectedDesktopProfile = currentSelectedProfile = currentSnapshot.ActiveProfile = "battery";
            isAutoProfileSwitchingEnabled = true;
            UpdateProfileCardsVisualState();
            UpdateAutoSwitchVisuals();
            // Reparent into a standalone control for offscreen WinForms rendering.
            using (var host = new Panel { BackColor = ColorBgMain }) {
                while (Controls.Count > 0) host.Controls.Add(Controls[0]);
                foreach (int width in new[] { 720, 1160, 1276, 1600 }) {
                    host.Size = ClientSize = new Size(width, width == 720 ? 560 : width == 1276 ? 1476 : 760);
                    foreach (int count in new[] { 6, 24, 64 }) {
                        var cpu = new CpuTopology { TotalCores = count };
                        cpu.Clusters.Add(new CpuCluster(0, "Standard cores", 0));
                        if (count == 24) {
                            cpu.Clusters[0] = new CpuCluster(0, "Performance cores", 1);
                            cpu.Clusters.Add(new CpuCluster(1, "Efficiency cores", 0));
                        }
                        for (int i = 0; i < count; i++) {
                            var cluster = cpu.Clusters[count == 24 && i >= 8 ? 1 : 0];
                            cluster.Cores.Add(new CpuCore(i, cluster.EfficiencyClass) {
                                CurrentGhz = 2.25, CurrentUtil = 40, IsParked = i % 3 == 0 });
                        }
                        topologyControl.SetCoreData(cpu, 12);
                        for (int i = 0; i <= 60; i++) {
                            foreach (var cluster in cpu.Clusters)
                                foreach (var core in cluster.Cores)
                                    core.CurrentUtil = 45 + 35 * Math.Sin(i * 0.3 + core.Id);
                            history.Record(new HubTelemetrySnapshot { CpuPowerW = 12 + 5 * Math.Sin(i),
                                GpuPowerW = 70 + 20 * Math.Cos(i * 0.25) }, cpu, i);
                        }
                        telemetry.UpdateData(new HubTelemetrySnapshot { CpuPowerW = 12, GpuPowerW = 120,
                            PCoreGhz = 2.25, ECoreGhz = 2, GpuClockMhz = 2200, GpuTempC = 70, GpuUtilPct = 99,
                            GpuStatus = "External display" }, cpu, 215, true);
                        foreach (int tab in new[] { 0, 1, 2, 3 }) {
                            SelectView(Math.Min(tab, 2));
                            if (tab == 3) ToggleTopologyTuningDrawer();
                            host.PerformLayout();
                            if (topologyControl.Visible && topologyControl.Height < topologyControl.ContentHeight(topologyControl.Width))
                                throw new Exception("Core rows clipped");
                            if (tab == 3 && topologyControl.Top < panelTopologyTuningDrawer.Bottom)
                                throw new Exception("Drawer overlaps core rows");
                            if (viewport.HorizontalScroll.Visible) throw new Exception("Horizontal overflow: " + tab + " " + width);
                            if (width == 1276 && count == 24 && (!history.Visible ||
                                history.Top <= viewport.Bottom || history.Bottom > panelFooter.Top))
                                throw new Exception("Tall window layout lost history or overlaps content");
                            if (count == 24) using (var image = new Bitmap(width, host.Height)) {
                                host.DrawToBitmap(image, host.ClientRectangle);
                                image.Save(Path.Combine(output, "vph-" + width + "-" + tab + ".png"), ImageFormat.Png);
                            }
                            if (tab == 3) ToggleTopologyTuningDrawer();
                        }
                    }
                }
            }
            Console.WriteLine("48 layout cases passed.");
        }
    }
}
