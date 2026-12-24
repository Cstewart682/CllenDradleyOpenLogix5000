using OpenLogix5000.Core.L5x;
using OpenLogix5000.Core.Model;
using OpenLogix5000.Core.Validation;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Studio 5000-style project Compare / Verify window. Compares the open project against another
/// project file (.olx5 native or .L5X/.ACDX XML) and lists every difference by category with a
/// Only-in-A / Only-in-B / Different verdict, mirroring Logix Designer's compare results pane.
/// </summary>
public sealed class CompareForm : Form
{
    private readonly ListView _list = new()
    {
        View = View.Details,
        FullRowSelect = true,
        GridLines = true,
        Dock = DockStyle.Fill,
    };

    private readonly Label _status = new()
    {
        AutoSize = true,
        Padding = new Padding(8, 6, 8, 6),
    };

    public static void Show(IWin32Window owner, Project a, Project b, string aLabel, string bLabel)
    {
        using var form = new CompareForm(a, b, aLabel, bLabel);
        form.ShowDialog(owner);
    }

    /// <summary>Update 68: show an already-computed difference list (e.g. a project-vs-PLC verify) in
    /// the compare results window, without loading project files.</summary>
    public static void ShowDifferences(IWin32Window owner, IReadOnlyList<CompareEntry> diffs, string title)
    {
        using var form = new CompareForm(diffs, title);
        form.ShowDialog(owner);
    }

    private CompareForm(IReadOnlyList<CompareEntry> diffs, string title)
    {
        Text = title;
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(860, 520);
        MinimizeBox = false;

        _list.Columns.Add("Category", 130);
        _list.Columns.Add("Difference", 100);
        _list.Columns.Add("Path", 280);
        _list.Columns.Add("Detail", 300);

        foreach (var d in diffs) AddDiffRow(d);

        int onlyA = diffs.Count(d => d.Difference == CompareDifference.OnlyInA);
        int onlyB = diffs.Count(d => d.Difference == CompareDifference.OnlyInB);
        int diff = diffs.Count(d => d.Difference == CompareDifference.Different);
        _status.Text = diffs.Count == 0
            ? "No differences."
            : $"{diffs.Count} difference(s): {onlyA} only-in-A, {onlyB} only-in-B, {diff} different.";

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.Controls.Add(_list, 0, 0);
        layout.Controls.Add(_status, 0, 1);
        Controls.Add(layout);
    }

    private void AddDiffRow(CompareEntry d)
    {
        var item = new ListViewItem(new[] { d.Category.ToString(), d.Difference.ToString(), d.Path, d.Detail });
        item.ForeColor = d.Difference switch
        {
            CompareDifference.OnlyInA => Color.Firebrick,
            CompareDifference.OnlyInB => Color.DarkGreen,
            _ => Color.DarkOrange,
        };
        _list.Items.Add(item);
    }

    private CompareForm(Project a, Project b, string aLabel, string bLabel)
    {
        Text = $"Compare Projects — {aLabel} vs {bLabel}";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(860, 520);
        MinimizeBox = false;

        _list.Columns.Add("Category", 130);
        _list.Columns.Add("Difference", 100);
        _list.Columns.Add("Path", 280);
        _list.Columns.Add("Detail", 300);

        var diffs = ProjectCompare.Compare(a, b);
        foreach (var d in diffs) AddDiffRow(d);

        int onlyA = diffs.Count(d => d.Difference == CompareDifference.OnlyInA);
        int onlyB = diffs.Count(d => d.Difference == CompareDifference.OnlyInB);
        int diff = diffs.Count(d => d.Difference == CompareDifference.Different);
        _status.Text = diffs.Count == 0
            ? "Projects are identical — 0 differences."
            : $"{diffs.Count} difference(s): {onlyA} only in '{aLabel}', {onlyB} only in '{bLabel}', {diff} different.";

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.Controls.Add(_list, 0, 0);
        layout.Controls.Add(_status, 0, 1);
        Controls.Add(layout);
    }

    /// <summary>Load a project file (.olx5 native or .L5X/.ACDX XML) for comparison. Returns null on
    /// failure (the caller reports the error).</summary>
    public static Project? LoadProjectFile(string path)
    {
        try
        {
            var ext = System.IO.Path.GetExtension(path).ToLowerInvariant();
            return ext switch
            {
                ".olx5" => Core.Persistence.ProjectStore.Load(path),
                ".l5x" or ".acdx" => L5xReader.ReadFile(path),
                _ => null,
            };
        }
        catch
        {
            return null;
        }
    }
}