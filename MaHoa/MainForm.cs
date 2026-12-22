namespace MaHoa;

internal enum Cipher
{
    Playfair,
    Rsa,
    Des,
    Aes
}

internal sealed class MainForm : Form
{
    private readonly TableLayoutPanel workspace = Ui.Table(1, 2);
    private readonly Dictionary<Cipher, Button> navigation = new();
    private readonly Dictionary<Cipher, CipherView> views = new();
    private readonly Label title = Ui.Label("", 27, Ui.Ink, bold: true);
    private readonly Label subtitle = Ui.Label("", 11, Ui.Muted);
    private Cipher? activeCipher;

    public MainForm()
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "Phòng thực hành mã hóa";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1100, 700);
        MinimumSize = new Size(940, 675);
        BackColor = Ui.Canvas;

        var root = Ui.Table(2, 1);
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 216));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.Controls.Add(BuildNavigation(), 0, 0);

        workspace.Padding = new Padding(28, 20, 28, 18);
        workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        workspace.RowStyles.Add(new RowStyle(SizeType.Absolute, 90));
        workspace.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        workspace.Controls.Add(BuildHeader(), 0, 0);
        var host = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        workspace.Controls.Add(host, 0, 1);
        root.Controls.Add(workspace, 1, 0);
        Controls.Add(root);

        foreach (var cipher in Enum.GetValues<Cipher>())
        {
            var view = new CipherView(cipher);
            views.Add(cipher, view);
            host.Controls.Add(view);
        }
        SelectCipher(Cipher.Playfair);
        ResumeLayout(performLayout: true);
    }

    private TableLayoutPanel BuildNavigation()
    {
        var rail = Ui.Table(1, 9);
        rail.BackColor = Ui.Rail;
        rail.Padding = new Padding(17, 20, 17, 13);
        rail.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (var height in new[] { 52, 38, 24, 48, 48, 48, 48 })
            rail.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        rail.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        rail.RowStyles.Add(new RowStyle(SizeType.Absolute, 37));

        var name = Ui.Label("Phòng thực hành\nmã hóa", 14, Color.White, bold: true);
        name.Padding = new Padding(8, 0, 0, 0);
        rail.Controls.Add(name, 0, 0);
        var category = Ui.Label("THUẬT TOÁN", 9, Ui.RailMuted, bold: true);
        category.Padding = new Padding(8, 0, 0, 0);
        rail.Controls.Add(category, 0, 2);

        var row = 3;
        foreach (var cipher in Enum.GetValues<Cipher>())
        {
            var button = Ui.Button(NameOf(cipher), Ui.Rail, Ui.RailText);
            button.Dock = DockStyle.Fill;
            button.TextAlign = ContentAlignment.MiddleLeft;
            button.Padding = new Padding(10, 0, 0, 0);
            button.Margin = new Padding(0, 3, 0, 3);
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Ui.RailHighlight;
            button.Click += (_, _) => SelectCipher(cipher);
            navigation.Add(cipher, button);
            rail.Controls.Add(button, 0, row++);
        }

        var course = Ui.Label("An toàn mạng máy tính", 9, Ui.RailMuted);
        course.Padding = new Padding(8, 0, 0, 0);
        rail.Controls.Add(course, 0, 8);
        return rail;
    }

    private TableLayoutPanel BuildHeader()
    {
        var header = Ui.Table(1, 2);
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.RowStyles.Add(new RowStyle(SizeType.Absolute, 49));
        header.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        header.Controls.Add(title, 0, 0);
        header.Controls.Add(subtitle, 0, 1);
        return header;
    }

    private void SelectCipher(Cipher selected)
    {
        if (activeCipher == selected)
            return;

        activeCipher = selected;
        title.Text = NameOf(selected);
        subtitle.Text = selected switch
        {
            Cipher.Playfair => "Mã thay thế theo cặp chữ cái với bảng khóa 5 × 5.",
            Cipher.Rsa => "Mã hóa bất đối xứng với cặp khóa PEM và OAEP–SHA-256.",
            Cipher.Des => "Mã khối cổ điển ở chế độ CBC với đệm PKCS#7.",
            Cipher.Aes => "Mã hóa có xác thực với AES-256 ở chế độ GCM.",
            _ => throw new ArgumentOutOfRangeException(nameof(selected))
        };

        foreach (var (cipher, button) in navigation)
        {
            views[cipher].Visible = cipher == selected;
            button.BackColor = cipher == selected ? Ui.RailHighlight : Ui.Rail;
            button.ForeColor = cipher == selected ? Color.White : Ui.RailText;
        }
    }

    private static string NameOf(Cipher cipher) => cipher switch
    {
        Cipher.Playfair => "Playfair",
        Cipher.Rsa => "RSA",
        Cipher.Des => "DES",
        Cipher.Aes => "AES",
        _ => throw new ArgumentOutOfRangeException(nameof(cipher))
    };
}
