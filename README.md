# SE104 – Nhóm 17 | SevenTeen Jewellers
**Đồ án Quản lý kinh doanh vàng bạc đá quý** · **ASP.NET Core MVC (.NET 10 LTS)** · **SQL Server**

> **Tình trạng tích hợp:** Đã có `ApplicationDbContext`, 21 bảng, migrations và Backend mua/bán/tồn kho, dịch vụ/thu tiền, kiểm kê, chốt/khóa kỳ và báo cáo. Đăng nhập, đăng xuất và đổi mật khẩu đã nối với `NGUOIDUNG`; giao diện Account dùng lại mẫu của Gia Bảo. Màn hình [báo cáo tồn kho](docs/report/INVENTORY_REPORT_ACCESS.md) đã nối dữ liệu thật: kho tổng hợp, quản lý xem. Bước tiếp theo là nối các màn hình nghiệp vụ còn lại. Xem [hướng dẫn Auth](docs/auth/AUTH_INTEGRATION.md) để tạo tài khoản thử và chạy.

**Hợp đồng nghiệp vụ:** [Database](docs/database/DB_CONTRACT.md) · [Mua/bán/tồn kho](docs/backend/BACKEND_SALES_INVENTORY_CUONG.md) · [Dịch vụ/kiểm kê/kỳ kế toán](docs/backend/BACKEND_SERVICES_DUCBAO.md).

**Phân công người cụ thể và lịch test từ 12/12:** [`docs/team/PHAN_CONG_VA_TEST_2026-12-12.md`](docs/team/PHAN_CONG_VA_TEST_2026-12-12.md). Thành viên đọc file này sau khi đọc README.

## 1. Đọc đúng phần theo vai trò

| Ai? | Đọc theo thứ tự | Phải làm gì đầu tiên? |
|---|---|---|
| **Người tạo repo / quản lý** | README này → `docs/team/OWNER_START_HERE.md` → `docs/team/TASKS.md` | Tạo repo **mới**, push bộ file, tạo `develop`, mời thành viên, tạo Issues, duyệt PR |
| **Mọi thành viên** | README này → `docs/team/MEMBER_START_HERE.md` → `docs/testing/LOCAL_TESTING.md` → `docs/team/TASKS.md` | Clone repo, chạy build, nhận Issue, làm trên `feature/*`, mở PR vào `develop` |
| **Database** | `docs/database/DB_CONTRACT.md` | Chốt ERD, khóa và ràng buộc, migration SQL Server |
| **Backend** | `docs/architecture/ARCHITECTURE.md` và `docs/requirements/FEATURE_MATRIX.md` | Viết nghiệp vụ C# + kiểm thử trên dữ liệu thật theo hợp đồng đã chốt |
| **Frontend** | `docs/frontend/RAZOR_MIGRATION.md` | Chuyển từng màn hình sang Razor Views, không để logic nghiệp vụ ở JS |

## 2. Yêu cầu công cụ (Windows)

- Cài **Git**, **.NET SDK 10** (không chỉ .NET Runtime), Visual Studio 2026 hoặc VS Code + C# Dev Kit.
- Cài **Python 3** và **Node.js** để chạy kiểm tra tài nguyên (không bắt buộc để chạy khung MVC).
- Thành viên Database/Backend dùng **SQL Server 2022 Developer** làm môi trường chuẩn của nhóm, cùng SSMS hoặc công cụ SQL Server phù hợp.
- **Không cần Python/Flask** để chạy phiên bản MVC này. Không cần Docker trong giai đoạn đầu.

### Chạy thử bộ khung MVC

Mở PowerShell ngay tại thư mục gốc repository:

```powershell
dotnet --version
dotnet restore .\src\JewelryStore.Web\JewelryStore.Web.csproj
dotnet build .\src\JewelryStore.Web\JewelryStore.Web.csproj
dotnet run --project .\src\JewelryStore.Web\JewelryStore.Web.csproj
```

Mở **http://localhost:5037** (hoặc URL thực tế trong terminal) để đăng nhập. Tạo tài khoản theo [hướng dẫn Auth](docs/auth/AUTH_INTEGRATION.md#cách-chạy-trên-windows). **http://localhost:5037/healthz** kiểm tra server; Prototype tham khảo ở **http://localhost:5037/Home/Prototype** trong Development.

Chưa cài .NET? Mở `preview/index.html` bằng trình duyệt để xem Prototype dùng localStorage, **không** chứng minh MVC đã chạy.

