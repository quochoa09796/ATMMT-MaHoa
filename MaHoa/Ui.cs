namespace MaHoa;

internal static class Ui
{
    public static readonly Color Canvas = Color.FromArgb(239, 243, 248);
    public static readonly Color Ink = Color.FromArgb(20, 34, 53);
    public static readonly Color Muted = Color.FromArgb(74, 91, 111);
    public static readonly Color Rail = Color.FromArgb(20, 35, 54);
    public static readonly Color RailText = Color.FromArgb(215, 225, 238);
    public static readonly Color RailMuted = Color.FromArgb(162, 184, 205);
    public static readonly Color RailHighlight = Color.FromArgb(43, 70, 95);
    public static readonly Color Accent = Color.FromArgb(0, 107, 99);
    public static readonly Color AccentDark = Color.FromArgb(0, 84, 80);
    public static readonly Color Input = Color.FromArgb(248, 250, 253);
    public static readonly Color Outline = Color.FromArgb(214, 224, 235);
    public static readonly Color Error = Color.FromArgb(159, 43, 46);

    public static TableLayoutPanel Table(int columns, int rows) => new()
    {
        ColumnCount = columns,
        RowCount = rows,
        Dock = DockStyle.Fill,
        Margin = Padding.Empty
    };

    public static Label Label(string text, float size, Color color, bool bold = false) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleLeft,
        Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
        ForeColor = color,
        Margin = Padding.Empty
    };

    public static Button Button(string text, Color background, Color foreground, int width = 120) => new()
    {
        Text = text,
        FlatStyle = FlatStyle.Flat,
        FlatAppearance = { BorderColor = Outline, MouseOverBackColor = background == Accent ? AccentDark : Canvas },
        BackColor = background,
        ForeColor = foreground,
        UseVisualStyleBackColor = false,
        Font = new Font("Segoe UI Semibold", 10),
        Size = new Size(width, 35),
        Margin = new Padding(0, 2, 8, 2),
        Cursor = Cursors.Hand
    };

    public static TextBox Editor(string name, bool multiline = true, bool mono = false) => new()
    {
        AccessibleName = name,
        Multiline = multiline,
        AcceptsReturn = multiline,
        ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None,
        MaxLength = 0,
        Dock = DockStyle.Fill,
        BackColor = Input,
        ForeColor = Ink,
        BorderStyle = BorderStyle.FixedSingle,
        Margin = Padding.Empty,
        Font = new Font(mono ? "Consolas" : "Segoe UI", mono ? 10 : 11)
    };
}
