using OpenLogix5000.Core.Model;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Studio 5000's "User-Defined" data type editor: lists the project's UDTs, lets you create/delete
/// them and edit their members (name, base type or another UDT, array dimensions, STRING capacity,
/// description) in a grid. Edits apply to the live model immediately and mark the project dirty.
/// The footer shows the computed struct size and member layout (recursive through nested UDTs).
/// </summary>
public sealed class UdtEditorForm : Form
{
    private static UdtEditorForm? _instance;

    private static readonly string[] ScalarTypes =
    {
        "BOOL", "SINT", "INT", "DINT", "LINT", "USINT", "UINT", "UDINT", "ULINT",
        "REAL", "LREAL", "BYTE", "WORD", "DWORD", "LWORD", "STRING",
    };

    private readonly ListBox _types = new() { Dock = DockStyle.Fill, IntegralHeight = false };
    private readonly TextBox _description = new() { Dock = DockStyle.Top, Anchor = AnchorStyles.Left | AnchorStyles.Right };
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        RowHeadersVisible = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
    };
    private readonly Label _sizeLabel = new()
    {
        Dock = DockStyle.Bottom,
        Height = 40,
        BorderStyle = BorderStyle.Fixed3D,
        Padding = new Padding(6, 4, 6, 4),
        Text = "",
    };

    private UserDataType? _selected;

    public static void ShowFor(MainForm main)
    {
        if (_instance == null || _instance.IsDisposed)
        {
            _instance = new UdtEditorForm { MdiParent = main };
            _instance.Show();
        }
        _instance.Activate();
        _instance.RefreshTypes();
    }

    private UdtEditorForm()
    {
        Text = "User-Defined Data Types";
        ClientSize = new Size(860, 520);
        MinimumSize = new Size(640, 360);

        var left = new Panel { Dock = DockStyle.Left, Width = 200, Padding = new Padding(6) };
        var typeButtons = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 34, FlowDirection = FlowDirection.LeftToRight };
        var newBtn = new Button { Text = "New…", Width = 80, Height = 26 };
        var delBtn = new Button { Text = "Delete", Width = 80, Height = 26 };
        newBtn.Click += (_, _) => NewType();
        delBtn.Click += (_, _) => DeleteType();
        typeButtons.Controls.Add(newBtn);
        typeButtons.Controls.Add(delBtn);
        left.Controls.Add(_types);
        left.Controls.Add(typeButtons);

        var right = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6) };
        var header = new Label { Text = "Description:", AutoSize = true, Dock = DockStyle.Top };
        _description.TextChanged += (_, _) => { if (_selected != null) { _selected.Description = _description.Text; MarkDirty(); } };

        _grid.Columns.Add("Name", "Name");
        _grid.Columns.Add("Type", "Data Type");
        _grid.Columns.Add("Dims", "Dimensions");
        _grid.Columns.Add("Cap", "STRING Cap");
        _grid.Columns.Add("Desc", "Description");
        _grid.CellEndEdit += OnCellEndEdit;

        var memberButtons = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 34 };
        var addMember = new Button { Text = "Add Member…", Width = 100, Height = 26 };
        var editMember = new Button { Text = "Edit Member…", Width = 100, Height = 26 };
        var removeMember = new Button { Text = "Remove Member", Width = 110, Height = 26 };
        addMember.Click += (_, _) => AddMember();
        editMember.Click += (_, _) => EditMember();
        removeMember.Click += (_, _) => RemoveMember();
        memberButtons.Controls.Add(addMember);
        memberButtons.Controls.Add(editMember);
        memberButtons.Controls.Add(removeMember);

        right.Controls.Add(_grid);
        right.Controls.Add(memberButtons);
        right.Controls.Add(_description);
        right.Controls.Add(header);

        Controls.Add(right);
        Controls.Add(left);
        Controls.Add(_sizeLabel);

        _types.SelectedIndexChanged += (_, _) => SelectType();
    }

    // ---------- type list ----------

    private void RefreshTypes()
    {
        var keep = _types.SelectedItem as string;
        _types.BeginUpdate();
        _types.Items.Clear();
        var project = ProjectSession.Current.Project;
        if (project != null)
            foreach (var dt in project.Controller.DataTypes)
                _types.Items.Add(dt.Name);
        _types.EndUpdate();

        if (keep != null && _types.Items.Contains(keep)) _types.SelectedItem = keep;
        else if (_types.Items.Count > 0) _types.SelectedIndex = 0;
        else { _selected = null; RenderMembers(); }
    }

    private void SelectType()
    {
        var name = _types.SelectedItem as string;
        _selected = ProjectSession.Current.Project?.Controller.DataTypes.Find(name ?? "");
        RenderMembers();
    }

    private void NewType()
    {
        using var dlg = new ToolStripInputPrompt("New User-Defined Type", "Type name:", "");
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        var name = dlg.Value.Trim();
        if (name.Length == 0) return;
        var project = ProjectSession.Current.Project;
        if (project == null) return;
        if (project.Controller.DataTypes.Contains(name))
        {
            MessageBox.Show(this, $"Type \"{name}\" already exists.", "User-Defined Types",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        var udt = new UserDataType { Name = name };
        project.Controller.DataTypes.Add(udt);
        MarkDirty();
        RefreshTypes();
        _types.SelectedItem = name;
    }

    private void DeleteType()
    {
        if (_selected == null) return;
        var result = MessageBox.Show(this,
            $"Delete type \"{_selected.Name}\"?\n\nTags instantiated with this type keep their data; " +
            "the definition is removed from the project.",
            "User-Defined Types", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (result != DialogResult.Yes) return;
        var project = ProjectSession.Current.Project;
        project?.Controller.DataTypes.Remove(_selected.Name);
        MarkDirty();
        _selected = null;
        RefreshTypes();
    }

    // ---------- member grid ----------

    private void RenderMembers()
    {
        _grid.Rows.Clear();
        if (_selected != null)
        {
            _description.Text = _selected.Description;
            foreach (var m in _selected.Members)
            {
                var row = new DataGridViewRow { Tag = m };
                row.Cells.Add(new DataGridViewTextBoxCell { Value = m.Name });
                row.Cells.Add(new DataGridViewTextBoxCell { Value = m.DataTypeName });
                row.Cells.Add(new DataGridViewTextBoxCell { Value = FormatDims(m.Dimensions) });
                row.Cells.Add(new DataGridViewTextBoxCell { Value = m.StringCapacity > 0 ? m.StringCapacity.ToString() : "" });
                row.Cells.Add(new DataGridViewTextBoxCell { Value = m.Description });
                _grid.Rows.Add(row);
            }
        }
        else
        {
            _description.Text = "";
        }
        RenderSize();
    }

    private void RenderSize()
    {
        if (_selected == null) { _sizeLabel.Text = ""; return; }
        var project = ProjectSession.Current.Project;
        UserDataType? Resolve(string n) => project?.Controller.DataTypes.Find(n);
        int size = _selected.ComputeSize(Resolve);
        var layout = _selected.ComputeLayout(Resolve);
        var parts = layout.Select(l => $"{l.Member.Name}@{l.Offset}").Take(8);
        _sizeLabel.Text = $"Size: {size} bytes    Layout: {string.Join(", ", parts)}"
                          + (layout.Count > 8 ? ", …" : "");
    }

    private void OnCellEndEdit(object? sender, DataGridViewCellEventArgs e)
    {
        if (_selected == null || e.RowIndex < 0) return;
        if (_grid.Rows[e.RowIndex].Tag is not UdtMember member) return;
        member.Name = CellText(e.RowIndex, 0).Trim();
        member.DataTypeName = CellText(e.RowIndex, 1).Trim().ToUpperInvariant();
        member.Dimensions = ParseDims(CellText(e.RowIndex, 2));
        member.StringCapacity = int.TryParse(CellText(e.RowIndex, 3).Trim(), out var cap) ? Math.Clamp(cap, 0, 255) : 0;
        member.Description = CellText(e.RowIndex, 4);
        MarkDirty();
        RenderSize();
    }

    private string CellText(int row, int col) => _grid.Rows[row].Cells[col].Value?.ToString() ?? "";

    private void AddMember()
    {
        if (_selected == null) return;
        using var dlg = new MemberDialog("New Member", _selected, TypeNames(), null);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        _selected.Members.Add(dlg.Result);
        MarkDirty();
        RenderMembers();
    }

    private void EditMember()
    {
        if (_selected == null || _grid.SelectedRows.Count == 0) return;
        if (_grid.SelectedRows[0].Tag is not UdtMember member) return;
        using var dlg = new MemberDialog("Edit Member", _selected, TypeNames(), member);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        member.Name = dlg.Result.Name;
        member.DataTypeName = dlg.Result.DataTypeName;
        member.Dimensions = dlg.Result.Dimensions;
        member.StringCapacity = dlg.Result.StringCapacity;
        member.Description = dlg.Result.Description;
        MarkDirty();
        RenderMembers();
    }

    private void RemoveMember()
    {
        if (_selected == null || _grid.SelectedRows.Count == 0) return;
        if (_grid.SelectedRows[0].Tag is not UdtMember member) return;
        _selected.Members.Remove(member);
        MarkDirty();
        RenderMembers();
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

    /// <summary>Member create/edit dialog shared by add and edit flows. Validation happens in the
    /// OK handler, so a DialogResult.OK result is always a complete, duplicate-free member.</summary>
    private sealed class MemberDialog : Form
    {
        private readonly TextBox _name = new() { Width = 200 };
        private readonly ComboBox _type = new() { Width = 200, DropDownStyle = ComboBoxStyle.DropDown };
        private readonly TextBox _dims = new() { Width = 200 };
        private readonly NumericUpDown _cap = new() { Minimum = 0, Maximum = 255, Width = 80 };
        private readonly TextBox _desc = new() { Width = 320 };
        private readonly UdtMember _result;

        public UdtMember Result => _result;

        public MemberDialog(string title, UserDataType owner, IEnumerable<string> typeNames, UdtMember? existing)
        {
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(400, 214);
            StartPosition = FormStartPosition.CenterParent;

            _type.Items.AddRange(typeNames.ToArray());
            _result = new UdtMember
            {
                Name = existing?.Name ?? "",
                DataTypeName = existing?.DataTypeName ?? "DINT",
                Dimensions = existing != null ? (int[])existing.Dimensions.Clone() : Array.Empty<int>(),
                Description = existing?.Description ?? "",
                StringCapacity = existing?.StringCapacity ?? 0,
            };
            _name.Text = _result.Name;
            _type.Text = _result.DataTypeName;
            _dims.Text = FormatDims(_result.Dimensions);
            _cap.Value = _result.StringCapacity;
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
            AddRow("Data type:", _type);
            AddRow("Dimensions:", _dims);
            AddRow("STRING cap:", _cap);
            AddRow("Description:", _desc);

            var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Anchor = AnchorStyles.Right };
            var ok = new Button { Text = "OK", Width = 80, Height = 26 };
            var cancel = new Button { Text = "Cancel", Width = 80, Height = 26, DialogResult = DialogResult.Cancel };
            ok.Click += (_, _) =>
            {
                var name = _name.Text.Trim();
                if (name.Length == 0) { _name.Focus(); return; }
                if (owner.Members.Any(m => !ReferenceEquals(m, existing)
                        && string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase)))
                {
                    MessageBox.Show(this, $"Member \"{name}\" already exists in {owner.Name}.",
                        "User-Defined Types", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                _result.Name = name;
                _result.DataTypeName = _type.Text.Trim().ToUpperInvariant();
                _result.Dimensions = ParseDims(_dims.Text);
                _result.StringCapacity = (int)_cap.Value;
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