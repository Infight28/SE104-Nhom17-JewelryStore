# Đăng nhập và phân quyền theo Database chung

## Phạm vi bản tích hợp

- Dùng `ApplicationDbContext` và bảng `NGUOIDUNG` hiện có; không thêm bảng hoặc migration.
- Đăng nhập, đăng xuất, đổi mật khẩu; quản lý xem danh sách, tạo và sửa tài khoản nhân viên, đặt lại mật khẩu, ngừng sử dụng/kích hoạt lại. Xem [quản lý tài khoản](ACCOUNT_ADMINISTRATION.md).
- Ba vai trò: `QuanLy`, `NhanVienBanHang`, `NhanVienKho`. Giữ nguyên quyền nghiệp vụ trong các Service đã tích hợp.
- Giao diện Account và CSS kế thừa nhánh Gia Bảo tại commit `05362c76985ad6e6c4c9a3edf41a197cfbe24edd`. Khung Backend lấy từ `develop` tại `f1d6722effa2abcaca55d3c6a9ac20a9b099a847`.
- Trang chính chuyển tới `/Account/Index` sau đăng nhập. Các màn hình mua/bán/dịch vụ/kiểm kê của nhánh giao diện sẽ được nối tiếp theo. Không dùng `InMemoryPreviewStore` trong phiên đăng nhập thật.
- Prototype cũ được giữ ở `/Home/Prototype` chỉ trong Development và `preview/index.html`. Dữ liệu/login trong Prototype độc lập với Database thật.

## Cách chạy trên Windows

Database phải đã có migrations của nhóm và connection string riêng máy trong User Secrets/biến môi trường, như bước Database đã thực hiện.

Tại thư mục gốc repo:

```powershell
dotnet build .\tests\JewelryStore.Tests\JewelryStore.Tests.csproj -c Release
.\scripts\CreateAuthTestAccounts.ps1
dotnet run --project .\src\JewelryStore.Web\JewelryStore.Web.csproj --no-build -c Release
```

Script yêu cầu tự nhập mật khẩu cho ba tài khoản:

| Tên đăng nhập | Mã nhân viên | Vai trò |
|---|---|---|
| `ql_demo` | `QL_DEMO` | Quản lý |
| `ban_demo` | `BH_DEMO` | Nhân viên bán hàng |
| `kho_demo` | `KHO_DEMO` | Nhân viên kho |

Mật khẩu từ 6 đến 128 ký tự, giữ mức tối thiểu của giao diện hiện có. Script đưa mật khẩu qua biến môi trường tạm, không ghi mật khẩu vào Git hoặc dòng lệnh. Mở `http://localhost:5037` hoặc URL được in trong terminal.

Script chỉ thêm tài khoản chưa có, trong môi trường Development. Nếu cùng mã/tên/vai trò đã tồn tại, mật khẩu, tình trạng và quyền của tài khoản đó được giữ nguyên. Mã/tên bị trùng với tài khoản khác làm cả đợt tạo dừng lại. Script không cập nhật schema, không đặt lại mật khẩu và không xóa dữ liệu.

Nếu PowerShell chặn script, tại cửa sổ đang dùng chạy:

```powershell
Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass
```

Cấu hình này chỉ có hiệu lực trong cửa sổ đó. Không cần chạy bằng Administrator.

## Những gì thành viên cần giữ đồng bộ

- Đăng nhập đọc `NGUOIDUNG`; mật khẩu được băm/kiểm tra bằng `PasswordHasher<NguoiDung>` của ASP.NET Core. Mật khẩu dạng văn bản và placeholder của bộ test không phải thông tin đăng nhập hợp lệ.
- Cookie dùng scheme `SevenTeenCookie`. Claim chuẩn: `NameIdentifier = MaNV`, `Name = TenNV`, `Role = VaiTro`.
- Mỗi request có cookie đối chiếu lại trạng thái, vai trò và phiên bản mật khẩu với Database. Tài khoản nghỉ việc, đổi vai trò hoặc đổi mật khẩu phải đăng nhập lại; phiên vừa đổi mật khẩu được cấp cookie mới.
- `X-Dev-User-Id`/`X-Dev-Role` không còn cấp quyền, kể cả trong Development. Các Service vẫn kiểm tra người thao tác và quyền nghiệp vụ ở máy chủ.
- Quản lý duyệt **mọi phiếu mua** và xác nhận kiểm kê. Phiếu bán, phiếu dịch vụ không cần duyệt. `CoQuyenChuyenNguoc` giữ nguyên giá trị riêng trong Database; không tự bật cho quản lý.
- Mọi POST/PUT/DELETE qua cookie phải có antiforgery token. Form Razor dùng token ẩn; gọi API theo hướng dẫn bên dưới.
- Nhánh giao diện tiếp theo lấy bản `develop` có Auth này làm nền, tái sử dụng từng View của Gia Bảo và nối vào Service hiện có. Khi xử lý xung đột, giữ đăng ký `ApplicationDbContext`, Backend và Auth trong `Program.cs`.

