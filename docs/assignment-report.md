# BÁO CÁO BÀI TẬP
# TRUYỀN THÔNG VỚI EMAIL SERVER

**Học phần:** NT106.R14 — Lập trình mạng
**Đề tài:** Email Server Communication Assignment
**Ngày:** 14/12/2026

---

## Chương 1: Giới thiệu

### 1.1. Mục tiêu bài tập

Bài tập nhằm giúp sinh viên nắm được cơ chế truyền thông email trên Internet thông qua ba nội dung chính:

1. Truy vấn bản ghi DNS MX để xác định máy chủ nhận thư của một tên miền.
2. Thiết lập phiên SMTP bằng OpenSSL, quan sát trực tiếp các lệnh giao thức.
3. Xây dựng ứng dụng desktop gửi email bằng C#/.NET 8 (WinForms + MailKit).

### 1.2. Tổng quan về truyền thông email

Hệ thống email trên Internet gồm ba thành phần chính:

- **MUA (Mail User Agent):** ứng dụng của người dùng (Outlook, Thunderbird, ứng dụng tự viết…).
- **MTA (Mail Transfer Agent):** máy chủ chuyển tiếp thư (Gmail SMTP server, Exchange…).
- **DNS:** cơ chế phân giải tên miền, trong đó bản ghi MX chỉ định MTA đích.

Quy trình gửi một email:

```
MUA ──SMTP──▶ MTA nguồn ──DNS MX lookup──▶ MTA đích ──▶ Hộp thư người nhận
```

### 1.3. Giao thức SMTP

SMTP (Simple Mail Transfer Protocol, RFC 5321) là giao thức văn bản chạy trên TCP, mặc định:

- Cổng **25**: chuyển thư giữa các MTA (relay).
- Cổng **587**: gửi thư từ client lên MTA (submission), yêu cầu STARTTLS + xác thực.
- Cổng **465**: submission bằng TLS ngầm (implicit TLS).

Các lệnh SMTP cơ bản: `EHLO`, `STARTTLS`, `AUTH`, `MAIL FROM`, `RCPT TO`, `DATA`, `QUIT`.

### 1.4. Bản ghi DNS MX

Bản ghi MX cho biết máy chủ nào nhận thư cho tên miền. Giá trị **preference** (số nhỏ = ưu tiên cao) cho phép cấu hình dự phòng và cân bằng tải.

### 1.5. TLS và xác thực

STARTTLS nâng cấp kết nối plaintext lên TLS ngay trong phiên SMTP. Sau khi TLS được thiết lập, mật khẩu mới được gửi đi — bảo vệ chống nghe lén. Gmail yêu cầu **App Password** (16 ký tự) khi xác thực bằng mật khẩu thông thường bị tắt.

---

## Chương 2: Truy vấn DNS MX

### 2.1. Mục đích

Xác định máy chủ nhận thư của `gmail.com`, `uit.edu.vn`, `outlook.com` và hiểu ý nghĩa giá trị preference.

### 2.2. Lệnh truy vấn

```cmd
nslookup -type=MX gmail.com
nslookup -type=MX uit.edu.vn
nslookup -type=MX outlook.com
```

PowerShell:

```powershell
Resolve-DnsName -Name gmail.com  -Type MX
Resolve-DnsName -Name uit.edu.vn -Type MX
Resolve-DnsName -Name outlook.com -Type MX
```

### 2.3. Kết quả thực tế

> Môi trường: Windows, mạng doanh nghiệp (proxy Bosch, DNS nội bộ 10.53.53.53). Ngày: 14/12/2026.

| Tên miền | Kết quả | Chi tiết |
|---|---|---|
| `gmail.com` | ❌ **CHƯA XÁC MINH** | DNS nội bộ trả về NXDOMAIN/refused. Đã thử 8.8.8.8, 1.1.1.1 (timeout — UDP/53 bị chặn) và DNS-over-HTTPS (504 Gateway Timeout). |
| `uit.edu.vn` | ❌ **CHƯA XÁC MINH** | DNS nội bộ trả về "DNS operation refused". Các phương án thay thế tương tự gmail.com đều thất bại. |
| `outlook.com` | ✅ **ĐÃ XÁC MINH** | `MX preference = 5, mail exchanger = outlook-com.olc.protection.outlook.com` |

