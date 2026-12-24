using OpenLogix5000.Core.Model;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Studio 5000's per-module Properties dialog (the <c>_756_*_pg_1</c> / <c>flex*_config_pg_1</c>
/// equivalent): three tabs over one <see cref="IoModule"/> —
/// <b>General</b> (identity, slot, parent/topology, EKey state, inhibit/major-fault flags),
/// <b>I/O Mappings</b> (produced/consumed tag mappings: direction, tag, offset, size, data type) and
/// <b>Parameters</b> (module-specific key/value configuration). Hardware identity fields
/// (vendor id / product type / product code) are read-only — they come from the catalog, not the
/// user. Applied changes mutate the live model, mark the project dirty and raise ProjectChanged so
/// open views (Organizer, Module Status) refresh.
/// </summary>
public sealed class ModulePropertiesForm : Form
{
    private static readonly string[] EKeyStates = { "", "ExactMatch", "CompatibleMatch", "CompatibleModule", "Incompatible", "Disabled" };

    private readonly IoModule _module;

    // General tab
    private readonly TextBox _name = new() { Width = 260 };
    private readonly TextBox _catalog = new() { Width = 200 };
    private readonly TextBox _description = new() { Width = 420 };
    private readonly TextBox _comment = new() { Width = 420, Multiline = true, Height = 56, ScrollBars = ScrollBars.Vertical };
    private readonly NumericUpDown _slot = new() { Minimum = 0, Maximum = 30, Width = 70 };
    private readonly Label _vendor = new() { AutoSize = true };
    private readonly Label _product = new() { AutoSize = true };
    private readonly NumericUpDown _major = new() { Minimum = 0, Maximum = 255, Width = 70 };
    private readonly NumericUpDown _minor = new() { Minimum = 0, Maximum = 255, Width = 70 };
    private readonly ComboBox _ekey = new() { Width = 160, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _portType = new() { Width = 160 };
    private readonly TextBox _parent = new() { Width = 160 };
    private readonly NumericUpDown _parentPort = new() { Minimum = 0, Maximum = 64, Width = 70 };
    private readonly CheckBox _inhibited = new() { AutoSize = true, Text = "Inhibit module" };
    private readonly CheckBox _majorFault = new() { AutoSize = true, Text = "Major fault on controller fault" };

    // Mappings tab
    private readonly DataGridView _mappings = new()
    {
        Dock = DockStyle.Fill,
        AllowUserToAddRows = false,
        RowHeadersVisible = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
    };

    // Parameters tab
    private readonly DataGridView _parameters = new()
    {
        Dock = DockStyle.Fill,
        AllowUserToAddRows = true,
        RowHeadersVisible = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
    };

    public static void ShowFor(MainForm main, IoModule module)
    {
        var form = new ModulePropertiesForm(module) { MdiParent = main };
        form.Show();
        form.Activate();
    }

    private ModulePropertiesForm(IoModule module)
    {
        _module = module;
        var title = string.IsNullOrEmpty(module.ModuleName) ? module.CatalogNumber : module.ModuleName;
        Text = $"Module Properties — {title}";
        ClientSize = new Size(640, 520);
        MinimumSize = new Size(560, 420);
        StartPosition = FormStartPosition.CenterParent;

        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(BuildGeneralTab());
        tabs.TabPages.Add(BuildMappingsTab());
        tabs.TabPages.Add(BuildParametersTab());

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 44,
            Padding = new Padding(6, 8, 6, 6),
        };
        var ok = new Button { Text = "OK", Width = 84, Height = 26 };
        var cancel = new Button { Text = "Cancel", Width = 84, Height = 26, DialogResult = DialogResult.Cancel };
        ok.Click += (_, _) => ApplyAndClose();
        buttons.Controls.Add(ok);
        buttons.Controls.Add(cancel);

        Controls.Add(tabs);
        Controls.Add(buttons);
        AcceptButton = ok;
        CancelButton = cancel;

        LoadFromModel();
    }

    // ---------- General ----------