## Kết nối giao diện với API

Sau đăng nhập cùng origin, trình duyệt gửi cookie cùng request. API trả `401` khi chưa đăng nhập và `403` khi sai quyền.

Lấy token mới sau mỗi lần đăng nhập, rồi gửi token trong header cho request làm thay đổi dữ liệu:

```javascript
const tokenResponse = await fetch('/Account/Antiforgery');
if (!tokenResponse.ok) throw new Error('Cần đăng nhập lại.');
const { token } = await tokenResponse.json();
const response = await fetch('/api/v1/purchases', {
  method: 'POST',
  headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': token },
  body: JSON.stringify(purchaseRequest)
});
```

`purchaseRequest` phải theo DTO của Backend mua hàng. Không đưa mã người dùng hoặc vai trò tự chọn vào request để thay cho đăng nhập. Token/API có thể thử ngay; màn hình nghiệp vụ chưa được nối trong bản Auth này.

## Kiểm thử

```powershell
$env:TEST_SQLSERVER_CONNECTION = 'Server=localhost;Database=master;Trusted_Connection=True;TrustServerCertificate=True'
dotnet test .\tests\JewelryStore.Tests\JewelryStore.Tests.csproj -c Release
```

Đổi `localhost` thành instance SQL Server thử nghiệm đang dùng nếu cần. Bộ test chỉ tạo/xóa Database `JewelryStore_Test_<GUID>` do chính lần chạy tạo; không dùng `JewelryStore_Dev` làm Database test. Test bị bỏ qua không được tính là đạt.

Các test HTTP thực hiện đăng nhập thật với cookie, token và SQL Server: ba vai trò, lỗi đăng nhập, đổi mật khẩu, thu hồi phiên khi tài khoản thay đổi, phân quyền URL/API, lập/duyệt phiếu mua và tồn kho. Test tạo tài khoản kiểm tra băm mật khẩu, chạy lại không ghi đè và rollback khi trùng tên.

Kiểm thử thủ công:

1. Đăng nhập lần lượt ba tài khoản; trang tài khoản hiển thị đúng tên, mã và vai trò.
2. Chỉ quản lý thấy danh sách tài khoản. Nhân viên mở trực tiếp `/Account/Users` phải bị từ chối.
3. Nhập sai mật khẩu, bỏ trống trường, xác nhận mật khẩu mới không khớp: có thông báo rõ và dữ liệu không bị sửa.
4. Đổi mật khẩu rồi đăng xuất; mật khẩu cũ không dùng được, mật khẩu mới đăng nhập được.
5. Đăng xuất rồi mở lại `/Account/Index`: quay về đăng nhập.

Giới hạn thử đăng nhập: tối đa 10 POST/phút cho mỗi địa chỉ IP trong tiến trình ứng dụng; vượt mức trả `429`, đợi một phút. Khi thử nhiều vai trò, dùng Đăng xuất hoặc cửa sổ riêng; các tab chung một trình duyệt dùng chung cookie.

## Tài liệu kỹ thuật

- [Cookie authentication và kiểm tra tài khoản thay đổi — Microsoft](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/cookie?view=aspnetcore-10.0).
- [PasswordHasher — Microsoft](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.identity.passwordhasher-1?view=aspnetcore-10.0).
- [Antiforgery — Microsoft](https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0).

Triển khai hosting là bước riêng: dùng HTTPS và cấu hình lưu khóa Data Protection phù hợp môi trường. Cookie Development hỗ trợ HTTP localhost; ngoài Development cookie chỉ gửi qua HTTPS.
