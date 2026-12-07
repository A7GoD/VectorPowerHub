using System;

public partial class PowerCoreEngine {
    private void ApplyCoreParkingAndScheduler(bool batteryMode) {
        Guid[] schemes = new Guid[] { BalancedSchemeGuid, PowerSaverSchemeGuid, HighPerfSchemeGuid };
        Guid subProc = SubProcessorGuid;
        Guid cpMinGuid = CpMinCoresGuid;
        Guid cpMax1Guid = CpMaxCores1Guid;
        Guid schedGuid = SchedPolicyGuid;
        Guid shortSchedGuid = ShortSchedPolicyGuid;

        // Battery mode: park P-cores (Class 1 max=0, min=0) and steer threads to E-cores (policy 3 = Efficient).
        // Normal mode: restore balanced parking (min=10, Class 1 max=100) and Automatic scheduler (policy 5).
        uint cpMin = batteryMode ? 0u : 10u;
        uint cpMax1 = batteryMode ? 0u : 100u;
        uint schedPolicy = batteryMode ? 3u : 5u;

        for (int i = 0; i < schemes.Length; i++) {
            Guid s = schemes[i];
            PowrProfNative.PowerWriteACValueIndex(IntPtr.Zero, ref s, ref subProc, ref cpMinGuid, cpMin);
            PowrProfNative.PowerWriteDCValueIndex(IntPtr.Zero, ref s, ref subProc, ref cpMinGuid, cpMin);

            PowrProfNative.PowerWriteACValueIndex(IntPtr.Zero, ref s, ref subProc, ref cpMax1Guid, cpMax1);
            PowrProfNative.PowerWriteDCValueIndex(IntPtr.Zero, ref s, ref subProc, ref cpMax1Guid, cpMax1);

            PowrProfNative.PowerWriteACValueIndex(IntPtr.Zero, ref s, ref subProc, ref schedGuid, schedPolicy);
            PowrProfNative.PowerWriteDCValueIndex(IntPtr.Zero, ref s, ref subProc, ref schedGuid, schedPolicy);

            PowrProfNative.PowerWriteACValueIndex(IntPtr.Zero, ref s, ref subProc, ref shortSchedGuid, schedPolicy);
            PowrProfNative.PowerWriteDCValueIndex(IntPtr.Zero, ref s, ref subProc, ref shortSchedGuid, schedPolicy);
        }
    }
}