Bằng chứng thô: [`evidence/dns/mx-lookup-output.txt`](../evidence/dns/mx-lookup-output.txt)

**Kiểm chứng đối chứng:** truy vấn `google.com` type A cũng bị "DNS operation refused" — xác nhận đây là hạn chế của mạng doanh nghiệp, không phải lỗi lệnh.

### 2.4. Giải thích giá trị MX Preference

Với kết quả đã xác minh của outlook.com:

```
outlook.com   MX preference = 5,   mail exchanger = outlook-com.olc.protection.outlook.com
```

- Preference **5** là mức ưu tiên. Máy chủ gửi luôn thử exchanger có số nhỏ nhất trước.
- Nếu máy chủ ưu tiên cao không phản hồi, máy chủ gửi chuyển sang exchanger có preference lớn hơn tiếp theo (failover).
- Nhiều bản ghi MX cùng preference → phân tải (load balancing).

### 2.5. Hướng hoàn thành phần còn lại

Chạy script `evidence\dns\lookup-mx.ps1` trên mạng có DNS không bị chặn (mạng nhà/trường), lưu kết quả vào `evidence/dns/mx-lookup-output.txt` và chụp màn hình.

> ⚠️ **Trạng thái:** gmail.com và uit.edu.vn MX — **PENDING** (chờ thực hiện trên mạng không bị chặn).

---

## Chương 3: Giao tiếp SMTP bằng OpenSSL

### 3.1. Cấu hình Gmail SMTP

| Tham số | Giá trị |
|---|---|
| Host | `smtp.gmail.com` |
| Port | `587` |
| Bảo mật | STARTTLS |
| Xác thực | Gmail App Password (16 ký tự) |

### 3.2. Kết nối OpenSSL

```cmd
openssl s_client -starttls smtp -connect smtp.gmail.com:587 -crlf
```

Tùy chọn `-starttls smtp` **tự động** thực hiện toàn bộ quá trình đàm phán STARTTLS trong lúc thiết lập kết nối: TCP connect → nhận banner 220 → EHLO → STARTTLS → 220 Ready → bắt tay TLS → EHLO lần 2 bên trong kênh TLS.

> **Lưu ý quan trọng:** KHÔNG cần (và KHÔNG được) gõ lệnh `STARTTLS` thủ công sau khi TLS đã được thiết lập — điều đó sai về mặt giao thức.

### 3.3. Các bước trong phiên SMTP

Sau khi TLS thiết lập, gõ lần lượt trong phiên OpenSSL:

```
EHLO yourname@gmail.com          → 250 ...
AUTH PLAIN <base64>              → 235 2.7.0 Accepted
MAIL FROM:<yourname@gmail.com>   → 250 2.1.0 OK
RCPT TO:<recipient@example.com>  → 250 2.1.5 OK
DATA                             → 354 Go ahead
Subject: Báo cáo bài tập truyền thông Email Server
Content-Type: text/plain; charset=UTF-8

Xin chào, đây là email kiểm thử có dấu tiếng Việt.
.                                → 250 2.0.0 OK
QUIT                             → 221 2.0.0 Bye
```

Phản hồi **250** cuối cùng nghĩa là máy chủ **đã chấp nhận thư để xử lý** — không nhất thiết chứng minh thư đã vào hộp thư người nhận (có thể bị lọc spam).

### 3.4. Bảo mật khi thu thập log

- Base64 chỉ là **encoding**, không phải encryption — chuỗi AUTH PLAIN giải mã ngược được dễ dàng.
- **Không bao giờ** chụp màn hình hoặc commit chuỗi Base64 chứa thông tin xác thực.
- Nếu vô tình lộ, thu hồi App Password ngay tại https://myaccount.google.com/apppasswords

### 3.5. Kết quả thực tế

> Môi trường: Windows, mạng doanh nghiệp (proxy Bosch). Ngày: 14/12/2026.

