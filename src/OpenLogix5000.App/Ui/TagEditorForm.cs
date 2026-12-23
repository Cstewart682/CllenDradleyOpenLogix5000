using OpenLogix5000.Core.Model;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Tag database editor for one scope ("" = controller, otherwise a program name).
/// Mirrors Studio 5000's tag list: name, type, dimensions, initial value, description.
/// </summary>
public sealed class TagEditorForm : Form
{
    private static readonly Dictionary<string, TagEditorForm> _open = new(StringComparer.Ordinal);

    private readonly string _scope;
    private readonly ListView _list = new()
    {
        View = View.Details,
        FullRowSelect = true,
        HideSelection = false,
        Dock = DockStyle.Fill,
    };

    public static void ShowFor(MainForm main, string scope)
    {
        var key = scope.Length == 0 ? "(controller)" : scope;
        if (_open.TryGetValue(key, out var existing) && !existing.IsDisposed)
        {
            existing.Activate();
            return;
        }
        var form = new TagEditorForm(scope) { MdiParent = main };
        _open[key] = form;
        form.FormClosed += (_, _) => _open.Remove(key);
        form.Show();
        form.Activate();
    }

    private TagEditorForm(string scope)
    {
        _scope = scope;
        Text = scope.Length == 0 ? "Controller Tags" : $"Tags — {scope}";
        ClientSize = new Size(860, 520);
        MinimumSize = new Size(560, 300);

        _list.Columns.Add("Name", 180);
        _list.Columns.Add("Type", 110);
        _list.Columns.Add("Dimensions", 110);
        _list.Columns.Add("Initial Value", 160);
        _list.Columns.Add("Description", 260);
        _list.Columns[4].Width = -2;
        _list.ItemActivate += (_, _) => EditTag();

        var bar = new ToolStrip { Dock = DockStyle.Top, GripStyle = ToolStripGripStyle.Hidden };
        bar.Items.Add(new ToolStripButton("Add", null, (_, _) => AddTag()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripButton("Edit", null, (_, _) => EditTag()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripButton("Delete", null, (_, _) => DeleteTag()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripButton("Print", null, (_, _) => PrintTags()) { DisplayStyle = ToolStripItemDisplayStyle.Text });
        bar.Items.Add(new ToolStripSeparator());
        bar.Items.Add(new ToolStripButton("Close", null, (_, _) => Close()) { DisplayStyle = ToolStripItemDisplayStyle.Text });

        Controls.Add(_list);
        Controls.Add(bar);
        RefreshList();
    }

    private TagCollection? Tags =>
        ProjectSession.Current.Project == null
            ? null
            : _scope.Length == 0
                ? ProjectSession.Current.Project.Controller.ControllerTags
                : ProjectSession.Current.Project.Controller.AllPrograms.FirstOrDefault(p => p.Name == _scope)?.Tags;

    private void RefreshList()
    {
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var tag in Tags ?? Enumerable.Empty<Tag>())
        {
            var item = new ListViewItem(tag.Name);
            item.SubItems.Add(tag.DataTypeName);
            item.SubItems.Add(tag.Dimensions.Length == 0 ? "" : "[" + string.Join(',', tag.Dimensions) + "]");
            item.SubItems.Add(tag.InitialValue);
            item.SubItems.Add(tag.Description);
            item.Tag = tag;
            _list.Items.Add(item);
        }
        _list.EndUpdate();
        Text = _scope.Length == 0
            ? $"Controller Tags  ({_list.Items.Count})"
            : $"Tags — {_scope}  ({_list.Items.Count})";
    }

    private void PrintTags()
    {
        var headers = new[] { "Name", "Type", "Dimensions", "Initial Value", "Description" };
        var rows = _list.Items.Cast<ListViewItem>()
            .Select(i => headers.Select((_, c) => c < i.SubItems.Count ? i.SubItems[c].Text : "").ToArray())
            .ToList();
        var title = _scope.Length == 0 ? "Controller Tag List" : $"Tag List — {_scope}";
        LadderPrinter.PrintPreviewText(this, title, LadderPrinter.BuildTableText(headers, rows));
    }

    private void AddTag() => EditTagDialog(null);

    private void EditTag()
    {
        if (_list.SelectedItems.Count == 0) return;
        EditTagDialog(_list.SelectedItems[0].Tag as Tag);
    }

    private void DeleteTag()
    {
        if (_list.SelectedItems.Count == 0 || Tags == null) return;
        var tag = _list.SelectedItems[0].Tag as Tag;
        if (tag == null) return;
        if (MessageBox.Show(this, $"Delete tag '{tag.Name}'?", "Confirm", MessageBoxButtons.YesNo,
            MessageBoxIcon.Question) != DialogResult.Yes) return;
        Tags.Remove(tag.Name);
        ProjectSession.Current.IsDirty = true;
        RefreshList();
    }

    private void EditTagDialog(Tag? tag)
    {
        using var dlg = new TagEditForm(tag);
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        var result = dlg.Result;

        if (tag == null)
        {
            if (Tags == null) return;
            if (Tags.Find(result.Name) != null)
            {
                MessageBox.Show(this, $"A tag named '{result.Name}' already exists.", "Duplicate name",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Tags.Add(result);
        }
        else
        {
            if (!string.Equals(tag.Name, result.Name, StringComparison.Ordinal))
            {
                if (Tags!.Find(result.Name) != null)
                {
                    MessageBox.Show(this, $"A tag named '{result.Name}' already exists.", "Duplicate name",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                Tags.Remove(tag.Name);
            }
            // Copy editable fields onto the existing instance (keeps references stable).
            tag.Name = result.Name;
            tag.DataTypeName = result.DataTypeName;
            tag.Dimensions = result.Dimensions;
            tag.InitialValue = result.InitialValue;
            tag.Description = result.Description;
        }
        ProjectSession.Current.IsDirty = true;
        RefreshList();
    }

    /// <summary>Tag add/edit dialog.</summary>
    private sealed class TagEditForm : Form
    {
        private static readonly string[] CommonTypes =
        {
            "BOOL", "SINT", "INT", "DINT", "LINT", "USINT", "UINT", "UDINT", "LWORD",
            "REAL", "LREAL", "BYTE", "WORD", "DWORD", "STRING", "TIMER", "COUNTER",
        };

        private readonly TextBox _name = new() { Left = 110, Top = 16, Width = 280 };
        private readonly ComboBox _type = new() { Left = 110, Top = 48, Width = 160, DropDownStyle = ComboBoxStyle.DropDown };
        private readonly TextBox _dims = new() { Left = 110, Top = 80, Width = 160 };
        private readonly TextBox _initial = new() { Left = 110, Top = 112, Width = 280 };
        private readonly TextBox _description = new() { Left = 110, Top = 144, Width = 280 };

        public Tag Result { get; } = new();

        public TagEditForm(Tag? existing)
        {
            Text = existing == null ? "New Tag" : $"Edit Tag — {existing.Name}";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(410, 220);

            _type.Items.AddRange(CommonTypes);
            _type.Text = existing?.DataTypeName ?? "DINT";

            if (existing != null)
            {
                _name.Text = existing.Name;
                _initial.Text = existing.InitialValue;
                _description.Text = existing.Description;
                if (existing.Dimensions.Length > 0) _dims.Text = string.Join(',', existing.Dimensions);
            }

            Controls.Add(new Label { Text = "Name:", Left = 12, Top = 19, AutoSize = true });
            Controls.Add(_name);
            Controls.Add(new Label { Text = "Data type:", Left = 12, Top = 51, AutoSize = true });
            Controls.Add(_type);
            Controls.Add(new Label { Text = "Dimensions:", Left = 12, Top = 83, AutoSize = true });
            Controls.Add(_dims);
            Controls.Add(new Label { Text = "Initial value:", Left = 12, Top = 115, AutoSize = true });
            Controls.Add(_initial);
            Controls.Add(new Label { Text = "Description:", Left = 12, Top = 147, AutoSize = true });
            Controls.Add(_description);

            var ok = new Button { Text = "OK", Left = 222, Top = 182, Width = 80, DialogResult = DialogResult.OK };
            var cancel = new Button { Text = "Cancel", Left = 310, Top = 182, Width = 80, DialogResult = DialogResult.Cancel };
            AcceptButton = ok;
            CancelButton = cancel;
            Controls.Add(ok);
            Controls.Add(cancel);
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (DialogResult == DialogResult.OK)
            {
                if (string.IsNullOrWhiteSpace(_name.Text)) { e.Cancel = true; return; }
                Result.Name = _name.Text.Trim();
                Result.DataTypeName = string.IsNullOrWhiteSpace(_type.Text) ? "DINT" : _type.Text.Trim().ToUpperInvariant();
                Result.InitialValue = _initial.Text.Trim();
                Result.Description = _description.Text.Trim();
                var dimsText = _dims.Text.Trim();
                Result.Dimensions = dimsText.Length == 0
                    ? Array.Empty<int>()
                    : dimsText.Split(',').Select(s => int.TryParse(s.Trim(), out var v) ? v : 0).ToArray();
            }
            base.OnClosing(e);
        }
    }
}