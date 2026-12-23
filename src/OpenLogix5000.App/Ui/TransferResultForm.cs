using OpenLogix5000.Core.Comm;

namespace OpenLogix5000.App.Ui;

/// <summary>
/// Modal dialog presenting the outcome of a PLC upload/download: a summary line plus the full
/// transferred / skipped / error list from the <see cref="TransferReport"/>.
/// </summary>
public sealed class TransferResultForm : Form
{
    public TransferResultForm(string title, string operation, TransferReport report)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        Width = 600;
        Height = 500;

        var summary = new Label
        {
            Left = 12,
            Top = 12,
            Width = Width - 24,
            Height = 42,
            Text = $"{operation}\r\n{report.SuccessCount} transferred, {report.Skipped.Count} skipped, {report.Errors.Count} error(s).",
            Font = new Font(Font, FontStyle.Bold),
        };

        var list = new ListBox
        {
            Left = 12,
            Top = 60,
            Width = Width - 24,
            Height = Height - 112,
            IntegralHeight = false,
        };
        foreach (var t in report.Transferred) list.Items.Add("[ok]   " + t);
        foreach (var s in report.Skipped) list.Items.Add("[skip] " + s);
        foreach (var e in report.Errors) list.Items.Add("[ERR]  " + e);
        if (list.Items.Count == 0) list.Items.Add("(nothing transferred)");

        var close = new Button
        {
            Text = "Close",
            DialogResult = DialogResult.OK,
            Width = 90,
            Height = 28,
            Left = Width - 12 - 90,
            Top = Height - 12 - 28,
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
        };

        AcceptButton = close;
        CancelButton = close;
        Controls.Add(summary);
        Controls.Add(list);
        Controls.Add(close);
    }
}