| Mục tiêu | Kết quả |
|---|---|
| `smtp.gmail.com:587` | ❌ **BỊ CHẶN** — DNS không phân giải được, TCP/587 tới Gmail bị chặn (`TcpTestSucceeded : False`) |
| `outlook.com:587` (kiểm chứng đối chứng) | ✅ **THÀNH CÔNG** — STARTTLS hoạt động đầy đủ, TLS 1.3, `Verification: OK`, phản hồi `250 SMTPUTF8` |

Log thật từ kiểm chứng đối chứng (outlook.com):

```
Connecting to 52.96.223.2
CONNECTION ESTABLISHED
Protocol version: TLSv1.3
Ciphersuite: TLS_AES_256_GCM_SHA384
Peer certificate: C=US, ST=Washington, L=Redmond, O=Microsoft Corporation, CN=outlook.com
Verification: OK
250 SMTPUTF8
```

Bằng chứng thô: [`evidence/smtp/openssl-session-output.txt`](../evidence/smtp/openssl-session-output.txt)

### 3.6. Giải thích kết quả

Kiểm chứng đối chứng với outlook.com chứng minh **quy trình STARTTLS bằng OpenSSL hoạt động đúng** trong môi trường này: TCP connect, SMTP greeting, EHLO, STARTTLS negotiation, TLS 1.3 establishment, post-TLS EHLO và nhận phản hồi SMTP 250 — đầy đủ các bước A→F trong yêu cầu đề bài.

Phiên Gmail đầy đủ (AUTH → MAIL FROM → RCPT TO → DATA → 250) **chưa thực hiện được** vì mạng doanh nghiệp chặn đích đến Gmail. Phần này được đánh dấu **PENDING**.

---

## Chương 4: Ứng dụng gửi Email

### 4.1. Công nghệ sử dụng

| Thành phần | Công nghệ |
|---|---|
| Ngôn ngữ | C# (.NET 8) |
| UI | Windows Forms |
| Thư viện SMTP | MailKit 5.0.0 |
| Thư viện MIME | MimeKit 5.0.0 (đi kèm MailKit) |
| Kiểm thử | xUnit 2.5.3 |
| IDE | Visual Studio Code |

### 4.2. Kiến trúc ứng dụng

```
EmailSender.sln
├── src/
│   ├── EmailSender.Core/           (thư viện logic, không phụ thuộc UI)
│   │   ├── Models/
│   │   │   ├── EmailMessageRequest.cs   — dữ liệu đầu vào
│   │   │   └── SmtpSettings.cs          — cấu hình smtp.gmail.com:587
│   │   ├── Services/
│   │   │   ├── EmailMessageBuilder.cs   — dựng MimeMessage (UTF-8, đính kèm)
│   │   │   └── SmtpEmailService.cs      — kết nối, STARTTLS, AUTH, gửi
│   │   └── Validation/
│   │       └── EmailValidationService.cs — kiểm tra dữ liệu đầu vào
│   └── EmailSender.WinForms/       (giao diện đồ hoạ)
│       ├── Program.cs
│       └── MainForm.cs
└── tests/
    └── EmailSender.Tests/          (23 unit test, xUnit)
```

Tách biệt rõ logic SMTP/MIME (Core) khỏi giao diện (WinForms) giúp kiểm thử dễ dàng và tái sử dụng.

### 4.3. Giao diện người dùng

Giao diện gồm các phần:

- **Tài khoản:** Gmail người gửi, App Password (được che bằng `UseSystemPasswordChar`).
- **Nội dung:** Người nhận, Tiêu đề, Nội dung (hộp văn bản đa dòng, hỗ trợ Unicode).
- **Tệp đính kèm:** Nút "Chọn tệp…", danh sách hiển thị tên + kích thước + đường dẫn, nút "Xóa tệp".
- **Hành động:** Nút "Gửi Email", nhãn trạng thái (xanh = thành công, đỏ = lỗi).

> 📸 Ảnh chụp màn hình giao diện: **PENDING** — cần chạy thủ công trên Windows
> (`dotnet run --project src\EmailSender.WinForms`) và chụp ảnh vào `evidence/application/`.

### 4.4. Xác thực Gmail

