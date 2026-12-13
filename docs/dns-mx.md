# DNS MX Lookup — Hướng dẫn & Kết quả

## 1. Bản ghi MX là gì?

**MX (Mail Exchanger)** là loại bản ghi DNS chỉ định máy chủ mail nào chịu trách nhiệm
nhận email cho một tên miền. Khi một máy chủ SMTP muốn gửi thư đến `someone@gmail.com`,
nó sẽ:

1. Truy vấn DNS để lấy bản ghi MX của `gmail.com`.
2. Nhận về danh sách các mail exchanger (ví dụ: `gmail-smtp-in.l.google.com`).
3. Kết nối tới máy chủ đó trên cổng 25 (SMTP) để chuyển thư.

Không có bản ghi MX, các máy chủ khác sẽ không biết gửi thư đến đâu cho tên miền đó.

## 2. Giá trị Preference (ưu tiên)

Mỗi bản ghi MX có một số **preference** (còn gọi là priority):

- **Số nhỏ hơn = ưu tiên cao hơn.** Máy chủ gửi luôn thử máy chủ có preference nhỏ nhất trước.
- Nếu máy chủ ưu tiên cao không phản hồi, máy chủ gửi chuyển sang máy chủ có preference lớn hơn tiếp theo (cơ chế dự phòng / failover).
- Nhiều tên miền dùng nhiều bản ghi MX với cùng preference để cân bằng tải (load balancing).

Ví dụ thực tế (outlook.com — đã xác minh trong môi trường này):

```
outlook.com   MX preference = 5,   mail exchanger = outlook-com.olc.protection.outlook.com
```

## 3. Lệnh truy vấn

### Windows (cmd / PowerShell)

```cmd
nslookup -type=MX gmail.com
nslookup -type=MX uit.edu.vn
nslookup -type=MX outlook.com
```

PowerShell (hiển thị chi tiết hơn):

```powershell
Resolve-DnsName -Name gmail.com  -Type MX
Resolve-DnsName -Name uit.edu.vn -Type MX
Resolve-DnsName -Name outlook.com -Type MX
```

Chỉ định máy chủ DNS công cộng (nếu DNS nội bộ chặn):

```cmd
nslookup -type=MX gmail.com 8.8.8.8
nslookup -type=MX gmail.com 1.1.1.1
```

### Linux / macOS

```bash
dig MX gmail.com +short
dig MX uit.edu.vn +short
dig MX outlook.com +short
```

## 4. Kết quả thực tế trong môi trường phát triển

> **Ngày kiểm tra:** 2026-12-14 · **Môi trường:** Windows, mạng doanh nghiệp (proxy Bosch, DNS 10.53.53.53)

| Tên miền | Kết quả | Ghi chú |
|---|---|---|
| `gmail.com` | ❌ **KHÔNG XÁC MINH** | DNS nội bộ trả về NXDOMAIN / refused. Đã thử 8.8.8.8, 1.1.1.1 (timeout — UDP/53 bị chặn ra ngoài) và DNS-over-HTTPS (504 Gateway Timeout). |
| `uit.edu.vn` | ❌ **KHÔNG XÁC MINH** | DNS nội bộ trả về "DNS operation refused". Các phương án thay thế tương tự gmail.com đều thất bại. |
| `outlook.com` | ✅ **ĐÃ XÁC MINH** | `MX preference = 5, mail exchanger = outlook-com.olc.protection.outlook.com` |

Bằng chứng thô: [`evidence/dns/mx-lookup-output.txt`](../evidence/dns/mx-lookup-output.txt)

**Kiểm chứng đối chứng (control test):** truy vấn `google.com` type A cũng bị
"DNS operation refused" — xác nhận đây là hạn chế của mạng doanh nghiệp, không phải
lỗi của lệnh truy vấn.

## 5. Cách hoàn thành phần còn lại

Chạy script tự động (cần mạng có DNS không bị chặn — ví dụ mạng nhà hoặc mạng trường):

```powershell
cd evidence\dns
.\lookup-mx.ps1
```

Script sẽ truy vấn MX cho cả 3 tên miền bằng cả `nslookup` lẫn `Resolve-DnsName`.
Sao chép kết quả vào `evidence/dns/mx-lookup-output.txt` và chụp màn hình để nộp bài.

Kết quả tham khảo (đã được kiểm chứng rộng rãi, dùng để đối chiếu — **không** phải
kết quả đo được trong môi trường này):

```
gmail.com    MX preference = 5,  mail exchanger = gmail-smtp-in.l.google.com
gmail.com    MX preference = 10, mail exchanger = alt1.gmail-smtp-in.l.google.com
gmail.com    MX preference = 20, mail exchanger = alt2.gmail-smtp-in.l.google.com
gmail.com    MX preference = 30, mail exchanger = alt3.gmail-smtp-in.l.google.com
gmail.com    MX preference = 40, mail exchanger = alt4.gmail-smtp-in.l.google.com
```

> ⚠️ Các dòng trên chỉ mang tính minh họa để đối chiếu. Bài nộp yêu cầu kết quả
> truy vấn **thực tế** từ máy của sinh viên.
