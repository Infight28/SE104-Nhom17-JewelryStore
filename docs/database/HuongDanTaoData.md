# HƯỚNG DẪN KHỞI TẠO DATABASE – NHÓM 17

**Đề tài:** Quản lý cửa hàng kinh doanh vàng bạc đá quý  
**Môi trường:** ASP.NET Core MVC (.NET 10), SQL Server 2022, EF Core 10.0.16  
**Cập nhật:** 21/12/2026  
**Phạm vi:** Database phát triển và kiểm thử trên máy từng thành viên, không phải hướng dẫn triển khai production.

## 1. Chuẩn bị

- Cài .NET SDK 10, SQL Server 2022 (Developer hoặc Express), SSMS và Git. Có thể dùng VS Code để mở project.
- SQL Server Database Engine phải đang chạy. Tài khoản kết nối cần quyền tạo database DEV hoặc quyền cập nhật schema trên database DEV đã được cấp.
- Mỗi thành viên dùng database riêng trên máy mình. Không chạy script demo hoặc kiểm thử trên database thật hoặc database đang dùng chung.
- Lấy source code có chứa Entities, `ApplicationDbContext`, các Configuration và đủ ba migration `InitialCreate`, `SeedInitialSettings`, `AddStocktakeRejection`. Sau khi PR được merge, sử dụng `develop`; trước khi merge, sử dụng branch tích hợp đã được nhóm thống nhất. Không tự tạo lại migration.

Nếu chưa có repository trên máy, clone một lần:

```powershell
git clone https://github.com/Infight28/SE104-Nhom17-JewelryStore.git
cd SE104-Nhom17-JewelryStore
```

Nếu đã clone, chỉ mở thư mục hiện có. Không clone lại hoặc chuyển branch khi đang có công việc chưa lưu/commit. Kiểm tra branch có chứa phần Database đã bàn giao trước khi tiếp tục.

## 2. Kiểm tra môi trường và restore công cụ

Mở Terminal PowerShell tại thư mục gốc repository (thư mục chứa `src`, `docs`, `scripts`):

```powershell
dotnet --version
dotnet tool restore
dotnet ef --version
dotnet restore .\src\JewelryStore.Web\JewelryStore.Web.csproj
```

Phiên bản đã dùng để tạo migration và kiểm thử: EF Core 10.0.16. Sử dụng local tool manifest đi kèm repository, không tự nâng phiên bản EF Core. Nếu `dotnet tool restore` báo thiếu manifest hoặc `dotnet ef` không chạy, kiểm tra branch và thông báo cho người phụ trách Database.

## 3. Xác định SQL Server của máy mình

Mở SSMS, kết nối tới Database Engine bằng Windows Authentication (nếu máy đã cấu hình theo cách này). Mở **New Query** và chạy:

```sql
SELECT
    SERVERPROPERTY('ServerName') AS ServerName,
    SERVERPROPERTY('InstanceName') AS InstanceName;
```

Dùng tên server/instance đã kết nối thành công ở SSMS cho bước tiếp theo. Ví dụ: `localhost` cho default instance hoặc `localhost\SQLEXPRESS` nếu dùng named instance SQLEXPRESS. Tên server khác nhau giữa các máy; không sao chép tên máy của người phụ trách Database.

## 4. Cấu hình Connection String bằng User Secrets

Dùng `ConnectionStrings:DefaultConnection`, đúng tên được sử dụng bởi `ApplicationDbContext` trong project.

Project đã được khởi tạo User Secrets khi phát triển Database. Chỉ chạy lệnh sau nếu `.csproj` chưa có `UserSecretsId` (không thay đổi ID hiện có):

```powershell
dotnet user-secrets init --project .\src\JewelryStore.Web\JewelryStore.Web.csproj
```

Trong PowerShell, thay `localhost` bằng tên SQL Server/instance thực tế của máy:

```powershell
$server = 'localhost'
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=$server;Database=JewelryStore_Dev;Trusted_Connection=True;TrustServerCertificate=True;" --project .\src\JewelryStore.Web\JewelryStore.Web.csproj
```

Ví dụ nếu sử dụng SQL Server Express: `$server = 'localhost\SQLEXPRESS'` rồi chạy lại lệnh set ở trên.

Chuỗi kết nối mẫu dành cho Windows Authentication trên máy phát triển. Nếu nhóm sử dụng SQL Server Authentication, cấu hình thông tin đăng nhập riêng trong User Secrets, không đưa mật khẩu vào Git. `TrustServerCertificate=True` chỉ là lựa chọn cho môi trường DEV. Không commit secrets, file dữ liệu cá nhân `.mdf`, `.ldf`, `.bak` hoặc dữ liệu khách hàng thật.

