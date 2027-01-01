# Đưa web lên MonsterASP.NET (miễn phí)

Gói miễn phí gồm 1 website, 1 database SQL Server 1 GB và địa chỉ dạng `ten-ban.runasp.net`. Tên nút trên trang quản lý có thể khác đôi chút so với hướng dẫn này; khi đó xem [trang trợ giúp của họ](https://help.monsterasp.net/).

**Không đưa chuỗi kết nối và mật khẩu vào Git, chat hoặc ảnh chụp màn hình.**

## 1. Tạo gói trên máy

Mở PowerShell tại thư mục gốc của repo:

```powershell
.\scripts\BuildHostingPackage.ps1
```

Kết quả nằm trong `deploy-output` (đã được Git bỏ qua):

| File | Dùng để |
|---|---|
| `web.zip` | Nội dung website |
| `01_tao_bang.sql` | Tạo bảng; chạy lại không mất dữ liệu |
| `02_du_lieu_mau.sql` | Danh mục mẫu (sản phẩm, nhà cung cấp, dịch vụ); không bắt buộc |

## 2. Tạo website và database

1. Đăng ký tại <https://www.monsterasp.net/>, tạo website miễn phí và chọn tên.
2. Tạo database, chọn loại **MSSQL** (không chọn MySQL hoặc PostgreSQL).
3. Trong phần database có hai chuỗi kết nối: **local** (cho website) và **remote** (cho máy của bạn, chỉ dùng được khi bật Remote access).

## 3. Tạo bảng

Mở công cụ web quản lý SQL hoặc chức năng import `.sql` trong phần database. Chạy `01_tao_bang.sql`, sau đó `02_du_lieu_mau.sql` nếu muốn có dữ liệu mẫu. Nếu công cụ báo lỗi ở chữ `GO`, hãy bật Remote access và chạy hai file bằng SQL Server Management Studio.

## 4. Tải web lên

1. Dừng website nếu đang chạy.
2. Trong File manager, mở thư mục gốc của website (thường là `wwwroot`), tải `web.zip` lên rồi giải nén tại đó. Có thể dùng FTP để tải nội dung `deploy-output\web`.
3. Kiểm tra `web.config` và `JewelryStore.Web.dll` nằm **ngay trong thư mục gốc**, không nằm trong một thư mục con. Bên trong đó có thêm một thư mục `wwwroot` nữa là đúng. Xóa `web.zip` trên hosting.

## 5. Cấu hình

Chọn runtime **.NET 10** nếu trang quản lý có mục này. Trong phần biến môi trường của website, thêm:

| Tên | Giá trị |
|---|---|
| `ConnectionStrings__DefaultConnection` | Chuỗi kết nối **local** của database |
| `ASPNETCORE_ENVIRONMENT` | `Production` |

Tên thứ nhất có **hai dấu gạch dưới** liền nhau. Bật HTTPS (Let's Encrypt) và chờ chứng chỉ có hiệu lực, vì ở chế độ Production chỉ đăng nhập được qua `https://`. Khởi động lại website.

Kiểm tra: mở `https://ten-ban.runasp.net/healthz`, phải thấy `"status":"ok"`. Trang này chỉ cho biết web đã chạy, chưa kiểm tra database.

## 6. Tạo tài khoản quản lý đầu tiên

Bật **Remote access** của database, nếu được thì chỉ cho phép địa chỉ IP của bạn. Mở một cửa sổ PowerShell mới tại thư mục gốc của repo, chạy lần lượt:

```powershell
$env:PATH = "$env:USERPROFILE\.dotnet;$env:PATH"
```

```powershell
$env:ConnectionStrings__DefaultConnection = Read-Host 'Dán chuỗi kết nối REMOTE'
```

```powershell
.\scripts\CreateInitialManager.ps1
```

Gõ `CREATE`, nhập mã nhân viên (ví dụ `QL001`), họ tên, tên đăng nhập và mật khẩu mới từ 12 ký tự. Xong thì **đóng cửa sổ PowerShell và tắt Remote access**.

Đăng nhập trên web bằng tài khoản quản lý, vào **Hệ thống → Danh sách nhân viên → Thêm nhân viên** để tạo tài khoản bán hàng và kho.

## Cập nhật phiên bản mới

Chạy lại bước 1, dừng website, giải nén `web.zip` đè lên, rồi khởi động lại. Chỉ chạy lại `01_tao_bang.sql` khi có migration mới. Nên sao lưu database trước.

## Khi gặp lỗi

| Hiện tượng | Kiểm tra |
|---|---|
| `500.30` / `500.31` | Runtime .NET 10; `web.config` đúng vị trí |
| `/healthz` chạy nhưng đăng nhập báo lỗi | Tên biến và chuỗi kết nối **local**; đã chạy `01_tao_bang.sql` |
| Đăng nhập báo "Trang đã cũ" hoặc không vào được | Đang mở bằng `http://`; chuyển sang `https://` |
| Chuyển hướng lặp vô hạn | HTTPS hoặc chứng chỉ chưa hoạt động |
| Thỉnh thoảng phải đăng nhập lại | Hosting vừa khởi động lại website |

Đây là link công khai: chỉ dùng dữ liệu giả, không nhập thông tin khách thật và không dùng lại mật khẩu ở nơi khác.
