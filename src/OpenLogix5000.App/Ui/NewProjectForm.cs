namespace OpenLogix5000.App.Ui;

/// <summary>New Project: controller name, catalog number, project name.</summary>
public sealed class NewProjectForm : Form
{
    private readonly TextBox _ctrlName = new() { Left = 130, Top = 16, Width = 260 };
    private readonly ComboBox _catalog = new()
    {
        Left = 130, Top = 48, Width = 260,
        DropDownStyle = ComboBoxStyle.DropDown,
    };
    private readonly TextBox _projName = new() { Left = 130, Top = 80, Width = 260 };

    public string ControllerName => _ctrlName.Text.Trim();
    public string CatalogNumber => _catalog.Text.Trim();
    public string ProjectName => _projName.Text.Trim();

    public NewProjectForm()
    {
        Text = "New Project";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(410, 150);

        _catalog.Items.AddRange(new object[]
        {
            "1756-L83E", "1756-L82E", "1756-L77E",   // ControlLogix
            "1769-L306ER", "1769-L320ER",            // CompactLogix 5370
            "5069-L306ER", "5069-L320ER",            // Compact 5000
        });
        _catalog.Text = "1756-L83E";

        Controls.Add(new Label { Text = "Controller name:", Left = 12, Top = 19, AutoSize = true });
        Controls.Add(_ctrlName);
        Controls.Add(new Label { Text = "Catalog number:", Left = 12, Top = 51, AutoSize = true });
        Controls.Add(_catalog);
        Controls.Add(new Label { Text = "Project name:", Left = 12, Top = 83, AutoSize = true });
        Controls.Add(_projName);

        var ok = new Button { Text = "Create", Left = 222, Top = 112, Width = 80, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancel", Left = 310, Top = 112, Width = 80, DialogResult = DialogResult.Cancel };
        AcceptButton = ok;
        CancelButton = cancel;
        Controls.Add(ok);
        Controls.Add(cancel);
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (DialogResult == DialogResult.OK)
        {
            if (string.IsNullOrEmpty(ControllerName)) { e.Cancel = true; MessageBox.Show(this, "Controller name is required."); return; }
            if (string.IsNullOrEmpty(ProjectName)) { e.Cancel = true; MessageBox.Show(this, "Project name is required."); return; }
        }
        base.OnClosing(e);
    }
}