using System.Globalization;
using System.Text;

namespace MaHoa;

internal sealed class Playfair
{
    private const string Alphabet = "ABCDEFGHIKLMNOPQRSTUVWXYZ";
    private readonly Dictionary<char, (int Row, int Column)> positions = new();

    public string Square { get; }

    public Playfair(string keyword)
    {
        var cleanKey = Normalize(keyword);
        if (cleanKey.Length == 0)
            throw new FormatException("Nhập từ khóa có ít nhất một chữ cái.");

        Square = new string((cleanKey + Alphabet).Distinct().ToArray());
        for (var index = 0; index < Square.Length; index++)
            positions.Add(Square[index], (index / 5, index % 5));
    }

    public (string Ciphertext, string PreparedText) Encrypt(string plaintext)
    {
        var letters = Normalize(plaintext);
        if (letters.Length == 0)
            throw new FormatException("Bản rõ cần có ít nhất một chữ cái.");

        var pairs = new StringBuilder(letters.Length);
        for (var index = 0; index < letters.Length;)
        {
            var first = letters[index++];
            pairs.Append(first);
            if (index == letters.Length || letters[index] == first)
                pairs.Append(first == 'X' ? 'Q' : 'X');
            else
                pairs.Append(letters[index++]);
        }

        var prepared = pairs.ToString();
        return (Transform(prepared, 1), prepared);
    }

    public string Decrypt(string ciphertext)
    {
        var letters = new string(ciphertext.Where(c => !char.IsWhiteSpace(c)).ToArray())
            .ToUpperInvariant();
        if (letters.Length == 0 || letters.Length % 2 != 0 || letters.Any(c => !positions.ContainsKey(c)))
            throw new FormatException("Bản mã Playfair phải có số chữ cái chẵn và thuộc bảng 5 × 5.");

        for (var index = 0; index < letters.Length; index += 2)
        {
            if (letters[index] == letters[index + 1])
                throw new FormatException("Mỗi cặp trong bản mã Playfair phải gồm hai chữ cái khác nhau.");
        }

        return Transform(letters, -1);
    }

    private string Transform(string letters, int direction)
    {
        var result = new char[letters.Length];
        for (var index = 0; index < letters.Length; index += 2)
        {
            var (rowA, colA) = positions[letters[index]];
            var (rowB, colB) = positions[letters[index + 1]];
            if (rowA == rowB)
            {
                colA = (colA + direction + 5) % 5;
                colB = (colB + direction + 5) % 5;
            }
            else if (colA == colB)
            {
                rowA = (rowA + direction + 5) % 5;
                rowB = (rowB + direction + 5) % 5;
            }
            else
            {
                (colA, colB) = (colB, colA);
            }

            result[index] = Square[rowA * 5 + colA];
            result[index + 1] = Square[rowB * 5 + colB];
        }

        return new string(result);
    }

    private static string Normalize(string text)
    {
        var result = new StringBuilder(text.Length);
        foreach (var character in text.ToUpperInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                continue;

            var letter = character switch { 'Đ' => 'D', 'J' => 'I', _ => character };
            if (letter is >= 'A' and <= 'Z')
                result.Append(letter);
        }

        return result.ToString();
    }
}
