# Phòng thực hành mã hóa

Ứng dụng Windows cho phép mã hóa và giải mã văn bản bằng Playfair, RSA, DES và AES. Mã nguồn C# dùng Windows Forms và thư viện mật mã của .NET. Việc xử lý diễn ra trên máy đang chạy ứng dụng.

## Mở ứng dụng

Cài [.NET SDK 10](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) trên Windows rồi chạy lệnh sau từ thư mục repository.

```powershell
dotnet run --project .\MaHoa\MaHoa.csproj
```

## Thử mã hóa và giải mã

1. Chọn thuật toán ở thanh bên và bấm **Nạp ví dụ**.
2. Với Playfair, dùng từ khóa có sẵn hoặc nhập từ khóa khác. Với RSA, bấm **Tạo cặp khóa** hoặc dán các khóa PEM tương ứng. Với DES hoặc AES, bấm **Sinh khóa** hoặc nhập khóa hex.
3. Bấm **Mã hóa**, rồi bấm **Dùng kết quả** để chuyển bản mã sang ô **Đầu vào**.
4. Giữ nguyên khóa và bấm **Giải mã**. Nút **Sao chép** đưa kết quả vào bộ nhớ tạm.

| Thuật toán | Khóa và dữ liệu |
| --- | --- |
| Playfair | Hiển thị bảng khóa 5 × 5 và các cặp chữ đã chuẩn bị. Ví dụ với `PLAYFAIR EXAMPLE` cho bản mã `BMODZBXDNABEKUDMUIXMMOUVIF`. Kết quả giải mã là `HIDETHEGOLDINTHETREXESTUMP`. Bản rõ được viết hoa, bỏ dấu và ký tự ngoài A–Z, gộp I/J, rồi bổ sung X hoặc Q khi cần. |
| RSA | Khóa công khai mã hóa, khóa riêng giải mã. Khóa sinh trong ứng dụng có 2048 bit, dùng OAEP–SHA-256 và nhận tối đa 190 byte UTF-8 mỗi lần mã hóa. |
| DES | Khóa gồm 16 ký tự hex biểu diễn 8 byte, trong đó độ dài hiệu dụng là 56 bit. Ứng dụng dùng CBC, IV ngẫu nhiên và đệm PKCS#7. DES phục vụ minh họa thuật toán lịch sử. |
| AES | Khóa gồm 64 ký tự hex biểu diễn 256 bit. GCM tạo nonce mới mỗi lần mã hóa và kiểm tra thẻ xác thực khi giải mã. |

RSA, DES và AES giữ nguyên văn bản UTF-8 khi giải mã thành công. Khóa RSA, DES và AES tồn tại trong phiên làm việc. Hãy lưu khóa cần thiết ở nơi an toàn nếu muốn giải mã sau khi đóng ứng dụng.

## Định dạng bản mã

| Tiền tố | Nội dung Base64 sau tiền tố |
| --- | --- |
| `RSA1:` | Bản mã RSA-OAEP |
| `DES1:` | IV 8 byte, sau đó là bản mã DES-CBC |
| `AES1:` | Nonce 12 byte, thẻ xác thực 16 byte, sau đó là bản mã AES-GCM |

Các tiền tố giúp ứng dụng nhận diện định dạng. Khi sao chép bản mã, hãy giữ cả tiền tố và phần Base64. Playfair dùng trực tiếp chuỗi chữ cái.

