using OpenLogix5000.Core;
using OpenLogix5000.Core.Comm;
using OpenLogix5000.Core.Model;
using OpenLogix5000.Core.Persistence;
using OpenLogix5000.Core.Validation;
using OpenLogix5000.App.Ui;
using ProgramType = OpenLogix5000.Core.Model.Program;

namespace OpenLogix5000.App;

/// <summary>
/// MDI shell: menu bar, organizer + editor MDI children, status bar (controller / file /
/// online mode / engine state). All project state lives in <see cref="ProjectSession"/>.
/// </summary>
public sealed class MainForm : Form
{
    private readonly StatusBarStrip _status = new();
    private OrganizerForm? _organizer;

    public MainForm()
    {
        Text = $"{VersionInfo.ProductName} {VersionInfo.Version} — {VersionInfo.Tagline}";
        Width = 1280;
        Height = 800;
        StartPosition = FormStartPosition.CenterScreen;
        IsMdiContainer = true;
        WindowState = FormWindowState.Maximized;

        BuildMenu();
        Controls.Add(_status);

        ProjectSession.Current.ProjectChanged += OnProjectChanged;
        ProjectSession.Current.OnlineChanged += UpdateStatus;

        // Start with a fresh default project so the shell is never empty.
        if (ProjectSession.Current.Project == null)
            ProjectSession.Current.NewProject("MyController", "1756-L83E", "Project1");
        else
            OnProjectChanged();

        ShowOrganizer();
    }

    // ------------------------------------------------------------------
    // Menu
    // ------------------------------------------------------------------

