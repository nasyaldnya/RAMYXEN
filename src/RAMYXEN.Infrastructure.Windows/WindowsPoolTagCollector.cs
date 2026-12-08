using System.Runtime.InteropServices;
using System.Text;
using RAMYXEN.Core.Models;

namespace RAMYXEN.Infrastructure.Windows;

/// <summary>
/// Reads current kernel pool usage grouped by four-character pool tag.
/// Windows does not document SystemPoolTagInformation; every failure is surfaced as unavailable
/// and the caller must not infer a driver from aggregate pool counters alone.
/// </summary>
public sealed class WindowsPoolTagCollector
{
    private const int SystemPoolTagInformation = 22;
    private const uint StatusInfoLengthMismatch = 0xC0000004;
    private const int InitialBufferBytes = 64 * 1024;
    private const int MaximumBufferBytes = 32 * 1024 * 1024;
    private static readonly object QuerySync = new();
    private static readonly NtQuerySystemInformationDelegate? Query = ResolveQuery();
    private static readonly IReadOnlyDictionary<string, string> DriverMap = LoadDriverMap();

    private readonly object _sync = new();
    private PoolTagSnapshot _latest = new(
        DateTimeOffset.MinValue, false, "Pool-tag sample has not been collected yet.", [], DataSourceProvenance.Unavailable);

    public PoolTagSnapshot Latest { get { lock (_sync) return _latest; } }

    public PoolTagSnapshot Collect(DateTimeOffset now)
    {
        lock (_sync)
        {
            if (_latest.TimestampUtc != DateTimeOffset.MinValue && now - _latest.TimestampUtc < TimeSpan.FromSeconds(5))
                return _latest;

            _latest = Query is null
                ? Unavailable(now, "NtQuerySystemInformation is unavailable on this Windows installation.")
                : QueryPoolTags(now);
            return _latest;
        }
    }

    private static PoolTagSnapshot QueryPoolTags(DateTimeOffset now)
    {
        lock (QuerySync)
        {
            int bufferSize = InitialBufferBytes;
            while (bufferSize <= MaximumBufferBytes)
            {
                nint buffer = Marshal.AllocHGlobal(bufferSize);
                try
                {
                    int status = Query!(SystemPoolTagInformation, buffer, (uint)bufferSize, out uint requiredBytes);
                    uint unsignedStatus = unchecked((uint)status);
                    if (unsignedStatus == StatusInfoLengthMismatch)
                    {
                        long suggested = requiredBytes > bufferSize ? requiredBytes : (long)bufferSize * 2;
                        if (suggested > MaximumBufferBytes)
                            return Unavailable(now, "Windows reported a pool-tag table larger than RAMYXEN's safe query limit.");
                        bufferSize = checked((int)suggested);
                        continue;
                    }

                    if (status < 0)
                        return Unavailable(now, $"Windows did not provide pool-tag data (NTSTATUS 0x{unsignedStatus:X8}).");

                    int count = Marshal.ReadInt32(buffer, 0);
                    int headerBytes = IntPtr.Size == 8 ? 8 : 4;
                    int entryBytes = IntPtr.Size == 8 ? 40 : 28;
                    int maxEntries = (bufferSize - headerBytes) / entryBytes;
                    if (count < 0 || count > maxEntries)
                        return Unavailable(now, "Windows returned an invalid pool-tag table size.");

                    var tags = new List<PoolTagMemoryInfo>(count);
                    byte[] tagBytes = new byte[4];
                    for (int i = 0; i < count; i++)
                    {
                        int entry = headerBytes + (i * entryBytes);
                        Marshal.Copy(buffer + entry, tagBytes, 0, tagBytes.Length);
                        string tag = FormatTag(tagBytes);
                        int pagedUsedOffset = IntPtr.Size == 8 ? 16 : 12;
                        int nonpagedAllocsOffset = IntPtr.Size == 8 ? 24 : 16;
                        int nonpagedFreesOffset = IntPtr.Size == 8 ? 28 : 20;
                        int nonpagedUsedOffset = IntPtr.Size == 8 ? 32 : 24;

                        tags.Add(new PoolTagMemoryInfo(
                            Tag: tag,
                            PagedAllocations: unchecked((uint)Marshal.ReadInt32(buffer, entry + 4)),
                            PagedFrees: unchecked((uint)Marshal.ReadInt32(buffer, entry + 8)),
                            PagedBytes: ReadUIntPtr(buffer, entry + pagedUsedOffset),
                            NonpagedAllocations: unchecked((uint)Marshal.ReadInt32(buffer, entry + nonpagedAllocsOffset)),
                            NonpagedFrees: unchecked((uint)Marshal.ReadInt32(buffer, entry + nonpagedFreesOffset)),
                            NonpagedBytes: ReadUIntPtr(buffer, entry + nonpagedUsedOffset),
                            DriverHint: DriverMap.TryGetValue(tag, out string? hint) ? hint : ""));
                    }

                    return new PoolTagSnapshot(now, true, "Live pool-tag counters are available.",
                        tags.OrderByDescending(t => t.NonpagedBytes + t.PagedBytes).ToArray(), DataSourceProvenance.Live);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException)
                {
                    return Unavailable(now, $"Pool-tag query failed safely ({ex.GetType().Name}).");
                }
                finally
                {
                    Marshal.FreeHGlobal(buffer);
                }
            }

            return Unavailable(now, "Windows pool-tag data exceeded the query limit.");
        }
    }