    private TabPage BuildGeneralTab()
    {
        var page = new TabPage("General");
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(10, 8, 10, 6),
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        int row = 0;
        void AddRow(string label, Control control)
        {
            table.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Padding = new Padding(0, 6, 8, 0) }, 0, row);
            control.Anchor = AnchorStyles.Left;
            table.Controls.Add(control, 1, row);
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            row++;
        }

        AddRow("Module name:", _name);
        AddRow("Catalog number:", _catalog);
        AddRow("Description:", _description);
        AddRow("Comment:", _comment);
        AddRow("Slot:", _slot);
        // Hardware identity (vendor/product ids) is read-only — it comes from the catalog.
        var identPanel = new FlowLayoutPanel { AutoSize = true };
        identPanel.Controls.Add(_vendor);
        identPanel.Controls.Add(_product);
        AddRow("Vendor / Product id:", identPanel);
        var revPanel = new FlowLayoutPanel { AutoSize = true };
        revPanel.Controls.Add(_major);
        revPanel.Controls.Add(new Label { Text = ".", AutoSize = true, Padding = new Padding(4, 6, 4, 0) });
        revPanel.Controls.Add(_minor);
        AddRow("Revision:", revPanel);
        _ekey.Items.AddRange(EKeyStates);
        AddRow("EKey state:", _ekey);
        _portType.Items.AddRange(new object[] { "ICP", "Ethernet", "PointIO", "Flex", "RIOChassis", "5094", "HF", "DH+", "ControlNet" });
        _portType.DropDownStyle = ComboBoxStyle.DropDown;
        AddRow("Connection port type:", _portType);
        AddRow("Parent module:", _parent);
        AddRow("Parent port id:", _parentPort);
        AddRow("", _inhibited);
        AddRow("", _majorFault);

        page.Controls.Add(table);
        return page;
    }

    // ---------- I/O mappings ----------

    private TabPage BuildMappingsTab()
    {
        var page = new TabPage("I/O Mappings");
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(10) };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

        var dirColumn = new DataGridViewComboBoxColumn
        {
            HeaderText = "Direction",
            FillWeight = 20,
            FlatStyle = FlatStyle.Standard,
        };
        dirColumn.Items.AddRange("Input", "Output");
        _mappings.Columns.Add(dirColumn);
        _mappings.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tag", FillWeight = 35 });
        _mappings.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Offset", FillWeight = 15 });
        _mappings.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Size", FillWeight = 15 });
        _mappings.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Data Type", FillWeight = 15 });

        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, Height = 34 };
        var add = new Button { Text = "Add", Width = 70, Height = 26 };
        var remove = new Button { Text = "Remove", Width = 80, Height = 26 };
        add.Click += (_, _) => _mappings.Rows.Add("Input", "", 0, 0, "DINT");
        remove.Click += (_, _) =>
        {
            if (_mappings.CurrentRow != null) _mappings.Rows.Remove(_mappings.CurrentRow);
        };
        bar.Controls.Add(add);
        bar.Controls.Add(remove);

        layout.Controls.Add(_mappings, 0, 0);
        layout.Controls.Add(bar, 0, 1);
        page.Controls.Add(layout);
        return page;
    }

    // ---------- Parameters ----------

    private TabPage BuildParametersTab()
    {
        var page = new TabPage("Parameters");
        _parameters.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Parameter", FillWeight = 40 });
        _parameters.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Value", FillWeight = 60 });

        var hint = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 24,
            Text = "Module-specific configuration parameters (name = value).",
            AutoSize = false,
            ForeColor = SystemColors.GrayText,
            Padding = new Padding(10, 4, 0, 0),
        };
        page.Controls.Add(_parameters);
        page.Controls.Add(hint);
        return page;
    }

    // ---------- load / apply ----------

    private void LoadFromModel()
    {
        _name.Text = _module.ModuleName;
        _catalog.Text = _module.CatalogNumber;
        _description.Text = _module.Description ?? "";
        _comment.Text = _module.Comment ?? "";
        _slot.Value = Math.Clamp(_module.Slot, 0, 30);
        _vendor.Text = $"Vendor {_module.Vendor}";
        _product.Text = $"Type {_module.ProductType} / Code {_module.ProductCode}";
        _major.Value = Math.Clamp(_module.MajorRevision, 0, 255);
        _minor.Value = Math.Clamp(_module.MinorRevision, 0, 255);
        _ekey.SelectedIndex = Math.Max(0, Array.IndexOf(EKeyStates, _module.EKeyState));
        _portType.Text = _module.PortType;
        _parent.Text = _module.ParentModule;
        _parentPort.Value = Math.Clamp(_module.ParentModPortId, 0, 64);
        _inhibited.Checked = _module.Inhibited;
        _majorFault.Checked = _module.MajorFault;

        foreach (var mp in _module.Mappings)
            _mappings.Rows.Add(mp.Direction, mp.TagName, mp.Offset, mp.Size, mp.DataType);

        foreach (var (key, value) in _module.Parameters)
            _parameters.Rows.Add(key, value);
    }

    private void ApplyAndClose()
    {
        _module.ModuleName = _name.Text.Trim();
        _module.CatalogNumber = _catalog.Text.Trim();
        _module.Description = _description.Text.Trim();
        _module.Comment = _comment.Text.Trim();
        _module.Slot = (int)_slot.Value;
        _module.MajorRevision = (int)_major.Value;
        _module.MinorRevision = (int)_minor.Value;
        _module.EKeyState = EKeyStates[Math.Max(0, _ekey.SelectedIndex)];
        _module.PortType = _portType.Text.Trim();
        _module.ParentModule = _parent.Text.Trim();
        _module.ParentModPortId = (int)_parentPort.Value;
        _module.Inhibited = _inhibited.Checked;
        _module.MajorFault = _majorFault.Checked;

        _module.Mappings.Clear();
        foreach (DataGridViewRow row in _mappings.Rows)
        {
            if (row.IsNewRow) continue;
            _module.Mappings.Add(new IoMapping
            {
                Direction = row.Cells[0].Value?.ToString() ?? "Input",
                TagName = row.Cells[1].Value?.ToString() ?? "",
                Offset = ToInt(row.Cells[2].Value),
                Size = ToInt(row.Cells[3].Value),
                DataType = row.Cells[4].Value?.ToString() ?? "DINT",
            });
        }

        _module.Parameters.Clear();
        foreach (DataGridViewRow row in _parameters.Rows)
        {
            if (row.IsNewRow) continue;
            var key = row.Cells[0].Value?.ToString()?.Trim();
            if (string.IsNullOrEmpty(key)) continue;
            _module.Parameters[key] = row.Cells[1].Value?.ToString() ?? "";
        }

        ProjectSession.Current.IsDirty = true;
        ProjectSession.Current.NotifyChanged();
        Close();
    }

    private static int ToInt(object? value) =>
        value == null ? 0 : int.TryParse(value.ToString(), out var n) ? n : 0;
}