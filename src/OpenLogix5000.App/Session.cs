using OpenLogix5000.Core.Comm;
using OpenLogix5000.Core.Model;
using OpenLogix5000.Core.Persistence;

namespace OpenLogix5000.App;

public enum OnlineMode
{
    Offline,
    /// <summary>In-process simulated PLC (CipClient loopback over the real scan engine).</summary>
    Simulated,
    /// <summary>Ethernet to a real (or external simulated) controller on 44818.</summary>
    Ethernet,
    /// <summary>DF1 full-duplex link to the in-process MicroLogix-style word simulator.</summary>
    Df1Simulated,
    /// <summary>DF1 full-duplex link over a real serial port.</summary>
    Df1Serial,
}

/// <summary>
/// Application-wide session state: the open project, its file, dirty flag, and the online
/// connection. Online mode always goes through <see cref="CipClient"/> — the simulated PLC is
/// just a local server — so the UI's online code path is identical for simulator and hardware.
/// </summary>
public sealed class ProjectSession : IDisposable
{
    private static ProjectSession? _current;

    public static ProjectSession Current => _current ??= new ProjectSession();

    public Project? Project { get; private set; }
    public string? FilePath { get; private set; }
    public bool IsDirty { get; set; }

    // Update 53: Studio-style Undo/Redo. Snapshots are captured before each mutating edit via
    // BeginEdit(); Undo/Redo swap the live project and notify listeners.
    private readonly EditHistory _history = new();
    public EditHistory History => _history;
    public bool CanUndo => _history.CanUndo;
    public bool CanRedo => _history.CanRedo;

    /// <summary>Capture an undo checkpoint before mutating the open project. No-op if no project.</summary>
    public void BeginEdit()
    {
        if (Project == null) return;
        _history.Capture(Project);
    }

    /// <summary>Undo the last edit; returns true when a checkpoint was restored.</summary>
    public bool Undo()
    {
        var prev = _history.Undo(Project);
        if (prev == null) return false;
        Project = prev;
        IsDirty = true;
        ProjectChanged?.Invoke();
        return true;
}

    /// <summary>Redo the last undone edit; returns true when a snapshot was re-applied.</summary>
    public bool Redo()
    {
        var next = _history.Redo(Project);
        if (next == null) return false;
        Project = next;
        IsDirty = true;
        ProjectChanged?.Invoke();
        return true;
    }

    public OnlineMode Mode { get; private set; } = OnlineMode.Offline;
    public SimulatedPlcServer? Simulator { get; private set; }
    public CipClient? Client { get; private set; }
    public Df1Session? Df1 { get; private set; }
    public Df1TagMap? Df1Map { get; private set; }

    public string OnlineDescription => Mode switch
    {
        OnlineMode.Simulated => $"ONLINE (simulated) {Client?.Host}:{Client?.Port}",
        OnlineMode.Ethernet => $"ONLINE {Client?.Host}:{Client?.Port}",
        OnlineMode.Df1Simulated => $"ONLINE DF1 (simulated) {Df1?.Description}",
        OnlineMode.Df1Serial => $"ONLINE DF1 {Df1?.Description}",
        _ => "OFFLINE",
    };

    /// <summary>Raised whenever the project model changes (editors refresh, status bar updates).</summary>
    public event Action? ProjectChanged;
    /// <summary>Raised when online state changes.</summary>
    public event Action? OnlineChanged;

    /// <summary>Raises <see cref="ProjectChanged"/> after external model edits (properties windows etc.).</summary>
    public void NotifyChanged() => ProjectChanged?.Invoke();

    private ProjectSession() { }

    // ------------------------------------------------------------------
    // File operations
    // ------------------------------------------------------------------

    public void NewProject(string controllerName, string catalogNumber, string projectName)
    {
        GoOffline();
        Project = Project.CreateNew(controllerName, catalogNumber, projectName);
        FilePath = null;
        IsDirty = true;
        _history.Clear();
        ProjectChanged?.Invoke();
    }

    public void Open(string path)
    {
        GoOffline();
        Project = ProjectStore.Load(path);
        FilePath = path;
        IsDirty = false;
        _history.Clear(); // Studio clears undo on file open
        ProjectChanged?.Invoke();
    }

    public void Save()
    {
        if (Project == null) throw new InvalidOperationException("no project open");
        if (string.IsNullOrEmpty(FilePath)) throw new InvalidOperationException("no file path — use Save As");
        ProjectStore.BackupIfPresent(FilePath, BackupDirectory, keep: 20);
        ProjectStore.Save(Project, FilePath);
        IsDirty = false;
        ProjectChanged?.Invoke();
    }