    private static ulong ReadUIntPtr(nint buffer, int offset) => IntPtr.Size == 8
        ? unchecked((ulong)Marshal.ReadInt64(buffer, offset))
        : unchecked((uint)Marshal.ReadInt32(buffer, offset));

    private static string FormatTag(byte[] bytes)
    {
        string value = Encoding.ASCII.GetString(bytes);
        return value.All(c => c is >= ' ' and <= '~') ? value : $"0x{BitConverter.ToUInt32(bytes):X8}";
    }

    private static PoolTagSnapshot Unavailable(DateTimeOffset now, string reason) =>
        new(now, false, reason, [], DataSourceProvenance.Unavailable);

    private static NtQuerySystemInformationDelegate? ResolveQuery()
    {
        try
        {
            if (!NativeLibrary.TryLoad("ntdll.dll", out nint library) ||
                !NativeLibrary.TryGetExport(library, "NtQuerySystemInformation", out nint address))
                return null;
            return Marshal.GetDelegateForFunctionPointer<NtQuerySystemInformationDelegate>(address);
        }
        catch
        {
            return null;
        }
    }

    private static IReadOnlyDictionary<string, string> LoadDriverMap()
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        var roots = new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
        }.Where(p => !string.IsNullOrWhiteSpace(p)).Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (string root in roots)
        {
            foreach (string relative in new[]
            {
                @"Windows Kits\10\Debuggers\x64\triage\pooltag.txt",
                @"Windows Kits\10\Debuggers\x86\triage\pooltag.txt",
                @"Windows Kits\10\Debuggers\arm64\triage\pooltag.txt",
                @"Debugging Tools for Windows (x64)\triage\pooltag.txt"
            })
            {
                string path = Path.Combine(root, relative);
                try
                {
                    if (!File.Exists(path)) continue;
                    foreach (string line in File.ReadLines(path))
                    {
                        string[] fields = line.Split(" - ", 3, StringSplitOptions.TrimEntries);
                        if (fields.Length < 2 || fields[0].Length != 4 || fields[0].StartsWith("rem", StringComparison.OrdinalIgnoreCase))
                            continue;
                        string hint = fields.Length == 3 ? $"{fields[1]} — {fields[2]}" : fields[1];
                        if (!string.IsNullOrWhiteSpace(hint) && !hint.Equals("<unknown>", StringComparison.OrdinalIgnoreCase))
                            map.TryAdd(fields[0], hint);
                    }
                    if (map.Count > 0) return map;
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
        return map;
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate int NtQuerySystemInformationDelegate(int informationClass, nint information, uint informationLength, out uint returnLength);
}
