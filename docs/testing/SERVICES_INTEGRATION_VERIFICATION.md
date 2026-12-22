# Kết quả kiểm tra Backend dịch vụ

**Ngày:** 22/12/2026. **Cơ sở tích hợp:** `develop` tại `20696dc04a9a6c20aafe6ba4d0f16efd5c947cad` (sau PR #2). Phần Đức Bảo được đối chiếu từ `905ec4f562c146e766589dad46dce342baee3da5`, báo cáo V6 và `DB_CONTRACT` hiện hành.

## Kết quả bản tích hợp ban đầu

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

Đây là xác minh Backend trong các trường hợp đã kiểm thử. Đăng nhập thật, nối Razor Views/API và nghiệm thu toàn bộ luồng trên trình duyệt vẫn là bước tiếp theo. Máy người dùng đã chạy bản tích hợp ban đầu đạt 82/82 và đã mở PR #3; phần dịch vụ chưa merge.


## Hotfix lỗi đồng thời phát hiện trên CI — 22/12/2026

Lần chạy [Backend SQL Server tests của PR #3](https://github.com/Infight28/SE104-Nhom17-JewelryStore/actions/runs/51031397388/job/157556070285) đạt 81/82. Ca bán hàng đồng thời với chốt kỳ gặp SQL deadlock 1205 được bọc trong `InvalidOperationException → DbUpdateException → SqlException`; cách bắt lỗi cũ không nhận ra đầy đủ chuỗi này.

Hotfix nhận diện lỗi xuyên các lớp bọc, trả kết quả Conflict khi giao dịch bị hủy và xử lý thống nhất ở bán hàng, chốt kỳ, bộ lọc API. Giữ nguyên mức cô lập giao dịch, khóa, schema, migrations và quy định nghiệp vụ. Test đồng thời gọi trực tiếp service, bỏ hàm phụ tự đổi lỗi thành Conflict trong test.

Bổ sung 13 test: 11 ca nhận diện lỗi/API (gồm các lỗi không được chuyển thành Conflict) và 2 ca kiểm tra rollback trên SQL Server. Hai ca rollback cố ý chèn lỗi tổng hợp có đúng chuỗi bọc sau khi SQL đã lưu nhưng trước commit; chúng kiểm tra hoàn tác giao dịch, không giả nhận là đã gây deadlock thật.

- Trước sửa: 5/11 ca bộ lọc và 2/2 ca rollback tái hiện thất bại đúng lỗi cần sửa.
- Sau sửa: build thành công; **95/95 test đạt, 0 lỗi, 0 bỏ qua** trên SQL Server 2022 Developer 16.0.4205.1; vẫn có 8 cảnh báo xUnit2031 cũ.
- Ca bán hàng/chốt kỳ đồng thời được chạy lại riêng **10 lần, 10/10 đạt**, giữ kiểm tra khớp tồn kho, doanh thu và kết quả giao dịch.
- Bằng chứng hotfix: `evidence/ci-deadlock-full.trx`, log build/test và các TRX kiểm tra hồi quy trước sửa.

Kết quả 95/95 là lượt chạy tại môi trường chuẩn bị hotfix. Người nhận cần chạy `VERIFY_CI_DEADLOCK_FIX.ps1`, push bản vá lên nhánh PR #3 và đợi GitHub Actions chạy lại trước khi merge vào `develop`.