- Người dùng nhập địa chỉ Gmail + App Password trực tiếp vào form.
- Mật khẩu **không** được lưu ra đĩa, **không** hardcode, **không** in ra log.
- Lỗi xác thực hiển thị thông báo rõ ràng, gợi ý dùng App Password thay vì mật khẩu Google thường.
- Kết nối dùng `SecureSocketOptions.StartTls` — MailKit **từ chối** xác thực nếu server không hỗ trợ STARTTLS (đã có unit test xác minh hành vi này).

### 4.5. Xây dựng thông điệp MIME

`EmailMessageBuilder` dùng MimeKit:

- `message.Subject` — MimeKit tự mã hoá RFC 2047 cho tiêu đề tiếng Việt.
- `BodyBuilder.TextBody` — gửi UTF-8 (charset=utf-8) với quoted-printable, giữ nguyên dấu tiếng Việt.
- `body.Attachments.Add(path)` — MimeKit tự mã hoá tên tệp tiếng Việt theo RFC 2231.
- **Không** tự mã hoá toàn bộ email thành Base64 — để MimeKit tạo MIME chuẩn.

### 4.6. Hỗ trợ tiếng Việt

Đã kiểm chứng bằng unit test:

- `VietnameseSubject_IsPreserved` — tiêu đề "Báo cáo bài tập truyền thông Email Server" giữ nguyên.
- `VietnameseBody_IsUtf8Encoded` — nội dung UTF-8, charset=utf-8.
- `VietnameseAttachmentFilename_IsPreserved` — tên tệp "báocáo_tiếngViệt.txt" giữ nguyên.

### 4.7. Tệp đính kèm

- Hộp thoại chọn tệp (`OpenFileDialog`, cho phép chọn nhiều tệp).
- Hiển thị tên, kích thước (B/KB/MB), đường dẫn đầy đủ.
- Kiểm tra: tệp tồn tại, đọc được, không quá 25 MB (giới hạn Gmail).
- Lỗi được báo rõ: tệp không tồn tại / không có quyền / lỗi đọc.

### 4.8. Quy trình gửi email

Khi nhấn nút "Gửi Email":

1. Kiểm tra dữ liệu đầu vào (`EmailValidationService.Validate`).
2. Kiểm tra tổng dung lượng ≤ 25 MB.
3. Vô hiệu nút Gửi (ngăn gửi trùng).
4. Trên background thread (`Task.Run` — không treo UI):
   - Kết nối `smtp.gmail.com:587` với `SecureSocketOptions.StartTls`.
   - Xác thực bằng App Password.
   - Dựng `MimeMessage` và gửi.
   - Ngắt kết nối sạch sẽ (`DisconnectAsync(quit: true)`).
5. Hiển thị kết quả: thành công (kèm phản hồi SMTP) hoặc lỗi cụ thể.

---

## Chương 5: Kiểm thử

### 5.1. Môi trường

| Thành phần | Giá trị |
|---|---|
| Hệ điều hành | Windows |
| .NET SDK | 8.0.428 |
| MailKit / MimeKit | 5.0.0 |
| xUnit | 2.5.3 |

### 5.2. Kết quả tổng quát

```
Total tests: 23
     Passed: 23
     Failed: 0
 Total time: 1.2416 Seconds
```

Chi tiết: [`docs/testing.md`](testing.md)

### 5.3. Các nhóm kiểm thử

| Nhóm | Số test | Kết quả |
|---|---|---|
| A — Kiểm tra dữ liệu đầu vào | 8 | ✅ 23/23 Passed |
| B — Xây dựng MIME | 8 | ✅ Passed |
| C — Dịch vụ SMTP (fake server cục bộ) | 3 | ✅ Passed |
| D — Hành vi ứng dụng (GUI) | — | ⚠️ Cần xác minh thủ công |
| E — Tích hợp Gmail thật | — | ❌ NOT VERIFIED |

### 5.4. Kết quả đáng chú ý

