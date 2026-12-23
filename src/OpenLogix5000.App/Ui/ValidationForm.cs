using OpenLogix5000.Core.Validation;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Studio 5000-style build report: lists every issue <see cref="ProjectValidator"/> found in the
/// open project (severity, scope, message) with an error/warning count footer. Mirrors the
/// controller-window build results pane of Logix Designer.
/// </summary>
public sealed class ValidationForm : Form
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

    public static void Show(IWin32Window owner, IReadOnlyList<ValidationIssue> issues)
    {
        using var form = new ValidationForm(issues);
        form.ShowDialog(owner);
    }

    private ValidationForm(IReadOnlyList<ValidationIssue> issues)
    {
        Text = "Project Validation";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(780, 480);
        MinimizeBox = false;

        _list.Columns.Add("Severity", 80);
        _list.Columns.Add("Scope", 220);
        _list.Columns.Add("Message", 430);
        foreach (var issue in issues)
        {
            var item = new ListViewItem(new[] { issue.Severity.ToString(), issue.Scope, issue.Message });
            if (issue.Severity == ValidationSeverity.Error) item.ForeColor = Color.Firebrick;
            _list.Items.Add(item);
        }

        int errors = issues.Count(i => i.Severity == ValidationSeverity.Error);
        _status.Text = issues.Count == 0
            ? "Project is valid — 0 errors, 0 warnings."
            : $"{errors} error(s), {issues.Count - errors} warning(s).";

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.Controls.Add(_list, 0, 0);
        layout.Controls.Add(_status, 0, 1);
        Controls.Add(layout);
    }
}