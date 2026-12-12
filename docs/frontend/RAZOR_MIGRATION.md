# Hướng dẫn Frontend chuyển từ HTML mới sang Razor theo từng màn hình

## Đã chuyển những gì?
- Đưa HTML mới nhất vào `Views/Prototype/Index.cshtml` (layout tắt, hiển thị giữ nguyên mô phỏng).
- Tách style thành `wwwroot/css/prototype.css`.
- Tách logic JS thành `wwwroot/js/prototype-app.js`.
- Tách 17 hình JPEG base64 ra `wwwroot/images/`; `images-map.js` giữ các tên key ảnh cũ.
- `preview/index.html` cho xem nhanh (không phải ứng dụng hoàn chỉnh).

## Chuyển từng module khi đã có Controller/Service
1. Đọc HTML và JavaScript module tương ứng; chụp lại UI gốc làm chuẩn.
2. Tạo `Views/<Module>/Index.cshtml`, `Create.cshtml`, `Edit.cshtml` theo nhu cầu, dùng `_Layout.cshtml`.
3. Backend thống nhất dữ liệu: ViewModel, trường required, validate, action GET/POST.
4. Dùng Razor Tag Helpers (`asp-for`, `asp-validation-for`) và antiforgery token với form POST. Tránh gắn business logic vào `.cshtml`.
5. Không sao chép code `persist()`, `seedDB()` và đăng nhập client sang module mới. Dữ liệu bảng lấy từ Controller/Service/SQL Server.
6. UI chỉnh sửa có thể làm song song ở `wwwroot/css/` mới theo module; tránh sửa tất cả trong cùng `prototype.css`.
7. Khi đã chạy end-to-end và test đạt, đánh dấu module chuyển xong ở `FEATURE_MATRIX.md`.

## Lưu ý ở bản mới
Quản lý chỉ có quyền duyệt/quản trị, không được lập phiếu; NV bán hàng và NV kho có menu/khả năng lập phiếu khác nhau. Giao diện được ẩn/hiện theo authorization policy server, không chỉ so `role` trong JS.

Không xóa file HTML gốc hoặc tự thay `Views/Prototype` trước khi Owner review. Nếu đổi tên lớp CSS hoặc asset, test lại JS và đường ảnh trong browser.