Kiểm tra tài nguyên và cú pháp JS:

```powershell
python .\scripts\check_static.py
node --check .\src\JewelryStore.Web\wwwroot\js\prototype-app.js
```

### Xem thay đổi ngay trong lúc code (Hot Reload)

Thay vì `dotnet run`, thành viên nên chạy:

```powershell
dotnet watch run --project .\src\JewelryStore.Web\JewelryStore.Web.csproj
```

Mỗi khi lưu file Razor/CSS/C#, thay đổi thường được áp dụng trực tiếp. Với JavaScript hãy tải lại trình duyệt; nếu chưa cập nhật, dùng Ctrl+F5 trên trình duyệt hoặc Ctrl+R tại terminal `dotnet watch`. Khi thêm route/cấu hình dịch vụ có thể phải khởi động lại.

Để **xem nhanh giao diện tĩnh** (chưa cần .NET):

```powershell
python -m http.server 5500
```

Mở `http://localhost:5500/preview/index.html`. Đây chỉ là Prototype; test Backend/Database phải chạy bằng `dotnet` sau khi các module được tích hợp.

### Test sau khi code xong

Chạy kiểm thử Backend theo [hướng dẫn dịch vụ](docs/backend/BACKEND_SERVICES_DUCBAO.md#kiem-thu). Project `tests/JewelryStore.Tests` kiểm tra cả mua/bán và dịch vụ trên SQL Server; mỗi test tạo Database riêng qua migrations rồi dọn đúng Database đó. Phải có `TEST_SQLSERVER_CONNECTION` trỏ tới `master` của SQL Server thử nghiệm; test SQL bị bỏ qua không được tính là đạt. Workflow `backend-tests.yml` chạy bộ này trên SQL Server 2022 khi mở PR hoặc push vào `develop`/`main`.

**Hướng dẫn theo từng bước:** [`docs/testing/LOCAL_TESTING.md`](docs/testing/LOCAL_TESTING.md).

Migrations và dữ liệu cấu hình theo [DB_CONTRACT](docs/database/DB_CONTRACT.md). Giữ connection string riêng máy trong User Secrets/biến môi trường; không tạo lại Database DEV để chạy bộ test.

## 3. Cấu trúc thư mục

```text
SE104-Nhom17-JewelryStore/
├── README.md                         <-- BẮT ĐẦU Ở ĐÂY
├── CONTRIBUTING.md                   <-- QUY ƯỚC CODE & PR
├── .github/workflows/ci.yml          <-- CI build tự động khi push/PR
├── src/JewelryStore.Web/
│   ├── Controllers/                  <-- MVC Account và API nghiệp vụ
│   ├── Models/                       <-- Entities, DTOs và ViewModels
│   ├── Services/                     <-- Backend xử lý nghiệp vụ
│   ├── Data/                         <-- EF Core, DbContext, migrations
│   ├── Views/
│   │   ├── Prototype/Index.cshtml    <-- HTML cũ đưa vào Razor, còn JS mô phỏng
│   │   └── Shared/                   <-- Layout cho các trang MVC mới
│   ├── wwwroot/
│   │   ├── css/prototype.css
│   │   ├── js/images-map.js
│   │   ├── js/prototype-app.js
│   │   └── images/                   <-- 17 ảnh JPG tách khỏi base64
│   ├── Program.cs
│   └── JewelryStore.Web.csproj
├── prototype/                         <-- FILE HTML GỐC; KHÔNG SỬA TRỰC TIẾP
├── preview/                           <-- Xem nhanh giao diện không cần .NET
├── docs/
│   ├── team/                          <-- CHỦ REPO / THÀNH VIÊN / PHÂN VIỆC
│   ├── database/                      <-- Thiết kế DB và hợp đồng dữ liệu
│   ├── frontend/                      <-- Lộ trình tách Razor Views
│   ├── architecture/                  <-- Kiến trúc & module
│   ├── requirements/                  <-- Chức năng và tiêu chí nghiệm thu
│   └── report/                        <-- Demo, ghi tiến độ thật
├── scripts/                           <-- Kiểm tra asset / JS
└── tests/                             <-- Kiểm thử nghiệp vụ, SQL Server và HTTP Auth
```

## 4. Quy định dùng GitHub — bắt buộc

**Nhánh chính:** `main` = bản ổn định; `develop` = bản tích hợp. Thành viên chỉ code trên nhánh `feature/<module>-<username>` hoặc `fix/<module>-<username>`, tạo Pull Request **vào `develop`**. Người quản lý duyệt trước khi merge. Không push trực tiếp `main`; tuyệt đối không dùng `git push --force` trên `main/develop`.

**Một nhiệm vụ = một GitHub Issue = một branch = một PR.** Trước khi code, cập nhật `develop`, kiểm tra Issue đã được giao, đọc tiêu chí nghiệm thu. Có xung đột hoặc thay đổi database thì trao đổi trên Issue/PR trước.

Hướng dẫn đầy đủ: [`CONTRIBUTING.md`](CONTRIBUTING.md) và [`docs/team/MEMBER_START_HERE.md`](docs/team/MEMBER_START_HERE.md).

## 5. Thứ tự triển khai tránh đụng mã nguồn

1. **Owner:** Tạo repo mới, đăng bộ file lên `main`, tạo `develop`, cấp quyền, chia Issues.
2. **Nhóm:** Chốt **phạm vi quản lý nội bộ**, quy tắc vai trò, biểu mẫu, ERD và hợp đồng dữ liệu. Mỗi module ghi rõ input/output, trạng thái và ràng buộc.
3. **Database:** Thiết kế SQL Server schema và EF Core migrations, chuẩn bị seed dữ liệu demo.
4. **Backend:** Làm auth và danh mục, rồi mua/bán/tồn kho, dịch vụ/thu tiền, kiểm kê, duyệt/chốt kỳ, báo cáo; viết test.
5. **Frontend:** Tách Razor Views theo module và tích hợp backend, bỏ localStorage ở những module đã chuyển.
6. **Review/QA:** test thêm/sửa/hủy, số âm, số lượng theo ĐVT, không âm tồn kho, khóa kỳ, kiểm tra phân quyền, tra cứu đa tiêu chí, lịch sử khách, báo cáo tháng.
7. **Owner:** Merge vào `develop` khi PR qua kiểm tra; chỉ merge `develop` vào `main` khi demo hoạt động ổn định.

**Lưu ý phân quyền của file Prototype MỚI:** Quản lý **duyệt phiếu/thiết lập/cấp quyền** nhưng **không được tự lập/sửa chứng từ**; Nhân viên bán hàng lập phiếu bán/dịch vụ; Nhân viên kho lập phiếu mua/kiểm kê. Backend phải thực thi cùng quy tắc trên server, không chỉ ẩn nút.

## 6. Tiến độ thực tế

| Thành phần | Trạng thái tích hợp hiện tại |
|---|---|
| HTML gốc, CSS, JavaScript, 17 ảnh | ĐÃ CHUYỂN (cầu nối Prototype) |
| Khung ASP.NET Core MVC, routes, docs | ĐÃ TÍCH HỢP |
| Razor Views tách theo từng chức năng | ĐÃ NỐI ACCOUNT VÀ BÁO CÁO TỒN; CÁC MÀN HÌNH CÒN LẠI CHỜ TÍCH HỢP |
| SQL Server, schema, EF Core migrations | ĐÃ TÍCH HỢP 21 BẢNG |
| Auth / phân quyền server | ĐÃ NỐI NGUOIDUNG, COOKIE VÀ 3 VAI TRÒ |
| Controllers/Services nghiệp vụ C# | ĐÃ TÍCH HỢP MUA/BÁN, DỊCH VỤ, KIỂM KÊ VÀ KỲ KẾ TOÁN |
| Unit/Integration tests .NET | ĐÃ CÓ TEST SQL SERVER VÀ HTTP AUTH |
| Bản deploy sản xuất | CHƯA TRIỂN KHAI |

Bản tích hợp cần build và chạy đủ bộ test trên CI/máy thành viên trước khi merge. Xem `docs/report/DEMO_CHECKLIST.md` để chuẩn bị báo cáo cuối tháng 12/2026.

## 7. Tài liệu gốc và bảo mật

File `prototype/SevenTeenJewellers_Nhom17.html` là dữ liệu đầu vào mới nhất của nhóm; dùng đối chiếu UI. Ứng dụng chứa tài khoản/mật khẩu demo trong JS và dữ liệu mẫu. **Không dùng thông tin thật của nhân viên, khách hàng hoặc mật khẩu thật trong project / ảnh minh chứng.** Khi có backend, dùng Identity hoặc giải pháp xác thực server-side và lưu secret ngoài Git.
