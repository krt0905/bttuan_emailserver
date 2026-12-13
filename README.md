# Gmail SMTP Email Sender — NT106.R14

Ứng dụng desktop gửi email qua Gmail SMTP, xây dựng bằng C# / .NET 8 / WinForms / MailKit.
Kèm theo quy trình truy vấn DNS MX và giao tiếp SMTP bằng OpenSSL.

> **Ngôn ngữ:** Tài liệu chính bằng tiếng Việt. Code comment bằng tiếng Anh.

## 1. Tổng quan dự án

Dự án gồm ba phần:

1. **Ứng dụng WinForms** gửi email qua Gmail SMTP (STARTTLS, App Password).
2. **Quy trình DNS MX lookup** cho `gmail.com`, `uit.edu.vn`, `outlook.com`.
3. **Quy trình SMTP bằng OpenSSL** minh hoạ EHLO → STARTTLS → AUTH → MAIL FROM → RCPT TO → DATA → 250.

## 2. Yêu cầu bài tập

| ID | Yêu cầu | Trạng thái |
|---|---|---|
| R1 | DNS MX lookup (3 tên miền) | ⚠️ outlook.com ✅ · gmail.com, uit.edu.vn ❌ (mạng chặn DNS) |
| R2 | SMTP bằng OpenSSL (Gmail) | ⚠️ Quy trình đầy đủ · Gmail bị chặn mạng · outlook.com ✅ (kiểm chứng đối chứng) |
| R3 | Ứng dụng WinForms gửi email | ✅ Hoàn thành, build thành công, 23/23 test pass |

Chi tiết: [`docs/assignment-report.md`](docs/assignment-report.md)

## 3. Công nghệ

- C# / **.NET 8**
- **Windows Forms** (WinForms)
- **MailKit 5.0.0** + **MimeKit 5.0.0**
- xUnit 2.5.3
- Visual Studio Code / Visual Studio
- Hệ điều hành đích: **Windows**

## 4. Yêu cầu hệ thống

- Windows 10/11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Kết nối mạng cho phép truy cập `smtp.gmail.com:587` (mạng nhà/trường, không phải mạng doanh nghiệp chặn SMTP)

## 5. Build

```cmd
git clone <repository-url>
cd bt
dotnet restore EmailSender.sln
dotnet build EmailSender.sln
```

## 6. Chạy ứng dụng

```cmd
dotnet run --project src\EmailSender.WinForms
```

## 7. Thiết lập Gmail App Password

1. Bật **2-Step Verification**: https://myaccount.google.com/security
2. Tạo App Password: https://myaccount.google.com/apppasswords
3. Google hiển thị 16 ký tự (ví dụ `abcd efgh ijkl mnop`) — dùng chuỗi này làm mật khẩu trong ứng dụng.
4. **Không** dùng mật khẩu Google thường. **Không** commit App Password vào repository.

## 8. Cách gửi email

1. Chạy ứng dụng (mục 6).
2. Nhập **Gmail người gửi** và **App Password**.
3. Nhập **Người nhận**, **Tiêu đề**, **Nội dung** (hỗ trợ tiếng Việt Unicode).
4. Nhấn **Gửi Email**.
5. Nhãn trạng thái hiển thị kết quả (xanh = thành công, đỏ = lỗi).

## 9. Cách đính kèm tệp

1. Nhấn **Chọn tệp…** → chọn một hoặc nhiều tệp (PDF, TXT, DOCX, XLSX, PNG, JPG, …).
2. Danh sách hiển thị: tên tệp — kích thước — đường dẫn.
3. Chọn tệp trong danh sách → nhấn **Xóa tệp** để bỏ đính kèm.
4. Tổng dung lượng không vượt **25 MB** (giới hạn Gmail).

## 10. Chạy kiểm thử

```cmd
dotnet test EmailSender.sln
```

Kết quả hiện tại: **23/23 Passed**. Chi tiết: [`docs/testing.md`](docs/testing.md)

## 11. DNS MX Lookup

```cmd
nslookup -type=MX gmail.com
nslookup -type=MX uit.edu.vn
nslookup -type=MX outlook.com
```

Hoặc chạy script tự động:

```powershell
cd evidence\dns
.\lookup-mx.ps1
```

Chi tiết: [`docs/dns-mx.md`](docs/dns-mx.md)

## 12. SMTP bằng OpenSSL

```cmd
openssl s_client -starttls smtp -connect smtp.gmail.com:587 -crlf
```

> Tùy chọn `-starttls smtp` tự động thực hiện đàm phán STARTTLS — không cần gõ `STARTTLS` thủ công sau khi TLS đã thiết lập.

Chi tiết từng bước (EHLO, AUTH, MAIL FROM, RCPT TO, DATA, 250): [`docs/openssl-smtp.md`](docs/openssl-smtp.md)

## 13. Publish lên GitHub

```cmd
git init
git add .
git commit -m "NT106.R14 - Email Server Communication Assignment"
git branch -M main
git remote add origin https://github.com/<username>/<repo>.git
git push -u origin main
```

> ⚠️ Kiểm tra kỹ trước khi push: **không** commit App Password, chuỗi Base64 xác thực, hay log SMTP chứa thông tin nhạy cảm. Xem `.gitignore`.

## 14. Hạn chế đã biết

1. **Mạng doanh nghiệp:** `smtp.gmail.com` bị chặn ở tầng DNS và TCP/587 trong môi trường phát triển — cần mạng không chặn để gửi email thật.
2. **DNS:** `gmail.com` và `uit.edu.vn` MX không truy vấn được từ DNS nội bộ — dùng script ở mục 11 trên mạng khác.
3. **GUI:** không có kiểm thử tự động cho WinForms — cần chạy thủ công.
4. **NuGet:** proxy chặn api.nuget.org → dự án dùng phiên bản package có sẵn trong cache cục bộ (MailKit 5.0.0, xunit 2.5.3). Máy khác có thể nâng lên bản mới hơn.
5. **SMTP 250 ≠ delivery:** máy chủ chấp nhận thư không đảm bảo thư vào hộp thư người nhận (có thể bị lọc spam).

## 15. Cấu trúc thư mục

```
bt/
├── EmailSender.sln
├── README.md
├── .gitignore
├── docs/
│   ├── dns-mx.md
│   ├── openssl-smtp.md
│   ├── testing.md
│   └── assignment-report.md
├── evidence/
│   ├── dns/
│   │   ├── mx-lookup-output.txt
│   │   └── lookup-mx.ps1
│   ├── smtp/
│   │   └── openssl-session-output.txt
│   └── application/          (chưa có — cần chụp màn hình thủ công)
├── src/
│   ├── EmailSender.Core/
│   └── EmailSender.WinForms/
└── tests/
    └── EmailSender.Tests/
```

## 16. Bảo mật

- App Password **không** được lưu, hardcode hay in ra log.
- Kết nối bắt buộc STARTTLS — MailKit từ chối xác thực qua kênh plaintext.
- Chứng chỉ TLS **không** bị tắt xác thực.
- Exception message được lọc (`Sanitize`) trước khi hiển thị để tránh lộ thông tin nhạy cảm.
