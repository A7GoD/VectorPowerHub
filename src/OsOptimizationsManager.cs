using System;
using System.IO;
using System.Diagnostics;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace VectorPowerHub {
    public class OsOptimizationsConfig {
        public int WifiMimoMode { get; set; }
        public bool WifiThroughputBooster { get; set; }
        public bool WifiEee { get; set; }
        public bool WifiPacketCoalescing { get; set; }
        public bool UsbSelectiveSuspend { get; set; }
        public int AudioIdleTimeout { get; set; }
        public int PcieAspm { get; set; }
        public int DiskSleepTimeout { get; set; }
        public bool NvmeNoppme { get; set; }
        public bool DisableBloatware { get; set; }

        public int ProcAutoActivityWindow { get; set; }
        public int CoreParkingThreshold { get; set; }
        public int ProcPerfIncreaseThreshold { get; set; }
        public int CoreParkingDecreasePolicy { get; set; }
        public int ProcPerfDecreaseThreshold { get; set; }
        public int CoreParkingIncreaseTime { get; set; }
        public int HibernateAfterSleep { get; set; }
        public int AutonomousHwp { get; set; }
        public int IntelGraphicsPowerPlan { get; set; }

        public OsOptimizationsConfig() {
            WifiMimoMode = 0;
            WifiThroughputBooster = true;
            WifiEee = true;
            WifiPacketCoalescing = true;
            UsbSelectiveSuspend = true;
            AudioIdleTimeout = 5;
            PcieAspm = 2;
            DiskSleepTimeout = 60;
            NvmeNoppme = true;
            DisableBloatware = true;

            ProcAutoActivityWindow = 2000000;
            CoreParkingThreshold = 85;
            ProcPerfIncreaseThreshold = 90;
            CoreParkingDecreasePolicy = 0;
            ProcPerfDecreaseThreshold = 5;
            CoreParkingIncreaseTime = 4;
            HibernateAfterSleep = 0;
            AutonomousHwp = 1;
            IntelGraphicsPowerPlan = 0;
        }
    }

    public static class OsOptimizationsManager {
        public static OsOptimizationsConfig Config = new OsOptimizationsConfig();

        // The hub always activates the Balanced scheme, so tweaks are written there only.
        // Applying to every scheme tripled the powercfg process count on each launch.
        private const string ActiveScheme = "381b4222-f694-41f0-9685-ff5bb260df2e";

        private static string GetConfigPath() {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VectorPowerHub");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            return Path.Combine(dir, "os_optimizations.json");
        }

        public static void Load() {
            try {
                string path = GetConfigPath();
                if (File.Exists(path)) {
                    JavaScriptSerializer js = new JavaScriptSerializer();
                    Config = js.Deserialize<OsOptimizationsConfig>(File.ReadAllText(path));
                }
            } catch { }
        }

        public static void Save() {
            try {
                JavaScriptSerializer js = new JavaScriptSerializer();
                File.WriteAllText(GetConfigPath(), js.Serialize(Config));
            } catch { }
        }

        private static int Clamp(int value, int min, int max) {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        public static void ApplyAll() {
            Load();
            try {
                string s = ActiveScheme;

                // 1. Wi-Fi: power save while idle, full throughput while in use.
                string mimo = Config.WifiMimoMode == 0 ? "Auto SMPS" : (Config.WifiMimoMode == 1 ? "Static SMPS" : "No SMPS");
                string tb = Config.WifiThroughputBooster ? "Enabled" : "Disabled";
                string eee = Config.WifiEee ? "Enabled" : "Disabled";
                string pc = Config.WifiPacketCoalescing ? "Enabled" : "Disabled";

                string script = "$a = Get-NetAdapter | ? {$_.InterfaceDescription -match 'BE1750|Killer|Wi-Fi|Wireless'}; if($a){ Set-NetAdapterAdvancedProperty -Name $a.Name -DisplayName 'MIMO Power Save Mode' -DisplayValue '" + mimo + "' -ErrorAction SilentlyContinue; Set-NetAdapterAdvancedProperty -Name $a.Name -DisplayName 'Throughput Booster' -DisplayValue '" + tb + "' -ErrorAction SilentlyContinue; Set-NetAdapterAdvancedProperty -Name $a.Name -DisplayName 'Energy Efficient Ethernet' -DisplayValue '" + eee + "' -ErrorAction SilentlyContinue; Set-NetAdapterAdvancedProperty -Name $a.Name -DisplayName 'Packet Coalescing' -DisplayValue '" + pc + "' -ErrorAction SilentlyContinue; };";

                // 2. Background lighting/audio services only. Xbox Gaming Services are left alone
                //    (they power Game Pass / Xbox app titles) and are restored to Manual if an
                //    earlier build had disabled them.
                if (Config.DisableBloatware) {
                    script += " 'LightKeeperService', 'Mystic_Light_Service', 'LEDKeeper2', 'NahimicService' | % { Stop-Service $_ -Force -ErrorAction SilentlyContinue; Set-Service $_ -StartupType Disabled -ErrorAction SilentlyContinue };";
                }
                script += " 'GamingServices', 'GamingServicesNet' | % { $svc = Get-Service $_ -ErrorAction SilentlyContinue; if ($svc -and $svc.StartType -eq 'Disabled') { Set-Service $_ -StartupType Manual -ErrorAction SilentlyContinue } };";

                ProcessStartInfo psi = new ProcessStartInfo("powershell", "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -Command \"" + script + "\"");
                psi.CreateNoWindow = true; psi.UseShellExecute = false; Process.Start(psi);

                // 3. Audio: let idle endpoints drop to D3 instead of staying powered.
                try {
                    using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e96c-e325-11ce-bfc1-08002be10318}")) {
                        if (k != null) {
                            foreach (string sk in k.GetSubKeyNames()) {
                                using (RegistryKey pk = k.OpenSubKey(sk + @"\PowerSettings", true)) {
                                    if (pk != null) {
                                        byte[] t = BitConverter.GetBytes(Config.AudioIdleTimeout);
                                        if (Config.AudioIdleTimeout > 0) {
                                            pk.SetValue("ConservationIdleTime", t, RegistryValueKind.Binary);
                                            pk.SetValue("PerformanceIdleTime", t, RegistryValueKind.Binary);
                                            pk.SetValue("IdlePowerState", new byte[] {3,0,0,0}, RegistryValueKind.Binary);
                                        } else {
                                            pk.SetValue("ConservationIdleTime", new byte[] {0,0,0,0}, RegistryValueKind.Binary);
                                            pk.SetValue("PerformanceIdleTime", new byte[] {0,0,0,0}, RegistryValueKind.Binary);
                                            pk.SetValue("IdlePowerState", new byte[] {0,0,0,0}, RegistryValueKind.Binary);
                                        }
                                    }
                                }
                            }
                        }
                    }
                } catch { }

                // 4. Power policy: sleep storage/USB when idle, keep PCIe ASPM off on wall power
                //    so the dGPU link / Dynamic Boost is never throttled while gaming.
                RunCmd(string.Format("powercfg /setacvalueindex {0} SUB_PCIEXPRESS ee12f906-d277-404b-b6da-e5fa1a576df5 0", s));
                RunCmd(string.Format("powercfg /setdcvalueindex {0} SUB_PCIEXPRESS ee12f906-d277-404b-b6da-e5fa1a576df5 {1}", s, Clamp(Config.PcieAspm, 0, 2)));
                RunCmd(string.Format("powercfg /setacvalueindex {0} SUB_DISK 6738e2c4-e8a5-4a42-b16a-e040e769756e {1}", s, Config.DiskSleepTimeout));
                RunCmd(string.Format("powercfg /setdcvalueindex {0} SUB_DISK 6738e2c4-e8a5-4a42-b16a-e040e769756e {1}", s, Config.DiskSleepTimeout));
                string noppme = Config.NvmeNoppme ? "1" : "0";
                RunCmd(string.Format("powercfg /setacvalueindex {0} SUB_DISK fc7372b6-ab2d-43ee-8797-15e9841f2cca {1}", s, noppme));
                RunCmd(string.Format("powercfg /setdcvalueindex {0} SUB_DISK fc7372b6-ab2d-43ee-8797-15e9841f2cca {1}", s, noppme));

                string usbSuspend = Config.UsbSelectiveSuspend ? "1" : "0";
                RunCmd(string.Format("powercfg /setacvalueindex {0} 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 {1}", s, usbSuspend));
                RunCmd(string.Format("powercfg /setdcvalueindex {0} 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 {1}", s, usbSuspend));

                RunCmd(string.Format("powercfg /setacvalueindex {0} SUB_PROCESSOR cfeda3d0-7697-4566-a922-a9086cd49dfa {1}", s, Config.ProcAutoActivityWindow));
                RunCmd(string.Format("powercfg /setdcvalueindex {0} SUB_PROCESSOR cfeda3d0-7697-4566-a922-a9086cd49dfa {1}", s, Config.ProcAutoActivityWindow));
                RunCmd(string.Format("powercfg /setacvalueindex {0} SUB_PROCESSOR 943c8cb6-6f93-4227-ad87-e9a3feec08d1 {1}", s, Clamp(Config.CoreParkingThreshold, 0, 100)));
                RunCmd(string.Format("powercfg /setdcvalueindex {0} SUB_PROCESSOR 943c8cb6-6f93-4227-ad87-e9a3feec08d1 {1}", s, Clamp(Config.CoreParkingThreshold, 0, 100)));
                RunCmd(string.Format("powercfg /setacvalueindex {0} SUB_PROCESSOR 06cadf0e-64ed-448a-8927-ce7bf90eb35d {1}", s, Clamp(Config.ProcPerfIncreaseThreshold, 0, 100)));
                RunCmd(string.Format("powercfg /setdcvalueindex {0} SUB_PROCESSOR 06cadf0e-64ed-448a-8927-ce7bf90eb35d {1}", s, Clamp(Config.ProcPerfIncreaseThreshold, 0, 100)));
                RunCmd(string.Format("powercfg /setacvalueindex {0} SUB_PROCESSOR 12a0ab44-fe28-4fa9-b3bd-4b64f44960a6 {1}", s, Clamp(Config.ProcPerfDecreaseThreshold, 0, 100)));
                RunCmd(string.Format("powercfg /setdcvalueindex {0} SUB_PROCESSOR 12a0ab44-fe28-4fa9-b3bd-4b64f44960a6 {1}", s, Clamp(Config.ProcPerfDecreaseThreshold, 0, 100)));
                RunCmd(string.Format("powercfg /setacvalueindex {0} SUB_PROCESSOR 71021b41-c749-4d21-be74-a00f335d582b {1}", s, Clamp(Config.CoreParkingDecreasePolicy, 0, 3)));
                RunCmd(string.Format("powercfg /setdcvalueindex {0} SUB_PROCESSOR 71021b41-c749-4d21-be74-a00f335d582b {1}", s, Clamp(Config.CoreParkingDecreasePolicy, 0, 3)));
                RunCmd(string.Format("powercfg /setacvalueindex {0} SUB_PROCESSOR 2ddd5a84-5a71-437e-912a-db0b8c788732 {1}", s, Clamp(Config.CoreParkingIncreaseTime, 1, 100)));
                RunCmd(string.Format("powercfg /setdcvalueindex {0} SUB_PROCESSOR 2ddd5a84-5a71-437e-912a-db0b8c788732 {1}", s, Clamp(Config.CoreParkingIncreaseTime, 1, 100)));
                RunCmd(string.Format("powercfg /setacvalueindex {0} 238c9fa8-0aad-41ed-83f4-97be242c8f20 9d7815a6-7ee4-497e-8888-515a05f02364 {1}", s, Config.HibernateAfterSleep));
                RunCmd(string.Format("powercfg /setdcvalueindex {0} 238c9fa8-0aad-41ed-83f4-97be242c8f20 9d7815a6-7ee4-497e-8888-515a05f02364 {1}", s, Config.HibernateAfterSleep));
                RunCmd(string.Format("powercfg /setacvalueindex {0} SUB_PROCESSOR 8baa4a8a-14c6-4451-8e8b-14bdbd197537 {1}", s, Clamp(Config.AutonomousHwp, 0, 1)));
                RunCmd(string.Format("powercfg /setdcvalueindex {0} SUB_PROCESSOR 8baa4a8a-14c6-4451-8e8b-14bdbd197537 {1}", s, Clamp(Config.AutonomousHwp, 0, 1)));

                string intelGfx = Clamp(Config.IntelGraphicsPowerPlan, 0, 2).ToString();
                RunCmd(string.Format("powercfg /setacvalueindex {0} 44f3beca-a7c0-460e-9df2-bb8b99e0cba6 3619c3f2-afb2-4afc-b0e9-e7fef372de36 {1}", s, intelGfx));
                RunCmd(string.Format("powercfg /setdcvalueindex {0} 44f3beca-a7c0-460e-9df2-bb8b99e0cba6 3619c3f2-afb2-4afc-b0e9-e7fef372de36 {1}", s, intelGfx));

                // Re-activate the scheme so Windows re-reads the values just written.
                RunCmd("powercfg /setactive " + ActiveScheme);
            } catch { }
        }

        private static void RunCmd(string cmd) {
            try {
                int firstSpace = cmd.IndexOf(' ');
                string exe = (firstSpace > 0) ? cmd.Substring(0, firstSpace) : cmd;
                string args = (firstSpace > 0) ? cmd.Substring(firstSpace + 1) : "";
                ProcessStartInfo psi = new ProcessStartInfo(exe, args) { CreateNoWindow = true, UseShellExecute = false };
                Process p = Process.Start(psi);
                if (p != null) p.WaitForExit(1000);
            } catch { }
        }
    }
}