    private void BuildMenu()
    {
        var menu = new MenuStrip();

        var file = new ToolStripMenuItem("&File");
        file.DropDownItems.Add(MenuItem("&New Project...", Keys.Control | Keys.N, (_, _) => NewProjectDialog()));
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add(MenuItem("&Open...", Keys.Control | Keys.O, (_, _) => OpenDialog()));
        file.DropDownItems.Add(MenuItem("&Save", Keys.Control | Keys.S, (_, _) => SaveProject()));
        file.DropDownItems.Add(MenuItem("Save &As...", Keys.Control | Keys.Shift | Keys.S, (_, _) => SaveAsDialog()));
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add(MenuItem("Create &Archive...", Keys.None, (_, _) => CreateArchiveDialog()));
        file.DropDownItems.Add(MenuItem("&Restore from Archive...", Keys.None, (_, _) => RestoreArchiveDialog()));
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add(MenuItem("E&xit", Keys.None, (_, _) => Close()));

        var online = new ToolStripMenuItem("&Online");
        online.DropDownItems.Add(MenuItem("&Who Active...", Keys.None, (_, _) => WhoActive()));
        online.DropDownItems.Add(new ToolStripSeparator());
        online.DropDownItems.Add(MenuItem("Go Online (&Simulated PLC)", Keys.F4, (_, _) => GoOnlineSimulated()));
        online.DropDownItems.Add(MenuItem("Go Online (&Ethernet...)", Keys.None, (_, _) => GoOnlineEthernetDialog()));
        online.DropDownItems.Add(MenuItem("Go Online (DF1 &Simulated)", Keys.None, (_, _) => GoOnlineDf1Simulated()));
        online.DropDownItems.Add(MenuItem("Go Online (DF1 &Serial...)", Keys.None, (_, _) => GoOnlineDf1SerialDialog()));
        // Update 71: the remaining driver families (fieldbus, remote adapter, motion, virtual).
        online.DropDownItems.Add(MenuItem("Go Online (&All Drivers...)", Keys.None, (_, _) => GoOnlineDriverMenu()));
        online.DropDownItems.Add(MenuItem("Go &Offline", Keys.None, (_, _) => ProjectSession.Current.GoOffline()));
        online.DropDownItems.Add(new ToolStripSeparator());
        online.DropDownItems.Add(MenuItem("Upload Tags &from PLC...", Keys.None, (_, _) => UploadTagsFromPlc()));
        online.DropDownItems.Add(MenuItem("Download Tags &to PLC...", Keys.None, (_, _) => DownloadTagsToPlc()));
        online.DropDownItems.Add(MenuItem("&Verify against PLC...", Keys.None, (_, _) => VerifyAgainstPlc()));
        online.DropDownItems.Add(new ToolStripSeparator());
        online.DropDownItems.Add(MenuItem("&Run Engine", Keys.None, (_, _) => SetRunEngine(true)));
        online.DropDownItems.Add(MenuItem("S&top Engine", Keys.None, (_, _) => SetRunEngine(false)));

        var view = new ToolStripMenuItem("&View");
        view.DropDownItems.Add(MenuItem("&Organizer", Keys.None, (_, _) => ShowOrganizer()));
        view.DropDownItems.Add(MenuItem("&Controller Tags", Keys.None, (_, _) => ShowTagEditor("")));
        view.DropDownItems.Add(MenuItem("&Data Monitor", Keys.None, (_, _) => ShowDataMonitor()));
        view.DropDownItems.Add(MenuItem("Force &Table", Keys.None, (_, _) => ShowForceTable()));
        view.DropDownItems.Add(MenuItem("Cross-&Reference", Keys.Control | Keys.F, (_, _) => ShowCrossReference()));
        view.DropDownItems.Add(MenuItem("&Fault Log", Keys.None, (_, _) => ShowFaultLog()));
        view.DropDownItems.Add(MenuItem("Module &Status…", Keys.None, (_, _) => ShowModuleStatus()));
        view.DropDownItems.Add(MenuItem("Module &Properties…", Keys.None, (_, _) => ShowModuleProperties()));
        view.DropDownItems.Add(MenuItem("&Trends…", Keys.None, (_, _) => ShowTrend()));
        view.DropDownItems.Add(MenuItem("&Controller Properties", Keys.None, (_, _) => ShowControllerProperties()));
        view.DropDownItems.Add(MenuItem("&Project Validation…", Keys.None, (_, _) => ShowValidation()));
        view.DropDownItems.Add(MenuItem("&Compare Projects…", Keys.None, (_, _) => ShowCompareProjects()));
        view.DropDownItems.Add(MenuItem("Data &Types…", Keys.None, (_, _) => UdtEditorForm.ShowFor(this)));
        view.DropDownItems.Add(MenuItem("&Add-On Instructions…", Keys.None, (_, _) => AoiEditorForm.ShowFor(this)));
        view.DropDownItems.Add(MenuItem("&Sequencer Editor…", Keys.None, (_, _) => SequencerEditorForm.ShowFor(this)));

        // Update 53: Studio-style Edit menu — Undo/Redo over the snapshot edit history.
        var edit = new ToolStripMenuItem("&Edit");
        _undoItem = MenuItem("&Undo", Keys.Control | Keys.Z, (_, _) => DoUndo());
        _redoItem = MenuItem("&Redo", Keys.Control | Keys.Y, (_, _) => DoRedo());
        edit.DropDownItems.Add(_undoItem);
        edit.DropDownItems.Add(_redoItem);
        ProjectSession.Current.ProjectChanged += UpdateEditMenuState;

        var help = new ToolStripMenuItem("&Help");
        help.DropDownItems.Add(MenuItem("&About", Keys.None, (_, _) => ShowAbout()));

        menu.Items.AddRange(new ToolStripItem[] { file, online, edit, view, help });
        MainMenuStrip = menu;
        Controls.Add(menu);
        UpdateEditMenuState();
    }

    private ToolStripMenuItem? _undoItem;
    private ToolStripMenuItem? _redoItem;

    private void DoUndo()
    {
        if (ProjectSession.Current.Undo()) MessageBox.Show(this, "Undo complete.", "OpenLogix5000");
    }

    private void DoRedo()
    {
        if (ProjectSession.Current.Redo()) MessageBox.Show(this, "Redo complete.", "OpenLogix5000");
    }

    /// <summary>Enable/disable Undo/Redo menu items to match history availability.</summary>
    private void UpdateEditMenuState()
    {
        var s = ProjectSession.Current;
        if (_undoItem != null) _undoItem.Enabled = s.CanUndo;
        if (_redoItem != null) _redoItem.Enabled = s.CanRedo;
    }

