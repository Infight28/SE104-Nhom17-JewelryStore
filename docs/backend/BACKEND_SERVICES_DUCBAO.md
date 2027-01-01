# Backend dịch vụ, kiểm kê và kỳ kế toán

Tích hợp phần Đức Bảo từ `feature/backend-services-ducbao` vào `develop` sau PR #2. Căn cứ: báo cáo V6 (QĐ3, QĐ6, QĐ10–15; mục 4.4) và [DB_CONTRACT](../database/DB_CONTRACT.md), gồm các quyết định tại mục 8. Dùng `ApplicationDbContext`, 21 bảng và hai migrations hiện có.

## Quy tắc áp dụng

- Ba vai trò theo [ROLE_MATRIX](../requirements/ROLE_MATRIX.md). Nhân viên bán hàng lập phiếu dịch vụ, thu tiền và giao dịch vụ; nhân viên kho lập kiểm kê; quản lý sửa danh mục/quy định, xác nhận kiểm kê và chốt/khóa kỳ. Backend kiểm tra tài khoản đang làm việc và vai trò thực tế trong `NGUOIDUNG`.
- Phiếu dịch vụ có hiệu lực khi lưu hợp lệ, không duyệt. Giá dịch vụ, chi phí riêng và tỷ lệ trả trước được chốt trên phiếu; tổng tiền bằng tổng các dòng đã làm tròn. Tỷ lệ lấy từ `THAMSO`, lưu dạng `0.50 = 50%`, không cố định trong code. Trả trước tối thiểu từng dòng làm tròn lên đến 0,01.
- Nhận giữ món đồ: số lượng 1 và đủ mô tả món đồ/tình trạng tiếp nhận. Không nhận giữ thì cả hai NULL. Các loại dịch vụ đã ngừng chỉ bị chặn khi lập phiếu mới; phiếu đã nhận vẫn tiếp tục xử lý.
- Tổng trả trước dương tạo đúng một phiếu thu cùng giao dịch; tổng bằng 0 hợp lệ không tạo phiếu thu 0 đồng. Thu thêm không sửa `TraTruoc` ban đầu, không vượt số dư và không ghi nhận lặp. BM10 dùng trả trước/còn lại ban đầu; số dư thực tế là tổng phiếu trừ tổng thực thu.
- Giao từng dòng quyết định trạng thái toàn phiếu. Chuyển ngược cần `CoQuyenChuyenNguoc = 1` và lý do; quản lý không tự có quyền này. Thay trạng thái và thêm lịch sử trong cùng giao dịch; đã giao không đồng nghĩa đã thu đủ.
- Thu tiền/giao trả cho phiếu cũ được ghi theo kỳ hiện tại đang mở, giữ nguyên giá, trả trước và số liệu tài chính kỳ cũ. Không nhận ngày thao tác hồi tố. Đây là sự kiện mới, không mở lại chứng từ tài chính đã chốt.
- Kiểm kê lưu tồn hệ thống tại thời điểm lập, tồn thực tế đúng đơn vị và lý do khi có chênh lệch. Phiếu mới phải có đủ sản phẩm còn tồn; người lập sửa được khi phiếu còn chờ và kỳ còn mở, giữ nguyên ngày và tồn hệ thống đã ghi. Quản lý khác người kiểm kê xác nhận hoặc từ chối (kèm lý do) đúng một lần. Lập/sửa/xác nhận/từ chối không cập nhật tồn kho.
- Chốt kỳ lưu tồn kho và doanh thu bán/dịch vụ cùng giao dịch. Dịch vụ tính theo ngày và số lần thực thu. Báo cáo kỳ đã chốt/khóa đọc số liệu đã lưu. Không chốt kỳ tương lai, không chốt lùi trước kỳ đã chốt sau đó, không bỏ qua tháng trước còn giao dịch chưa chốt, không chốt khi còn phiếu kiểm kê chờ xác nhận hoặc phiếu mua chờ duyệt; kỳ đã chốt chỉ chuyển sang đã khóa. Chưa có nghiệp vụ mở lại kỳ trong hợp đồng V6.
- Thay đơn giá dịch vụ/tỷ lệ trả trước ghi nhật ký giá trị cũ/mới; không sửa phiếu lịch sử. Không đổi schema, nhập tồn thủ công hoặc thêm bảng nghiệp vụ riêng.

## API để Frontend nối vào

Mọi route dưới `/api/v1`. Phản hồi thống nhất `{ succeeded, message, data }`; lỗi dữ liệu 400, chưa đăng nhập 401, không đủ quyền 403, không tìm thấy 404, trùng/xung đột 409. Khi lỗi có thêm `errors` (danh sách chuỗi); nội dung gửi lên thiếu trường hoặc sai kiểu thì `errors` chỉ ra trường bị lỗi (chi tiết kỹ thuật bằng tiếng Anh).

