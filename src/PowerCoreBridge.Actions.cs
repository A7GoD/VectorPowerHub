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
    public partial class PowerCoreBridge : IDisposable {

        public void SetAutoProfileSwitching(bool enabled) {
            if (isEngineLoaded && setAutoSwitchMethod != null && engineInstance != null) {
                try {
                    setAutoSwitchMethod.Invoke(engineInstance, new object[] { enabled });
                } catch { }
            }
        }

        public void SetGamingProfile(string profileId) {
            if (isEngineLoaded && setGamingProfileMethod != null && engineInstance != null) {
                try {
                    setGamingProfileMethod.Invoke(engineInstance, new object[] { profileId });
                    return;
                } catch { }
            }
        }

        public void SetDesktopProfile(string profileId) {
            if (isEngineLoaded && setDesktopProfileMethod != null && engineInstance != null) {
                try {
                    setDesktopProfileMethod.Invoke(engineInstance, new object[] { profileId });
                    return;
                } catch { }
            }
        }

        public void SetSelectedDesktopProfile(string profileId) {
            SetDesktopProfile(profileId);
        }

        public void SetBenchmarking(bool benchmarking) {
            if (isEngineLoaded && setBenchmarkingMethod != null && engineInstance != null) {
                try {
                    setBenchmarkingMethod.Invoke(engineInstance, new object[] { benchmarking });
                } catch { }
            }
        }

        public void SetTrayMinimized(bool minimized) {
            if (isEngineLoaded && setTrayMinimizedMethod != null && engineInstance != null) {
                try {
                    setTrayMinimizedMethod.Invoke(engineInstance, new object[] { minimized });
                } catch { }
            }
        }

        private double[] ReadDoubleArray(Type t, object obj, string name) {
            FieldInfo f = t.GetField(name);
            if (f != null) {
                object val = f.GetValue(obj);
                if (val is double[]) return (double[])val;
            }
            PropertyInfo p = t.GetProperty(name);
            if (p != null) {
                object val = p.GetValue(obj, null);
                if (val is double[]) return (double[])val;
            }
            return new double[24];
        }

        private double ReadDouble(Type t, object obj, string name) {
            FieldInfo f = t.GetField(name);
            if (f != null) return Convert.ToDouble(f.GetValue(obj));
            PropertyInfo p = t.GetProperty(name);
            if (p != null) return Convert.ToDouble(p.GetValue(obj, null));
            return 0.0;
        }

        private int ReadInt(Type t, object obj, string name) {
            FieldInfo f = t.GetField(name);
            if (f != null) return Convert.ToInt32(f.GetValue(obj));
            PropertyInfo p = t.GetProperty(name);
            if (p != null) return Convert.ToInt32(p.GetValue(obj, null));
            return 0;
        }

        private bool ReadBool(Type t, object obj, string name) {
            FieldInfo f = t.GetField(name);
            if (f != null) return Convert.ToBoolean(f.GetValue(obj));
            PropertyInfo p = t.GetProperty(name);
            if (p != null) return Convert.ToBoolean(p.GetValue(obj, null));
            return false;
        }

        private string ReadString(Type t, object obj, string name) {
            FieldInfo f = t.GetField(name);
            if (f != null) {
                object val = f.GetValue(obj);
                return val != null ? val.ToString() : "";
            }
            PropertyInfo p = t.GetProperty(name);
            if (p != null) {
                object val = p.GetValue(obj, null);
                return val != null ? val.ToString() : "";
            }
            return "";
        }

        public void SetProfileOverride(string profile, string ovr) {
            if (PowerCoreEngine.Instance != null) {
                if (profile == "snappy") PowerCoreEngine.Instance.SnappyOverride = ovr;
                else if (profile == "clamped") PowerCoreEngine.Instance.ClampedOverride = ovr;
                else if (profile == "cold") PowerCoreEngine.Instance.ColdOverride = ovr;
                else if (profile == "guaranteed") PowerCoreEngine.Instance.GuaranteedOverride = ovr;
                else if (profile == "desktop") PowerCoreEngine.Instance.DesktopOverride = ovr;
                else if (profile == "battery") PowerCoreEngine.Instance.BatteryOverride = ovr;
                PowerCoreEngine.Instance.SaveUserSettings();
            }
        }

        public string GetProfileOverride(string profile) {
            if (PowerCoreEngine.Instance != null) {
                if (profile == "snappy") return PowerCoreEngine.Instance.SnappyOverride;
                else if (profile == "clamped") return PowerCoreEngine.Instance.ClampedOverride;
                else if (profile == "cold") return PowerCoreEngine.Instance.ColdOverride;
                else if (profile == "guaranteed") return PowerCoreEngine.Instance.GuaranteedOverride;
                else if (profile == "desktop") return PowerCoreEngine.Instance.DesktopOverride;
                else if (profile == "battery") return PowerCoreEngine.Instance.BatteryOverride;
            }
            return "";
        }
    }
}
