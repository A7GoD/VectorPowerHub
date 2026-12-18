using System;
using System.Drawing;

namespace VectorPowerHub {
    internal static class HubFont {
        private static readonly float dpi = ReadDpi();

        private static float ReadDpi() {
            using (var screen = Graphics.FromHwnd(IntPtr.Zero)) return screen.DpiY;
        }

        // Use 9pt at 150% scaling, with bounds for the compact WinForms layout.
        internal static float Body { get { return Math.Max(16, Math.Min(19, dpi / 8)); } }
        internal static Font Text(float offset = 0, bool semibold = false) {
            return new Font(semibold ? "Segoe UI Semibold" : "Segoe UI", Body + offset, GraphicsUnit.Pixel);
        }
        internal static Font Value(float offset) {
            return new Font("Consolas", Body + offset, FontStyle.Bold, GraphicsUnit.Pixel);
        }
    }
}
