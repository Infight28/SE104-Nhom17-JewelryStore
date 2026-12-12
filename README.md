# SE104 – Nhóm 17 | SevenTeen Jewellers
**Đồ án Quản lý kinh doanh vàng bạc đá quý** · **ASP.NET Core MVC (.NET 10 LTS)** · **SQL Server (sẽ triển khai)**

> **Đọc đầu tiên — tình trạng thật:** Repository này là **bộ khung chung để nhóm bắt đầu làm việc**, được tạo từ file `SevenTeenJewellers_Nhom17 (1).html` mới nhất mà nhóm cung cấp (12/12/2026). **Đã chuyển khung MVC và tách tài nguyên Prototype**, nhưng **chưa có Backend nghiệp vụ C#, SQL Server, DbContext, xác thực thật hoặc Razor Views riêng theo module**. Giao diện hiện tại vẫn dùng `localStorage` và tài khoản demo trong JS. Không báo cáo đây là website hoàn chỉnh.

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
- Thành viên Database/Backend cài **SQL Server** và SSMS/Azure Data Studio hoặc công cụ SQL Server phù hợp **sau khi nhóm thống nhất cấu hình**.
- **Không cần Python/Flask** để chạy phiên bản MVC này. Không cần Docker trong giai đoạn đầu.

### Chạy thử bộ khung MVC

Mở PowerShell ngay tại thư mục gốc repository:

```powershell
dotnet --version
dotnet restore .\src\JewelryStore.Web\JewelryStore.Web.csproj
dotnet build .\src\JewelryStore.Web\JewelryStore.Web.csproj
dotnet run --project .\src\JewelryStore.Web\JewelryStore.Web.csproj
```

Mở **http://localhost:5037** (hoặc URL thực tế trong terminal). Mở **http://localhost:5037/Progress** để xem trạng thái, **http://localhost:5037/healthz** để kiểm tra server.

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

Chạy `dotnet build`, `python .\scripts\check_static.py`, `node --check` như trên và kiểm thử thao tác trực tiếp trên trình duyệt. **Hiện repository chưa có project Unit/Integration Test .NET**; khi nhóm tạo `tests/JewelryStore.Tests/JewelryStore.Tests.csproj`, chạy `dotnet test .\tests\JewelryStore.Tests\JewelryStore.Tests.csproj` và thêm bước test vào CI. CI hiện chỉ xác nhận build, cú pháp và tài nguyên, không chứng minh các nghiệp vụ đã đúng.

**Hướng dẫn theo từng bước:** [`docs/testing/LOCAL_TESTING.md`](docs/testing/LOCAL_TESTING.md).

Sau này Database/Backend phải bổ sung cách tạo DB, migration, seed demo và test vào README trước khi merge.

## 3. Cấu trúc thư mục

```text
SE104-Nhom17-JewelryStore/
├── README.md                         <-- BẮT ĐẦU Ở ĐÂY
├── CONTRIBUTING.md                   <-- QUY ƯỚC CODE & PR
├── .github/workflows/ci.yml          <-- CI build tự động khi push/PR
├── src/JewelryStore.Web/
│   ├── Controllers/                  <-- Controller MVC (mới có Home, Progress)
│   ├── Models/                       <-- Database/Backend sẽ tạo Models, ViewModels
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
└── tests/                             <-- Chưa có bài test .NET nghiệp vụ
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

| Thành phần | Trạng thái lúc tạo repo |
|---|---|
| HTML gốc, CSS, JavaScript, 17 ảnh | ĐÃ CHUYỂN (cầu nối Prototype) |
| Khung ASP.NET Core MVC, routes, docs | ĐÃ TẠO – CẦN CHẠY `dotnet build` |
| Razor Views tách theo từng chức năng | CHƯA TRIỂN KHAI |
| SQL Server, schema, EF Core migrations | CHƯA TRIỂN KHAI |
| Auth / phân quyền server | CHƯA TRIỂN KHAI |
| Controllers/Services nghiệp vụ C# | CHƯA TRIỂN KHAI |
| Unit/Integration tests .NET | CHƯA TRIỂN KHAI |
| Bản deploy sản xuất | CHƯA TRIỂN KHAI |

**Bộ khung chưa được `dotnet build` trong môi trường tạo file vì thiếu .NET SDK.** CI và máy thành viên sẽ thực hiện bước xác nhận này. Xem `docs/report/DEMO_CHECKLIST.md` để chuẩn bị báo cáo cuối tháng 12/2026.

## 7. Tài liệu gốc và bảo mật

File `prototype/SevenTeenJewellers_Nhom17.html` là dữ liệu đầu vào mới nhất của nhóm; dùng đối chiếu UI. Ứng dụng chứa tài khoản/mật khẩu demo trong JS và dữ liệu mẫu. **Không dùng thông tin thật của nhân viên, khách hàng hoặc mật khẩu thật trong project / ảnh minh chứng.** Khi có backend, dùng Identity hoặc giải pháp xác thực server-side và lưu secret ngoài Git.
