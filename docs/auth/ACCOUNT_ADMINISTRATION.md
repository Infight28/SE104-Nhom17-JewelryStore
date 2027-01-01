# Quản lý tài khoản nhân viên

## Phạm vi

- Dùng bảng NGUOIDUNG và PasswordHasher hiện có; quyền riêng của từng nhân viên lưu ở bảng QUYENNGUOIDUNG (migration `AddEmployeeRights`).
- Quản lý vào Danh sách nhân viên để thêm tài khoản bán hàng/kho, sửa họ tên và tên đăng nhập, đổi vai trò giữa hai vai trò nhân viên, đặt lại mật khẩu, ngừng sử dụng hoặc kích hoạt lại.
- Mã nhân viên cố định sau khi tạo, mã và tên đăng nhập không trùng kể cả tài khoản đã nghỉ việc. Tài khoản mới hoạt động ngay, quyền chuyển ngược trạng thái dịch vụ mặc định false. Quản lý cấp hoặc thu hồi quyền này bằng ô "Chuyển ngược tình trạng dịch vụ" trong khung Quyền của nhân viên, chỉ khi nhân viên bán hàng có quyền lập phiếu dịch vụ (QĐ11); thay đổi có hiệu lực ngay, không làm mất phiên đăng nhập của nhân viên.
- Khung Quyền của nhân viên nằm bên phải form thêm/sửa. Đổi vai trò thì các ô về mặc định, sau đó tích thêm hoặc bỏ bớt. Danh sách quyền và quyền không cấp được: [ROLE_MATRIX](../requirements/ROLE_MATRIX.md).
- Không xóa vật lý tài khoản, kể cả tài khoản chưa phát sinh chứng từ; giữ ID và lịch sử. Dùng trạng thái `Đã nghỉ việc` để ngừng sử dụng. Không tạo thêm hoặc thay đổi tài khoản quản lý qua màn hình nhân viên để tránh mất quyền quản trị. Quản lý vẫn đổi mật khẩu của mình qua chức năng hiện có.
- Ngừng tài khoản sẽ thay hash mật khẩu bằng hash của chuỗi ngẫu nhiên không được công bố. Kích hoạt lại hoặc đổi vai trò của tài khoản hoạt động phải đặt mật khẩu mới. Đặt lại mật khẩu cũng thu hồi cookie cũ; không có mật khẩu trong HTML, danh sách hoặc Git. Không bắt buộc đổi mật khẩu lần đầu (nhân viên nên tự đổi sau khi nhận tài khoản).
- Controller yêu cầu vai trò QuanLy, POST phải có antiforgery token. `AccountAdminService` kiểm tra lại trạng thái/vai trò/phiên mật khẩu của người quản lý trong transaction Serializable. Form sửa dùng dấu phiên bản của dữ liệu để phát hiện ghi đè từ form cũ. Mã/tên trùng hoặc xung đột SQL được từ chối, không ghi dở dang.

## Phân lớp xử lý

`AccountAdminController` nhận form, kiểm tra dữ liệu nhập, lấy danh tính từ cookie, gọi `IAccountAdminService` và trả View/redirect. Controller không truy cập `ApplicationDbContext`, mở transaction hoặc băm mật khẩu. DTO trong `Models/DTOs/Auth` truyền dữ liệu giữa controller và service; service không phụ thuộc ViewModel hay ModelState của MVC.

`AccountAdminService` xử lý đọc/tạo/sửa tài khoản, kiểm tra quản lý còn quyền tại thời điểm ghi, trùng mã/tên, phiên bản form và các điều kiện đổi vai trò/kích hoạt lại. `EmployeeAccountRules` dùng chung để kiểm tra đầu vào ở cả MVC và service. Dữ liệu actor được lấy từ principal đã xác thực, không bind từ form. Mật khẩu không nằm trong read model của màn hình sửa.

## Sử dụng trên web

