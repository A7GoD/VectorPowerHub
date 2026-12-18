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
        // -----------------------------------------------------------------------------------------
        [STAThread]
        public static void Main(string[] args) {
            // The MSI runs this after copying the executable. Never start the UI or engine here.
            if (args != null && args.Length > 0 && args[0] == "/register-startup") {
                try {
                    if (args.Length != 2) throw new ArgumentException();
                    StartupTask.Configure(true, args[1]);
                } catch (Exception) { Environment.ExitCode = 1; }
                return;
            }
            RunHub(args);
        }

        private static void RunHub(string[] args) {
            int initialTab = 0;
            bool startMinimized = false;
            bool savedStartMin;
            int savedLastTab;
            if (PowerCoreEngine.TryLoadGuiSettings(out savedStartMin, out savedLastTab)) {
                startMinimized = savedStartMin;
                if (savedLastTab >= 0 && savedLastTab <= 2) initialTab = savedLastTab;
            }

            if (args != null && args.Length > 0) {
                for (int i = 0; i < args.Length; i++) {
                    string a = args[i].ToLowerInvariant();
                    if (a == "/minimized" || a == "--minimized" || a == "/tray" || a == "--tray" || a == "/startup" || a == "--startup") {
                        startMinimized = true;
                    }
                }
                if (args[0] == "/test" || args[0] == "--test") {
                    Console.WriteLine("[TEST] Starting VectorPowerHubForm headless verification...");
                    using (VectorPowerHubForm form = new VectorPowerHubForm()) {
                        Thread.Sleep(1200);
                        form.OnTelemetryTick(null, EventArgs.Empty);
                        HubTelemetrySnapshot s = form.currentSnapshot;
                        Console.WriteLine("[TEST] Telemetry Snapshot:");
                        Console.WriteLine(string.Format("  In-Game FPS: {0}", s.Fps > 0.1 ? string.Format("{0:0.0} FPS", s.Fps) : "not captured (no frame-rate source)"));
                        Console.WriteLine(string.Format("  CPU Package Power: {0:0.0} W (P-Core: {1:0.00} GHz | E-Core: {2:0.00} GHz)", s.CpuPowerW, s.PCoreGhz, s.ECoreGhz));
                        Console.WriteLine(string.Format("  GPU Dynamic Draw: {0:0.0} W (Clock: {1} MHz | Temp: {2} C | Util: {3}%)", s.GpuPowerW, s.GpuClockMhz, s.GpuTempC, s.GpuUtilPct));
                        Console.WriteLine(string.Format("  Total Platform Draw: {0:0.0} W / {1:0.0} W Ceiling", s.TotalPlatformPowerW, PowerCoreEngine.Instance.PlatformPowerCeilingW));
                        Console.WriteLine(string.Format("  GPU Status Badge: {0}", s.GpuStatus));
                        Console.WriteLine(string.Format("  Display Attached: {0} ({1})", s.IsNvidiaDisplayAttached, s.NvidiaMonitorName));
                        Console.WriteLine(string.Format("  Active Profile: {0}", form.currentSelectedProfile));
                        PowerCoreEngine.Instance.SaveUserSettings();
                        Console.WriteLine(string.Format("  Config Persisted: {0} (Exists: {1})", PowerCoreEngine.SettingsFilePath, File.Exists(PowerCoreEngine.SettingsFilePath)));
                        Console.WriteLine("[TEST] VectorPowerHubForm verification completed successfully!");
                    }
                    return;
                }
                if (args[0] == "/render" || args[0] == "/screenshot") {
                    string outDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "previews");
                    if (!Directory.Exists(outDir)) { Directory.CreateDirectory(outDir); }
                    for (int t = 0; t <= 2; t++) {
                        using (VectorPowerHubForm form = new VectorPowerHubForm(t)) {
                            form.StartPosition = FormStartPosition.Manual;
                            form.Location = new Point(-2000, -2000);
                            form.Show();
                            Application.DoEvents();
                            Thread.Sleep(2200);
                            form.OnTelemetryTick(null, EventArgs.Empty);
                            // The benchmark grid is rendered with its real (empty) state: no
                            // sample data is fabricated for preview screenshots.
                            Application.DoEvents();

                            Bitmap bmp = new Bitmap(form.Width, form.Height);
                            using (Graphics g = Graphics.FromImage(bmp)) {
                                g.Clear(VectorPowerHubForm.ColorBgMain);
                                RenderControlHierarchy(form, g, Point.Empty);
                            }
                            string outName = Path.Combine(outDir, string.Format("tab{0}_preview.png", t));
                            bmp.Save(outName, System.Drawing.Imaging.ImageFormat.Png);
                            Console.WriteLine(string.Format("[SCREENSHOT] Saved tab {0} to {1}", t, outName));
                            // Hide instead of Close: closing routes through ExitApplication and
                            // would terminate the offscreen renderer before the next tab.
                            form.Hide();
                        }
                    }
                    return;
                }
                if (args[0] == "/tab2" || args[0] == "/topology" || (args.Length > 1 && args[0] == "/tab" && args[1] == "2")) {
                    initialTab = 2;
                } else if (args[0] == "/tab1" || args[0] == "/bench" || (args.Length > 1 && args[0] == "/tab" && args[1] == "1")) {
                    initialTab = 1;
                }
            }
            bool createdNew = false;
            using (Mutex appMutex = new Mutex(true, "VectorPowerHub_SingleInstance_Mutex_v2", out createdNew)) {
                if (!createdNew) {
                    if (args != null && args.Length > 0 && (args[0] == "/test" || args[0] == "--test")) {
                        return;
                    }
                    // Another instance is already running!
                    bool isAutomatedStartup = false;
                    if (args != null && args.Length > 0) {
                        for (int i = 0; i < args.Length; i++) {
                            string a = args[i].ToLowerInvariant();
                            if (a == "/minimized" || a == "--minimized" || a == "/tray" || a == "--tray" || a == "/startup" || a == "--startup") {
                                isAutomatedStartup = true;
                            }
                        }
                    }

                    if (!isAutomatedStartup) {
                        try {
                            using (EventWaitHandle wakeEvent = EventWaitHandle.OpenExisting("VectorPowerHub_WakeEvent_v2")) {
                                wakeEvent.Set();
                            }
                        } catch { }

                        try {
                            if (WM_SHOW_HUB != 0) {
                                PostMessage((IntPtr)HWND_BROADCAST, WM_SHOW_HUB, IntPtr.Zero, IntPtr.Zero);
                            }
                        } catch { }

                        try {
                            Process current = Process.GetCurrentProcess();
                            foreach (Process p in Process.GetProcessesByName(current.ProcessName)) {
                                if (p.Id != current.Id) {
                                    if (p.MainWindowHandle != IntPtr.Zero) {
                                        ShowWindow(p.MainWindowHandle, SW_RESTORE);
                                        SetForegroundWindow(p.MainWindowHandle);
                                    }
                                    break;
                                }
                            }
                        } catch { }
                    }

                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                if (!File.Exists(PowerCoreEngine.SettingsFilePath)) {
                    int chosen = ShowPowerCeilingPrompt(PowerCoreEngine.Instance.PlatformPowerCeilingW);
                    PowerCoreEngine.Instance.PlatformPowerCeilingW = chosen;
                }
                Application.Run(new VectorPowerHubForm(initialTab, startMinimized));
                GC.KeepAlive(appMutex);
            }
        }

    }
}
