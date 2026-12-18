using System;
using System.IO;
using System.Runtime.InteropServices;

public partial class PowerCoreEngine {
    [DllImport("powrprof.dll")]
    private static extern uint PowerReadACValueIndex(IntPtr root, ref Guid scheme, ref Guid group,
        ref Guid setting, out uint value);

    [DllImport("powrprof.dll")]
    private static extern uint PowerReadDCValueIndex(IntPtr root, ref Guid scheme, ref Guid group,
        ref Guid setting, out uint value);

    // Windows Constrained DC parking parameters, applied on either power source.
    // Keep Eco's own boost and EPP targets. Times are check intervals, latency is in us.
    private static readonly Tuple<Guid, uint>[] EcoParking = {
        Tuple.Create(new Guid("7f2f5cfa-f10c-4823-b5e1-e93ae85f46b5"), 4u),    // HETEROPOLICY
        Tuple.Create(new Guid("4009efa7-e72d-4cba-9edf-91084ea8cbc3"), 6u),    // HETEROINCREASETIME
        Tuple.Create(new Guid("7f2492b6-60b1-45e5-ae55-773f8cd5caec"), 1u),    // HETERODECREASETIME
        Tuple.Create(new Guid("b000397d-9b0b-483d-98c9-692a6060cfbf"), 0u),    // HETEROINCREASETHRESHOLD
        Tuple.Create(new Guid("f8861c27-95e7-475c-865b-13c0cb3f9d6b"), 0u),    // HETERODECREASETHRESHOLD
        Tuple.Create(new Guid("97cfac41-2217-47eb-992d-618b1977c907"), 5000u)  // SOFTPARKLATENCY
    };

    // Keep the original AC/DC pairs across repeated Eco applications and process restarts.
    internal static bool ApplyHybridParking(Guid scheme, bool eco, string path) {
        try {
            Guid group = SubProcessorGuid;
            if (!File.Exists(path)) {
                if (!eco) return true;
                using (MemoryStream data = new MemoryStream())
                using (BinaryWriter writer = new BinaryWriter(data)) {
                    writer.Write(scheme.ToByteArray());
                    foreach (var entry in EcoParking) {
                        Guid id = entry.Item1;
                        uint ac, dc;
                        if (PowerReadACValueIndex(IntPtr.Zero, ref scheme, ref group, ref id, out ac) != 0 ||
                            PowerReadDCValueIndex(IntPtr.Zero, ref scheme, ref group, ref id, out dc) != 0)
                            return false;
                        writer.Write(id.ToByteArray());
                        writer.Write(ac);
                        writer.Write(dc);
                    }
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    File.WriteAllBytes(path + ".tmp", data.ToArray());
                    File.Move(path + ".tmp", path);
                }
            }

            uint[] acValues = new uint[EcoParking.Length], dcValues = new uint[EcoParking.Length];
            using (BinaryReader reader = new BinaryReader(File.OpenRead(path))) {
                if (reader.BaseStream.Length != 16 + EcoParking.Length * 24 ||
                    new Guid(reader.ReadBytes(16)) != scheme) return false;
                for (int i = 0; i < EcoParking.Length; i++) {
                    if (new Guid(reader.ReadBytes(16)) != EcoParking[i].Item1) return false;
                    acValues[i] = reader.ReadUInt32();
                    dcValues[i] = reader.ReadUInt32();
                }
            }
            bool ok = true;
            for (int i = 0; i < EcoParking.Length; i++) {
                Guid id = EcoParking[i].Item1;
                ok &= PowrProfNative.PowerWriteACValueIndex(IntPtr.Zero, ref scheme, ref group, ref id,
                    eco ? EcoParking[i].Item2 : acValues[i]) == 0;
                ok &= PowrProfNative.PowerWriteDCValueIndex(IntPtr.Zero, ref scheme, ref group, ref id,
                    eco ? EcoParking[i].Item2 : dcValues[i]) == 0;
            }
            if (!eco && ok) File.Delete(path);
            if (eco && !ok) ApplyHybridParking(scheme, false, path);
            return ok;
        } catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }
}
