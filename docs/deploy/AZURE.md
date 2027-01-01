# Đưa web lên Azure for Students

Kết quả: web tại `https://ten-ban.azurewebsites.net` (có thể kèm thêm mã và khu vực trong địa chỉ) và database Azure SQL. Tên nút trên Azure có thể thay đổi đôi chút.

**Không đưa chuỗi kết nối và mật khẩu vào Git, chat hoặc ảnh chụp màn hình.**

## 1. Đăng ký

Đăng ký [Azure for Students](https://azure.microsoft.com/free/students/) bằng email trường. Không chọn **Azure for Students Starter**: bản đó không dùng được [Azure SQL miễn phí](https://learn.microsoft.com/en-us/azure/azure-sql/database/free-offer-faq).

Tài khoản sinh viên thường chỉ được dùng một số khu vực. Trong [Azure Portal](https://portal.azure.com), tìm **Policy → Assignments → Allowed resource deployment regions → Parameters** để xem danh sách. Nên chọn khu vực gần Việt Nam nhất trong danh sách và dùng **cùng một khu vực** cho web và database.

## 2. Tạo database

1. Mở [Azure SQL hub](https://aka.ms/azuresqlhub), chọn **Start free** ở phần tạo database. Trang tạo phải hiện **Free offer applied!**; nếu không thấy thì dừng lại, vì database có thể bị trừ tiền vào credit.
2. Resource group: tạo mới, ví dụ `rg-jewelry`. Database name: `JewelryStore`.
3. Server: tạo mới, chọn khu vực được phép, **Use SQL authentication**, đặt tên đăng nhập và mật khẩu mạnh.
4. Khi hết hạn mức miễn phí: chọn **Auto-pause the database until next month**, không chọn phương án tính thêm tiền.
5. Networking: **Public endpoint**; bật **Allow Azure services and resources to access this server** (để web kết nối được) và **Add current client IP address** (để máy bạn tạo bảng).
6. Kiểm tra lại chi phí ước tính rồi tạo.

Mở database, vào **Connection strings → ADO.NET (SQL authentication)** và chép chuỗi kết nối. Thay `{your_password}` bằng mật khẩu ở bước 3, đổi `Connection Timeout=30` thành `Connection Timeout=60`.

## 3. Tạo gói, bảng và tài khoản quản lý

Mở PowerShell tại thư mục gốc của repo.

```powershell
powershell -ExecutionPolicy Bypass -File scripts\BuildHostingPackage.ps1
```

```powershell
powershell -ExecutionPolicy Bypass -File scripts\SetupHostingDatabase.ps1 -IncludeSampleData
```

Lệnh thứ hai hỏi chuỗi kết nối (nội dung được ẩn khi dán), cho xem tên server và database để xác nhận, rồi tạo bảng và danh mục mẫu. Bỏ `-IncludeSampleData` nếu không muốn dữ liệu mẫu. Sau đó gõ `CREATE` và nhập thông tin quản lý đầu tiên; dùng mật khẩu mới từ 12 ký tự.

## 4. Tạo web

**Create a resource → Web App**:

| Mục | Chọn |
|---|---|
| Resource group | `rg-jewelry` |
| Name | Tên muốn có trên địa chỉ web |
| Publish | Code |
| Runtime stack | .NET 10 (LTS) |
| Operating System | **Windows** (cách tải ZIP bên dưới không chạy trên Linux) |
| Region | Cùng khu vực với database |
| Pricing plan | **Free F1** |

Tạo xong, vào **Settings → Environment variables → App settings**, thêm rồi bấm **Apply**:

| Name | Value |
|---|---|
| `ConnectionStrings__DefaultConnection` | Chuỗi kết nối ở bước 2 (tên có **hai dấu gạch dưới** liền nhau) |
| `ASPNETCORE_ENVIRONMENT` | `Production` |

Trong **Settings → Configuration → General settings**, bật **HTTPS Only**.

## 5. Tải web lên

1. Trong Web App, mở **Development Tools → Advanced Tools → Go**.
2. Trên trang Kudu vừa mở, chọn **Tools → Zip Push Deploy**.
3. Kéo `deploy-output\web.zip` vào vùng danh sách file và chờ báo xong. Không cần giải nén.

Mở `https://dia-chi-web/healthz`, phải thấy `"status":"ok"`. Trang này chưa kiểm tra database; hãy đăng nhập bằng tài khoản quản lý để kiểm tra tiếp. Tài khoản bán hàng và kho tạo ngay trên web, trong danh sách nhân viên.

## Chép dữ liệu từ máy lên web

Việc này **thay thế** toàn bộ danh mục, phiếu, báo cáo và quy định đang có trên web bằng dữ liệu trong `JewelryStore_Dev`. Database trên máy chỉ được đọc.

1. Báo mọi người ngừng dùng web; đóng app đang chạy trên máy.
2. SQL server → **Networking**: thêm IP của máy (**Add your client IPv4 address**), bấm **Save**.
3. Chạy lệnh dưới, dán chuỗi kết nối, xem bảng so sánh số dòng rồi gõ `THAY THE`:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\CopyLocalDataToHosting.ps1
```

Muốn chép từ database khác trên máy thì thêm `-SourceConnection "Server=localhost;Database=TEN_DATABASE;Trusted_Connection=True;TrustServerCertificate=True"`. Thêm `-RemoveDemoAccounts` để xóa các tài khoản có mã kết thúc bằng `_DEMO` trên web.

Nếu có lỗi giữa chừng, dữ liệu trên web giữ nguyên. Tài khoản khác đang có trên web không đổi. Nhân viên chỉ có trên máy được thêm nhưng chưa có mật khẩu dùng được; quản lý phải vào Danh sách nhân viên, sửa tài khoản và đặt mật khẩu mới. Phiếu do quản lý trên máy duyệt được ghi cho quản lý đang hoạt động trên web.

## Khi demo

- Database tự ngủ khi không ai dùng. Lần truy cập đầu có thể báo lỗi; chờ khoảng một phút rồi tải lại. Nên mở web và đăng nhập trước giờ demo vài phút.
- Gói F1 có 60 phút CPU mỗi ngày; hết hạn mức thì web dừng tới ngày hôm sau.
- Theo dõi **Cost Management** để biết credit còn lại.

## Cập nhật phiên bản mới

Chạy lại `BuildHostingPackage.ps1`, rồi tải `web.zip` như bước 5. Nếu bản mới có migration mới, chạy `SetupHostingDatabase.ps1 -SkipManager` **trước** khi tải `web.zip`; việc này không xóa dữ liệu.

## Khi gặp lỗi

| Hiện tượng | Kiểm tra |
|---|---|
| `RequestDisallowedByAzure` | Khu vực không được phép; chọn khu vực khác trong Policy |
| Không kết nối được từ máy bạn | IP đã đổi; thêm lại IP trong Networking của SQL server |
| `/healthz` chạy nhưng đăng nhập báo lỗi | Database đang ngủ; tên biến; mật khẩu trong chuỗi; mục Allow Azure services |
| `500.30` / `500.31` | Runtime phải là .NET 10; xem **Log stream** |
| `403` báo site đã dừng | Hết hạn mức CPU trong ngày |

Đây là link công khai: chỉ dùng dữ liệu giả và không dùng lại mật khẩu ở nơi khác.
