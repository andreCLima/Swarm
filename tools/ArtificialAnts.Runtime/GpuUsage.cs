using System.Runtime.InteropServices;

namespace ArtificialAnts.Runtime;

// Host-wide utilization of the busiest engine. Windows exposes one counter per process and engine.
internal sealed class GpuUsage : IDisposable
{
    private nint query;
    private nint counter;

    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    private static extern uint PdhOpenQueryW(string? source, nuint data, out nint query);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    private static extern uint PdhAddEnglishCounterW(nint query, string path, nuint data, out nint counter);
    [DllImport("pdh.dll")]
    private static extern uint PdhCollectQueryData(nint query);
    [DllImport("pdh.dll")]
    private static extern uint PdhCloseQuery(nint query);
    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    private static extern uint PdhGetFormattedCounterArrayW(nint counter, uint format, ref uint size,
        out uint count, nint buffer);

    [StructLayout(LayoutKind.Sequential)]
    private struct Value
    {
        public uint Status;
        public double Percent;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Item
    {
        public nint Name;
        public Value Value;
    }

    public GpuUsage()
    {
        if (!OperatingSystem.IsWindows()) return;
        try
        {
            if (PdhOpenQueryW(null, 0, out query) != 0) return;
            if (PdhAddEnglishCounterW(query, @"\GPU Engine(*)\Utilization Percentage", 0, out counter) != 0 ||
                PdhCollectQueryData(query) != 0) Dispose();
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
        {
            Dispose();
        }
    }

    public double? Read()
    {
        const uint formatDouble = 0x200, moreData = 0x800007D2;
        if (query == 0 || PdhCollectQueryData(query) != 0) return null;
        uint size = 0;
        if (PdhGetFormattedCounterArrayW(counter, formatDouble, ref size, out _, 0) != moreData || size == 0)
            return null;
        var buffer = Marshal.AllocHGlobal(checked((int)size));
        try
        {
            if (PdhGetFormattedCounterArrayW(counter, formatDouble, ref size, out var count, buffer) != 0)
                return null;
            var totals = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            int stride = Marshal.SizeOf<Item>();
            for (int i = 0; i < count; i++)
            {
                var item = Marshal.PtrToStructure<Item>(buffer + i * stride);
                if (item.Value.Status > 1 || !double.IsFinite(item.Value.Percent)) continue;
                var name = Marshal.PtrToStringUni(item.Name);
                if (name == null) continue;
                int start = name.IndexOf("_luid_", StringComparison.OrdinalIgnoreCase);
                if (start < 0) continue;
                string engine = name[start..];
                totals[engine] = totals.GetValueOrDefault(engine) + item.Value.Percent;
            }
            return totals.Count == 0 ? null : Math.Clamp(totals.Values.Max(), 0, 100);
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    public void Dispose()
    {
        if (query != 0) PdhCloseQuery(query);
        query = 0;
    }
}