## 5. Tạo Database bằng migration đã có

Chạy lần lượt:

```powershell
dotnet build .\src\JewelryStore.Web\JewelryStore.Web.csproj

dotnet ef dbcontext info --project .\src\JewelryStore.Web --context ApplicationDbContext -- --environment Development
```

Kiểm tra Provider là SQL Server, Database name là `JewelryStore_Dev`, Data source là đúng server của máy. `dbcontext info` chỉ xác nhận cấu hình mô hình, không chứng minh đã kết nối được SQL Server.

Sau khi build thành công và xác nhận đúng database DEV, chạy:

```powershell
dotnet ef database update --project .\src\JewelryStore.Web --context ApplicationDbContext -- --environment Development
```

EF Core sẽ tạo database nếu chưa tồn tại và áp dụng các migration còn thiếu. Bản bàn giao hiện tại có:

- `20261221035304_InitialCreate`: tạo 21 bảng nghiệp vụ.
- `20261221040337_SeedInitialSettings`: khởi tạo `THAMSO` với `MaThamSo = 1`, `TiLeTraTruoc = 0.5000` nếu chưa có bản ghi.
- `20261229154700_AddStocktakeRejection`: thêm lý do và trạng thái từ chối cho phiếu kiểm kê, giữ nguyên dữ liệu cũ.

Không chạy `migrations add InitialCreate` lần nữa, không chạy SQL Preview để tạo bảng thủ công, không xóa database đang có dữ liệu khi gặp lỗi. Nếu máy đã có database cùng tên nhưng schema khác, trao đổi với người phụ trách Database trước khi cập nhật.

## 6. Kiểm tra bằng SSMS

Kết nối đúng server, nhấn phải **Databases → Refresh**, mở `JewelryStore_Dev → Tables`. Có 21 bảng nghiệp vụ và bảng `__EFMigrationsHistory` của EF Core.

Mở New Query tại database DEV và chạy:

```sql
USE [JewelryStore_Dev];
GO
SELECT
    (SELECT COUNT(*) FROM sys.tables
     WHERE name <> '__EFMigrationsHistory') AS SoBang,
    (SELECT COUNT(*) FROM sys.columns c
     JOIN sys.tables t ON t.object_id = c.object_id
     WHERE t.name <> '__EFMigrationsHistory') AS SoCot,
    (SELECT COUNT(*) FROM sys.key_constraints
     WHERE type = 'PK'
     AND OBJECT_NAME(parent_object_id) <> '__EFMigrationsHistory') AS SoKhoaChinh,
    (SELECT COUNT(*) FROM sys.foreign_keys) AS SoKhoaNgoai,
    (SELECT COUNT(*) FROM sys.check_constraints) AS SoCheck,
    (SELECT COUNT(*) FROM sys.default_constraints) AS SoDefault;

SELECT * FROM dbo.__EFMigrationsHistory;
SELECT MaThamSo, TiLeTraTruoc FROM dbo.THAMSO;
```

Kết quả mong đợi đối với phiên bản schema hiện tại:

| SoBang | SoCot | SoKhoaChinh | SoKhoaNgoai | SoCheck | SoDefault |
|---:|---:|---:|---:|---:|---:|
| 21 | 137 | 21 | 26 | 87 | 14 |

Lịch sử có hai migration ở mục 5. Database mới có một dòng `THAMSO` với tỷ lệ 0.5000 (50%). Database đã sử dụng có thể có tỷ lệ khác nếu quản lý đã thay đổi hợp lệ; migration không được ghi đè tỷ lệ đó.

## 7. Tạo dữ liệu mẫu phục vụ phát triển

Dữ liệu danh mục demo không nằm trong migration chính thức.

1. Trong SSMS, chọn đúng `JewelryStore_Dev` tại máy phát triển.
2. Nhấn `Ctrl + O`, mở `scripts/database/SeedDemoCatalog.sql` trong repository.
3. Không bôi đen một đoạn riêng; nhấn `F5` để chạy toàn bộ script.
4. Kiểm tra danh mục bằng các câu lệnh sau:

```sql
SELECT * FROM dbo.DONVITINH;
SELECT * FROM dbo.LOAISANPHAM;
SELECT * FROM dbo.SANPHAM;
SELECT * FROM dbo.NHACUNGCAP;
SELECT * FROM dbo.DICHVU;
SELECT * FROM dbo.THAMSO;
```

Trên database mới, dự kiến có 5 đơn vị tính, 4 loại sản phẩm, 6 sản phẩm, 3 nhà cung cấp, 4 dịch vụ và 1 bản ghi tham số. Mã dữ liệu demo có tiền tố `DEMO_`. Sản phẩm mẫu mới có tồn kho và giá mua ban đầu bằng 0. Tồn kho và giá mua được cập nhật qua nghiệp vụ duyệt phiếu mua; không sửa tồn bằng tay để làm demo.

