using System;
using System.Diagnostics;
using System.IO;

namespace VectorPowerHub {
    public partial class PowerCoreBridge : IDisposable {
        private void ExecuteFallbackProfile(string profileId) {
            if (profileId == "snappy") {
                ApplyPowerCfgValues(0, 0, 4, 30);
                RunCmd("nvidia-smi -rgc");
            } else if (profileId == "clamped") {
                ApplyPowerCfgValues(4900, 2800, 4, 25);
                RunCmd("nvidia-smi -rgc");
            } else if (profileId == "cold") {
                ApplyPowerCfgValues(0, 0, 3, 20);
                RunCmd("nvidia-smi -lgc 300,2100");
            } else if (profileId == "guaranteed") {
                ApplyPowerCfgValues(0, 0, 6, 25);
                RunCmd("nvidia-smi -rgc");
            } else if (profileId == "battery") {
                ApplyPowerCfgValues(0, 0, 0, 100, true);
                RunCmd("nvidia-smi -lgc 300,1200");
            } else if (profileId == "powersaver" || profileId == "silent" || profileId == "eco") {
                ApplyPowerCfgValues(0, 0, 0, 80);
                RunCmd("nvidia-smi -rgc");
            } else if (profileId == "desktop") {
                ApplyPowerCfgValues(0, 0, 3, 50);
                RunCmd("nvidia-smi -rgc");
            }
        }

        private void ApplyPowerCfgValues(int pcore, int ecore, int boostMode, int epp, bool batteryMode = false) {
            string[] schemes = new string[] {
                "381b4222-f694-41f0-9685-ff5bb260df2e",
                "961cc777-2547-4f9d-8174-7d86181b8a7a",
                "ded574b5-45a0-4f42-8737-46345c09c238"
            };
            int cpMin = batteryMode ? 0 : 10;
            int cpMax1 = batteryMode ? 0 : 100;
            int sched = batteryMode ? 3 : 5;
            foreach (string s in schemes) {
                RunCmd(string.Format("powercfg /setacvalueindex {0} SUB_PROCESSOR 75b0ae3f-bce0-45a7-8c89-c9611c25e101 {1}", s, pcore));
                RunCmd(string.Format("powercfg /setdcvalueindex {0} SUB_PROCESSOR 75b0ae3f-bce0-45a7-8c89-c9611c25e101 {1}", s, pcore));
                RunCmd(string.Format("powercfg /setacvalueindex {0} SUB_PROCESSOR 75b0ae3f-bce0-45a7-8c89-c9611c25e100 {1}", s, ecore));
                RunCmd(string.Format("powercfg /setdcvalueindex {0} SUB_PROCESSOR 75b0ae3f-bce0-45a7-8c89-c9611c25e100 {1}", s, ecore));
                RunCmd(string.Format("powercfg /setacvalueindex {0} SUB_PROCESSOR be337238-0d82-4146-a960-4f3749d470c7 {1}", s, boostMode));
                RunCmd(string.Format("powercfg /setdcvalueindex {0} SUB_PROCESSOR be337238-0d82-4146-a960-4f3749d470c7 {1}", s, boostMode));
                RunCmd(string.Format("powercfg /setacvalueindex {0} SUB_PROCESSOR 36687f9e-e3a5-4dbf-b1dc-15eb381c6863 {1}", s, epp));
                RunCmd(string.Format("powercfg /setdcvalueindex {0} SUB_PROCESSOR 36687f9e-e3a5-4dbf-b1dc-15eb381c6863 {1}", s, epp));
                RunCmd(string.Format("powercfg /setacvalueindex {0} SUB_PROCESSOR 0cc5b647-c1df-4637-891a-dec35c318583 {1}", s, cpMin));
                RunCmd(string.Format("powercfg /setdcvalueindex {0} SUB_PROCESSOR 0cc5b647-c1df-4637-891a-dec35c318583 {1}", s, cpMin));
                RunCmd(string.Format("powercfg /setacvalueindex {0} SUB_PROCESSOR ea062031-0e34-4ff1-9b6d-eb1059334029 {1}", s, cpMax1));
                RunCmd(string.Format("powercfg /setdcvalueindex {0} SUB_PROCESSOR ea062031-0e34-4ff1-9b6d-eb1059334029 {1}", s, cpMax1));
                RunCmd(string.Format("powercfg /setacvalueindex {0} SUB_PROCESSOR 93b8b6dc-0698-4d1c-9ee4-0644e900c85d {1}", s, sched));
                RunCmd(string.Format("powercfg /setdcvalueindex {0} SUB_PROCESSOR 93b8b6dc-0698-4d1c-9ee4-0644e900c85d {1}", s, sched));
                RunCmd(string.Format("powercfg /setacvalueindex {0} SUB_PROCESSOR bae08b81-2d5e-4688-ad6a-13243356654b {1}", s, sched));
                RunCmd(string.Format("powercfg /setdcvalueindex {0} SUB_PROCESSOR bae08b81-2d5e-4688-ad6a-13243356654b {1}", s, sched));
                
                // Enforce Maximum Power Saving (Index 3) for Wi-Fi on DC
                RunCmd(string.Format("powercfg /setdcvalueindex {0} 19cbb8fa-5279-450e-9fac-8a3d5fedd0c1 12bbebe6-58d6-4636-95bb-3217ef867c1a 3", s));
            }
            RunCmd("powercfg /setactive 381b4222-f694-41f0-9685-ff5bb260df2e");

            try {
                File.WriteAllText(@"C:\Users\a7god\game_pcore_cap.txt", pcore.ToString() + "\n");
            } catch { }
        }

        private void RunCmd(string cmd) {
            try {
                int firstSpace = cmd.IndexOf(' ');
                string exe = (firstSpace > 0) ? cmd.Substring(0, firstSpace) : cmd;
                string args = (firstSpace > 0) ? cmd.Substring(firstSpace + 1) : "";
                ProcessStartInfo psi = new ProcessStartInfo(exe, args);
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                using (Process p = Process.Start(psi)) {
                    if (p != null) {
                        p.WaitForExit(1000);
                    }
                }
            } catch { }
        }
    }
}