1. Đăng nhập `ql_demo` trên DEV hiện có. Mở Danh sách nhân viên → Thêm nhân viên.
2. Nhập mã, họ tên, tên đăng nhập, vai trò và mật khẩu có xác nhận. Dùng mật khẩu mạnh riêng cho từng người; gửi thông tin đăng nhập qua kênh riêng.
3. Dùng Sửa / phân quyền trên dòng nhân viên. Để trống mật khẩu nếu chỉ sửa họ tên/tên đăng nhập hoặc quyền; khi chọn Đã nghỉ việc phải để trống mật khẩu. Để kích hoạt lại chọn Đang làm việc và nhập mật khẩu mới. Khi đổi vai trò tài khoản đang làm việc cũng phải nhập mật khẩu mới.
4. Mã NV không thay đổi; thông tin hiển thị lấy từ Database. Nhân viên không thấy mục quản lý tài khoản, không được mở hoặc POST trực tiếp các URL quản lý tài khoản.

## Khởi tạo quản lý đầu tiên khi triển khai môi trường mới

Tạo database bằng migrations chính thức của nhóm trước. Nạp danh mục mẫu theo hướng dẫn, kiểm tra `ConnectionStrings:DefaultConnection` đang trỏ đúng database mới. Không dùng tài khoản demo trên môi trường chung; không bật Development cho web public. Chỉ người triển khai có quyền chạy lệnh trên máy/hosting quản trị.

Trên Windows, tại thư mục gốc repo, build Release rồi chạy:

```powershell
dotnet build .\src\JewelryStore.Web\JewelryStore.Web.csproj -c Release
.\scripts\CreateInitialManager.ps1 -Environment Production
```

Chỉ định `-Environment Development` cho database local khi cần. Script hỏi xác nhận target, mã, tên và mật khẩu; các biến môi trường được khôi phục khi kết thúc. Ngoài Windows có thể chạy assembly đã publish với tham số `--bootstrap-manager` và cung cấp các biến môi trường `JEWELRY_BOOTSTRAP_MANAGER_ID`, `JEWELRY_BOOTSTRAP_MANAGER_NAME`, `JEWELRY_BOOTSTRAP_MANAGER_USERNAME`, `JEWELRY_BOOTSTRAP_MANAGER_PASSWORD` qua cơ chế secret của hosting. Chạy một lần bằng tiến trình riêng, không thêm tham số vào lệnh startup thông thường. Xóa bí mật khởi tạo khỏi môi trường sau khi dùng.

Lệnh không chạy migration, không khởi động web, không ghi đè người dùng. Nếu đã có quản lý hoạt động thì không tạo thêm; nếu chỉ còn quản lý nghỉ việc thì báo lỗi, không tự phục hồi. Trên máy đã có ql_demo, không cần chạy lệnh này. Khi đưa web lên HTTPS, cấu hình connection string, khóa Data Protection và bí mật riêng; không commit mật khẩu hay connection string thật.

## Kiểm thử cần chạy

Bộ test bổ sung dùng AuthWebFactory, cookie thật, token chống CSRF và SQL Server test riêng. Các ca kiểm tra tạo tài khoản, trùng mã/tên, nhập vai trò trái phép, chặn nhân viên, chống CSRF, bảo vệ quản lý, sửa tên, đổi vai trò, đặt lại mật khẩu, ngừng/kích hoạt lại giữ chứng từ, stale form, khởi tạo quản lý đầu tiên và chạy lại không ghi đè. Không dùng JewelryStore_Dev làm database kiểm thử tự động.

Sau khi tách service, chạy lại `EmployeeAccountManagementTests` và `AccountAdminServiceTests`. Bộ thứ hai gọi trực tiếp service để kiểm tra danh tính quản lý, phiên mật khẩu cũ, dữ liệu nhập không hợp lệ và việc giữ nguyên `CoQuyenChuyenNguoc` khi chỉ đổi vai trò. Việc cấp/thu hồi quyền qua form được kiểm tra ở bộ thứ nhất. Chạy thêm `AuthenticationEdgeRegressionTests` cho phản hồi 429 UTF-8 và mật khẩu toàn khoảng trắng; `node --test scripts/check_account_client_regressions.mjs` kiểm tra các listener form phía client. Kết quả C#/SQL chỉ được ghi PASS sau khi chạy trên máy có .NET 10 và SQL Server test, không tính ca bị SKIP là đạt.
