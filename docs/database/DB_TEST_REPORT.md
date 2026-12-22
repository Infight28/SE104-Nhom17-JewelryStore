# BÁO CÁO KIỂM THỬ DATABASE – NHÓM 17

## 1. Thông tin chung

- Đề tài: Quản lý cửa hàng kinh doanh vàng bạc đá quý.
- Người thực hiện: Dương Thùy Trâm.
- Database: JewelryStore_Dev.
- Hệ quản trị: SQL Server 2022.
- EF Core: 10.0.16.
- Ngày kiểm thử: 21/12/2026.

## 2. Kết quả kiểm tra cấu trúc

| Thành phần | Số lượng |
|---|---:|
| Bảng nghiệp vụ | 21 |
| Thuộc tính | 137 |
| Khóa chính | 21 |
| Khóa ngoại | 26 |
| CHECK | 87 |
| DEFAULT | 14 |

## 3. Kết quả kiểm thử

| Chỉ tiêu | Kết quả |
|---|---:|
| Tổng số test case | 184 |
| PASS | 184 |
| FAIL | 0 |
| Tỷ lệ thành công | 100% |
| Transaction còn mở | 0 |

## 4. Phương pháp kiểm thử

Kiểm tra khóa chính, khóa ngoại, UNIQUE, CHECK, DEFAULT, NOT NULL, cột tính toán và khả năng lưu dữ liệu hợp lệ.

Sử dụng transaction và rollback để tránh lưu dữ liệu kiểm thử vào Database.

## 5. Minh chứng

- Script kiểm thử: `scripts/database/TestDatabaseConstraints_Full184.sql`.
- Kết quả thực tế: ba file CSV trong thư mục `docs/database/database-evidence`.

## 6. Kết luận

Database đã được triển khai thành công trên SQL Server. Toàn bộ 184 trường hợp kiểm thử đều đạt yêu cầu.

Cấu trúc Database sẵn sàng để tích hợp với Backend. Các quy tắc nghiệp vụ liên bảng, phân quyền và giao dịch mua bán cần tiếp tục kiểm thử khi tích hợp hệ thống.