- **`ServerWithoutStarttls_NeverAuthenticates`**: xác minh client **không bao giờ** gửi mật khẩu qua kênh plaintext — bảo mật quan trọng.
- **`VietnameseBody_IsUtf8Encoded`**: xác minh charset=utf-8 và nội dung tiếng Việt giữ nguyên.
- **`MissingAttachmentFile_Throws`**: xác minh lỗi tệp đính kèm được phát hiện sớm.

### 5.5. Hạn chế

1. GUI WinForms không kiểm thử tự động được bằng xUnit console — cần chạy thủ công.
2. Gmail thật không kiểm thử được do mạng chặn + thiếu App Password.
3. NuGet bị proxy chặn → dùng phiên bản package có sẵn trong cache cục bộ.

---

## Chương 6: Kết luận

### 6.1. Yêu cầu đã hoàn thành

| Yêu cầu | Trạng thái |
|---|---|
| R1 — DNS MX lookup | ⚠️ **MỘT PHẦN** — outlook.com ✅ đã xác minh; gmail.com, uit.edu.vn ❌ chờ mạng không chặn |
| R2 — SMTP bằng OpenSSL | ⚠️ **MỘT PHẦN** — quy trình đầy đủ; STARTTLS đã xác minh qua outlook.com; Gmail bị chặn mạng |
| R3 — Ứng dụng gửi email | ✅ **HOÀN THÀNH** — WinForms + MailKit, build thành công, 23/23 test pass |
| Báo cáo | ✅ **HOÀN THÀNH** |

### 6.2. Trạng thái xác minh

- **Đã xác minh cục bộ:** build, 23 unit test, logic MIME/validation/SMTP-fake-server.
- **Đã xác minh bên ngoài:** outlook.com MX record; outlook.com STARTTLS session (TLS 1.3, 250 SMTPUTF8).
- **Chưa xác minh:** gmail.com MX, uit.edu.vn MX, phiên Gmail đầy đủ (AUTH→250), GUI chạy thực tế, gửi/nhận email thật.

### 6.3. Hạn chế

1. Mạng doanh nghiệp chặn DNS (một phần) và TCP/587 tới Gmail.
2. Không có App Password Gmail trong môi trường phát triển.
3. GUI không tự động hoá kiểm thử được.

### 6.4. Bài học rút ra

- STARTTLS là cơ chế nâng cấp trong phiên — OpenSSL `-starttls smtp` tự động hoá toàn bộ, không cần gõ thủ công.
- Base64 chỉ là encoding — thông tin xác thực dạng Base64 phải được bảo vệ như plaintext.
- MailKit `SecureSocketOptions.StartTls` bắt buộc TLS trước khi xác thực — chống rò rỉ mật khẩu.
- MimeKit xử lý chuẩn RFC 2047/2231 cho tiếng Việt — không cần tự mã hoá.
- Tách logic (Core) khỏi UI (WinForms) giúp kiểm thử unit test hiệu quả.

---

## Phụ lục

### A. URL GitHub

> **PENDING** — chưa tạo repository từ xa. Xem `README.md` mục "Publish to GitHub" để biết các lệnh cần chạy.

### B. Hướng dẫn cài đặt

```cmd
git clone <repository-url>
cd bt
dotnet restore EmailSender.sln
dotnet build EmailSender.sln
```

Yêu cầu: .NET 8 SDK, Windows (để chạy WinForms).

### C. Hướng dẫn sử dụng

```cmd
dotnet run --project src\EmailSender.WinForms
```

1. Nhập địa chỉ Gmail + App Password.
2. Nhập người nhận, tiêu đề, nội dung.
3. (Tuỳ chọn) Nhấn "Chọn tệp…" để đính kèm.
4. Nhấn "Gửi Email".

### D. Chạy kiểm thử

```cmd
dotnet test EmailSender.sln
```

### E. Cấu trúc bằng chứng

```
evidence/
├── dns/
│   ├── mx-lookup-output.txt      (kết quả thật — outlook.com ✅, còn lại pending)
│   └── lookup-mx.ps1             (script để chạy lại trên mạng không chặn)
├── smtp/
│   └── openssl-session-output.txt (kết quả thật — outlook.com ✅, Gmail bị chặn)
└── application/                   (chưa có — cần chụp màn hình thủ công)
```
