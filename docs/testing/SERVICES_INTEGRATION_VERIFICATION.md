# Kết quả kiểm tra Backend dịch vụ

**Ngày:** 22/12/2026. **Cơ sở tích hợp:** `develop` tại `20696dc04a9a6c20aafe6ba4d0f16efd5c947cad` (sau PR #2). Phần Đức Bảo được đối chiếu từ `905ec4f562c146e766589dad46dce342baee3da5`, báo cáo V6 và `DB_CONTRACT` hiện hành.

## Kết quả đã chạy

| Kiểm tra | Kết quả |
|---|---|
| Build bản develop trước sửa | Thành công, 0 lỗi |
| Bộ test cũ trên SQL Server | 40/40 đạt, 0 lỗi, 0 bỏ qua |
| Build sau tích hợp | Thành công, 0 lỗi; 8 cảnh báo xUnit2031 đã có ở test mua/bán cũ |
| Toàn bộ test sau tích hợp | **82/82 đạt, 0 lỗi, 0 bỏ qua** |
| Kiểm tra tài nguyên và cú pháp JavaScript | Đạt |
| `git diff --check` | Đạt |
| Schema/migrations/Entities | Đối chiếu byte: giữ nguyên 28 file trong Data và 21 Entities |

Môi trường kiểm tra: .NET SDK 10.0.100, EF Core 10.0.16, SQL Server 2022 Developer **16.0.4205.1** chạy riêng trong môi trường thực thi. Bộ test sử dụng `ApplicationDbContext`, migrations thật và Database `JewelryStore_Test_<GUID>` do từng ca tạo/dọn; không dùng SQLite/InMemory thay SQL Server. Lượt tích hợp kết thúc lúc 16:26 ngày 22/12/2026 (giờ Việt Nam), thời gian test khoảng 37 giây.

## 42 test bổ sung

| Nhóm | Số test | Phạm vi chính |
|---|---:|---|
| Danh mục/quy định dịch vụ | 9 | Vai trò, tài khoản nghỉ việc, tiền/chuỗi, ngừng/xóa danh mục, tỷ lệ 0–1, nhật ký và cập nhật đồng thời |
| Phiếu dịch vụ | 12 | Lưu trực tiếp, chốt giá/tỷ lệ, làm tròn, đồ nhận giữ, trả trước 0, trùng mã, lịch sử giao/chuyển ngược, rollback và khoảng ngày |
| Thu tiền dịch vụ | 5 | Số dư thực thu, thu đồng thời/trùng yêu cầu, vai trò, dịch vụ ngừng, xử lý phiếu qua kỳ |
| Kiểm kê | 6 | Số lượng/đơn vị/lý do, quyền và ngày, kỳ chốt, xác nhận đồng thời, giữ nguyên tồn và lọc ngày |
| Kỳ kế toán | 6 | Chốt/khóa, cả hai nhóm doanh thu, tồn nối tiếp, rollback, chốt đồng thời và chốt cùng lúc bán |
| Doanh thu dịch vụ | 3 | Thực thu theo ngày/số lần thu, số liệu cố định và quyền xem |
| Báo cáo bán/dịch vụ kết hợp | 1 | Tách đúng ngày phát sinh của từng nhóm trước và sau chốt |
| **Tổng mới** | **42** | Cộng 40 test cũ = **82** |

Hai ca rollback cố ý tạo ràng buộc kiểm thử trong Database tạm để gây lỗi lưu phiếu thu/lịch sử; xác minh không còn đầu phiếu, chi tiết hoặc trạng thái bị ghi dở. Các ràng buộc thử nghiệm này không nằm trong migrations và không áp dụng lên Database DEV.

## Bằng chứng và giới hạn

Trong gói ZIP: `evidence/baseline-40.trx`, `evidence/services-integration.trx` và log build/test. File TRX xác nhận `total = executed = passed = 82`, `failed = notExecuted = 0`. Script `VERIFY_SERVICES_FIX.ps1` sẽ chạy lại trên máy nhận và chỉ báo đạt khi mọi test thực sự chạy.

Đây là xác minh Backend trong các trường hợp đã kiểm thử. Đăng nhập thật, nối Razor Views/API và nghiệm thu toàn bộ luồng trên trình duyệt vẫn là bước tiếp theo. Chưa áp dụng gói này lên máy người dùng, chưa tạo PR hoặc merge phần dịch vụ.
