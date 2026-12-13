# Kết quả kiểm thử

## 1. Môi trường kiểm thử

| Thành phần | Giá trị |
|---|---|
| Hệ điều hành | Windows (biên dịch & chạy test trên Windows) |
| .NET SDK | 8.0.428 |
| MailKit / MimeKit | 5.0.0 |
| xUnit | 2.5.3 |
| IDE | Visual Studio Code |
| Mạng | Doanh nghiệp (proxy Bosch) — chặn Gmail SMTP & một phần DNS |

## 2. Tóm tắt

```
Total tests: 23
     Passed: 23
     Failed: 0
 Total time: 1.2416 Seconds
```

Lệnh chạy:

```cmd
dotnet test EmailSender.sln
```

## 3. Chi tiết kết quả

### Test Group A — Kiểm tra dữ liệu đầu vào (`EmailValidationServiceTests`)

| Test case | Kết quả |
|---|---|
| EmptyRecipient_IsRejected | ✅ Passed |
| InvalidRecipient_IsRejected | ✅ Passed |
| EmptySender_IsRejected | ✅ Passed |
| InvalidSender_IsRejected | ✅ Passed |
| MissingAppPassword_IsRejected | ✅ Passed |
| ValidInput_Passes | ✅ Passed |
| IsValidEmailAddress (5 tham số) | ✅ Passed |
| Redact_HidesLocalPart | ✅ Passed |

### Test Group B — Xây dựng MIME (`EmailMessageBuilderTests`)

| Test case | Kết quả |
|---|---|
| VietnameseSubject_IsPreserved | ✅ Passed |
| VietnameseBody_IsUtf8Encoded | ✅ Passed |
| SenderAndRecipient_AreSet | ✅ Passed |
| Attachment_IsIncluded | ✅ Passed |
| VietnameseAttachmentFilename_IsPreserved | ✅ Passed |
| MultipleAttachments_AreAllIncluded | ✅ Passed |
| MissingAttachmentFile_Throws | ✅ Passed |
| EstimateSize_IncludesAttachmentSize | ✅ Passed |

### Test Group C — Dịch vụ SMTP (`SmtpEmailServiceTests`)

| Test case | Kết quả |
|---|---|
| ServerWithoutStarttls_IsRejected | ✅ Passed |
| ServerWithoutStarttls_NeverAuthenticates | ✅ Passed |
| DefaultSettings_AreGmailStartTls | ✅ Passed |

> Các test này dùng một fake SMTP server cục bộ (không kết nối Gmail thật).
> Chúng xác minh: client **từ chối** xác thực khi server không hỗ trợ STARTTLS
> (bảo vệ chống rò rỉ mật khẩu qua kênh plaintext), và cấu hình mặc định đúng
> là `smtp.gmail.com:587` với STARTTLS.

### Test Group D — Hành vi ứng dụng (GUI)

| Mục | Trạng thái |
|---|---|
| Ứng dụng khởi động | ⚠️ **CHƯA XÁC MINH TỰ ĐỘNG** — cần chạy thủ công trên Windows |
| Các trường nhập liệu dùng được | ⚠️ Chưa xác minh tự động |
| Mật khẩu bị che (mask) | ✅ Đã cài đặt (`UseSystemPasswordChar = true`) — xác minh bằng đọc mã nguồn |
| Chọn tệp hoạt động | ⚠️ Chưa xác minh tự động |
| Nút Gửi kiểm tra dữ liệu | ⚠️ Chưa xác minh tự động |
| Gửi không làm treo UI | ✅ Đã cài đặt (`async/await` + `Task.Run`) — xác minh bằng đọc mã nguồn |
| Hiển thị thông báo trạng thái | ✅ Đã cài đặt (`SetStatus`) — xác minh bằng đọc mã nguồn |
| Ngăn gửi trùng lặp | ✅ Đã cài đặt (cờ `_isSending`) — xác minh bằng đọc mã nguồn |

> **Lý do:** WinForms GUI không thể kiểm thử tự động bằng xUnit console.
> Cần chạy thủ công: `dotnet run --project src\EmailSender.WinForms`

### Test Group E — Tích hợp Gmail thật

| Mục | Trạng thái |
|---|---|
| Gửi email không đính kèm | ❌ **NOT VERIFIED** |
| Gửi email chứa tiếng Việt | ❌ **NOT VERIFIED** |
| Gửi email có tệp đính kèm PDF/TXT | ❌ **NOT VERIFIED** |
| Xác minh thư nhận được | ❌ **NOT VERIFIED** |
| Xác minh tệp đính kèm nguyên vẹn | ❌ **NOT VERIFIED** |

> **Lý do:** (1) Mạng doanh nghiệp chặn `smtp.gmail.com:587` ở cả tầng DNS lẫn TCP.
> (2) Không có App Password Gmail thật trong môi trường phát triển.
> Không tạo bằng chứng giả — phần này được đánh dấu rõ ràng là CHƯA XÁC MINH.

## 4. Hạn chế đã biết

1. **Mạng:** `smtp.gmail.com` không thể truy cập từ mạng doanh nghiệp hiện tại.
2. **DNS:** `gmail.com` và `uit.edu.vn` MX không truy vấn được từ DNS nội bộ.
3. **GUI:** không có kiểm thử tự động cho WinForms; cần xác minh thủ công.
4. **Gmail thật:** cần App Password + mạng không chặn để hoàn thành Test Group E.
5. **NuGet:** proxy chặn api.nuget.org → dùng phiên bản package có sẵn trong cache
   cục bộ (MailKit 5.0.0, xunit 2.5.3). Trên máy khác có thể nâng lên bản mới hơn.
