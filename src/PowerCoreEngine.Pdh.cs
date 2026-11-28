using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

public partial class PowerCoreEngine : IDisposable {
    // CPU TELEMETRY (PDH P/INVOKE)
    private volatile bool _pdhQueryActive = false;

    private void ReadCpuTelemetry(out double cpuWatts, out double pCoreGhz, out double eCoreGhz, out double[] perCoreGhz, out double[] perCoreUtil) {
        cpuWatts = 0.0;
        pCoreGhz = 0.0;
        eCoreGhz = 0.0;

        int totalCores = (_hPdhCounterPerCore != null && _hPdhCounterPerCore.Length > 0)
            ? _hPdhCounterPerCore.Length
            : ((this.Topology != null && this.Topology.TotalCores > 0) ? this.Topology.TotalCores : Environment.ProcessorCount);

        perCoreGhz = new double[totalCores];
        perCoreUtil = new double[totalCores];

        if (!_isPdhInitialized || _hPdhQuery == IntPtr.Zero) {
            InitPdh();
            return;
        }

        try {
            uint pdhResult = PdhNative.PdhCollectQueryData(_hPdhQuery);
            if (pdhResult == 0) {
                if (_hPdhCounterPwr != IntPtr.Zero) {
                    PdhNative.PDH_FMT_COUNTERVALUE_DOUBLE val;
                    if (PdhNative.PdhGetFormattedCounterValue(_hPdhCounterPwr, PdhNative.PDH_FMT_DOUBLE, IntPtr.Zero, out val) == 0) {
                        cpuWatts = val.doubleValue / 1000.0; // Counter reports milliwatts -> Watts
                        if (cpuWatts < 0.0) cpuWatts = 0.0;
                    }
                }

                double pSum = 0; int pCount = 0;
                double eSum = 0; int eCount = 0;
                int idx = 0;

                if (this.Topology != null && this.Topology.Clusters != null && this.Topology.Clusters.Count > 0) {
                    for (int c = 0; c < this.Topology.Clusters.Count; c++) {
                        CpuCluster cluster = this.Topology.Clusters[c];
                        if (cluster.Cores == null) continue;
                        for (int k = 0; k < cluster.Cores.Count; k++) {
                            if (idx >= totalCores) break;
                            CpuCore core = cluster.Cores[k];

                            double ghz = 0.0;
                            double u = 0.0;

                            if (_hPdhCounterPerCore != null && idx < _hPdhCounterPerCore.Length && _hPdhCounterPerCore[idx] != IntPtr.Zero) {
                                PdhNative.PDH_FMT_COUNTERVALUE_DOUBLE val;
                                if (PdhNative.PdhGetFormattedCounterValue(_hPdhCounterPerCore[idx], PdhNative.PDH_FMT_DOUBLE, IntPtr.Zero, out val) == 0) {
                                    double nominal = (core.EfficiencyClass > 0) ? 2.7 : 2.1;
                                    ghz = (val.doubleValue / 100.0) * nominal;
                                    if (ghz < 0.0) ghz = 0.0;
                                }
                            }

                            if (_hPdhCounterPerCoreUtil != null && idx < _hPdhCounterPerCoreUtil.Length && _hPdhCounterPerCoreUtil[idx] != IntPtr.Zero) {
                                PdhNative.PDH_FMT_COUNTERVALUE_DOUBLE val;
                                if (PdhNative.PdhGetFormattedCounterValue(_hPdhCounterPerCoreUtil[idx], PdhNative.PDH_FMT_DOUBLE, IntPtr.Zero, out val) == 0) {
                                    u = val.doubleValue;
                                    if (u < 0.0) u = 0.0;
                                    if (u > 100.0) u = 100.0;
                                }
                            }

                            if (_hPdhCounterPerCoreParked != null && idx < _hPdhCounterPerCoreParked.Length && _hPdhCounterPerCoreParked[idx] != IntPtr.Zero) {
                                PdhNative.PDH_FMT_COUNTERVALUE_DOUBLE val;
                                if (PdhNative.PdhGetFormattedCounterValue(_hPdhCounterPerCoreParked[idx], PdhNative.PDH_FMT_DOUBLE, IntPtr.Zero, out val) == 0) {
                                    core.IsParked = (val.doubleValue > 0.0);
                                }
                            }

                            perCoreGhz[idx] = ghz;
                            perCoreUtil[idx] = u;
                            core.CurrentGhz = ghz;
                            core.CurrentUtil = u;

                            if (core.EfficiencyClass > 0) { pSum += ghz; pCount++; }
                            else { eSum += ghz; eCount++; }
                            idx++;
                        }
                    }
                }

                while (idx < totalCores) {
                    double ghz = 0.0;
                    double u = 0.0;

                    if (_hPdhCounterPerCore != null && idx < _hPdhCounterPerCore.Length && _hPdhCounterPerCore[idx] != IntPtr.Zero) {
                        PdhNative.PDH_FMT_COUNTERVALUE_DOUBLE val;
                        if (PdhNative.PdhGetFormattedCounterValue(_hPdhCounterPerCore[idx], PdhNative.PDH_FMT_DOUBLE, IntPtr.Zero, out val) == 0) {
                            double nominal = (idx < 8) ? 2.7 : 2.1;
                            ghz = (val.doubleValue / 100.0) * nominal;
                            if (ghz < 0.0) ghz = 0.0;
                        }
                    }

                    if (_hPdhCounterPerCoreUtil != null && idx < _hPdhCounterPerCoreUtil.Length && _hPdhCounterPerCoreUtil[idx] != IntPtr.Zero) {
                        PdhNative.PDH_FMT_COUNTERVALUE_DOUBLE val;
                        if (PdhNative.PdhGetFormattedCounterValue(_hPdhCounterPerCoreUtil[idx], PdhNative.PDH_FMT_DOUBLE, IntPtr.Zero, out val) == 0) {
                            u = val.doubleValue;
                            if (u < 0.0) u = 0.0;
                            if (u > 100.0) u = 100.0;
                        }
                    }

                    perCoreGhz[idx] = ghz;
                    perCoreUtil[idx] = u;
                    if (idx < 8) { pSum += ghz; pCount++; }
                    else { eSum += ghz; eCount++; }
                    idx++;
                }

                pCoreGhz = (pCount > 0) ? (pSum / pCount) : 0.0;
                eCoreGhz = (eCount > 0) ? (eSum / eCount) : 0.0;
            }
        } catch {
            _pdhQueryActive = false; // Reset on general exception
        }
    }

    // ---------------------------------------------------------------------------------------------

}
