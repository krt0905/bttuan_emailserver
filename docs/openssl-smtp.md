# Giao tiếp SMTP bằng OpenSSL — Quy trình & Bằng chứng

## 1. Mục tiêu

Thiết lập một phiên SMTP hoàn chỉnh tới `smtp.gmail.com:587` bằng OpenSSL,
thể hiện đầy đủ: EHLO → STARTTLS → AUTH → MAIL FROM → RCPT TO → DATA → **250**.

## 2. Cấu hình Gmail SMTP

| Tham số | Giá trị |
|---|---|
| Host | `smtp.gmail.com` |
| Port | `587` |
| Bảo mật | STARTTLS (nâng cấp kết nối plaintext lên TLS) |
| Xác thực | Gmail **App Password** (16 ký tự) — KHÔNG dùng mật khẩu Google thường |

> **Bảo mật:** Base64 chỉ là **mã hóa hoá (encoding)**, không phải mã hoá (encryption).
> Chuỗi Base64 dùng cho AUTH PLAIN có thể giải mã ngược dễ dàng — luôn coi nó là
> thông tin nhạy cảm và **không bao giờ** đưa vào log, screenshot hay commit.

## 3. Tạo App Password

1. Truy cập https://myaccount.google.com/security
2. Bật **2-Step Verification** (bắt buộc).
3. Truy cập https://myaccount.google.com/apppasswords
4. Tạo App Password mới → Google hiển thị 16 ký tự (ví dụ `abcd efgh ijkl mnop`).
5. Dùng đúng 16 ký tự này (bỏ khoảng trắng) khi được hỏi mật khẩu.

## 4. Quy trình OpenSSL từng bước

### Bước 1 — Kết nối và đàm phán STARTTLS

```cmd
openssl s_client -starttls smtp -connect smtp.gmail.com:587 -crlf
```

> **Quan trọng:** tùy chọn `-starttls smtp` tự động thực hiện toàn bộ quá trình
> đàm phán STARTTLS trong lúc thiết lập kết nối:
> 1. Kết nối TCP tới cổng 587.
> 2. Nhận banner chào `220 ... ESMTP`.
> 3. Gửi `EHLO` và nhận danh sách capability (bao gồm `STARTTLS`).
> 4. Gửi `STARTTLS`, nhận `220 2.0.0 Ready to start TLS`.
> 5. Bắt tay TLS, thiết lập kênh mã hoá.
> 6. Gửi `EHLO` lần thứ hai **bên trong** kênh TLS để lấy capability mới.
>
> **KHÔNG** cần (và **không được**) gõ lệnh `STARTTLS` thủ công sau khi TLS đã
> được thiết lập — điều đó là sai về mặt giao thức.

Sau khi kết nối thành công, OpenSSL hiển thị thông tin chứng chỉ và trả về
dấu nhắc nhập lệnh. Gõ `EHLO yourname@gmail.com` để xem capability sau TLS.

### Bước 2 — Xác thực (AUTH)

Trong phiên OpenSSL đang mở, gửi chuỗi AUTH PLAIN. Chuỗi Base64 có dạng
`\0email\0apppassword` (NUL separator). Tạo chuỗi (PowerShell, **không** lưu ra file):

```powershell
$pair = "`0yourname@gmail.com`0YOUR_APP_PASSWORD"
[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($pair))
```

Sau đó trong phiên OpenSSL:

```
AUTH PLAIN <chuỗi_base64_vừa_tạo>
```

Phản hồi mong đợi: `235 2.7.0 Accepted`

> ⚠️ **Không bao giờ** chụp màn hình hoặc lưu chuỗi Base64 này. Nếu đã vô tình
> tạo ra, hãy thu hồi App Password ngay tại https://myaccount.google.com/apppasswords

### Bước 3 — Đặt người gửi, người nhận, nội dung

```
MAIL FROM:<yourname@gmail.com>
→ 250 2.1.0 OK

RCPT TO:<recipient@example.com>
→ 250 2.1.5 OK

DATA
→ 354  Go ahead

Subject: Báo cáo bài tập truyền thông Email Server
From: yourname@gmail.com
To: recipient@example.com
Content-Type: text/plain; charset=UTF-8

Xin chào,

Đây là email kiểm thử chức năng gửi thư có dấu tiếng Việt.

Trân trọng.
.
→ 250 2.0.0 OK — máy chủ đã chấp nhận thư
```