Tài khoản mẫu ba vai trò và dữ liệu giao dịch mua/bán/dịch vụ đầy đủ cần phối hợp với Backend. Không dùng tài khoản tạm của bộ kiểm thử để đăng nhập; không lưu mật khẩu gốc vào bảng `NGUOIDUNG`.

## 8. Chạy bộ kiểm thử Database

Mở `scripts/database/TestDatabaseConstraints_Full184.sql` bằng SSMS trong một cửa sổ query riêng, đúng server và database DEV. Đảm bảo đây là bản đầy đủ 184 test (không phải bản TC01–TC04 cũ). Không chạy trong transaction đang mở. Nhấn F5 để chạy toàn bộ file.

Kết quả đã ghi nhận trên máy người phụ trách ngày 21/12/2026:

| Tổng test | PASS | FAIL | Tỷ lệ PASS | Transaction còn mở |
|---:|---:|---:|---:|---:|
| 184 | 184 | 0 | 100.00% | 0 |

Đây là kết quả tham chiếu, không phải bảo đảm máy khác sẽ tự động PASS. Nếu có FAIL, lưu bảng chi tiết lỗi và trao đổi với người phụ trách Database; không sửa CHECK hoặc bỏ FK chỉ để test PASS.

Các thao tác kiểm thử dùng transaction và rollback; bộ đếm IDENTITY vẫn có thể tăng. Không chạy trên database thật. Kết quả không thay thế kiểm thử tích hợp Backend, phân quyền và giao dịch liên bảng.

Bằng chứng và báo cáo đã chạy được lưu ở `docs/database/database-evidence/` và báo cáo `docs/database/DB_TEST_REPORT.md` (nếu đã được đưa vào repository).

## 9. Chạy ứng dụng để tích hợp Backend

```powershell
dotnet run --project .\src\JewelryStore.Web\JewelryStore.Web.csproj
```

Mở địa chỉ localhost mà Terminal in ra. Dùng `Ctrl + C` để dừng. Việc ứng dụng chạy hoặc hiển thị giao diện không đồng nghĩa tất cả nghiệp vụ đã kết nối database, phân quyền và hoạt động đầy đủ. Các thành viên Backend phải tích hợp và kiểm thử Service/Controller của mình.

## 10. Lỗi thường gặp

| Hiện tượng | Cách kiểm tra |
|---|---|
| `dotnet ef` không tìm thấy | Chạy `dotnet tool restore` tại root; kiểm tra đúng branch, SDK và manifest. |
| `DefaultConnection is not configured` | Kiểm tra User Secrets của đúng `.csproj` và môi trường Development. |
| Không kết nối được SQL Server | Kiểm tra Database Engine đang chạy; kiểm tra server/instance, Windows Authentication và quyền. |
| Không thấy `JewelryStore_Dev` | Kiểm tra `database update` thành công, đúng server trong SSMS, sau đó Refresh. |
| Migration báo trùng bảng hoặc schema không khớp | Kiểm tra `__EFMigrationsHistory` và nguồn gốc database. Không xóa bảng, drop database hoặc tạo lại migration tùy ý. |
| Lỗi khi chạy seed demo | Kiểm tra đúng DEV, schema đã cập nhật và xung đột mã/tên duy nhất; không xóa dữ liệu đang tham chiếu để né lỗi. |

## 11. Quy ước phối hợp trong nhóm

- Hợp đồng dữ liệu: `docs/database/DB_CONTRACT.md`. Sử dụng ba vai trò `NhanVienBanHang`, `NhanVienKho`, `QuanLy`; đơn giá chi tiết phiếu mua phải lớn hơn 0; giá mua hiện hành của sản phẩm không âm.
- Backend dùng `ApplicationDbContext`, không tạo schema riêng hoặc sửa bảng thủ công. Kiểm tra quyền, trạng thái, tính tiền và các quy tắc liên bảng trong transaction phù hợp.
- Mọi thay đổi schema cần trao đổi với Database và thêm migration mới sau khi thống nhất; không sửa migration đã áp dụng chung.
- Không commit connection string có thông tin riêng, mật khẩu, database cá nhân hoặc dữ liệu thật. Dùng feature branch và PR vào `develop` để review.
- Word/DBML/ROLE_MATRIX cũ cần đồng bộ với các quyết định ở mục 8 của DB_CONTRACT.md; không coi hướng dẫn này là xác nhận nhóm đã duyệt PR hay đã hoàn tất Backend.
