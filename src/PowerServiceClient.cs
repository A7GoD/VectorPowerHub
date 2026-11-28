using System;
using System.IO;
using System.IO.Pipes;
using System.Text;

namespace VectorPowerHub
{
    public static class PowerServiceClient
    {
        private const string PipeName = "VectorPowerHub_IPC";

        public static bool SendCommand(string command, out string response, int timeoutMs = 1000)
        {
            response = "";
            try
            {
                using (NamedPipeClientStream client = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut, PipeOptions.None))
                {
                    client.Connect(timeoutMs);
                    using (StreamWriter writer = new StreamWriter(client, new UTF8Encoding(false)) { AutoFlush = true })
                    using (StreamReader reader = new StreamReader(client, Encoding.UTF8))
                    {
                        writer.WriteLine(command);
                        response = reader.ReadLine();
                        if (response != null)
                        {
                            string upper = response.Trim().ToUpperInvariant();
                            return upper.StartsWith("OK") || upper.StartsWith("PONG");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                response = "ERROR: " + ex.Message;
            }
            return false;
        }

        public static bool IsServiceAvailable()
        {
            string resp;
            return SendCommand("PING", out resp, 500);
        }

        public static bool SetPower(string acDc, string subgroup, string setting, string value)
        {
            string cmd = string.Format("SET_POWER {0} {1} {2} {3}", acDc, subgroup, setting, value);
            string resp;
            return SendCommand(cmd, out resp, 1000);
        }

        public static bool SetActiveScheme(string guid)
        {
            string cmd = string.Format("SET_ACTIVE_SCHEME {0}", guid);
            string resp;
            return SendCommand(cmd, out resp, 1000);
        }

        public static bool SetGpuClock(int mhz)
        {
            string cmd = string.Format("SET_GPU_CLOCK {0}", mhz);
            string resp;
            return SendCommand(cmd, out resp, 2000);
        }
    }
}