| Phần | Route và thao tác |
|---|---|
| Danh mục dịch vụ | `GET/POST service-types`; `GET/PUT/DELETE service-types/{code}` |
| Tỷ lệ trả trước | `GET/PUT service-settings` (`minimumPrepaymentRatio` từ 0 đến 1) |
| Phiếu dịch vụ | `GET/POST service-orders`; `GET service-orders/{id}` |
| Mã phiếu | `GET service-orders/new-code`; `GET service-payments/new-code` |
| Giao/chuyển ngược | `POST service-orders/{id}/lines/{lineId}/deliver` hoặc `/revert` |
| Thu tiền | `GET/POST service-orders/{id}/payments` |
| Kiểm kê | `GET/POST stocktakes`; `GET stocktakes/new-code`; `GET stocktakes/{id}`; `PUT stocktakes/{id}`; `POST stocktakes/{id}/confirm`; `POST stocktakes/{id}/reject` |
| Kỳ kế toán | `GET accounting-periods/{year}/{month}`; `POST .../status` với `targetStatus` = `Đã chốt` hoặc `Đã khóa` |
| Doanh thu dịch vụ | `GET reports/service-revenue?yearMonth=2026-12` (bỏ tháng để dùng tháng hiện tại) |

Bắt buộc gửi đủ, thiếu trả 400: `basicPrice` (thêm/sửa dịch vụ), `isActive` (sửa dịch vụ), `minimumPrepaymentRatio`, `actualQuantity` của từng dòng kiểm kê.

Trên biểu mẫu web, số tiền dịch vụ gõ `100.000` được hiểu là một trăm nghìn. Tồn thực tế gõ `1.500` bị từ chối vì không rõ là 1500 hay 1,5. API JSON vẫn nhận số như cũ.

Lấy mã một lần khi mở biểu mẫu và giữ nguyên nếu gửi lại: `voucherCode`, `initialPaymentCode` khi có trả trước, `paymentCode` cho lần thu thêm. Tên/SDT/mã phiếu và khoảng ngày dùng trong `ServiceOrderFilterRequest`; `progressStatus` là `Chưa hoàn thành` hoặc `Hoàn thành`. Không gửi các trường duyệt/hủy, trạng thái đầu phiếu hoặc phân bổ tiền thu theo dòng từ DTO cũ.

`ServiceOrderDto.initialRemainingAmount` là số còn lại ban đầu; `totalRemaining` là số dư thực thu. Tiền thu liên kết cả phiếu, không tự chia cho từng dòng dịch vụ. DTO chi tiết và chữ ký Service nằm trong `Models/DTOs/Services` và `Services/Contracts`.

## Kiểm thử

<a id="kiem-thu"></a>

PowerShell tại thư mục repo (đổi `localhost` nếu máy dùng named instance):

```powershell
dotnet build .\tests\JewelryStore.Tests\JewelryStore.Tests.csproj -c Release
$env:TEST_SQLSERVER_CONNECTION = "Server=localhost;Database=master;Trusted_Connection=True;TrustServerCertificate=True"
dotnet test .\tests\JewelryStore.Tests\JewelryStore.Tests.csproj --no-build -c Release --logger "trx;LogFileName=backend.trx" --results-directory .\TestResults
Remove-Item Env:TEST_SQLSERVER_CONNECTION
```

Chỉ dùng SQL Server thử nghiệm. Harness yêu cầu đầu vào `Database=master`, tự tạo/xóa đúng Database `JewelryStore_Test_<GUID>`, không reset Database DEV. Kết quả đạt phải có `Failed: 0`, `Skipped: 0` và số đã chạy bằng tổng test. Bộ test bao gồm mua/bán cũ, dịch vụ, thu đồng thời, rollback, kiểm kê không đổi tồn, chốt kỳ cùng lúc phát sinh giao dịch và báo cáo theo thực thu. Xem [bằng chứng lượt kiểm tra](../testing/SERVICES_INTEGRATION_VERIFICATION.md).

## Phần tiếp theo

Nối Razor Views vào các Service/API này. Đăng nhập thật đã tích hợp theo [hướng dẫn Auth](../auth/AUTH_INTEGRATION.md); các `X-Dev-*` header đã được bỏ. Đăng nhập demo trong Prototype vẫn độc lập với phiên Backend. Không merge thẳng nhánh Đức Bảo cũ lên bản này vì nhánh đó còn DbContext/bộ bảng tạm và các thao tác duyệt phiếu dịch vụ.