Dòng `.` (dấu chấm một mình) kết thúc phần DATA. Phản hồi **250** cuối cùng
nghĩa là máy chủ **đã chấp nhận thư để xử lý** — không nhất thiết chứng minh
thư đã vào hộp thư người nhận (có thể bị lọc spam).

Gõ `QUIT` để đóng kết nối sạch sẽ.

### Bước 4 — Lưu bằng chứng an toàn

```cmd
openssl s_client -starttls smtp -connect smtp.gmail.com:587 -crlf -brief > evidence\smtp\session.txt 2>&1
```

Trước khi commit, kiểm tra và **xóa** mọi dòng chứa:
- Chuỗi Base64 dài ≥ 16 ký tự
- `AUTH PLAIN`, `AUTH LOGIN`
- App Password (16 ký tự)
- Địa chỉ email cá nhân (nếu muốn ẩn danh)

## 5. Giải thích các lệnh SMTP

| Lệnh | Ý nghĩa | Phản hồi thành công |
|---|---|---|
| `EHLO` | Chào máy chủ, xin danh sách capability | `250` |
| `STARTTLS` | Yêu cầu nâng cấp lên TLS | `220` |
| `AUTH PLAIN` | Xác thực người dùng | `235` |
| `MAIL FROM:` | Địa chỉ người gửi (envelope sender) | `250` |
| `RCPT TO:` | Địa chỉ người nhận | `250` |
| `DATA` | Bắt đầu phần nội dung thư | `354` |
| `.` | Kết thúc DATA | `250` |
| `QUIT` | Đóng phiên | `221` |

## 6. Xử lý sự cố

| Hiện tượng | Nguyên nhân | Cách xử lý |
|---|---|---|
| `Name or service not known` | DNS không phân giải được `smtp.gmail.com` | Thử mạng khác; kiểm tra `nslookup smtp.gmail.com` |
| `connect:errno=111/88` | TCP/587 bị firewall chặn | Thử mạng khác (mạng nhà/trường) |
| `535 5.7.8 Username and Password not accepted` | Sai App Password, hoặc dùng mật khẩu Google thường | Tạo lại App Password; chắc chắn bật 2FA |
| `530 5.7.0 Must issue a STARTTLS command first` | Gửi AUTH trước khi TLS được thiết lập | Dùng `-starttls smtp`, không gõ STARTTLS thủ công sau TLS |
| `421 ... Try again later` | Gmail rate-limit | Chờ vài phút rồi thử lại |
| Chứng chỉ `Verification: FAILED` | Proxy doanh nghiệp chặn TLS | Kiểm tra proxy; không tắt xác thực chứng chỉ |

## 7. Kết quả thực tế trong môi trường phát triển

> **Ngày kiểm tra:** 2026-12-14 · **Môi trường:** Windows, mạng doanh nghiệp (proxy Bosch)

| Mục tiêu | Kết quả |
|---|---|
| `smtp.gmail.com:587` | ❌ **BỊ CHẶN** — DNS không phân giải được, TCP/587 tới Gmail bị chặn (`TcpTestSucceeded : False`) |
| `outlook.com:587` (kiểm chứng đối chứng) | ✅ **THÀNH CÔNG** — STARTTLS hoạt động đầy đủ, TLS 1.3, `Verification: OK`, phản hồi `250 SMTPUTF8` |

Bằng chứng thô: [`evidence/smtp/openssl-session-output.txt`](../evidence/smtp/openssl-session-output.txt)

Kiểm chứng đối chứng với outlook.com chứng minh **quy trình STARTTLS bằng OpenSSL
hoạt động đúng** trong môi trường này; chỉ có đích đến Gmail là bị mạng chặn.
Phiên Gmail đầy đủ (AUTH → MAIL FROM → RCPT TO → DATA → 250) cần được thực hiện
trên mạng không bị chặn và **được đánh dấu là CHƯA XÁC MINH** trong báo cáo.
