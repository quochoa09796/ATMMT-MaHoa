using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace MaHoa;

internal sealed class CipherView : Panel
{
    private readonly Cipher cipher;
    private readonly TextBox input = Ui.Editor("Đầu vào");
    private readonly TextBox output = Ui.Editor("Kết quả");
    private readonly TextBox key = Ui.Editor("Từ khóa hoặc khóa hex", multiline: false, mono: true);
    private readonly TextBox publicKey = Ui.Editor("Khóa công khai PEM", mono: true);
    private readonly TextBox privateKey = Ui.Editor("Khóa riêng PEM", mono: true);
    private readonly Label status = Ui.Label("", 10, Ui.Muted);
    private bool generatingRsa;

    public CipherView(Cipher cipher)
    {
        this.cipher = cipher;
        Dock = DockStyle.Fill;
        Margin = Padding.Empty;
        output.ReadOnly = true;
        output.BackColor = Ui.Input;
        publicKey.WordWrap = privateKey.WordWrap = false;
        publicKey.ScrollBars = privateKey.ScrollBars = ScrollBars.Both;

        var layout = Ui.Table(1, 4);
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, cipher switch
        {
            Cipher.Playfair => 203,
            Cipher.Rsa => 222,
            _ => 135
        }));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));

        var configuration = cipher switch
        {
            Cipher.Playfair => BuildPlayfairSettings(),
            Cipher.Rsa => BuildRsaSettings(),
            _ => BuildSymmetricSettings()
        };
        configuration.Margin = new Padding(0, 0, 0, 14);
        layout.Controls.Add(configuration, 0, 0);
        layout.Controls.Add(BuildEditors(), 0, 1);
        layout.Controls.Add(BuildActions(), 0, 2);
        status.Padding = new Padding(10, 0, 10, 0);
        status.Margin = new Padding(0, 4, 0, 0);
        status.AccessibleName = "Trạng thái";
        layout.Controls.Add(status, 0, 3);
        Controls.Add(layout);

        ShowStatus("Nhập văn bản và khóa để bắt đầu hoặc nạp một ví dụ.");
    }

    private TableLayoutPanel BuildPlayfairSettings()
    {
        var settings = Card(2, 1);
        settings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        settings.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 178));
        settings.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var left = Ui.Table(1, 4);
        left.Margin = new Padding(0, 0, 18, 0);
        left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (var height in new[] { 28, 32, 47, 48 })
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        left.Controls.Add(Ui.Label("Từ khóa", 11, Ui.Ink, bold: true), 0, 0);
        key.AccessibleName = "Từ khóa Playfair";
        key.PlaceholderText = "Nhập từ khóa";
        left.Controls.Add(key, 0, 1);
        left.Controls.Add(Ui.Label("Chuẩn hóa thành A–Z, gộp I/J, bỏ dấu và ký tự ngoài bảng chữ cái.", 10, Ui.Muted), 0, 2);
        left.Controls.Add(Ui.Label("Giải mã giữ nguyên ký tự đệm X hoặc Q để bạn đối chiếu từng cặp chữ.", 10, Ui.Muted), 0, 3);
        settings.Controls.Add(left, 0, 0);

        var matrix = Ui.Table(5, 5);
        var cells = new Label[25];
        for (var index = 0; index < 5; index++)
        {
            matrix.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            matrix.RowStyles.Add(new RowStyle(SizeType.Percent, 20));
        }

        for (var index = 0; index < cells.Length; index++)
        {
            var cell = Ui.Label("", 11, Ui.AccentDark, bold: true);
            cell.TextAlign = ContentAlignment.MiddleCenter;
            cell.Margin = new Padding(2);
            cell.BackColor = Color.FromArgb(228, 243, 239);
            cells[index] = cell;
            matrix.Controls.Add(cell, index % 5, index / 5);
        }

        settings.Controls.Add(matrix, 1, 0);
        key.TextChanged += (_, _) =>
        {
            string? square = null;
            try { square = new Playfair(key.Text).Square; }
            catch (Exception error) when (error is FormatException or ArgumentException) { }

            for (var index = 0; index < cells.Length; index++)
                cells[index].Text = square is null ? "·" : square[index] == 'I' ? "I/J" : square[index].ToString();
        };
        key.Text = "PLAYFAIR EXAMPLE";
        return settings;
    }

    private TableLayoutPanel BuildRsaSettings()
    {
        var settings = Card(2, 3);
        settings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        settings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        settings.RowStyles.Add(new RowStyle(SizeType.Absolute, 41));
        settings.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        settings.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));

        var generate = Ui.Button("Tạo cặp khóa", Color.White, Ui.Ink, 150);
        generate.AutoSize = true;
        generate.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        generate.Padding = new Padding(12, 4, 12, 4);
        generate.MinimumSize = new Size(140, 35);
        generate.Click += async (_, _) => await GenerateRsa(generate);
        settings.Controls.Add(generate, 0, 0);
        settings.Controls.Add(Ui.Label("Khóa tạo sẵn 2048 bit mã hóa tối đa 190 byte UTF-8.", 9, Ui.Muted), 1, 0);
        var publicField = EditorField("Khóa công khai · Mã hóa", publicKey);
        publicField.Margin = new Padding(0, 0, 8, 0);
        settings.Controls.Add(publicField, 0, 1);
        var privateField = EditorField("Khóa riêng · Giải mã", privateKey);
        privateField.Margin = new Padding(8, 0, 0, 0);
        settings.Controls.Add(privateField, 1, 1);
        var note = Ui.Label("Có thể dán khóa PEM đã có. Hãy giữ kín khóa riêng và lưu lại nếu cần giải mã sau khi đóng ứng dụng.", 9, Ui.Muted);
        settings.Controls.Add(note, 0, 2);
        settings.SetColumnSpan(note, 2);
        return settings;
    }

    private TableLayoutPanel BuildSymmetricSettings()
    {
        var settings = Card(2, 3);
        settings.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        settings.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125));
        settings.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
        settings.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));
        settings.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var aes = cipher == Cipher.Aes;
        var keyLabel = aes ? "Khóa AES · 64 ký tự hex" : "Khóa DES · 16 ký tự hex";
        key.AccessibleName = keyLabel;
        key.PlaceholderText = aes ? "Nhập hoặc sinh khóa 256 bit" : "Nhập hoặc sinh khóa 8 byte";
        key.Margin = new Padding(0, 3, 12, 0);
        settings.Controls.Add(Ui.Label(keyLabel, 11, Ui.Ink, bold: true), 0, 0);
        settings.Controls.Add(key, 0, 1);
        var generate = Ui.Button("Sinh khóa", Color.White, Ui.Ink, 125);
        generate.Margin = Padding.Empty;
        generate.Dock = DockStyle.Fill;
        generate.Click += (_, _) =>
        {
            try
            {
                key.Text = aes ? TextCrypto.GenerateAesKey() : TextCrypto.GenerateDesKey();
                ShowStatus("Đã sinh khóa mới. Giữ lại khóa này để giải mã bản mã tương ứng.");
            }
            catch (CryptographicException)
            {
                ShowStatus("Không thể sinh khóa trên hệ thống này.", error: true);
            }
        };
        settings.Controls.Add(generate, 1, 1);

        var note = Ui.Label(aes
            ? "Mỗi lần mã hóa sinh nonce mới. Bản mã kèm thẻ xác thực để kiểm tra khi giải mã."
            : "DES dùng IV ngẫu nhiên và được đưa vào ứng dụng để minh họa thuật toán lịch sử.", 9, Ui.Muted);
        settings.Controls.Add(note, 0, 2);
        settings.SetColumnSpan(note, 2);
        return settings;
    }

    private TableLayoutPanel BuildEditors()
    {
        var editors = Card(2, 1);
        editors.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        editors.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        editors.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var inputField = EditorField("Đầu vào", input);
        inputField.Margin = new Padding(0, 0, 8, 0);
        editors.Controls.Add(inputField, 0, 0);
        var outputField = EditorField("Kết quả", output);
        outputField.Margin = new Padding(8, 0, 0, 0);
        editors.Controls.Add(outputField, 1, 0);
        return editors;
    }

    private FlowLayoutPanel BuildActions()
    {
        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            Padding = new Padding(0, 9, 0, 0),
            WrapContents = false
        };
        var encrypt = Ui.Button("Mã hóa", Ui.Accent, Color.White, 98);
        encrypt.FlatAppearance.BorderSize = 0;
        encrypt.Click += (_, _) => RunCrypto(encrypt: true);
        var decrypt = Ui.Button("Giải mã", Color.White, Ui.AccentDark, 98);
        decrypt.Click += (_, _) => RunCrypto(encrypt: false);
        var move = Ui.Button("Dùng kết quả", Color.White, Ui.Ink, 124);
        move.Click += (_, _) =>
        {
            if (output.TextLength == 0)
            {
                ShowStatus("Chưa có kết quả để chuyển sang đầu vào.", error: true);
                return;
            }

            input.Text = output.Text;
            ShowStatus("Đã chuyển kết quả sang ô Đầu vào.");
        };
        var copy = Ui.Button("Sao chép", Color.White, Ui.Ink, 104);
        copy.Click += (_, _) => CopyOutput();
        var example = Ui.Button("Nạp ví dụ", Color.White, Ui.Ink, 104);
        example.Click += (_, _) => LoadExample();
        actions.Controls.AddRange([encrypt, decrypt, move, copy, example]);
        return actions;
    }

    private static TableLayoutPanel Card(int columns, int rows)
    {
        var card = Ui.Table(columns, rows);
        card.BackColor = Color.White;
        card.Padding = new Padding(16, 12, 16, 12);
        return card;
    }

    private static TableLayoutPanel EditorField(string label, TextBox box)
    {
        var field = Ui.Table(1, 2);
        field.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        field.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        field.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        field.Controls.Add(Ui.Label(label, 11, Ui.Ink, bold: true), 0, 0);
        field.Controls.Add(box, 0, 1);
        return field;
    }

    private async Task GenerateRsa(Button button)
    {
        generatingRsa = true;
        button.Enabled = false;
        publicKey.ReadOnly = privateKey.ReadOnly = true;
        ShowStatus("Đang tạo cặp khóa RSA 2048 bit…");
        try
        {
            var pair = await Task.Run(TextCrypto.GenerateRsa);
            publicKey.Text = pair.PublicKey.ReplaceLineEndings("\r\n");
            privateKey.Text = pair.PrivateKey.ReplaceLineEndings("\r\n");
            ShowStatus("Đã tạo cặp khóa RSA. Lưu khóa riêng nếu cần giải mã sau khi đóng ứng dụng.");
        }
        catch (CryptographicException)
        {
            ShowStatus("Không thể tạo cặp khóa RSA trên hệ thống này.", error: true);
        }
        finally
        {
            generatingRsa = false;
            publicKey.ReadOnly = privateKey.ReadOnly = false;
            button.Enabled = true;
        }
    }

    private void RunCrypto(bool encrypt)
    {
        if (generatingRsa)
        {
            ShowStatus("Đang tạo cặp khóa RSA. Hãy chạy lại khi tạo khóa xong.");
            return;
        }

        try
        {
            var text = input.Text;
            if (text.Length == 0)
                throw new FormatException("Nhập văn bản vào ô Đầu vào.");

            if (cipher == Cipher.Playfair)
            {
                RunPlayfair(text, encrypt);
                return;
            }

            output.Text = (cipher, encrypt) switch
            {
                (Cipher.Rsa, true) => TextCrypto.EncryptRsa(text, publicKey.Text),
                (Cipher.Rsa, false) => TextCrypto.DecryptRsa(text, privateKey.Text),
                (Cipher.Des, true) => TextCrypto.EncryptDes(text, key.Text),
                (Cipher.Des, false) => TextCrypto.DecryptDes(text, key.Text),
                (Cipher.Aes, true) => TextCrypto.EncryptAes(text, key.Text),
                (Cipher.Aes, false) => TextCrypto.DecryptAes(text, key.Text),
                _ => throw new InvalidOperationException()
            };

            var bytes = Encoding.UTF8.GetByteCount(encrypt ? text : output.Text);
            ShowStatus(encrypt ? $"Đã mã hóa {bytes} byte UTF-8." : $"Đã giải mã {bytes} byte UTF-8.");
        }
        catch (FormatException error)
        {
            ShowFailure(error.Message);
        }
        catch (AuthenticationTagMismatchException)
        {
            ShowFailure("AES không xác thực được dữ liệu. Hãy kiểm tra khóa và bản mã.");
        }
        catch (CryptographicException)
        {
            ShowFailure(encrypt ? "Không thể mã hóa. Hãy kiểm tra khóa." : "Không thể giải mã. Hãy kiểm tra khóa và bản mã.");
        }
        catch (ArgumentException)
        {
            ShowFailure("Văn bản hoặc bản mã chứa ký tự không hợp lệ.");
        }
    }

    private void RunPlayfair(string text, bool encrypt)
    {
        var playfair = new Playfair(key.Text);
        if (!encrypt)
        {
            output.Text = playfair.Decrypt(text);
            ShowStatus("Đã giải mã Playfair. Kết quả là bản rõ đã chuẩn hóa, gồm cả ký tự đệm nếu có.");
            return;
        }

        var result = playfair.Encrypt(text);
        output.Text = result.Ciphertext;
        var previewLength = Math.Min(result.PreparedText.Length, 32);
        var pairs = new string[previewLength / 2];
        for (var index = 0; index < pairs.Length; index++)
            pairs[index] = result.PreparedText.Substring(index * 2, 2);

        var preview = string.Join(" ", pairs);
        if (previewLength < result.PreparedText.Length)
            preview += " …";
        ShowStatus($"Đã mã hóa {result.PreparedText.Length / 2} cặp. Bản rõ đã tách cặp: {preview}");
    }

    private void LoadExample()
    {
        input.Text = cipher == Cipher.Playfair ? "HIDE THE GOLD IN THE TREE STUMP" : "Xin chào! Đây là bài thực hành mã hóa.";
        if (cipher == Cipher.Playfair)
            key.Text = "PLAYFAIR EXAMPLE";

        output.Clear();
        ShowStatus(cipher == Cipher.Playfair ? "Đã nạp bản rõ và từ khóa mẫu." : "Đã nạp bản rõ mẫu. Nhập hoặc sinh khóa để mã hóa.");
    }

    private void CopyOutput()
    {
        if (output.TextLength == 0)
        {
            ShowStatus("Chưa có kết quả để sao chép.", error: true);
            return;
        }

        try
        {
            Clipboard.SetText(output.Text);
            ShowStatus("Đã sao chép kết quả.");
        }
        catch (ExternalException)
        {
            ShowStatus("Bộ nhớ tạm đang bận. Hãy thử lại.", error: true);
        }
    }

    private void ShowFailure(string message)
    {
        output.Clear();
        ShowStatus(message, error: true);
    }

    private void ShowStatus(string message, bool error = false)
    {
        status.Text = message;
        status.ForeColor = error ? Ui.Error : Ui.Muted;
        status.BackColor = error ? Color.FromArgb(255, 235, 234) : Color.FromArgb(228, 235, 243);
    }
}
