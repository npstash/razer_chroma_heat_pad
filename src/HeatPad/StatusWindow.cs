using System.Diagnostics;
using HeatPad.Core;

namespace HeatPad;

/// <summary>One checked item of the status: a dependency or a state.</summary>
internal readonly record struct StatusLine(bool Ok, string Text);

/// <summary>Shows the status of the app and its runtime dependencies, and the About text.</summary>
internal sealed class StatusWindow : Form
{
    private const string AboutText =
        "Shows the CPU temperature on the LED strip of the Razer Laptop Cooling Pad: "
        + "green at 60 °C or less, red at 100 °C or more.\n"
        + "Copyright © 2026 Nestor Pawlowski. Free to use, with no warranty.\n"
        + "RAZER is the trademark or registered trademark of Razer Inc. This app is not a Razer product.";

    public StatusWindow(IReadOnlyList<StatusLine> lines, Icon appIcon)
    {
        bool allOk = lines.All(line => line.Ok);
        Text = "HeatPad RGB - Status";
        Icon = appIcon;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = true;
        TopMost = true;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(16);

        var layout = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Dock = DockStyle.Fill };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        using (var large = new Icon(appIcon, new Size(64, 64)))
        {
            var picture = new PictureBox
            {
                Image = large.ToBitmap(),
                SizeMode = PictureBoxSizeMode.AutoSize,
                Margin = new Padding(0, 0, 16, 0),
            };
            layout.Controls.Add(picture, 0, 0);
            layout.SetRowSpan(picture, 6);
        }

        layout.Controls.Add(Label($"HeatPad RGB {Version}", bold: true), 1, 0);
        layout.Controls.Add(LineTable(lines), 1, 1);
        layout.Controls.Add(Label(allOk ? "The app and all its runtime dependencies work." : "A runtime dependency does not work.", bold: true), 1, 2);
        layout.Controls.Add(Label(AboutText, bold: false), 1, 3);

        var link = new LinkLabel { Text = Product.ProjectUrl, AutoSize = true, Margin = new Padding(3, 3, 3, 12) };
        link.LinkClicked += (_, _) =>
        {
            using Process? browser = Process.Start(new ProcessStartInfo(Product.ProjectUrl) { UseShellExecute = true });
        };
        layout.Controls.Add(link, 1, 4);

        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Anchor = AnchorStyles.Right, AutoSize = true };
        layout.Controls.Add(ok, 1, 5);
        AcceptButton = ok;
        CancelButton = ok;
        Controls.Add(layout);
    }

    /// <summary>The version of the app, e.g. "0.2.0".</summary>
    public static string Version
    {
        get
        {
            Version version = typeof(StatusWindow).Assembly.GetName().Version ?? new Version(0, 0, 0);
            return $"{version.Major}.{version.Minor}.{version.Build}";
        }
    }

    /// <summary>Gives a table with a colored result and a text for each line.</summary>
    private static TableLayoutPanel LineTable(IReadOnlyList<StatusLine> lines)
    {
        var table = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Margin = new Padding(0, 0, 0, 12) };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        foreach (StatusLine line in lines)
        {
            Label result = Label(line.Ok ? "OK" : "ERROR", bold: true);
            result.ForeColor = line.Ok ? Color.ForestGreen : Color.Firebrick;
            result.Margin = new Padding(3, 2, 8, 2);
            Label text = Label(line.Text, bold: false);
            text.Margin = new Padding(3, 2, 3, 2);
            table.Controls.Add(result);
            table.Controls.Add(text);
        }
        return table;
    }

    private static Label Label(string text, bool bold)
    {
        var label = new Label { Text = text, AutoSize = true, MaximumSize = new Size(560, 0), Margin = new Padding(3, 3, 3, 12) };
        if (bold)
        {
            label.Font = new Font(label.Font, FontStyle.Bold);
        }
        return label;
    }
}
