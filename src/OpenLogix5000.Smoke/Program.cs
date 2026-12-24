using System.Diagnostics;
using OpenLogix5000.Core;

namespace OpenLogix5000.Smoke;

/// <summary>
/// Headless self-test suite (predecessor pattern: no hardware, no UI required).
/// Exit code 0 = all green.
/// </summary>
internal static class Program
{
    private static int _passed;
    private static int _failed;
    private static readonly Stopwatch Watch = Stopwatch.StartNew();

    private static int Main(string[] args)
    {
        Console.WriteLine($"{VersionInfo.ProductName} smoke suite v{VersionInfo.Version}");
        Console.WriteLine(new string('-', 60));

        Test("version info sane", () =>
        {
            Assert(!string.IsNullOrEmpty(VersionInfo.ProductName));
            Assert(VersionInfo.ProjectExtension == ".olx5");
        });

        // ---- suites register here as they land (Phase 2+) ----
        ScanEngineSuite.Register();
        L5xSuite.Register();
        CipProtocolSuite.Register();
        Df1Suite.Register();
        InstructionSuite.Register();
        TransferSuite.Register();
        LadderLayoutSuite.Register();
        LadderEditSuite.Register();
        ValidationSuite.Register();
        StSuite.Register();
        DriverSuite.Register();   // Update 71: driver families (fieldbus / adapter / motion / virtual)
        AcdSuite.Register();      // Update 73: .ACD container reader/writer
        // DataModelSuite.Register();   // project/tag/UDT model
        // SimulatorSuite.Register();   // in-process simulated PLC end-to-end

        Console.WriteLine(new string('-', 60));
        Console.WriteLine($"{_passed} passed, {_failed} failed  ({Watch.Elapsed.TotalSeconds:F2}s)");
        return _failed == 0 ? 0 : 1;
    }

    public static void Test(string name, Action body)
    {
        try
        {
            body();
            _passed++;
            Console.WriteLine($"  PASS  {name}");
        }
        catch (Exception ex)
        {
            _failed++;
            var detail = ex is AssertException ? ex.Message : $"{ex.Message}  @  {FirstFrame(ex)}";
            Console.WriteLine($"  FAIL  {name}: {detail}");
        }
    }

    private static string FirstFrame(Exception ex)
    {
        var frame = ex.StackTrace?.Split('\n').Skip(1).FirstOrDefault();
        return frame?.Trim() ?? "(no stack)";
    }

    public static void Assert(bool condition, string? because = null)
    {
        if (!condition) throw new AssertException(because ?? "assertion failed");
    }

    public static void AssertEqual<T>(T expected, T actual, string? what = null)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new AssertException($"{what ?? "value"}: expected {expected}, got {actual}");
    }

    private sealed class AssertException : Exception
    {
        public AssertException(string message) : base(message) { }
    }
}