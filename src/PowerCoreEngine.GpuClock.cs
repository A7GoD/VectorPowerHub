using System;
using System.Diagnostics;
using System.Threading;

public partial class PowerCoreEngine : IDisposable {
    // Last GPU clock cap requested. int.MinValue = unknown (the first call always runs), so startup
    // still normalizes the GPU, while repeated profile applications that resolve to the same cap no
    // longer wake the dGPU with a redundant nvidia-smi invocation.
    private static int _lastGpuClockMhz = int.MinValue;
    private static readonly object _gpuClockLock = new object();

    private static bool ClaimGpuClockChange(int gpuClockMhz) {
        lock (_gpuClockLock) {
            if (_lastGpuClockMhz == gpuClockMhz) return false;
            _lastGpuClockMhz = gpuClockMhz;
            return true;
        }
    }

    private void RunGpuClockCommand(int gpuClockMhz) {
        try {
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = "nvidia-smi.exe";
            if (gpuClockMhz > 0) {
                psi.Arguments = string.Format("-lgc 300,{0}", gpuClockMhz);
            } else {
                psi.Arguments = "-rgc";
            }
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            psi.WindowStyle = ProcessWindowStyle.Hidden;

            using (Process p = Process.Start(psi)) {
                if (p != null) {
                    p.WaitForExit(2000);
                }
            }
        } catch { }
    }

    private void ApplyGpuClockLimit(int gpuClockMhz) {
        if (gpuClockMhz < 0) gpuClockMhz = 0;
        if (!ClaimGpuClockChange(gpuClockMhz)) return;

        ThreadPool.QueueUserWorkItem(delegate(object state) {
            RunGpuClockCommand(gpuClockMhz);
        });
    }

    // Synchronous variant used on suspend, where the GPU must enter D3cold immediately.
    private void ApplyGpuClockLimitSync(int gpuClockMhz) {
        if (gpuClockMhz < 0) gpuClockMhz = 0;
        if (!ClaimGpuClockChange(gpuClockMhz)) return;

        RunGpuClockCommand(gpuClockMhz);
    }
}
