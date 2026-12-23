using OpenLogix5000.Core.Model;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Studio 5000's Add-On Instruction editor: lists the project's AOIs, lets you create/delete them
/// and edit their parameters (name, direction Input/Output/InOut/Local, data type, dimensions,
/// default value, description) plus description and revision. Edits apply to the live model
/// immediately and mark the project dirty. AOI internal logic/routines are edited like any other
/// routine (they appear in the organizer when an AOI has routines).
/// </summary>
public sealed class AoiEditorForm : Form
{
    private static AoiEditorForm? _instance;

    private static readonly string[] ScalarTypes =
    {
        "BOOL", "SINT", "INT", "DINT", "LINT", "USINT", "UINT", "UDINT", "ULINT",
        "REAL", "LREAL", "BYTE", "WORD", "DWORD", "LWORD", "STRING",
    };

    private readonly ListBox _aois = new() { Dock = DockStyle.Fill, IntegralHeight = false };
    private readonly TextBox _description = new() { Dock = DockStyle.Top };
    private readonly NumericUpDown _revMajor = new() { Minimum = 0, Maximum = 255, Width = 70 };
    private readonly NumericUpDown _revMinor = new() { Minimum = 0, Maximum = 255, Width = 70 };
    private readonly CheckBox _protected = new() { AutoSize = true, Text = "Protected (signature-protected in Studio)" };
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        RowHeadersVisible = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
    };
    private readonly Label _infoLabel = new()
    {
        Dock = DockStyle.Bottom,
        Height = 26,
        BorderStyle = BorderStyle.Fixed3D,
        Padding = new Padding(6, 4, 6, 4),
        Text = "",
    };

    private AddOnInstruction? _selected;

    public static void ShowFor(MainForm main)
    {
        if (_instance == null || _instance.IsDisposed)
        {
            _instance = new AoiEditorForm { MdiParent = main };
            _instance.Show();
        }
        _instance.Activate();
        _instance.RefreshAois();
    }

    private AoiEditorForm()
    {
        Text = "Add-On Instructions";
        ClientSize = new Size(900, 520);
        MinimumSize = new Size(680, 360);

        var left = new Panel { Dock = DockStyle.Left, Width = 200, Padding = new Padding(6) };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 34 };
        var newBtn = new Button { Text = "New…", Width = 80, Height = 26 };
        var delBtn = new Button { Text = "Delete", Width = 80, Height = 26 };
        newBtn.Click += (_, _) => NewAoi();
        delBtn.Click += (_, _) => DeleteAoi();
        buttons.Controls.Add(newBtn);
        buttons.Controls.Add(delBtn);
        left.Controls.Add(_aois);
        left.Controls.Add(buttons);

        var right = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6) };
        var descLabel = new Label { Text = "Description:", AutoSize = true, Dock = DockStyle.Top };
        _description.TextChanged += (_, _) => { if (_selected != null) { _selected.Description = _description.Text; MarkDirty(); } };

        var revPanel = new Panel { Dock = DockStyle.Top, Height = 34 };
        var revLabel = new Label { Text = "Revision:", AutoSize = true, Location = new Point(0, 8) };
        _revMajor.Location = new Point(60, 5);
        _revMajor.ValueChanged += (_, _) => { if (_selected != null) { _selected.RevisionMajor = (int)_revMajor.Value; MarkDirty(); } };
        var revDot = new Label { Text = ".", AutoSize = true, Location = new Point(134, 8) };
        _revMinor.Location = new Point(142, 5);
        _revMinor.ValueChanged += (_, _) => { if (_selected != null) { _selected.RevisionMinor = (int)_revMinor.Value; MarkDirty(); } };
        _protected.Location = new Point(240, 7);
        _protected.CheckedChanged += (_, _) => { if (_selected != null) { _selected.Protected = _protected.Checked; MarkDirty(); } };
        revPanel.Controls.Add(revLabel);
        revPanel.Controls.Add(_revMajor);
        revPanel.Controls.Add(revDot);
        revPanel.Controls.Add(_revMinor);
        revPanel.Controls.Add(_protected);

        _grid.Columns.Add("Name", "Name");
        _grid.Columns.Add("Dir", "Direction");
        _grid.Columns.Add("Type", "Data Type");
        _grid.Columns.Add("Dims", "Dimensions");
        _grid.Columns.Add("Default", "Default");
        _grid.Columns.Add("Desc", "Description");
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) EditParameter(); };

        var paramButtons = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 34 };
        var addParam = new Button { Text = "Add Parameter…", Width = 120, Height = 26 };
        var editParam = new Button { Text = "Edit Parameter…", Width = 120, Height = 26 };
        var removeParam = new Button { Text = "Remove Parameter", Width = 130, Height = 26 };
        addParam.Click += (_, _) => AddParameter();
        editParam.Click += (_, _) => EditParameter();
        removeParam.Click += (_, _) => RemoveParameter();
        paramButtons.Controls.Add(addParam);
        paramButtons.Controls.Add(editParam);
        paramButtons.Controls.Add(removeParam);

        right.Controls.Add(_grid);
        right.Controls.Add(paramButtons);
        right.Controls.Add(revPanel);
        right.Controls.Add(_description);
        right.Controls.Add(descLabel);

        Controls.Add(right);
        Controls.Add(left);
        Controls.Add(_infoLabel);

        _aois.SelectedIndexChanged += (_, _) => SelectAoi();
    }

    // ---------- AOI list ----------

    private void RefreshAois()
    {
        var keep = _aois.SelectedItem as string;
        _aois.BeginUpdate();
        _aois.Items.Clear();
        var project = ProjectSession.Current.Project;
        if (project != null)
            foreach (var aoi in project.Controller.AddOnInstructions)
                _aois.Items.Add(aoi.Name);
        _aois.EndUpdate();

        if (keep != null && _aois.Items.Contains(keep)) _aois.SelectedItem = keep;
        else if (_aois.Items.Count > 0) _aois.SelectedIndex = 0;
        else { _selected = null; RenderParameters(); }
    }

    private void SelectAoi()
    {
        var name = _aois.SelectedItem as string;
        _selected = ProjectSession.Current.Project?.Controller.AddOnInstructions.Find(name ?? "");
        RenderParameters();
    }

    private void NewAoi()
    {
        using var dlg = new ToolStripInputPrompt("New Add-On Instruction", "Instruction name:", "");
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        var name = dlg.Value.Trim();
        if (name.Length == 0) return;
        var project = ProjectSession.Current.Project;
        if (project == null) return;
        if (project.Controller.AddOnInstructions.Contains(name))
        {
            MessageBox.Show(this, $"Add-On Instruction \"{name}\" already exists.", "Add-On Instructions",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        project.Controller.AddOnInstructions.Add(new AddOnInstruction { Name = name });
        MarkDirty();
        RefreshAois();
        _aois.SelectedItem = name;
    }

    private void DeleteAoi()
    {
        if (_selected == null) return;
        var result = MessageBox.Show(this,
            $"Delete add-on instruction \"{_selected.Name}\"?",
            "Add-On Instructions", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (result != DialogResult.Yes) return;
        ProjectSession.Current.Project?.Controller.AddOnInstructions.Remove(_selected.Name);
        MarkDirty();
        _selected = null;
        RefreshAois();
    }

    // ---------- parameter grid ----------

    private void RenderParameters()
    {
        _grid.Rows.Clear();
        if (_selected != null)
        {
            _description.Text = _selected.Description;
            _revMajor.Value = Math.Clamp(_selected.RevisionMajor, 0, 255);
            _revMinor.Value = Math.Clamp(_selected.RevisionMinor, 0, 255);
            _protected.Checked = _selected.Protected;
            foreach (var p in _selected.Parameters)
            {
                var row = new DataGridViewRow { Tag = p };
                row.Cells.Add(new DataGridViewTextBoxCell { Value = p.Name });
                row.Cells.Add(new DataGridViewTextBoxCell { Value = p.Direction.ToString() });
                row.Cells.Add(new DataGridViewTextBoxCell { Value = p.DataTypeName });
                row.Cells.Add(new DataGridViewTextBoxCell { Value = FormatDims(p.Dimensions) });
                row.Cells.Add(new DataGridViewTextBoxCell { Value = p.DefaultValue });
                row.Cells.Add(new DataGridViewTextBoxCell { Value = p.Description });
                _grid.Rows.Add(row);
            }
            _infoLabel.Text = $"{_selected.Parameters.Count} parameter(s)   ·   " +
                              $"{_selected.LocalTags.Count} local tag(s)   ·   " +
                              $"{_selected.Routines.Count} routine(s)";
        }
        else
        {
            _description.Text = "";
            _infoLabel.Text = "";
        }
    }

    private void AddParameter()
    {
        if (_selected == null) return;
        using var dlg = new ParameterDialog("New Parameter", _selected, TypeNames(), null);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        _selected.Parameters.Add(dlg.Result);
        MarkDirty();
        RenderParameters();
    }

    private void EditParameter()
    {
        if (_selected == null || _grid.SelectedRows.Count == 0) return;
        if (_grid.SelectedRows[0].Tag is not AoiParameter parameter) return;
        using var dlg = new ParameterDialog("Edit Parameter", _selected, TypeNames(), parameter);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        parameter.Name = dlg.Result.Name;
        parameter.Direction = dlg.Result.Direction;
        parameter.DataTypeName = dlg.Result.DataTypeName;
        parameter.Dimensions = dlg.Result.Dimensions;
        parameter.DefaultValue = dlg.Result.DefaultValue;
        parameter.Description = dlg.Result.Description;
        MarkDirty();
        RenderParameters();
    }

    private void RemoveParameter()
    {
        if (_selected == null || _grid.SelectedRows.Count == 0) return;
        if (_grid.SelectedRows[0].Tag is not AoiParameter parameter) return;
        _selected.Parameters.Remove(parameter);
        MarkDirty();
        RenderParameters();
    }

    private IEnumerable<string> TypeNames()
    {
        var names = ScalarTypes.ToList();
        var project = ProjectSession.Current.Project;
        if (project != null)
            foreach (var dt in project.Controller.DataTypes)
                if (dt.Name != _selected?.Name) names.Add(dt.Name);
        return names;
    }

    private static string FormatDims(int[] dims) => dims.Length == 0 ? "" : string.Join(",", dims);

    private static int[] ParseDims(string text)
    {
        text = text.Trim();
        if (text.Length == 0) return Array.Empty<int>();
        return text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => int.TryParse(s, out var n) ? Math.Clamp(n, 0, 65535) : 0)
            .Where(n => n > 0)
            .ToArray();
    }

    private void MarkDirty() => ProjectSession.Current.IsDirty = true;

    /// <summary>Parameter create/edit dialog. Validation happens in the OK handler.</summary>
    private sealed class ParameterDialog : Form
    {
        private readonly TextBox _name = new() { Width = 200 };
        private readonly ComboBox _direction = new() { Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox _type = new() { Width = 200, DropDownStyle = ComboBoxStyle.DropDown };
        private readonly TextBox _dims = new() { Width = 200 };
        private readonly TextBox _default = new() { Width = 200 };
        private readonly TextBox _desc = new() { Width = 320 };
        private readonly AoiParameter _result;

        public AoiParameter Result => _result;

        public ParameterDialog(string title, AddOnInstruction owner, IEnumerable<string> typeNames, AoiParameter? existing)
        {
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(400, 246);
            StartPosition = FormStartPosition.CenterParent;

            _direction.Items.AddRange(new object[] { "Input", "Output", "InOut", "Local" });
            _type.Items.AddRange(typeNames.ToArray());
            _result = new AoiParameter
            {
                Name = existing?.Name ?? "",
                Direction = existing?.Direction ?? AoiParameterDirection.Input,
                DataTypeName = existing?.DataTypeName ?? "DINT",
                Dimensions = existing != null ? (int[])existing.Dimensions.Clone() : Array.Empty<int>(),
                DefaultValue = existing?.DefaultValue ?? "",
                Description = existing?.Description ?? "",
            };
            _name.Text = _result.Name;
            _direction.SelectedItem = _result.Direction.ToString();
            _type.Text = _result.DataTypeName;
            _dims.Text = FormatDims(_result.Dimensions);
            _default.Text = _result.DefaultValue;
            _desc.Text = _result.Description;

            var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(10) };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            int row = 0;
            void AddRow(string label, Control c)
            {
                table.Controls.Add(new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left, Padding = new Padding(0, 6, 6, 0) }, 0, row);
                c.Anchor = AnchorStyles.Left;
                table.Controls.Add(c, 1, row);
                table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                row++;
            }
            AddRow("Name:", _name);
            AddRow("Direction:", _direction);
            AddRow("Data type:", _type);
            AddRow("Dimensions:", _dims);
            AddRow("Default:", _default);
            AddRow("Description:", _desc);

            var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Anchor = AnchorStyles.Right };
            var ok = new Button { Text = "OK", Width = 80, Height = 26 };
            var cancel = new Button { Text = "Cancel", Width = 80, Height = 26, DialogResult = DialogResult.Cancel };
            ok.Click += (_, _) =>
            {
                var name = _name.Text.Trim();
                if (name.Length == 0) { _name.Focus(); return; }
                if (owner.Parameters.Any(p => !ReferenceEquals(p, existing)
                        && string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)))
                {
                    MessageBox.Show(this, $"Parameter \"{name}\" already exists in {owner.Name}.",
                        "Add-On Instructions", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                _result.Name = name;
                _result.Direction = _direction.SelectedItem?.ToString() switch
                {
                    "Output" => AoiParameterDirection.Output,
                    "InOut" => AoiParameterDirection.InOut,
                    "Local" => AoiParameterDirection.Local,
                    _ => AoiParameterDirection.Input,
                };
                _result.DataTypeName = _type.Text.Trim().ToUpperInvariant();
                _result.Dimensions = ParseDims(_dims.Text);
                _result.DefaultValue = _default.Text.Trim();
                _result.Description = _desc.Text.Trim();
                DialogResult = DialogResult.OK;
                Close();
            };
            buttons.Controls.Add(ok);
            buttons.Controls.Add(cancel);
            table.Controls.Add(buttons, 1, row);

            Controls.Add(table);
            AcceptButton = ok;
            CancelButton = cancel;
        }
    }
}