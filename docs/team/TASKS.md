# PHÂN CHIA CÔNG VIỆC VÀ THỨ TỰ — người quản lý tạo GitHub Issues từ bảng này

> **Đã có phương án phân công cụ thể trong [`PHAN_CONG_VA_TEST_2026-12-12.md`](PHAN_CONG_VA_TEST_2026-12-12.md).** Bảng dưới đây là ma trận module để người quản lý chuyển thành GitHub Issues và gán đúng người; chỉ owner được điều chỉnh khi nhóm thống nhất. Không cho hai người cùng sửa một file quan trọng mà không trao đổi.

| Issue / ưu tiên | Người phụ trách (owner gán) | Đầu ra phải giao | Phụ thuộc / tiêu chí hoàn thành |
|---|---|---|---|
| **T00 – Setup / CI / quản lý GitHub** | Owner | `main`, `develop`, collaborators, Issues, PR rules, CI xanh | Root README hiện, `dotnet build` trên 1 máy chạy |
| **T01 – Chốt phạm vi + ERD + contract** | DB + Backend + Owner | ERD, bảng/cột/PK/FK, Data Dictionary, trạng thái phiếu, quyết định nghiệp vụ | Review ghi nhận trên PR tài liệu, không viết DB theo phỏng đoán |
| **T02 – SQL Server + EF Core** | Database | Schema, DbContext, migrations, seed demo + README migration | `database update` chạy trên DB rỗng; PK/FK/check constraints |
| **T03 – Auth & phân quyền** | Backend / Owner | Đăng nhập, đăng xuất, vai trò/quyền ở server, tài khoản seed | Manager không tạo/sửa phiếu, staff/kho quyền đúng; thử URL trực tiếp phải bị chặn |
| **T04 – Danh mục + kho** | Backend A | CRUD sản phẩm/loại/ĐVT/NCC, tồn kho, quy định được sửa | Không xóa nếu có FK; ĐVT nguyên/thập phân; test trường bắt buộc |
| **T05 – Mua/bán hàng** | Backend A/B | Tạo, sửa/hủy hợp lệ, duyệt/từ chối; kiểm tra tồn | Transaction DB, không âm tồn, không sửa kỳ khóa, trạng thái và lịch sử rõ |
| **T06 – Dịch vụ & thu tiền** | Backend B | Phiếu dịch vụ, trạng thái, trả trước, thu bổ sung, lịch sử | Tổng thu không vượt phải thu; manager chỉ duyệt/điều chỉnh quyền thích hợp |
| **T07 – Kiểm kê, báo cáo** | Backend B / DB | Tồn theo mốc ngày, kiểm kê, khóa/chốt kỳ, báo cáo tháng | Tồn theo thời điểm; không tự sửa kho từ kiểm kê; chặn kỳ khóa |
| **T08 – Frontend Razor** | Frontend | Views theo module, validation, tra cứu, lịch sử, báo cáo | Dữ liệu từ controller/service, không còn localStorage ở module đã chuyển |
| **T09 – QA / Demo** | Cả nhóm / Owner dẫn dắt | Checklist có bằng chứng, dữ liệu demo 12/2026, tài liệu tiến độ thật | Test âm giá, số lượng, quyền, giao dịch/thu tiền/kho/báo cáo có thể tái hiện |

## Thứ tự khuyên làm theo sprint ngắn
- **Sprint 0:** T00 + T01 (bắt buộc chốt trước khi DB và Backend sửa schema).
- **Sprint 1:** T02 + T03 + chuẩn bị ViewModels; Frontend có thể làm layout/validation tĩnh.
- **Sprint 2:** T04 + T05 và kết nối Frontend danh mục/mua/bán.
- **Sprint 3:** T06 + T07 và kết nối Frontend dịch vụ/kiểm kê/báo cáo.
- **Sprint 4:** T09, sửa lỗi, chuẩn bị demo.

## Quy định phối hợp
1. Trước khi làm mỗi module: thống nhất dữ liệu đầu vào, đầu ra, thuộc tính bắt buộc, bảng và trạng thái; ghi vào Issue hoặc `docs/database/DB_CONTRACT.md`.
2. Backend viết Service + test trước; Frontend gắn ViewModel sau khi controller action thống nhất. Nếu đổi field → cập nhật docs + cảnh báo người phụ trách liên quan.
3. Không lấy CSS/JS Prototype làm nghiệp vụ chuẩn server. Sử dụng nó để tham khảo UI và cách người dùng thao tác.
4. Khi giao việc: ghi **tiêu chí hoàn thành**, không chỉ giao tên module.
5. Báo cáo tiến độ thật: UI mô phỏng ≠ Backend/Database hoàn thành; chưa có module chạy C# thì tính theo từng tiêu chí chứ không chấm 100%.