    public void SaveAs(string path)
    {
        if (Project == null) throw new InvalidOperationException("no project open");
        ProjectStore.BackupIfPresent(path, BackupDirectory, keep: 20);
        ProjectStore.Save(Project, path);
        FilePath = path;
        IsDirty = false;
        ProjectChanged?.Invoke();
    }

    /// <summary>Backup vault location (workspace backups\ folder, Studio-style).</summary>
    public static string BackupDirectory
    {
        get
        {
            var root = FindWorkspaceRoot();
            var dir = Path.Combine(root, "backups");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    private static string FindWorkspaceRoot()
    {
        // Walk up from the executable until we find the OpenLogix5000 solution folder.
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "OpenLogix5000.sln"))) return dir.FullName;
            dir = dir.Parent;
        }
        return AppContext.BaseDirectory;
    }

    // ------------------------------------------------------------------
    // Online operations
    // ------------------------------------------------------------------

    /// <summary>Go online against the in-process simulator running this project's logic.</summary>
    public void GoOnlineSimulated()
    {
        if (Project == null) throw new InvalidOperationException("no project open");
        GoOffline();

        Simulator = new SimulatedPlcServer(Project, 0);
        Simulator.Start();
        Client = new CipClient("127.0.0.1", Simulator.Port);
        Client.Connect();
        Mode = OnlineMode.Simulated;
        OnlineChanged?.Invoke();
    }

    /// <summary>Go online over Ethernet (44818) to a real or external controller.</summary>
    public void GoOnlineEthernet(string host, int port = CipConstants.EipPort)
    {
        GoOffline();
        Client = new CipClient(host, port);
        Client.Connect(); // throws on failure — caller shows the error
        Mode = OnlineMode.Ethernet;
        OnlineChanged?.Invoke();
    }

    /// <summary>Go online against the in-process DF1 word-memory simulator. Project tags are
    /// mapped onto N7 words (see <see cref="Df1TagMap"/>) and seeded from their initial values.</summary>
    public void GoOnlineDf1Simulated()
    {
        if (Project == null) throw new InvalidOperationException("no project open");
        GoOffline();

        Df1Map = Df1TagMap.Build(Project);
        var plc = new Df1SimulatedPlc(Df1WireProfile.TestProfile());
        SeedDf1Simulator(plc, Df1Map);

        var config = new Df1DriverConfig { ErrorCheck = Df1ErrorCheck.Crc };
        Df1 = new Df1Session(Df1WireProfile.TestProfile(), config, new SimulatedTransport(config, plc));
        Df1.Connect();
        Mode = OnlineMode.Df1Simulated;
        OnlineChanged?.Invoke();
    }

    /// <summary>Go online over a real serial port with the given DF1 driver configuration.</summary>
    public void GoOnlineDf1Serial(Df1DriverConfig config)
    {
        GoOffline();
        if (Project != null) Df1Map = Df1TagMap.Build(Project); // for display/monitor parity
        var transport = new SerialTransport(config);
        Df1 = new Df1Session(Df1WireProfile.TestProfile(), config, transport);
        Df1.Connect(); // throws on failure — caller shows the error
        Mode = OnlineMode.Df1Serial;
        OnlineChanged?.Invoke();
    }

    private void SeedDf1Simulator(Df1SimulatedPlc plc, Df1TagMap map)
    {
        // Seed through the same word layout the monitor reads, using the project's initial values.
        foreach (var (path, entry) in map.Entries)
        {
            var tag = FindTag(path);
            if (tag == null) continue;
            var words = Df1TagMap.SeedWords(tag);
            if (words.Length > 0) plc.Seed(Df1TagMap.FileNumber, entry.Element, words);
        }
    }

    private Tag? FindTag(string path)
    {
        var project = Project;
        if (project == null) return null;
        int colon = path.IndexOf(':');
        if (colon < 0)
            return project.Controller.ControllerTags.Find(path);
        string programName = path[..colon];
        string tagName = path[(colon + 1)..];
        return project.Controller.AllPrograms.FirstOrDefault(p => p.Name == programName)?.Tags.Find(tagName);
    }

    public void GoOffline()
    {
        try { Client?.Dispose(); } catch { }
        Client = null;
        try { Simulator?.Dispose(); } catch { }
        Simulator = null;
        try { Df1?.Dispose(); } catch { }
        Df1 = null;
        Df1Map = null;
        if (Mode != OnlineMode.Offline)
        {
            Mode = OnlineMode.Offline;
            OnlineChanged?.Invoke();
        }
    }

    public bool RunEngine
    {
        get => Simulator?.RunEngine ?? false;
        set { if (Simulator != null) Simulator.RunEngine = value; }
    }

    public bool IsOnline => Mode != OnlineMode.Offline && (Client != null || Df1 != null);

    public void Dispose() => GoOffline();
}