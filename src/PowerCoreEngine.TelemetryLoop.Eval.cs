using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;

public partial class PowerCoreEngine : IDisposable {
    private void EvaluateCycleEnforcement(double elapsed, int detectedGamePid, string detectedGameName) {
        // 3. State Machine Transition & Profile Enforcement
        if (!_isBenchmarking) {
            if (detectedGamePid > 0) {
                _gameModeExitTimer = 0.0;
                _currentGamePid = detectedGamePid;
                _currentGameName = detectedGameName;

                if (!_isGameMode) {
                    _isGameMode = true;
                    if (_autoProfileSwitching) {
                        ApplyProfileInternal(_selectedGamingProfile);
                    }
                    EnsureNvmlInitialized();
                }
            } else if (_isGameMode) {
                // The tracked game is alive but not in the foreground. Keep game mode through
                // a short grace period for a brief alt-tab, then drop back to the desktop
                // profile so an unfocused game does not keep the gaming profile applied.
                _gameModeExitTimer += elapsed;
                if (_gameModeExitTimer >= 15.0) {
                    _isGameMode = false;
                    _currentGamePid = 0;
                    _currentGameName = "";
                    _currentFps = 0.0;
                    _gameModeExitTimer = 0.0;
                    DetachMonitoredGameProcess();

                    if (_autoProfileSwitching) {
                        ApplyProfileInternal(_selectedDesktopProfile);
                    }
                    ShutdownNvml();
                }
            } else {
                _currentFps = 0.0;
                _currentGamePid = 0;
                _currentGameName = "";
                _gameModeExitTimer = 0.0;
                ShutdownNvml();
            }
        } else {
            // Benchmarking active: track which game is rendering, but never invent an FPS value.
            // _currentFps stays 0.0 (= "not captured") for the whole run.
            if (detectedGamePid > 0 && _currentGamePid <= 0) {
                _currentGamePid = detectedGamePid;
                _currentGameName = detectedGameName;
            }
        }

        // 4. Read CPU Telemetry (Intel RAPL Package Power + 24-Core Clocks & Util)
        double cpuWatts = 0.0, pCoreGhz = 0.0, eCoreGhz = 0.0;
        double[] perCoreGhz, perCoreUtil;
        ReadCpuTelemetry(out cpuWatts, out pCoreGhz, out eCoreGhz, out perCoreGhz, out perCoreUtil);

        // 5. Read GPU Telemetry (Physical Display & In-Game Detection with D3cold Protection)
        double gpuWatts = 0.0;
        int gpuClockMhz = 0, gpuTempC = 0, gpuUtilPct = 0;
        string gpuStatus = "D3cold Sleeping (0.0W) • PCIe Link Off";

        string monitorName = "";
        bool isDisplayAttached = CheckNvidiaDisplayAttached(out monitorName);

        if (_isGameMode || _isBenchmarking) {
            // 3D Game or Benchmark is actively rendering on discrete GPU
            ReadGpuTelemetrySafe(out gpuWatts, out gpuClockMhz, out gpuTempC, out gpuUtilPct, out gpuStatus);
            if (_currentFps <= 0.0 && gpuWatts >= 30.0) {
                gpuStatus = string.Format("3D Active ({0:F1}W) • Passive Game Mode", gpuWatts);
            } else if (isDisplayAttached) {
                gpuStatus = string.Format("3D Active ({0:F1}W) • Driving {1}", gpuWatts, monitorName);
            } else {
                gpuStatus = string.Format("3D Active ({0:F1}W Dynamic Boost)", gpuWatts);
            }
        } else if (isDisplayAttached) {
            // NVIDIA GPU is actively driving an attached display (e.g. External Display) in D0 active state
            ReadGpuTelemetrySafe(out gpuWatts, out gpuClockMhz, out gpuTempC, out gpuUtilPct, out gpuStatus);
            if (gpuWatts > 25.0 || gpuUtilPct > 20) {
                gpuStatus = string.Format("3D Active ({0:F1}W) • Driving {1}", gpuWatts, monitorName);
            } else {
                gpuStatus = string.Format("Active (D0) • Driving {0}", monitorName);
            }
        } else {
            // No display attached to NVIDIA and no game rendering!
            // Discrete GPU is in true D3cold sleep. DO NOT POLL! Zero NVML calls.
            ShutdownNvml();
            gpuWatts = 0.0;
            gpuClockMhz = 0;
            gpuTempC = 0;
            gpuUtilPct = 0;
            gpuStatus = "D3cold Sleeping (0.0W) • PCIe Link Off";
        }

        // 5b. Enforce the platform power ceiling on the active gaming profile.
        EvaluatePowerCeilingGovernor(cpuWatts + gpuWatts);

        // 6. Construct Snapshot
        TelemetrySnapshot snapshot = new TelemetrySnapshot();
        snapshot.Fps = _currentFps;
        snapshot.CpuPowerW = cpuWatts;
        snapshot.PCoreGhz = pCoreGhz;
        snapshot.ECoreGhz = eCoreGhz;
        snapshot.PerCoreGhz = perCoreGhz;
        snapshot.PerCoreUtil = perCoreUtil;
        snapshot.GpuPowerW = gpuWatts;
        snapshot.GpuClockMhz = gpuClockMhz;
        snapshot.GpuTempC = gpuTempC;
        snapshot.GpuUtilPct = gpuUtilPct;
        snapshot.IsGameMode = _isGameMode;
        snapshot.ActiveGameName = _currentGameName;
        snapshot.ActiveGamePid = _currentGamePid;
        snapshot.GpuStatus = gpuStatus;
        snapshot.TotalPlatformPowerW = cpuWatts + gpuWatts;
        snapshot.IsNvidiaDisplayAttached = isDisplayAttached;
        snapshot.NvidiaMonitorName = monitorName;
        snapshot.ActiveProfile = _activeProfile;
        snapshot.SelectedGamingProfile = _selectedGamingProfile;
        snapshot.SelectedDesktopProfile = _selectedDesktopProfile;
        snapshot.AutoProfileSwitching = _autoProfileSwitching;

        lock (_syncLock) {
            _currentSnapshot = snapshot;
        }

        // 7. Notify Subscribers
        EventHandler<TelemetrySnapshot> handler = OnTelemetryUpdated;
        if (handler != null) {
            try {
                handler(this, snapshot);
            } catch { }
        }
    }

}