    private static ToolStripMenuItem MenuItem(string text, Keys keys, EventHandler handler)
    {
        var item = new ToolStripMenuItem(text);
        if (keys != Keys.None) item.ShortcutKeys = keys;
        item.Click += handler;
        return item;
    }

    // ------------------------------------------------------------------
    // File actions
    // ------------------------------------------------------------------

    private void NewProjectDialog()
    {
        using var dlg = new NewProjectForm();
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        ProjectSession.Current.NewProject(dlg.ControllerName, dlg.CatalogNumber, dlg.ProjectName);
        _organizer?.Rebuild();
    }

    private void OpenDialog()
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Open Project",
            Filter = "OpenLogix5000 projects (*.olx5)|*.olx5|L5X interchange (*.l5x;*.L5X)|*.l5x;*.L5X|All files (*.*)|*.*",
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            ProjectSession.Current.Open(dlg.FileName);
            _organizer?.Rebuild();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not open project:\n{ex.Message}", "Open failed",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void SaveProject()
    {
        if (ProjectSession.Current.Project == null) return;
        if (string.IsNullOrEmpty(ProjectSession.Current.FilePath)) { SaveAsDialog(); return; }
        try { ProjectSession.Current.Save(); }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Save failed:\n{ex.Message}", "Save error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void SaveAsDialog()
    {
        using var dlg = new SaveFileDialog
        {
            Title = "Save Project As",
            Filter = "OpenLogix5000 projects (*.olx5)|*.olx5|All files (*.*)|*.*",
            DefaultExt = "olx5",
            FileName = ProjectSession.Current.Project?.Controller.Info.Name ?? "Project",
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try { ProjectSession.Current.SaveAs(dlg.FileName); }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Save failed:\n{ex.Message}", "Save error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void CreateArchiveDialog()
    {
        var project = ProjectSession.Current.Project;
        if (project == null) return;
        using var dlg = new SaveFileDialog
        {
            Title = "Create Project Archive",
            Filter = "OpenLogix5000 archives (*.ola)|*.ola|All files (*.*)|*.*",
            DefaultExt = "ola",
            FileName = (project.Controller.Info.Name ?? "Project") + "_" +
                       DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".ola",
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            ProjectArchive.Create(project, dlg.FileName, ProjectSession.BackupDirectory, includeBackups: 10);
            var manifest = ProjectArchive.ReadManifest(dlg.FileName);
            MessageBox.Show(this,
                $"Archive created:\n{dlg.FileName}" +
                (manifest != null && manifest.BackupCount > 0 ? $"\n{manifest.BackupCount} backup(s) included." : ""),
                "Create Archive", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Archive creation failed:\n{ex.Message}", "Archive error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RestoreArchiveDialog()
    {
        using var pick = new OpenFileDialog
        {
            Title = "Restore from Archive",
            Filter = "OpenLogix5000 archives (*.ola)|*.ola|All files (*.*)|*.*",
        };
        if (pick.ShowDialog(this) != DialogResult.OK) return;

        var manifest = ProjectArchive.ReadManifest(pick.FileName);
        var hint = manifest != null
            ? $"Project: {manifest.ProjectName}\nController: {manifest.ControllerName} ({manifest.CatalogNumber})\nCreated (UTC): {manifest.CreatedUtc}\nBackups included: {manifest.BackupCount}\n\n"
            : "This archive has no manifest.\n\n";

        using var folder = new FolderBrowserDialog
        {
            Description = "Choose the folder to restore the archive into",
            UseDescriptionForTitle = true,
        };
        if (folder.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            var projectPath = ProjectArchive.Extract(pick.FileName, folder.SelectedPath);
            var confirm = MessageBox.Show(this,
                hint + $"Extracted to:\n{folder.SelectedPath}\n\nOpen the restored project now?",
                "Restore from Archive", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (confirm == DialogResult.Yes)
            {
                ProjectSession.Current.Open(projectPath);
                _organizer?.Rebuild();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Restore failed:\n{ex.Message}", "Archive error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ------------------------------------------------------------------
    // Online actions
    // ------------------------------------------------------------------

    private void GoOnlineSimulated()
    {
        try
        {
            ProjectSession.Current.GoOnlineSimulated();
            ShowDataMonitor();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not go online (simulated):\n{ex.Message}", "Online error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void WhoActive()
    {
        using var dlg = new WhoActiveForm();
        if (dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrEmpty(dlg.SelectedAddress)) return;
        try
        {
            ProjectSession.Current.GoOnlineEthernet(dlg.SelectedAddress);
            ShowDataMonitor();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not go online to {dlg.SelectedAddress}:\n{ex.Message}", "Online error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void GoOnlineDf1Simulated()
    {
        try
        {
            ProjectSession.Current.GoOnlineDf1Simulated();
            ShowDataMonitor();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not go online (DF1 simulated):\n{ex.Message}", "Online error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void GoOnlineDf1SerialDialog()
    {
        using var dlg = new Df1SerialForm();
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            ProjectSession.Current.GoOnlineDf1Serial(dlg.Config);
            ShowDataMonitor();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not open the DF1 link:\n{ex.Message}", "Online error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ------------------------------------------------------------------
    // Update 71: driver-family selection (fieldbus / remote adapter / motion / virtual)
    // ------------------------------------------------------------------

    /// <summary>Opens the unified driver-selection dialog and connects through the chosen driver.</summary>
    private void GoOnlineDriverMenu()
    {
        using var dlg = new DriverSelectForm();
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        var kind = dlg.SelectedKind;
        try
        {
            switch (kind)
            {
                case DriverKind.Virtual:
                    using (var v = new VirtualDriverForm())
                    {
                        if (v.ShowDialog(this) != DialogResult.OK) return;
                        ProjectSession.Current.GoOnlineVirtual(v.Config);
                    }
                    break;
                case DriverKind.ControlNet:
                    using (var c = new ControlNetForm())
                    {
                        if (c.ShowDialog(this) != DialogResult.OK) return;
                        ProjectSession.Current.GoOnlineControlNetSimulated(c.Config);
                    }
                    break;
                case DriverKind.DeviceNet:
                    using (var d = new DeviceNetForm())
                    {
                        if (d.ShowDialog(this) != DialogResult.OK) return;
                        ProjectSession.Current.GoOnlineDeviceNetSimulated(d.Config);
                    }
                    break;
                case DriverKind.RemoteAdapter:
                    using (var r = new RemoteAdapterForm())
                    {
                        if (r.ShowDialog(this) != DialogResult.OK) return;
                        ProjectSession.Current.GoOnlineRemoteAdapter(r.Config);
                    }
                    break;
                case DriverKind.Motion:
                    ProjectSession.Current.GoOnlineMotion(BuildDemoMotionNetwork());
                    break;
                default:
                    MessageBox.Show(this, $"{kind} is selected from the Online menu directly.", "Driver",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
            }
            ShowDataMonitor();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not go online ({kind}):\n{ex.Message}", "Online error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>A small demo EtherCAT network (two axes) for the motion driver until a real
    /// master stack / axis configuration UI exists (HARDWARE_PENDING #31).</summary>
    private static MotionNetworkSession BuildDemoMotionNetwork() =>
        new(MotionAxisKind.EtherCat, new[]
        {
            new MotionAxisConfig { AxisName = "Axis_1", Kind = MotionAxisKind.EtherCat, NodeAddress = 1 },
            new MotionAxisConfig { AxisName = "Axis_2", Kind = MotionAxisKind.EtherCat, NodeAddress = 2 },
        });

    private void GoOnlineEthernetDialog()
    {
        using var dlg = new ToolStripInputPrompt("Go Online — Ethernet", "Controller IP address or host name:", "192.168.1.10");
        if (dlg.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dlg.Value)) return;
        try
        {
            ProjectSession.Current.GoOnlineEthernet(dlg.Value.Trim());
            ShowDataMonitor();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Could not go online:\n{ex.Message}", "Online error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ------------------------------------------------------------------
    // PLC transfer — tag database upload/download over CIP
    // ------------------------------------------------------------------

    private void UploadTagsFromPlc()
    {
        var session = ProjectSession.Current;
        if (!RequireCipOnline(session)) return;
        if (session.Project == null)
        {
            MessageBox.Show(this, "Open a project first.", "Upload tags", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var confirm = MessageBox.Show(this,
            "Upload the controller's tag database into this project?\r\n\r\n" +
            "Tags that already exist are skipped (never overwritten). TIMER/COUNTER/UDT tags and " +
            "BOOL/STRING arrays are not transferred yet (see docs\\HARDWARE_PENDING.md).\r\n\r\n" +
            "Routine logic (ladder/ST) is uploaded as well when the controller supports it — " +
            "the simulated PLC does; real hardware does not.",
            "Upload tags from PLC", MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
        if (confirm != DialogResult.OK) return;

        var project = session.Project;
        var report = RunTransfer("upload", () => new PlcTransferService(session.Client!).UploadTags(project));
        string logicNote;
        try
        {
            var svc = new PlcTransferService(session.Client!);
            if (svc.SupportsLogicTransfer())
            {
                var status = svc.PullLogic(project, out int routines, out var created);
                logicNote = status == 0
                    ? $" Logic uploaded: {routines} routine(s) replaced, {created.Count} tag(s) created."
                    : $" Logic upload rejected by controller (CIP status 0x{status:X2}).";
            }
            else
            {
                logicNote = " Controller does not support logic upload (tag data only).";
            }
        }
        catch (Exception ex)
        {
            logicNote = $" Logic upload skipped: {ex.Message}";
        }
        project.Dirty = true;
        session.IsDirty = true;
        _organizer?.Rebuild();
        using var dlg = new TransferResultForm("Upload from PLC", "Uploaded the controller tag database." + logicNote, report);
        dlg.ShowDialog(this);
    }

    private void DownloadTagsToPlc()
    {
        var session = ProjectSession.Current;
        if (!RequireCipOnline(session)) return;
        if (session.Project == null)
        {
            MessageBox.Show(this, "Open a project first.", "Download tags", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        // Studio 5000 builds before downloading and blocks on errors — same gate here.
        var validationIssues = ProjectValidator.Validate(session.Project);
        if (validationIssues.Any(i => i.Severity == ValidationSeverity.Error))
        {
            MessageBox.Show(this,
                "The project has build errors — the download is blocked (Studio 5000 behavior). " +
                "Review the validation report and fix the errors first.",
                "Download tags to PLC", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            ValidationForm.Show(this, validationIssues);
            return;
        }

        var confirm = MessageBox.Show(this,
            "Download this project's tag values to the controller?\r\n\r\n" +
            "Tags must already exist on the controller (symbol creation is not supported). " +
            "This project's current values will overwrite the controller's.\r\n\r\n" +
            "Routine logic is pushed to the simulated PLC as well, so it runs the new logic " +
            "immediately; real hardware receives tag values only.",
            "Download tags to PLC", MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
        if (confirm != DialogResult.OK) return;

        var project = session.Project;
        var report = RunTransfer("download", () => new PlcTransferService(session.Client!).DownloadTagValues(project));
        string logicNote;
        try
        {
            var svc = new PlcTransferService(session.Client!);
            var status = svc.PushLogic(project);
            logicNote = status == 0
                ? " Logic pushed: the controller now runs this project's routines (simulator extension)."
                : $" Logic push rejected (CIP status 0x{status:X2}) — tag values only.";
        }
        catch (Exception ex)
        {
            logicNote = $" Logic push skipped: {ex.Message}";
        }
        using var dlg = new TransferResultForm("Download to PLC", "Downloaded tag values to the controller." + logicNote, report);
        dlg.ShowDialog(this);
    }

    /// <summary>Update 68: project-vs-PLC verify (the online half of Studio 5000's Verify). Pulls the
    /// connected controller's routine logic, rebuilds it as a project, and compares the open project
    /// against it. The simulated PLC supports the logic-transfer extension; real hardware does not.</summary>
    private void VerifyAgainstPlc()
    {
        var session = ProjectSession.Current;
        if (!RequireCipOnline(session)) return;
        if (session.Project == null)
        {
            MessageBox.Show(this, "Open a project first.", "Verify against PLC", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            var svc = new PlcTransferService(session.Client!);
            if (!svc.SupportsLogicTransfer())
            {
                MessageBox.Show(this,
                    "The connected controller does not support logic transfer, so a project-vs-PLC " +
                    "verify is not available (the simulated PLC does; real hardware reports " +
                    "service-not-supported).",
                    "Verify against PLC", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var result = svc.VerifyAgainstPlc(session.Project);
            if (result == null)
            {
                MessageBox.Show(this, "The controller returned no logic to verify against.",
                    "Verify against PLC", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (result.Matches)
            {
                MessageBox.Show(this, "Verify complete — the open project matches the controller's logic.",
                    "Verify against PLC", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                CompareForm.ShowDifferences(this, result.Differences, "Open project vs PLC");
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Verify failed: {ex.Message}", "Verify against PLC",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private bool RequireCipOnline(ProjectSession session)
    {
        if (session.Client == null)
        {
            MessageBox.Show(this,
                "This operation needs an EtherNet/IP (CIP) connection.\r\n\r\n" +
                "Go Online via the simulated PLC or Ethernet first. DF1 links use word memory and " +
                "do not support tag-database transfer.",
                "PLC transfer", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }
        return true;
    }

    private TransferReport RunTransfer(string operation, Func<TransferReport> action)
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            return action();
        }
        catch (Exception ex)
        {
            var failed = new TransferReport();
            failed.Errors.Add($"{operation} failed: {ex.Message}");
            return failed;
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void SetRunEngine(bool run)
    {
        if (ProjectSession.Current.Simulator == null)
        {
            MessageBox.Show(this, "The engine only runs while online against the simulated PLC.",
                "Run engine", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        ProjectSession.Current.RunEngine = run;
        UpdateStatus();
    }

    // ------------------------------------------------------------------
    // Views
    // ------------------------------------------------------------------

    public void ShowOrganizer()
    {
        if (_organizer == null || _organizer.IsDisposed)
        {
            _organizer = new OrganizerForm { MdiParent = this };
            _organizer.Show();
        }
        _organizer.Activate();
    }

    /// <summary>Opens the right editor for a routine: SFC routines get the graphical SFC editor, FBD
    /// routines the graphical FBD editor, ladder/ST routines the ladder/ST editor. Used by the organizer
    /// and any other routine entry point.</summary>
    public void ShowRoutineEditor(ProgramType program, Routine routine)
    {
        if (routine.Language == RoutineLanguage.SFC) SfcEditorForm.ShowFor(this, program, routine);
        else if (routine.Language == RoutineLanguage.FunctionBlock) FbdEditorForm.ShowFor(this, program, routine);
        else LadderEditorForm.ShowFor(this, program, routine);
    }

    public void ShowLadderEditor(ProgramType program, Routine routine) => LadderEditorForm.ShowFor(this, program, routine);
    public void ShowTagEditor(string scope) => TagEditorForm.ShowFor(this, scope);
    public void ShowDataMonitor() => DataMonitorForm.ShowFor(this);
    public void ShowForceTable() => ForceTableForm.ShowFor(this);
    public void ShowCrossReference() => CrossReferenceForm.ShowFor(this);
    public void ShowFaultLog() => FaultLogForm.ShowFor(this);
    public void ShowModuleStatus() => new ModuleStatusForm().Show(this);
    public void ShowControllerProperties() => ControllerPropertiesForm.ShowFor(this);
    public void ShowTrend() => TrendForm.ShowFor(this);

    /// <summary>Studio-style module Properties. Opens the dialog for <paramref name="module"/>; with
    /// no module (menu entry) opens the first configured module or informs the user none exist.</summary>
    public void ShowModuleProperties(IoModule? module = null)
    {
        var project = ProjectSession.Current.Project;
        if (project == null) return;
        module ??= project.Controller.Io.LocalModules.FirstOrDefault();
        if (module == null)
        {
            MessageBox.Show(this, "No modules are configured in this project.", "Module Properties",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        ModulePropertiesForm.ShowFor(this, module);
    }

    public void ShowValidation()
    {
        var project = ProjectSession.Current.Project;
        if (project == null) return; // nothing to validate before a project exists
        ValidationForm.Show(this, ProjectValidator.Validate(project));
    }

    /// <summary>Studio-style project Compare: compare the open project against another project file
    /// (.olx5 or .L5X/.ACDX) and report every difference.</summary>
    public void ShowCompareProjects()
    {
        var current = ProjectSession.Current.Project;
        if (current == null)
        {
            MessageBox.Show(this, "Open a project first to compare.", "Compare Projects",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dlg = new OpenFileDialog
        {
            Title = "Select a project to compare against",
            Filter = "Project files (*.olx5;*.l5x;*.acdx)|*.olx5;*.l5x;*.acdx|All files (*.*)|*.*",
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        var other = CompareForm.LoadProjectFile(dlg.FileName);
        if (other == null)
        {
            MessageBox.Show(this, $"Could not load '{dlg.FileName}'.", "Compare Projects",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        CompareForm.Show(this, current, other,
            current.Controller.Info.Name.Length > 0 ? current.Controller.Info.Name : "Open project",
            System.IO.Path.GetFileName(dlg.FileName));
    }

    private void ShowAbout()
    {
        MessageBox.Show(this,
            $"{VersionInfo.ProductName} {VersionInfo.Version}\n{VersionInfo.Tagline}\n\n" +
            "An open Logix Designer-class programming environment.\n" +
            "Ladder/ST editing, tag database, UDTs, AOIs, L5X interchange,\n" +
            "EtherNet/IP connectivity and an in-process simulated PLC.",
            "About OpenLogix5000", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    // ------------------------------------------------------------------
    // Status bar
    // ------------------------------------------------------------------

    private void OnProjectChanged()
    {
        var p = ProjectSession.Current.Project;
        _status.Project = p == null ? "(none)" : $"{p.Controller.Info.Name} — {p.Controller.Name} [{p.Controller.CatalogNumber}]";
        _status.File = ProjectSession.Current.FilePath ?? "(unsaved)";
        UpdateStatus();
    }

    private void UpdateStatus()
    {
        _status.Mode = ProjectSession.Current.OnlineDescription;
        _status.Engine = ProjectSession.Current.RunEngine ? "RUNNING" : (ProjectSession.Current.Simulator == null ? "" : "STOPPED");
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        ProjectSession.Current.ProjectChanged -= OnProjectChanged;
        ProjectSession.Current.OnlineChanged -= UpdateStatus;
        base.OnFormClosed(e);
    }
}

/// <summary>Three-section status strip (project/file | online mode | engine).</summary>
public sealed class StatusBarStrip : StatusStrip
{
    private readonly ToolStripStatusLabel _project = new("/") { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripStatusLabel _mode = new("OFFLINE") { TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripStatusLabel _engine = new("") { TextAlign = ContentAlignment.MiddleLeft };
    private string _projectText = "/";

    public string Project
    {
        set { _projectText = value; _project.Text = value; }
    }

    public string File { set => _project.Text = $"{value}  ·  {_projectText}"; }
    public string Mode { set => _mode.Text = value; }
    public string Engine
    {
        set { _engine.Text = value; _engine.ForeColor = value == "RUNNING" ? Color.ForestGreen : Color.DimGray; }
    }

    public StatusBarStrip()
    {
        Items.Add(_project);
        Items.Add(new ToolStripStatusLabel("|") { BorderSides = ToolStripStatusLabelBorderSides.Left });
        Items.Add(_mode);
        Items.Add(new ToolStripStatusLabel("|") { BorderSides = ToolStripStatusLabelBorderSides.Left });
        Items.Add(_engine);
    }
}

/// <summary>Minimal single-textbox input prompt (IP address etc.).</summary>
public sealed class ToolStripInputPrompt : Form
{
    private readonly TextBox _box;

    public string Value => _box.Text;

    public ToolStripInputPrompt(string title, string prompt, string initial)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(420, 110);

        var label = new Label { Text = prompt, Left = 12, Top = 12, AutoSize = true };
        _box = new TextBox { Left = 12, Top = 36, Width = 396, Text = initial };
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Left = 232, Top = 70, Width = 80 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Left = 320, Top = 70, Width = 80 };
        AcceptButton = ok;
        CancelButton = cancel;
        Controls.AddRange(new Control[] { label, _box, ok, cancel });
    }
}