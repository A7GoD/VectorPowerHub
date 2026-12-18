using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

public partial class PowerCoreEngine : IDisposable {
    [DllImport("powrprof.dll")]
    private static extern uint CallNtPowerInformation(int level, IntPtr input, uint length,
        [Out] uint[] output, int outputBytes);

    private uint[] processorPowerInfo;

    private double NominalGhz(int logicalId) {
        // PROCESSOR_POWER_INFORMATION: Number, MaxMhz, CurrentMhz, MhzLimit, MaxIdleState, CurrentIdleState.
        int offset = logicalId * 6;
        return processorPowerInfo != null && offset + 1 < processorPowerInfo.Length
            ? processorPowerInfo[offset + 1] / 1000.0 : 0;
    }
    // CPU TELEMETRY INITIALIZATION & TEARDOWN (PDH P/INVOKE)
    // ---------------------------------------------------------------------------------------------
    private void InitPdh() {
        try {
            if (_hPdhQuery != IntPtr.Zero) {
                PdhNative.PdhCloseQuery(_hPdhQuery);
                _hPdhQuery = IntPtr.Zero;
            }

            BuildTopology();
            processorPowerInfo = new uint[Environment.ProcessorCount * 6];
            if (CallNtPowerInformation(11, IntPtr.Zero, 0, processorPowerInfo, processorPowerInfo.Length * 4) != 0)
                processorPowerInfo = null;

            uint res = PdhNative.PdhOpenQueryW(null, IntPtr.Zero, out _hPdhQuery);
            if (res == 0) {
                PdhNative.PdhAddEnglishCounterW(_hPdhQuery, @"\Energy Meter(RAPL_Package0_PKG)\Power", IntPtr.Zero, out _hPdhCounterPwr);

                int firstPCoreId = 0, firstECoreId = 0;
                if (this.Topology != null && this.Topology.Clusters != null) {
                    for (int c = 0; c < this.Topology.Clusters.Count; c++) {
                        CpuCluster cl = this.Topology.Clusters[c];
                        if (cl.Cores != null && cl.Cores.Count > 0) {
                            if (cl.EfficiencyClass > 0 && firstPCoreId == 0) firstPCoreId = cl.Cores[0].Id;
                            else if (cl.EfficiencyClass == 0 && firstECoreId == 0) firstECoreId = cl.Cores[0].Id;
                        }
                    }
                }
                PdhNative.PdhAddEnglishCounterW(_hPdhQuery, string.Format(@"\Processor Information(0,{0})\% Processor Performance", firstPCoreId), IntPtr.Zero, out _hPdhCounterPCore);
                PdhNative.PdhAddEnglishCounterW(_hPdhQuery, string.Format(@"\Processor Information(0,{0})\% Processor Performance", firstECoreId), IntPtr.Zero, out _hPdhCounterECore);

                int totalCores = (this.Topology != null && this.Topology.TotalCores > 0) ? this.Topology.TotalCores : Environment.ProcessorCount;
                _hPdhCounterPerCore = new IntPtr[totalCores];
                _hPdhCounterPerCoreUtil = new IntPtr[totalCores];
                _hPdhCounterPerCoreParked = new IntPtr[totalCores];

                int coreIdx = 0;
                if (this.Topology != null && this.Topology.Clusters != null) {
                    for (int c = 0; c < this.Topology.Clusters.Count; c++) {
                        CpuCluster cluster = this.Topology.Clusters[c];
                        if (cluster.Cores == null) continue;
                        for (int k = 0; k < cluster.Cores.Count; k++) {
                            if (coreIdx >= totalCores) break;
                            CpuCore core = cluster.Cores[k];
                            PdhNative.PdhAddEnglishCounterW(_hPdhQuery, string.Format(@"\Processor Information(0,{0})\% Processor Performance", core.Id), IntPtr.Zero, out _hPdhCounterPerCore[coreIdx]);
                            PdhNative.PdhAddEnglishCounterW(_hPdhQuery, string.Format(@"\Processor Information(0,{0})\% Processor Utility", core.Id), IntPtr.Zero, out _hPdhCounterPerCoreUtil[coreIdx]);
                            PdhNative.PdhAddEnglishCounterW(_hPdhQuery, string.Format(@"\Processor Information(0,{0})\Parking Status", core.Id), IntPtr.Zero, out _hPdhCounterPerCoreParked[coreIdx]);
                            coreIdx++;
                        }
                    }
                }

                while (coreIdx < totalCores) {
                    PdhNative.PdhAddEnglishCounterW(_hPdhQuery, string.Format(@"\Processor Information(0,{0})\% Processor Performance", coreIdx), IntPtr.Zero, out _hPdhCounterPerCore[coreIdx]);
                    PdhNative.PdhAddEnglishCounterW(_hPdhQuery, string.Format(@"\Processor Information(0,{0})\% Processor Utility", coreIdx), IntPtr.Zero, out _hPdhCounterPerCoreUtil[coreIdx]);
                    PdhNative.PdhAddEnglishCounterW(_hPdhQuery, string.Format(@"\Processor Information(0,{0})\Parking Status", coreIdx), IntPtr.Zero, out _hPdhCounterPerCoreParked[coreIdx]);
                    coreIdx++;
                }

                // Initial baseline sample
                PdhNative.PdhCollectQueryData(_hPdhQuery);
                _isPdhInitialized = true;
            }
        } catch {
            _isPdhInitialized = false;
        }
    }

    private void ClosePdh() {
        if (_hPdhQuery != IntPtr.Zero) {
            try {
                PdhNative.PdhCloseQuery(_hPdhQuery);
            } catch { }
            _hPdhQuery = IntPtr.Zero;
            _isPdhInitialized = false;
        }
    }
}
