# Kiến trúc đích và trạng thái hiện tại

## Hiện tại: MVC bridge
`GET /` → `HomeController` → `Views/Prototype/Index.cshtml` → JS Prototype + localStorage. Không phải backend MVC nghiệp vụ.

## Mục tiêu: ASP.NET Core MVC + SQL Server
```text
Browser (Razor View + JavaScript nhập liệu)
    → Controller (binding, validation, policy)
    → Service (nghiệp vụ + transaction)
    → EF Core DbContext (truy xuất/khóa ngoại)
    → SQL Server
```

Đối với login: dùng ASP.NET Core Identity hoặc Auth cookie server-side, không xác thực bằng username/password từ JS. Phân quyền tại Controller và Service. Các trang Razor mới mặc định cần xác thực, ngoại trừ login.

## Phân ranh giới các module để tránh conflict
- Auth/Permissions: AccountController, policies, User/Role/Permission.
- Catalog: Products, ProductTypes, Units, Suppliers, ServiceCatalog.
- Sales/Purchases: SalesService, PurchaseService, phiếu và chi tiết; tác động tồn.
- Inventory: Stock ledger, audit, tồn theo ngày, khóa kỳ.
- Services/Collections: Phiếu dịch vụ, trạng thái, thu tiền.
- Reports: Kết quả truy vấn dữ liệu có trạng thái hợp lệ theo tháng.

**Không được có hai nguồn dữ liệu đồng thời cho một module.** Khi đã chuyển module sản phẩm sang SQL Server, View sản phẩm chỉ dùng nguồn server, không tiếp tục cập nhật localStorage cùng lúc. Nếu chưa chuyển, vẫn dùng Prototype gốc ở `/` như reference; module mới đặt ở route riêng.

## Definition of Done mỗi module
- Có Controller + Service (và entity/migration nếu cần) + ViewModel + Razor View.
- Validate tại server, kiểm soát quyền, thông báo lỗi rõ.
- Có test cơ bản và kịch bản test thủ công trong PR.
- Khớp schema và mẫu biểu, không để tồn âm hoặc tác động kỳ khóa.
- Được một thành viên khác review, CI xanh, merge vào develop.
