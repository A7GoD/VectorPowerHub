using System;
using System.Diagnostics;

namespace VectorPowerHub.Service
{
    public static class CommandExecutor
    {
        public static string Execute(string commandLine)
        {
            if (string.IsNullOrWhiteSpace(commandLine))
                return "ERROR: Empty command";

            string trimmed = commandLine.Trim();
            if (trimmed.Equals("PING", StringComparison.OrdinalIgnoreCase))
                return "PONG";

            string[] parts = trimmed.Split(new[] { ' ' }, 5, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                return "ERROR: Invalid command format";

            string action = parts[0].ToUpperInvariant();

            try
            {
                switch (action)
                {
                    case "SET_POWER":
                        if (parts.Length < 5)
                            return "ERROR: Usage: SET_POWER <ac|dc> <subgroup> <setting> <value>";
                        return ExecutePowerCfg(parts[1], parts[2], parts[3], parts[4]);

                                        case "UPDATE_BINARY":
                        return ExecuteUpdateBinary();
                                        case "DISABLE_PRESENTMON":
                        return ExecuteDisablePresentMon();
                    case "SET_ACTIVE_SCHEME":
                        if (parts.Length < 2)
                            return "ERROR: Usage: SET_ACTIVE_SCHEME <guid>";
                        return ExecutePowerScheme(parts[1]);

                    case "SET_GPU_CLOCK":
                        if (parts.Length < 2)
                            return "ERROR: Usage: SET_GPU_CLOCK <mhz>";
                        int mhz;
                        if (!int.TryParse(parts[1], out mhz))
                            return "ERROR: Invalid MHz value";
                        return ExecuteGpuClock(mhz);

                    default:
                        return "ERROR: Unknown command: " + action;
                }
            }
            catch (Exception ex)
            {
                return "ERROR: " + ex.Message;
            }
        }

        private static string ExecutePowerCfg(string schemeType, string subgroup, string setting, string val)
        {
            string mode = schemeType.ToLowerInvariant();
            if (mode != "ac" && mode != "dc")
                return "ERROR: schemeType must be 'ac' or 'dc'";

            string args1 = string.Format("-set{0}valueindex SCHEME_CURRENT {1} {2} {3}", mode, subgroup, setting, val);
            RunProcess("powercfg.exe", args1);

            string args2 = "-setactive SCHEME_CURRENT";
            RunProcess("powercfg.exe", args2);

            return "OK";
        }

        private static string ExecutePowerScheme(string guid)
        {
            string args = string.Format("-setactive {0}", guid);
            RunProcess("powercfg.exe", args);
            return "OK";
        }

        private static string ExecuteGpuClock(int mhz)
        {
            string args;
            if (mhz >  0)
            {
                args = string.Format("-lgc 300,{0}", mhz);
            }
            else
            {
                args = "-rgc";
            }
            RunProcess("nvidia-smi.exe", args);
            return "OK";
        }

        private static void RunProcess(string fileName, string arguments)
        {
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true
            };

            using (Process p = Process.Start(psi))
            {
                p.WaitForExit(5000);
                if (p.ExitCode != 0)
                {
                    string err = p.StandardError.ReadToEnd();
                    if (string.IsNullOrEmpty(err))
                        err = p.StandardOutput.ReadToEnd();
                    throw new Exception(string.Format("{0} exited with code {1}: {2}", fileName, p.ExitCode, err.Trim()));
                }
            }
        }
        private static string ExecuteUpdateBinary()
        {
            try
            {
                foreach (var p in Process.GetProcessesByName("VectorPowerHub"))
                {
                    try { p.Kill(); p.WaitForExit(2000); } catch { }
                }
                string src = @"C:\Users\a7god\Coding\VectorPowerHub\bin\VectorPowerHub.exe";
                string dst = @"C:\Program Files\VectorPowerHub\VectorPowerHub.exe";
                System.IO.File.Copy(src, dst, true);
                return "OK: Binary copied to " + dst;
            }
            catch (Exception ex)
            {
                return "ERROR: " + ex.Message;
            }
        }
        private static string ExecuteDisablePresentMon()
        {
            try
            {
                RunProcess("logman.exe", "stop GraphicsPerfMonitorSession -ets");
                RunProcess("sc.exe", "stop PresentMonSharedService");
                RunProcess("sc.exe", "config PresentMonSharedService start= disabled");
                return "OK: PresentMon disabled";
            }
            catch (Exception ex)
            {
                return "ERROR: " + ex.Message;
            }
        }
    }
}
