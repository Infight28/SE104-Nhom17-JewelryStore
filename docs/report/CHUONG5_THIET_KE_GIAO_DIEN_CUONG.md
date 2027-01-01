# 5. THIẾT KẾ GIAO DIỆN (PHẦN PHỤ TRÁCH CỦA BÙI QUỐC CƯỜNG)

> **Phạm vi thực hiện:** Mục **5.1** (Sơ đồ liên kết các màn hình theo ba vai trò) và Mục **5.3** (Mô tả các màn hình Danh mục, Tra cứu tồn kho, Mua hàng, Duyệt/Từ chối phiếu mua, Bán hàng — kèm đề xuất phần chia sẻ Đăng nhập, Tổng quan, Quản lý tài khoản để ghép cùng Đức Bảo và Viễn).
> **Nền giao diện đối chiếu:** Mã nguồn thực tế nhánh `develop` mới nhất (`origin/develop`, commit `74dc7ff5`), đồng bộ theo Báo cáo V6/V7 (`Nhom17QLKDVBĐQ_7.docx`), **không** dùng ảnh/logic của bản Prototype cũ.

## 5.1. Sơ đồ liên kết các màn hình

Hệ thống được tổ chức theo một khung giao diện thống nhất (`_Layout.cshtml`) với cơ chế xác thực Cookie và kiểm soát phân quyền ở cả giao diện điều hướng lẫn phía máy chủ cho ba vai trò: **Quản lý (`QuanLy`)**, **Nhân viên bán hàng (`NhanVienBanHang`)** và **Nhân viên kho (`NhanVienKho`)**. Người dùng chưa đăng nhập sẽ được chuyển về màn hình Đăng nhập; người dùng cố tình truy cập trực tiếp đường dẫn ngoài phạm vi vai trò sẽ nhận trang Từ chối truy cập (`HTTP 403`).

![Hình 5.1. Sơ đồ liên kết các màn hình theo ba vai trò](Hinh_5_1_So_do_lien_ket_man_hinh.png)

### Bảng tóm tắt luồng điều hướng theo ba vai trò

| STT | Màn hình / Nhóm chức năng | Đường dẫn (URL) | Vai trò được phép | Vai trò điều hướng & Ghi chú |
|---|---|---|---|---|
| 1 | Màn hình Đăng nhập | `/Account/Login` | Chưa đăng nhập | Xác thực tài khoản nội bộ; sau đăng nhập chuyển đến Tổng quan (/Account/Index). |
| 2 | Tổng quan (Dashboard) | `/Account/Index` | Cả 3 vai trò | Hiển thị chỉ số KPI và các lối tắt thao tác nhanh tùy biến theo từng vai trò. |
| 3 | Tài khoản cá nhân & Đổi mật khẩu | `/Account/Profile, /Account/ChangePassword` | Cả 3 vai trò | Xem thông tin nhân viên, đổi mật khẩu (thu hồi phiên cũ) và đăng xuất. |
| 4 | Tra cứu sản phẩm & tồn kho (BM7) | `/stock-lookup` | Cả 3 vai trò | Tra cứu sản phẩm, đơn giá mua, % lợi nhuận, giá bán và số lượng tồn hiện tại. |
| 5 | Danh mục dùng chung (BM1–BM3, Loại SP, ĐVT) | `/catalog/{kind} (products, types, units, suppliers, services)` | Cả 3 vai trò (xem); chỉ Quản lý thêm/sửa/xóa | Quản lý dùng menu 'Danh mục' có CRUD; nhân viên dùng 'Xem danh mục' ở chế độ chỉ xem. |
| 6 | Tra cứu phiếu mua (BM8) & Xem chi tiết (BM4) | `/transactions/purchases, /{code}/details` | Cả 3 vai trò (xem) | Xem danh sách, chi tiết và in phiếu mua; Quản lý có thêm thao tác Duyệt/Từ chối; NV Kho có thêm Sửa phiếu chờ duyệt của mình. |
| 7 | Lập & Sửa phiếu mua hàng (BM4) | `/transactions/purchases/create, /{code}/edit` | Chỉ Nhân viên kho | Lập phiếu mua ở trạng thái Chờ duyệt (chưa tăng tồn); sửa phiếu Chờ duyệt do chính mình lập khi kỳ còn mở. |
| 8 | Duyệt / Từ chối phiếu mua hàng (BM4) | `/transactions/purchases?status=Chờ duyệt → /details` | Chỉ Quản lý | Duyệt phiếu mua (tăng tồn + cập nhật giá mua hiện hành trong cùng giao dịch) hoặc Từ chối (bắt buộc nhập lý do). |
| 9 | Tra cứu phiếu bán (BM9) & Xem chi tiết (BM5) | `/transactions/sales, /{code}/details` | Cả 3 vai trò (xem) | Xem danh sách, chi tiết thanh toán và in A4 phiếu bán hàng. |
| 10 | Lập phiếu bán hàng (BM5) | `/transactions/sales/create` | Chỉ Nhân viên bán hàng | Tự tính giá bán, kiểm tra đủ tồn & thanh toán; lưu có hiệu lực ngay và giảm tồn trong 1 giao dịch (không cần duyệt). |
| 11 | Phiếu dịch vụ, Thu tiền & Tình trạng (BM6, BM10, BM11) | `/service-vouchers, /create, /{code}/details, /status` | Cả 3 vai trò (xem); NV Bán hàng lập/thu/bàn giao | Lập phiếu dịch vụ, ghi nhận thu tiền, bàn giao; chuyển ngược Đã giao → Chưa giao cần quyền CoQuyenChuyenNguoc và lý do. |
| 12 | Kiểm kê kho (BM12) | `/stocktakes, /create, /{code}/details, /{code}/edit` | Cả 3 vai trò (xem); NV Kho lập, sửa phiếu chờ; Quản lý xác nhận/từ chối | Phiếu có sẵn mọi sản phẩm còn tồn; Quản lý khác người kiểm kê xác nhận hoặc từ chối kèm lý do; không làm thay đổi tồn kho. |
| 13 | Báo cáo tồn kho (BM13) | `/reports/inventory` | Nhân viên kho (Lập) & Quản lý (Xem) | Tổng hợp tồn đầu, nhập, xuất, tồn cuối theo tháng; kỳ mở truy vấn trực tiếp, kỳ chốt/khóa đọc snapshot. Chặn NV Bán hàng. |
| 14 | Báo cáo doanh thu (BM14) & Chốt/Khóa kỳ | `/reports/revenue, /reports/period` | Chỉ Quản lý | Lập báo cáo doanh thu bán hàng & dịch vụ theo tháng; chốt đồng thời tồn kho và doanh thu, khóa kỳ đã chốt. |
| 15 | Quản lý tài khoản & Thay đổi quy định (YCHT05, QĐ15) | `/Account/Users, /AccountAdmin/*, /settings` | Chỉ Quản lý | Tạo/sửa/ngừng/kích hoạt lại tài khoản nhân viên; thay đổi tỷ lệ trả trước tối thiểu và quy định danh mục. |
| 16 | Từ chối truy cập (403) | `/Account/AccessDenied` | Ngoại lệ hệ thống | Hiển thị khi người dùng nhập trực tiếp URL vượt quá quyền vai trò. |

*(Mục **5.2. Tổng hợp danh sách các màn hình, loại màn hình và chức năng** do Hoàng Đức Bảo phụ trách.)*

## 5.3. Mô tả chi tiết các màn hình

> **Nguồn hình ảnh:** Toàn bộ 12 ảnh giao diện dưới đây được chụp trực tiếp từ ứng dụng thực tế nhánh `develop` đang chạy kết nối SQL Server (`JewelryStore_Dev`) ở độ phân giải màn hình desktop (`1440×900`, tỉ lệ 2x), **không** dùng ảnh Prototype cũ. Có thể cập nhật lại ảnh khi nhóm triển khai website chung với bộ dữ liệu trình diễn cuối cùng.

### 5.3.1. Màn hình Danh sách Danh mục (Sản phẩm, Loại sản phẩm, Đơn vị tính, Nhà cung cấp, Dịch vụ)

- **Đường dẫn (Route):** `/catalog/products | /catalog/types | /catalog/units | /catalog/suppliers | /catalog/services`
- **Biểu mẫu / Quy định liên quan:** BM1–QĐ1, BM2–QĐ2, BM3–QĐ3, QĐ15

#### a. Hình ảnh giao diện

![Hình 5.3.1. Giao diện màn hình Danh sách Danh mục (chế độ Quản lý — tab Sản phẩm).](screenshots/5_3_1_danh_muc.png)

*Hình 5.3.1. Giao diện màn hình Danh sách Danh mục (chế độ Quản lý — tab Sản phẩm).*

#### b. Bảng mô tả các đối tượng

| STT | Tên | Kiểu | Ràng buộc | Chức năng |
|---|---|---|---|---|
| 1 | Tiêu đề màn hình & mô tả | Label | Hiển thị theo loại danh mục đang chọn và quyền vai trò | Hiển thị tên danh mục (Sản phẩm, Loại sản phẩm, Đơn vị tính, Nhà cung cấp, Dịch vụ) và mô tả chế độ cập nhật/tra cứu. |
| 2 | Nút '+ Thêm mới' | Button / Link | Chỉ hiển thị với vai trò Quản lý (QuanLy) | Điều hướng tới màn hình thêm mới bản ghi cho loại danh mục đang chọn (/catalog/{kind}/create). |
| 3 | Thanh thẻ chuyển loại danh mục | Tab / Link | Gồm 5 mục cố định: Sản phẩm, Loại sản phẩm, Đơn vị tính, Nhà cung cấp, Dịch vụ | Cho phép chuyển nhanh giữa 5 danh sách danh mục dùng chung, đánh dấu thẻ đang mở. |
| 4 | Từ khóa (mã, tên / SĐT) | TextBox | Tùy chọn; tối đa 150 ký tự; tab Nhà cung cấp hiển thị nhãn 'Từ khóa (mã, tên, SĐT)' | Nhập chuỗi lọc theo mã hoặc tên đối tượng (không phân biệt hoa thường); riêng Nhà cung cấp hỗ trợ lọc thêm theo SĐT đã chuẩn hóa. |
| 5 | Tình trạng | ComboBox | Chỉ hiển thị ở Sản phẩm (Đang/Ngừng kinh doanh), Nhà cung cấp (Đang/Ngừng hợp tác), Dịch vụ (Đang/Ngừng hoạt động), kèm lựa chọn 'Tất cả' | Lọc danh sách theo trạng thái hoạt động đặc thù của từng danh mục. |
| 6 | Nút 'Tra cứu' | Button | Submit biểu mẫu lọc (HTTP GET) | Thực hiện truy vấn danh sách từ SQL Server theo bộ lọc đã nhập. |
| 7 | Nút 'Xóa bộ lọc' | Link / Button | Không có ràng buộc | Đặt lại từ khóa và tình trạng về mặc định rồi tải lại toàn bộ danh sách. |
| 8 | Nhãn số kết quả | Badge / Label | Tự động đếm số dòng trả về | Hiển thị tổng số bản ghi khớp điều kiện tra cứu. |
| 9 | Bảng dữ liệu danh mục | DataGrid / Table | Đọc từ CSDL; đánh số STT tự động; cột 'Thao tác' chỉ hiển thị với Quản lý | Hiển thị danh sách theo từng biểu mẫu:<br>- Sản phẩm (BM1): STT, Mã SP, Tên SP, Loại SP, ĐVT, Giá mua (đ), Lợi nhuận, Giá bán (đ), Tồn hiện tại, Tình trạng.<br>- Loại SP: STT, Mã loại, Tên loại SP, ĐVT, Tỷ lệ lợi nhuận, Đang được sử dụng.<br>- ĐVT: STT, Mã ĐVT, Tên ĐVT, Cho phép số lượng lẻ, Đang được sử dụng.<br>- Nhà cung cấp (BM2): STT, Mã NCC, Tên NCC, Địa chỉ, SĐT, Tình trạng.<br>- Dịch vụ (BM3): STT, Mã DV, Tên dịch vụ, Đơn giá cơ bản (đ), Tình trạng. Nhân viên bán hàng không thấy cột Giá mua, Lợi nhuận. |
| 10 | Nút 'Sửa' trên từng dòng | Link / Button | Chỉ hiển thị với Quản lý | Mở màn hình chỉnh sửa thông tin bản ghi (/catalog/{kind}/{id}/edit). |
| 11 | Nút 'Xóa' trên từng dòng | Button | Chỉ hiển thị với Quản lý; bị vô hiệu hóa (Disabled) nếu đối tượng còn tồn kho hoặc đã được tham chiếu trong chứng từ/báo cáo | Xóa vật lý bản ghi chưa từng được sử dụng (có hộp thoại xác nhận và AntiForgeryToken). |
| 12 | Ghi chú hướng dẫn bảo toàn lịch sử | Label | Hiển thị với Quản lý ở các danh mục có cột Tình trạng | Nhắc người quản lý chuyển sang trạng thái ngừng sử dụng thay vì xóa đối với dữ liệu đã phát sinh giao dịch. |

#### c. Bảng danh sách biến cố và xử lý tương ứng

| STT | Biến cố | Xử lý |
|---|---|---|
| 1 | Mở màn hình Danh mục hoặc chọn thẻ chuyển loại danh mục | Hệ thống kiểm tra phiên đăng nhập, truy vấn danh sách tương ứng từ SQL Server qua Service và hiển thị bảng dữ liệu; tự động ẩn các nút Thêm/Sửa/Xóa nếu vai trò là Nhân viên bán hàng hoặc Nhân viên kho. |
| 2 | Nhập từ khóa / chọn tình trạng và nhấn 'Tra cứu' | Gửi yêu cầu HTTP GET tới CatalogPagesController.Index; lọc dữ liệu trên máy chủ và hiển thị lại bảng cùng số lượng kết quả (nếu rỗng hiện 'Không có dữ liệu phù hợp.'). |
| 3 | Nhấn 'Xóa bộ lọc' | Xóa các tham số lọc trên URL và tải lại danh sách mặc định. |
| 4 | Quản lý nhấn '+ Thêm mới' hoặc 'Sửa' | Chuyển sang màn hình Biểu mẫu Thêm / Sửa Danh mục tương ứng (Mục 5.3.2). |
| 5 | Quản lý nhấn 'Xóa' trên dòng chưa tham chiếu | Hiển thị hộp thoại xác nhận; nếu đồng ý, gửi HTTP POST kèm AntiForgeryToken. Máy chủ kiểm tra lại điều kiện không còn tồn và chưa tham chiếu trước khi xóa; nếu hợp lệ thì xóa và thông báo thành công, nếu không thì chặn xóa và hiển thị thông báo lỗi. |
| 6 | Nhân viên nhập trực tiếp URL thêm/sửa/xóa danh mục | Thuộc tính [Authorize(Roles = "QuanLy")] và tầng Service từ chối thực thi, trả về trang Từ chối truy cập (HTTP 403). |

### 5.3.2. Màn hình Thêm / Sửa Danh mục (Sản phẩm, Loại sản phẩm, Đơn vị tính, Nhà cung cấp, Dịch vụ)

- **Đường dẫn (Route):** `/catalog/{kind}/create | /catalog/{kind}/{id}/edit`
- **Biểu mẫu / Quy định liên quan:** BM1–QĐ1, BM2–QĐ2, BM3–QĐ3, QĐ15

#### a. Hình ảnh giao diện

![Hình 5.3.2. Giao diện màn hình Thêm / Sửa Danh mục (mẫu Sửa Sản phẩm đã phát sinh giao dịch — khóa ô Đơn giá mua).](screenshots/5_3_2_them_sua_danh_muc.png)

*Hình 5.3.2. Giao diện màn hình Thêm / Sửa Danh mục (mẫu Sửa Sản phẩm đã phát sinh giao dịch — khóa ô Đơn giá mua).*

#### b. Bảng mô tả các đối tượng

| STT | Tên | Kiểu | Ràng buộc | Chức năng |
|---|---|---|---|---|
| 1 | Tiêu đề màn hình & chú thích bắt buộc | Label | Đổi theo chế độ Thêm/Sửa và loại danh mục | Hiển thị 'Thêm/Sửa [tên danh mục]' và dòng nhắc 'Các trường có dấu * là bắt buộc.' |
| 2 | Nút 'Quay lại danh sách' | Link | Không có ràng buộc | Hủy thao tác nhập hiện tại và quay về màn hình Danh sách Danh mục. |
| 3 | Khối thông báo lỗi tổng hợp | ValidationSummary | Chỉ hiển thị khi có lỗi dữ liệu hoặc xung đột nghiệp vụ | Liệt kê rõ các nguyên nhân không hợp lệ để người dùng điều chỉnh. |
| 4 | Mã đối tượng | TextBox | Thêm mới: readonly ('Hệ thống tự tạo khi lưu'); Chế độ Sửa: luôn readonly | Định danh duy nhất bản ghi (MaSP, MaLoaiSP, MaDVT, MaNCC, MaDichVu); khóa chính không được sửa sau khi tạo. |
| 5 | Tên danh mục (*) | TextBox | Bắt buộc, không được chỉ chứa khoảng trắng; độ dài tối đa: ĐVT 50, Loại SP 100, SP/NCC/DV 150; tên ĐVT và Loại SP là duy nhất | Nhập tên hiển thị của sản phẩm, loại sản phẩm, đơn vị tính, nhà cung cấp hoặc dịch vụ. |
| 6 | Danh mục liên quan (*) — Loại sản phẩm / Đơn vị tính | ComboBox | Hiển thị với Sản phẩm (chọn Loại SP) và Loại SP (chọn ĐVT); bắt buộc; không được đổi ĐVT khi đã có tồn hoặc tham chiếu chứng từ/báo cáo | Thiết lập mối quan hệ SANPHAM → LOAISANPHAM → DONVITINH. |
| 7 | Giá trị số (*) — Đơn giá mua / Tỷ lệ lợi nhuận (%) / Đơn giá cơ bản | TextBox (decimal) | Hiển thị với Sản phẩm, Loại SP, Dịch vụ; bắt buộc, không âm, không nhập dấu phân cách hàng nghìn. Tiền: tối đa 2 số lẻ; % lợi nhuận: tối đa 4 số lẻ. Với Sản phẩm đã giao dịch: khóa readonly | Nhập đơn giá mua ban đầu (SP), % lợi nhuận (Loại SP) hoặc đơn giá dịch vụ cơ bản (DV). Sản phẩm mới luôn khởi tạo tồn ban đầu = 0. |
| 8 | Cho phép số lượng lẻ (*) | ComboBox | Chỉ hiển thị với Đơn vị tính; giá trị: Không (số nguyên) / Có (tối đa 3 chữ số thập phân); không đổi khi ĐVT đã dùng trong chứng từ hoặc còn tồn lẻ | Quy định ChoPhepSoLe cho kiểm tra số lượng mua, bán và kiểm kê. |
| 9 | Địa chỉ & Số điện thoại | TextBox | Chỉ hiển thị với Nhà cung cấp; tùy chọn; Địa chỉ tối đa 255 ký tự; SĐT tối đa 20 ký tự, hợp lệ theo định dạng SĐT Việt Nam | Lưu địa chỉ liên hệ và số điện thoại chuẩn hóa của nhà cung cấp. |
| 10 | Tình trạng (*) | ComboBox | Chỉ hiển thị ở chế độ Sửa của Sản phẩm, Nhà cung cấp, Dịch vụ | Chuyển đổi giữa Đang kinh doanh / Ngừng kinh doanh (SP), Đang hợp tác / Ngừng hợp tác (NCC), Đang hoạt động / Ngừng hoạt động (DV). |
| 11 | Nút 'Lưu' | Button | Submit biểu mẫu (HTTP POST kèm AntiForgeryToken); chỉ vai trò Quản lý | Kiểm tra tính hợp lệ và lưu thay đổi vào SQL Server. |
| 12 | Nút 'Đóng' | Link / Button | Không có ràng buộc | Đóng biểu mẫu mà không lưu, quay về màn hình Danh sách Danh mục. |

#### c. Bảng danh sách biến cố và xử lý tương ứng

| STT | Biến cố | Xử lý |
|---|---|---|
| 1 | Mở màn hình Thêm mới (/catalog/{kind}/create) | Kiểm tra quyền Quản lý; nạp danh sách Loại SP (khi thêm SP) hoặc ĐVT (khi thêm Loại SP); đặt giá trị mặc định giá = 0 và tình trạng hoạt động. |
| 2 | Mở màn hình Sửa (/catalog/{kind}/{id}/edit) | Kiểm tra quyền Quản lý và mã hợp lệ; nạp dữ liệu hiện tại từ SQL Server; nếu sản phẩm đã có tham chiếu thì đánh dấu PriceLocked = true để khóa ô Đơn giá mua. |
| 3 | Nhấn 'Lưu' | Kiểm tra đầy đủ ràng buộc phía máy chủ (chuỗi bắt buộc không rỗng, độ dài, số không âm, số chữ số thập phân, SĐT hợp lệ, không trùng tên trong cùng danh mục, không đổi ĐVT/giá khi đã có chứng từ). Nếu thay đổi % lợi nhuận (Loại SP) hoặc đơn giá dịch vụ, ghi thêm bản ghi vào NHATKYTHAYDOIQUYDINH trong cùng giao dịch. Lưu thành công chuyển về trang danh sách kèm thông báo thành công; nếu lỗi giữ nguyên dữ liệu đã nhập và hiển thị chi tiết lỗi. |
| 4 | Xảy ra xung đột ghi đồng thời | Hệ thống bắt ngoại lệ xung đột DB (DatabaseWriteConflicts), không làm sai lệch dữ liệu và hiển thị thông báo yêu cầu tải lại trang. |
| 5 | Nhấn 'Đóng' hoặc 'Quay lại danh sách' | Không lưu thay đổi và quay lại /catalog/{kind}. |

### 5.3.3. Màn hình Tra cứu sản phẩm tồn kho (BM7)

- **Đường dẫn (Route):** `/stock-lookup`
- **Biểu mẫu / Quy định liên quan:** BM7–QĐ7, Mục 2.2.8

#### a. Hình ảnh giao diện

![Hình 5.3.3. Giao diện màn hình Tra cứu sản phẩm tồn kho (BM7 — mở rộng Bộ lọc nâng cao).](screenshots/5_3_3_tra_cuu_ton_kho.png)

*Hình 5.3.3. Giao diện màn hình Tra cứu sản phẩm tồn kho (BM7 — mở rộng Bộ lọc nâng cao).*

#### b. Bảng mô tả các đối tượng

| STT | Tên | Kiểu | Ràng buộc | Chức năng |
|---|---|---|---|---|
| 1 | Tiêu đề màn hình | Label | Mở cho cả 3 vai trò đã đăng nhập | Hiển thị 'Tra cứu sản phẩm tồn kho' và mô tả ngắn. |
| 2 | Khối thông báo lỗi lọc | ValidationSummary | Hiển thị khi người dùng nhập sai định dạng số ở bộ lọc nâng cao | Thông báo rõ trường lọc số nào không hợp lệ. |
| 3 | Mã hoặc tên sản phẩm | TextBox | Tùy chọn; tối đa 150 ký tự | Nhập mã hoặc tên sản phẩm cần tìm kiếm. |
| 4 | Loại sản phẩm | ComboBox | Tùy chọn; mặc định 'Tất cả' | Lọc sản phẩm theo loại sản phẩm tương ứng. |
| 5 | Mức tồn | ComboBox | Giá trị: Tất cả / Còn hàng (> 0) / Hết hàng (= 0) | Lọc nhanh sản phẩm còn hàng để bán hoặc đã hết hàng cần nhập. |
| 6 | Khối 'Bộ lọc nâng cao' | Collapsible (Details) | Mặc định thu gọn; tự mở nếu đang có tiêu chí nâng cao được áp dụng | Chứa các tiêu chí lọc chi tiết: Đơn vị tính (ComboBox), Tình trạng (ComboBox: Tất cả / Đang kinh doanh / Ngừng kinh doanh), Đơn giá mua (TextBox số không âm, ≤ 2 số lẻ), Tỷ lệ lợi nhuận % (TextBox số không âm, ≤ 4 số lẻ), Số lượng tồn (TextBox số không âm, ≤ 3 số lẻ). Các ô số lọc theo giá trị chính xác, hỗ trợ cả dấu chấm và dấu phẩy thập phân. Nhân viên bán hàng không có tiêu chí Đơn giá mua, Tỷ lệ lợi nhuận. |
| 7 | Nút 'Tra cứu' | Button | Submit biểu mẫu lọc (HTTP GET) | Truy vấn danh sách sản phẩm và số lượng tồn hiện tại từ CSDL. |
| 8 | Nút 'Xóa bộ lọc' | Link | Không có ràng buộc | Xóa toàn bộ bộ lọc cơ bản và nâng cao, hiển thị lại toàn bộ sản phẩm. |
| 9 | Nhãn số kết quả | Badge / Label | Tự động đếm theo kết quả truy vấn | Hiển thị tổng số sản phẩm thỏa điều kiện lọc. |
| 10 | Bảng 'Danh sách sản phẩm tồn kho' | DataGrid / Table | 10 cột cố định; chỉ đọc (không cho sửa tồn thủ công) | Hiển thị: STT, Mã SP, Sản phẩm, Loại sản phẩm, ĐVT, Đơn giá mua (đ), Lợi nhuận (%), Giá bán (đ), Tồn hiện tại, Tình trạng. Nhân viên bán hàng không thấy cột Đơn giá mua, Lợi nhuận. |

#### c. Bảng danh sách biến cố và xử lý tương ứng

| STT | Biến cố | Xử lý |
|---|---|---|
| 1 | Mở màn hình /stock-lookup | Kiểm tra đăng nhập (cho phép cả 3 vai trò); nạp danh mục Loại SP/ĐVT và truy vấn danh sách toàn bộ sản phẩm kèm số lượng tồn hiện hành (SoLuongTon) và giá bán tính từ DonGiaMua × (1 + PhanTramLoiNhuan). |
| 2 | Nhấn tiêu đề 'Bộ lọc nâng cao' | Mở rộng hoặc thu gọn nhóm 5 tiêu chí lọc nâng cao mà không tải lại trang. |
| 3 | Nhập tiêu chí và nhấn 'Tra cứu' | Kiểm tra hợp lệ các trường số (không âm, đúng số chữ số thập phân, không nhập dấu phân cách hàng nghìn), tình trạng và ĐVT. Nếu lỗi thì hiển thị thông báo; nếu hợp lệ thì lọc và hiển thị bảng kết quả (hoặc 'Không có sản phẩm phù hợp.'). |
| 4 | Nhấn 'Xóa bộ lọc' | Chuyển về /stock-lookup không có query string để hiển thị đầy đủ danh sách. |

### 5.3.4. Màn hình Danh sách / Tra cứu phiếu mua hàng (BM8)

- **Đường dẫn (Route):** `/transactions/purchases`
- **Biểu mẫu / Quy định liên quan:** BM8, Mục 2.2.9, QĐ4

#### a. Hình ảnh giao diện

![Hình 5.3.4. Giao diện màn hình Danh sách / Tra cứu phiếu mua hàng (BM8 — hiển thị đủ 3 trạng thái).](screenshots/5_3_4_danh_sach_phieu_mua.png)

*Hình 5.3.4. Giao diện màn hình Danh sách / Tra cứu phiếu mua hàng (BM8 — hiển thị đủ 3 trạng thái).*

#### b. Bảng mô tả các đối tượng

| STT | Tên | Kiểu | Ràng buộc | Chức năng |
|---|---|---|---|---|
| 1 | Tiêu đề màn hình & mô tả | Label | Hiển thị cho cả 3 vai trò | Hiển thị 'Danh sách phiếu mua hàng' và chú thích chỉ phiếu đã duyệt mới tăng tồn kho. |
| 2 | Nút '+ Lập phiếu mua' | Button / Link | Chỉ hiển thị với vai trò Nhân viên kho (NhanVienKho) | Chuyển sang màn hình Lập phiếu mua hàng (/transactions/purchases/create). |
| 3 | Khối thông báo lỗi lọc | ValidationSummary | Hiển thị khi bộ lọc không hợp lệ (ví dụ Từ ngày > Đến ngày) | Hiển thị thông báo nguyên nhân lỗi tìm kiếm. |
| 4 | Từ khóa | TextBox | Tùy chọn | Tìm theo mã phiếu mua, tên nhà cung cấp, số điện thoại nhà cung cấp hoặc tên người lập. |
| 5 | Từ ngày / Đến ngày | DatePicker | Tùy chọn; giới hạn 2000-01-01 đến 2100-12-31; Từ ngày ≤ Đến ngày | Lọc các phiếu mua theo khoảng ngày lập. |
| 6 | Tổng tiền tối thiểu (đ) | TextBox (decimal) | Tùy chọn; số không âm, tối đa 2 chữ số thập phân | Lọc các phiếu mua có tổng giá trị lớn hơn hoặc bằng mức nhập. |
| 7 | Mã nhà cung cấp | TextBox | Tùy chọn; tối đa 20 ký tự | Lọc chính xác theo mã nhà cung cấp (MaNCC). |
| 8 | Trạng thái | ComboBox | Giá trị: Tất cả / Chờ duyệt / Đã duyệt / Từ chối | Lọc phiếu mua theo trạng thái xử lý (khi Quản lý chọn 'Duyệt phiếu mua' từ menu, mặc định chọn sẵn 'Chờ duyệt'). |
| 9 | Nút 'Tra cứu' & 'Xóa bộ lọc' | Button / Link | Submit GET / xóa query string | Thực hiện lọc dữ liệu hoặc đặt lại bộ lọc mặc định. |
| 10 | Bảng 'Kết quả tra cứu' | DataGrid / Table | Sắp xếp mới nhất trước theo NgayLap và SoPhieuMua | Gồm 8 cột: STT, Số phiếu, Ngày lập (dd/MM/yyyy HH:mm), Mã NCC, Nhà cung cấp, Tổng tiền (đ), Trạng thái, Chi tiết. |
| 11 | Nút 'Xem phiếu' trên từng dòng | Link / Button | Hiển thị cho cả 3 vai trò | Mở màn hình Chi tiết phiếu mua hàng (/transactions/purchases/{code}/details). |

#### c. Bảng danh sách biến cố và xử lý tương ứng

| STT | Biến cố | Xử lý |
|---|---|---|
| 1 | Mở màn hình từ menu Tra cứu hoặc menu Duyệt phiếu mua | Xác thực tài khoản; nếu truy cập với ?status=Chờ duyệt thì lọc sẵn các phiếu chờ Quản lý xử lý; ẩn nút '+ Lập phiếu mua' với Quản lý và NV Bán hàng. |
| 2 | Nhấn 'Tra cứu' | Kiểm tra điều kiện lọc (định dạng ngày, Từ ngày ≤ Đến ngày, tổng tiền không âm, trạng thái hợp lệ); truy vấn PurchaseService.SearchAsync và hiển thị danh sách kết quả. |
| 3 | Nhấn 'Xóa bộ lọc' | Tải lại /transactions/purchases không có điều kiện lọc. |
| 4 | NV Kho nhấn '+ Lập phiếu mua' | Điều hướng đến màn hình Lập phiếu mua hàng (Mục 5.3.5). |
| 5 | Nhấn 'Xem phiếu' trên một dòng | Điều hướng đến màn hình Chi tiết và Duyệt / Từ chối phiếu mua hàng (Mục 5.3.6). |

### 5.3.5. Màn hình Lập / Sửa phiếu mua hàng (BM4)

- **Đường dẫn (Route):** `/transactions/purchases/create | /transactions/purchases/{code}/edit`
- **Biểu mẫu / Quy định liên quan:** BM4–QĐ4, Mục 2.1.4, Mục 2.2.5

#### a. Hình ảnh giao diện

![Hình 5.3.5. Giao diện màn hình Lập / Sửa phiếu mua hàng (BM4 — vai trò Nhân viên kho).](screenshots/5_3_5_lap_phieu_mua.png)

*Hình 5.3.5. Giao diện màn hình Lập / Sửa phiếu mua hàng (BM4 — vai trò Nhân viên kho).*

#### b. Bảng mô tả các đối tượng

| STT | Tên | Kiểu | Ràng buộc | Chức năng |
|---|---|---|---|---|
| 1 | Tiêu đề màn hình & nút 'Quay lại danh sách' | Label / Link | Chỉ vai trò Nhân viên kho truy cập được | Hiển thị 'Lập phiếu mua hàng' hoặc 'Sửa phiếu mua hàng' kèm liên kết quay lại danh sách. |
| 2 | Khối thông báo lỗi | ValidationSummary | Hiển thị lỗi validation hoặc xung đột dữ liệu từ máy chủ | Hiển thị đầy đủ danh sách lỗi theo từng dòng sản phẩm hoặc quy tắc nghiệp vụ. |
| 3 | Số phiếu | TextBox | Chỉ đọc (readonly); tự sinh theo định dạng PM... khi mở form mới và giữ nguyên khi gửi lại để chống ghi trùng | Định danh duy nhất cho phiếu mua hàng (SoPhieuMua). |
| 4 | Ngày lập | DatePicker | Chỉ đọc (readonly); cố định ngày hiện tại theo giờ Việt Nam khi lập mới (không lập hồi tố); giữ nguyên ngày cũ khi sửa | Ghi nhận ngày lập chứng từ theo QĐ4. |
| 5 | Nhà cung cấp (*) | ComboBox | Bắt buộc; chỉ cho chọn nhà cung cấp đang có tình trạng 'Đang hợp tác' | Chọn đối tác cung cấp lô hàng cho phiếu mua. |
| 6 | Nút '+ Thêm dòng sản phẩm' | Button | Xử lý phía client bằng voucher-pages.js | Thêm một dòng sản phẩm mới vào bảng chi tiết và tự đánh lại chỉ số dòng. |
| 7 | Bảng 'Chi tiết sản phẩm (*)' | Dynamic Table | Phải có tối thiểu 1 dòng; mỗi MaSP chỉ xuất hiện tối đa 1 lần trên cùng phiếu mua | Mỗi dòng gồm:<br>- Sản phẩm (*) [ComboBox]: chỉ chọn SP 'Đang kinh doanh'.<br>- Loại sản phẩm, ĐVT [Label]: tự động cập nhật khi chọn sản phẩm.<br>- Số lượng (*) [TextBox]: số dương, tối đa 3 số lẻ; đơn vị chiếc chỉ nhận số nguyên.<br>- Đơn giá mua (đ) (*) [TextBox]: số dương, tối đa 2 số lẻ.<br>- Thành tiền (đ) [Label]: tự tính và làm tròn theo mục 2.1.4.<br>- Nút 'Xóa dòng' [Button]: vô hiệu hóa khi chỉ còn 1 dòng. |
| 8 | Tổng tiền dự kiến & Cảnh báo nhập liệu | Label | Tự động cập nhật bằng số học chính xác (BigInt) trong voucher-pages.js | Hiển thị tổng tiền dự kiến của phiếu và cảnh báo sớm khi nhập sai quy tắc ĐVT hoặc lặp mã sản phẩm. |
| 9 | Nút 'Lưu & gửi duyệt' / 'Lưu cập nhật' | Button | Submit HTTP POST kèm AntiForgeryToken | Gửi dữ liệu phiếu mua về máy chủ để kiểm tra và lưu ở trạng thái 'Chờ duyệt'. |
| 10 | Nút 'Đóng' | Link / Button | Không có ràng buộc | Hủy thao tác nhập liệu và quay về danh sách phiếu mua. |

#### c. Bảng danh sách biến cố và xử lý tương ứng

| STT | Biến cố | Xử lý |
|---|---|---|
| 1 | NV Kho mở màn hình Lập phiếu mới | Kiểm tra vai trò NhanVienKho và kiểm tra kỳ kế toán tháng hiện tại còn 'Mở' (nếu đã chốt/khóa thì chuyển về danh sách và báo lỗi). Cấp mã phiếu PM mới và nạp NCC đang hợp tác, SP đang kinh doanh. |
| 2 | NV Kho mở màn hình Sửa phiếu mua | Kiểm tra đúng người lập phiếu, phiếu còn ở trạng thái 'Chờ duyệt' và các kỳ liên quan còn 'Mở'; nạp dữ liệu phiếu hiện tại lên biểu mẫu. |
| 3 | Chọn sản phẩm, nhập số lượng hoặc đơn giá mua | Script voucher-pages.js tự động điền Loại SP, ĐVT, tính thành tiền từng dòng (làm tròn 2 chữ số), cộng tổng tiền dự kiến và cảnh báo sớm nếu số lẻ sai ĐVT hoặc chọn trùng sản phẩm. |
| 4 | Nhấn '+ Thêm dòng sản phẩm' hoặc 'Xóa dòng' | Thêm dòng từ template hoặc xóa dòng đang chọn (chặn xóa nếu chỉ còn 1 dòng), cập nhật lại chỉ số name và tính lại tổng tiền. |
| 5 | Nhấn 'Lưu & gửi duyệt' hoặc 'Lưu cập nhật' | Máy chủ kiểm tra trong giao dịch Serializable: quyền NV Kho, kỳ mở, ngày hợp lệ (không hồi tố), NCC đang hợp tác, SP đang kinh doanh, không lặp MaSP, số lượng phù hợp ĐVT, đơn giá > 0. Lưu phiếu ở trạng thái 'Chờ duyệt' (chưa tăng tồn kho và chưa cập nhật DonGiaMua), chuyển đến trang Chi tiết phiếu mua kèm thông báo thành công. |
| 6 | Nhấn 'Đóng' hoặc 'Quay lại danh sách' | Không lưu dữ liệu đang nhập và quay lại /transactions/purchases. |

### 5.3.6. Màn hình Chi tiết và Duyệt / Từ chối phiếu mua hàng (BM4)

- **Đường dẫn (Route):** `/transactions/purchases/{code}/details`
- **Biểu mẫu / Quy định liên quan:** BM4–QĐ4, Mục 2.2.5

#### a. Hình ảnh giao diện

![Hình 5.3.6. Giao diện màn hình Chi tiết và Duyệt / Từ chối phiếu mua hàng (BM4 — vai trò Quản lý).](screenshots/5_3_6_chi_tiet_duyet_phieu_mua.png)

*Hình 5.3.6. Giao diện màn hình Chi tiết và Duyệt / Từ chối phiếu mua hàng (BM4 — vai trò Quản lý).*

#### b. Bảng mô tả các đối tượng

| STT | Tên | Kiểu | Ràng buộc | Chức năng |
|---|---|---|---|---|
| 1 | Tiêu đề chứng từ & Thanh thao tác | Header / Button Group | Ẩn khi in A4 (no-print) | Hiển thị số phiếu và các nút: 'Sửa phiếu mua' (chỉ NV Kho là người lập khi Chờ duyệt & kỳ mở), 'In phiếu' (mọi vai trò), 'Quay lại danh sách'. |
| 2 | Tiêu đề cửa hàng bản in | Label (print-only) | Chỉ hiển thị khi in A4 | Hiển thị tên cửa hàng 'SevenTeen Jewellers' ở đầu phiếu in. |
| 3 | Khối thông tin đầu phiếu mua | Read-only Fields | Dữ liệu đọc từ PHIEUMUAHANG và NHACUNGCAP | Hiển thị: Số phiếu, Ngày lập, Nhà cung cấp (Tên + Mã), SĐT, Địa chỉ hiện tại, Người lập (Họ tên + Mã NV), Trạng thái xử lý; bổ sung Người xử lý (Họ tên + Mã NV), Ngày xử lý và Lý do từ chối khi phiếu đã xử lý; kèm ghi chú giải thích nếu phiếu Chờ duyệt bị khóa do kỳ đã chốt/khóa. |
| 4 | Bảng chi tiết hàng nhập | DataGrid / Table | Chỉ đọc; gồm 7 cột + dòng tổng chân bảng | Hiển thị: STT, Sản phẩm (Mã — Tên), Loại SP hiện tại, ĐVT, SL, Đơn giá mua (đ), Thành tiền (đ) và dòng Tổng tiền (đ). Nhân viên bán hàng chỉ thấy đến cột SL. |
| 5 | Khung 'Xử lý phiếu mua' | Section / Panel | Chỉ hiển thị với vai trò Quản lý (QuanLy) khác người lập, khi phiếu đang ở trạng thái 'Chờ duyệt' và các kỳ liên quan còn 'Mở'; ẩn khi in | Chứa các thao tác phê duyệt hoặc từ chối phiếu mua của Quản lý. |
| 6 | Nút 'Duyệt phiếu mua' | Button | Submit HTTP POST tới /approve kèm AntiForgeryToken và hộp thoại xác nhận | Phê duyệt phiếu mua, tăng tồn kho và cập nhật đơn giá mua hiện hành của sản phẩm. |
| 7 | Lý do từ chối (*) | TextArea | Bắt buộc khi từ chối; không được chỉ chứa khoảng trắng; tối đa 255 ký tự | Ghi rõ nguyên nhân Quản lý không duyệt phiếu mua. |
| 8 | Nút 'Từ chối phiếu mua' | Button | Submit HTTP POST tới /reject kèm AntiForgeryToken | Chuyển phiếu mua sang trạng thái 'Từ chối' và lưu lý do. |

#### c. Bảng danh sách biến cố và xử lý tương ứng

| STT | Biến cố | Xử lý |
|---|---|---|
| 1 | Mở màn hình chi tiết phiếu mua | Nạp thông tin phiếu, chi tiết dòng, thông tin NCC và danh mục sản phẩm; kiểm tra điều kiện hiển thị nút 'Sửa phiếu mua' (NV Kho lập phiếu) và khung 'Xử lý phiếu mua' (Quản lý khác người lập). |
| 2 | Quản lý nhấn 'Duyệt phiếu mua' | Hiển thị hộp thoại xác nhận ('Xác nhận duyệt phiếu mua và nhập kho?'). Khi xác nhận, máy chủ mở giao dịch Serializable, khóa bản ghi phiếu và từng sản phẩm (UPDLOCK, HOLDLOCK), kiểm tra lại quyền Quản lý đang làm việc, khác người lập, trạng thái còn Chờ duyệt, kỳ mở, NCC còn hợp tác, SP còn kinh doanh. Nếu hợp lệ: cập nhật TrangThaiXuLy = 'Đã duyệt', MaNV_XuLy, NgayXuLy, cộng SoLuongTon và cập nhật DonGiaMua đúng 1 lần trong cùng giao dịch; nếu có bất kỳ lỗi nào thì hủy toàn bộ giao dịch. |
| 3 | Quản lý nhập lý do và nhấn 'Từ chối phiếu mua' | Kiểm tra lý do không rỗng và ≤ 255 ký tự, quyền Quản lý khác người lập, trạng thái còn Chờ duyệt và kỳ mở. Cập nhật TrangThaiXuLy = 'Từ chối', lưu MaNV_XuLy, NgayXuLy, LyDoXuLy; không thay đổi tồn kho hoặc giá mua. |
| 4 | NV Kho nhấn 'Sửa phiếu mua' | Điều hướng tới /transactions/purchases/{code}/edit (Mục 5.3.5). |
| 5 | Nhấn 'In phiếu' | Gọi window.print() để in bản phiếu mua A4 (tự ẩn thanh điều hướng, khung xử lý và các nút bấm). |
| 6 | Nhấn 'Quay lại danh sách' | Quay lại màn hình Danh sách phiếu mua hàng (/transactions/purchases). |

### 5.3.7. Màn hình Danh sách / Tra cứu phiếu bán hàng (BM9)

- **Đường dẫn (Route):** `/transactions/sales`
- **Biểu mẫu / Quy định liên quan:** BM9, Mục 2.2.10, QĐ5

#### a. Hình ảnh giao diện

![Hình 5.3.7. Giao diện màn hình Danh sách / Tra cứu phiếu bán hàng (BM9 — vai trò Nhân viên bán hàng).](screenshots/5_3_7_danh_sach_phieu_ban.png)

*Hình 5.3.7. Giao diện màn hình Danh sách / Tra cứu phiếu bán hàng (BM9 — vai trò Nhân viên bán hàng).*

#### b. Bảng mô tả các đối tượng

| STT | Tên | Kiểu | Ràng buộc | Chức năng |
|---|---|---|---|---|
| 1 | Tiêu đề màn hình & mô tả | Label | Hiển thị cho cả 3 vai trò | Hiển thị 'Danh sách phiếu bán hàng' và mô tả tra cứu phiếu bán đã ghi nhận. |
| 2 | Nút '+ Lập phiếu bán' | Button / Link | Chỉ hiển thị với vai trò Nhân viên bán hàng (NhanVienBanHang) | Điều hướng tới màn hình Lập phiếu bán hàng (/transactions/sales/create). |
| 3 | Khối thông báo lỗi lọc | ValidationSummary | Hiển thị khi dữ liệu bộ lọc sai định dạng | Thông báo lỗi ngày lọc, số tiền lọc hoặc phương thức thanh toán không hợp lệ. |
| 4 | Từ khóa | TextBox | Tùy chọn | Tìm kiếm theo số phiếu bán hoặc tên khách hàng. |
| 5 | Từ ngày / Đến ngày | DatePicker | Tùy chọn; 2000-01-01 đến 2100-12-31; Từ ngày ≤ Đến ngày | Lọc danh sách phiếu bán theo khoảng ngày lập. |
| 6 | Tổng tiền tối thiểu (đ) | TextBox (decimal) | Tùy chọn; số không âm, tối đa 2 chữ số thập phân | Lọc các phiếu bán có tổng tiền lớn hơn hoặc bằng ngưỡng nhập. |
| 7 | Phương thức thanh toán | ComboBox | Giá trị: Tất cả / Tiền mặt / Chuyển khoản | Lọc phiếu bán theo hình thức thanh toán. |
| 8 | Nút 'Tra cứu' & 'Xóa bộ lọc' | Button / Link | Submit GET / xóa query string | Thực hiện tìm kiếm hoặc đặt lại bộ lọc về mặc định. |
| 9 | Bảng 'Kết quả tra cứu' | DataGrid / Table | Sắp xếp mới nhất trước theo NgayLap | Gồm 8 cột: STT, Số phiếu, Ngày lập (dd/MM/yyyy HH:mm), Khách hàng (hiển thị 'Khách lẻ' nếu trống), Tổng tiền (đ), Thanh toán, Chi tiết. |
| 10 | Nút 'Xem phiếu' trên từng dòng | Link / Button | Hiển thị cho cả 3 vai trò | Mở màn hình Chi tiết phiếu bán hàng (/transactions/sales/{code}/details). |

#### c. Bảng danh sách biến cố và xử lý tương ứng

| STT | Biến cố | Xử lý |
|---|---|---|
| 1 | Mở màn hình /transactions/sales | Xác thực phiên làm việc; truy vấn SaleService.SearchAsync để hiển thị danh sách phiếu bán; chỉ hiển thị nút '+ Lập phiếu bán' cho vai trò Nhân viên bán hàng. |
| 2 | Nhập điều kiện lọc và nhấn 'Tra cứu' | Kiểm tra tính hợp lệ của ngày, tổng tiền tối thiểu và phương thức thanh toán; trả về danh sách khớp tiêu chí hoặc thông báo 'Không có phiếu phù hợp.'. |
| 3 | Nhấn 'Xóa bộ lọc' | Xóa các tham số lọc và tải lại toàn bộ danh sách phiếu bán. |
| 4 | NV Bán hàng nhấn '+ Lập phiếu bán' | Chuyển sang màn hình Lập phiếu bán hàng (Mục 5.3.8). |
| 5 | Nhấn 'Xem phiếu' trên một dòng | Chuyển sang màn hình Chi tiết và In phiếu bán hàng (Mục 5.3.9). |

### 5.3.8. Màn hình Lập phiếu bán hàng (BM5)

- **Đường dẫn (Route):** `/transactions/sales/create`
- **Biểu mẫu / Quy định liên quan:** BM5–QĐ5, Mục 2.1.4, Mục 2.2.6

#### a. Hình ảnh giao diện

![Hình 5.3.8. Giao diện màn hình Lập phiếu bán hàng (BM5 — vai trò Nhân viên bán hàng).](screenshots/5_3_8_lap_phieu_ban.png)

*Hình 5.3.8. Giao diện màn hình Lập phiếu bán hàng (BM5 — vai trò Nhân viên bán hàng).*

#### b. Bảng mô tả các đối tượng

| STT | Tên | Kiểu | Ràng buộc | Chức năng |
|---|---|---|---|---|
| 1 | Tiêu đề màn hình & nút 'Quay lại danh sách' | Label / Link | Chỉ vai trò Nhân viên bán hàng truy cập được | Hiển thị 'Lập phiếu bán hàng', ghi chú có hiệu lực ngay khi lưu & thanh toán đủ, kèm nút quay lại. |
| 2 | Khối thông báo lỗi | ValidationSummary | Hiển thị lỗi validation, thiếu tồn kho hoặc lỗi thanh toán từ máy chủ | Thông báo rõ nguyên nhân để nhân viên điều chỉnh. |
| 3 | Số phiếu | TextBox | Chỉ đọc (readonly); tự sinh theo định dạng PB... khi mở form mới | Định danh duy nhất cho phiếu bán (SoPhieuBan), chống trừ tồn lặp khi gửi lại. |
| 4 | Ngày lập | DatePicker | Chỉ đọc (readonly); cố định ngày hiện tại theo giờ Việt Nam | Ghi nhận ngày lập hóa đơn bán hàng. |
| 5 | Tên khách hàng | TextBox | Tùy chọn; tối đa 100 ký tự; để trống hiểu là 'Khách lẻ' | Ghi nhận tên khách hàng tại thời điểm mua. |
| 6 | Phương thức thanh toán (*) | ComboBox | Bắt buộc; 2 giá trị: Tiền mặt / Chuyển khoản | Xác định hình thức thanh toán và ràng buộc số tiền nhận. |
| 7 | Nút '+ Thêm dòng sản phẩm' | Button | Xử lý client bằng voucher-pages.js | Thêm dòng chọn sản phẩm mới vào bảng chi tiết. |
| 8 | Bảng 'Chi tiết sản phẩm (*)' | Dynamic Table | Phải có tối thiểu 1 dòng; tổng số lượng mỗi mã SP không vượt tồn hiện tại | Mỗi dòng gồm:<br>- Sản phẩm (*) [ComboBox]: chỉ sản phẩm 'Đang kinh doanh'.<br>- Loại sản phẩm, ĐVT, Tồn hiện tại [Label]: tự động hiển thị khi chọn SP.<br>- Số lượng (*) [TextBox]: số dương, đúng quy tắc ĐVT (chiếc nguyên; đơn vị đo tối đa 3 số lẻ).<br>- Đơn giá (đ) [Label]: tự tính từ DonGiaMua × (1 + PhanTramLoiNhuan), không cho sửa tay.<br>- Thành tiền (đ) [Label]: tự tính và làm tròn theo mục 2.1.4.<br>- Nút 'Xóa dòng' [Button]: vô hiệu hóa khi chỉ còn 1 dòng. |
| 9 | Tổng tiền dự kiến | Label | Tự động cộng tổng các dòng đã làm tròn | Hiển thị tổng số tiền khách cần thanh toán. |
| 10 | Số tiền nhận (đ) (*) & Nút 'Nhận đúng tổng tiền' | TextBox / Button | Bắt buộc; không âm, tối đa 2 số lẻ. Tiền mặt: ≥ Tổng tiền; Chuyển khoản: = Tổng tiền | Nhập số tiền khách thanh toán hoặc điền nhanh đúng bằng tổng tiền dự kiến. |
| 11 | Tiền thừa dự kiến & Cảnh báo nhập liệu | Label | Tự tính = Số tiền nhận − Tổng tiền (khi hợp lệ) | Hiển thị tiền trả lại khách và cảnh báo sớm khi vượt tồn, sai ĐVT hoặc sai thanh toán. |
| 12 | Nút 'Lưu phiếu bán' & Nút 'Đóng' | Button / Link | Submit HTTP POST kèm AntiForgeryToken | Ghi nhận phiếu bán, giảm tồn kho ngay lập tức hoặc đóng biểu mẫu không lưu. |

#### c. Bảng danh sách biến cố và xử lý tương ứng

| STT | Biến cố | Xử lý |
|---|---|---|
| 1 | NV Bán hàng mở màn hình lập phiếu bán | Kiểm tra vai trò NhanVienBanHang và kỳ hiện tại còn 'Mở'; cấp mã PB mới và nạp danh sách sản phẩm đang kinh doanh kèm tồn hiện tại và đơn giá bán dự kiến. |
| 2 | Chọn sản phẩm, nhập số lượng, đổi PTTT hoặc nhập số tiền nhận | Script voucher-pages.js tự động hiển thị Loại SP, ĐVT, Tồn hiện tại, Đơn giá bán; tính Thành tiền, Tổng tiền dự kiến và Tiền thừa; cảnh báo nếu số lẻ sai ĐVT, cộng dồn vượt tồn hoặc số tiền nhận không hợp lệ. |
| 3 | Nhấn 'Nhận đúng tổng tiền' | Tự động điền giá trị Tổng tiền dự kiến (khi toàn bộ dòng hợp lệ) vào ô Số tiền nhận và tính lại Tiền thừa = 0,00 đ. |
| 4 | Nhấn '+ Thêm dòng sản phẩm' hoặc 'Xóa dòng' | Thêm hoặc xóa dòng chi tiết và cập nhật lại tổng tiền. |
| 5 | Nhấn 'Lưu phiếu bán' | Máy chủ mở giao dịch Serializable, khóa dòng sản phẩm theo thứ tự MaSP (UPDLOCK, HOLDLOCK), kiểm tra lại quyền, kỳ mở, SP đang kinh doanh, quy tắc ĐVT, cộng dồn tổng SL theo từng MaSP ≤ SoLuongTon, tính lại đơn giá bán và tổng tiền, kiểm tra thanh toán (Tiền mặt ≥ Tổng tiền; Chuyển khoản = Tổng tiền). Lưu PHIEUBANHANG + CT_PHIEUBANHANG và trừ SoLuongTon trong cùng 1 giao dịch (không cần duyệt). Nếu thiếu tồn hoặc xung đột thì rollback toàn bộ và báo lỗi; nếu thành công chuyển đến Chi tiết phiếu bán. |
| 6 | Nhấn 'Đóng' hoặc 'Quay lại danh sách' | Hủy biểu mẫu và quay về /transactions/sales. |

### 5.3.9. Màn hình Chi tiết và In phiếu bán hàng (BM5)

- **Đường dẫn (Route):** `/transactions/sales/{code}/details`
- **Biểu mẫu / Quy định liên quan:** BM5–QĐ5

#### a. Hình ảnh giao diện

![Hình 5.3.9. Giao diện màn hình Chi tiết phiếu bán hàng (BM5).](screenshots/5_3_9_chi_tiet_phieu_ban.png)

*Hình 5.3.9. Giao diện màn hình Chi tiết phiếu bán hàng (BM5).*

#### b. Bảng mô tả các đối tượng

| STT | Tên | Kiểu | Ràng buộc | Chức năng |
|---|---|---|---|---|
| 1 | Tiêu đề cửa hàng bản in | Label (print-only) | Chỉ hiển thị khi in A4 | Hiển thị tên cửa hàng 'SevenTeen Jewellers' trên bản in hóa đơn. |
| 2 | Tiêu đề chứng từ & Thanh thao tác | Header / Button Group | Ẩn khi in A4; phiếu bán hoàn tất không có nút Sửa/Hủy/Duyệt theo QĐ5 | Hiển thị số phiếu, nút 'In phiếu' và nút 'Quay lại danh sách'. |
| 3 | Khối thông tin đầu phiếu bán | Read-only Fields | Đọc từ PHIEUBANHANG | Hiển thị: Số phiếu, Ngày lập (dd/MM/yyyy HH:mm), Khách hàng (hoặc 'Khách lẻ'), Người lập (Họ tên + Mã NV), Phương thức thanh toán (Tiền mặt / Chuyển khoản), Trạng thái ('Đã ghi nhận'). |
| 4 | Bảng chi tiết sản phẩm bán | DataGrid / Table | Chỉ đọc; 7 cột + dòng tổng tiền | Hiển thị: STT, Sản phẩm (Mã — Tên), Loại SP hiện tại, ĐVT hiện tại, SL, Đơn giá bán (đ) đã chốt, Thành tiền (đ) và dòng Tổng tiền (đ). |
| 5 | Khối thông tin thanh toán | Read-only Fields | Tính từ SoTienNhan và TongTien đã lưu | Hiển thị 'Số tiền nhận' và 'Tiền thừa'. |
| 6 | Nút 'In phiếu' | Button | Gọi window.print() | Mở hộp thoại in khổ A4 theo định dạng biểu mẫu BM5. |
| 7 | Nút 'Quay lại danh sách' | Link | Không có ràng buộc | Quay lại danh sách phiếu bán hàng (/transactions/sales). |

#### c. Bảng danh sách biến cố và xử lý tương ứng

| STT | Biến cố | Xử lý |
|---|---|---|
| 1 | Mở màn hình chi tiết phiếu bán (hoặc tự chuyển sau khi lưu phiếu mới) | Xác thực đăng nhập; tải thông tin đầu phiếu, các dòng chi tiết đã chốt đơn giá và thông tin danh mục sản phẩm để hiển thị. |
| 2 | Nhấn 'In phiếu' | Kích hoạt hộp thoại in trình duyệt (window.print()); CSS @media print tự động hiển thị tiêu đề SevenTeen Jewellers và ẩn thanh điều hướng, nút thao tác. |
| 3 | Nhấn 'Quay lại danh sách' | Quay lại /transactions/sales. |

### 5.3.10. Màn hình Đăng nhập hệ thống (Phần chia sẻ chung — phối hợp Đức Bảo & Viễn)

- **Đường dẫn (Route):** `/Account/Login`
- **Biểu mẫu / Quy định liên quan:** YCHT05

#### a. Hình ảnh giao diện

![Hình 5.3.10. Giao diện màn hình Đăng nhập hệ thống SevenTeen Jewellers.](screenshots/5_3_10_dang_nhap.png)

*Hình 5.3.10. Giao diện màn hình Đăng nhập hệ thống SevenTeen Jewellers.*

#### b. Bảng mô tả các đối tượng

| STT | Tên | Kiểu | Ràng buộc | Chức năng |
|---|---|---|---|---|
| 1 | Khối giới thiệu thương hiệu (bên trái) | Visual Panel | Hiển thị cố định ở giao diện độc lập (StandaloneLayout) | Hiển thị nhãn nhóm, tiêu đề đề tài và hình ảnh trưng bày trang sức SevenTeen Jewellers. |
| 2 | Khối thông báo lỗi đăng nhập | ValidationSummary / Alert | Hiển thị khi sai tài khoản, mật khẩu hoặc tài khoản đã nghỉ việc | Thông báo chung không để lộ chi tiết tồn tại tài khoản ('Tên đăng nhập hoặc mật khẩu không đúng, hoặc tài khoản không còn hoạt động.'). |
| 3 | Tên đăng nhập (*) | TextBox | Bắt buộc; tối đa 50 ký tự; không tự động viết hoa | Nhập tài khoản nội bộ được Quản lý cấp. |
| 4 | Mật khẩu (*) | PasswordBox | Bắt buộc; tối đa 128 ký tự; ẩn ký tự nhập | Nhập mật khẩu xác thực (đối chiếu với chuỗi băm trong bảng NGUOIDUNG). |
| 5 | Nút 'Đăng nhập' | Button | Submit HTTP POST kèm AntiForgeryToken và giới hạn tần suất (Rate Limiting 'login') | Gửi thông tin xác thực tới AccountController.Login. |

#### c. Bảng danh sách biến cố và xử lý tương ứng

| STT | Biến cố | Xử lý |
|---|---|---|
| 1 | Mở ứng dụng khi chưa đăng nhập | Hệ thống chuyển hướng tới /Account/Login (lưu ReturnUrl nếu người dùng truy cập URL nội bộ trước đó); nếu đã đăng nhập thì chuyển thẳng sang /Account/Index. |
| 2 | Nhập thông tin và nhấn 'Đăng nhập' | Kiểm tra hợp lệ dữ liệu, xác thực tên đăng nhập, mật khẩu băm và tình trạng 'Đang làm việc' tại AccountAuthenticationService. Nếu hợp lệ thì cấp Cookie xác thực server-side (chứa MaNV, TenNV, VaiTro, PasswordVersion) và chuyển về ReturnUrl hoặc Tổng quan (/Account/Index); nếu sai thì hiển thị thông báo lỗi. |

### 5.3.11. Màn hình Tổng quan theo vai trò (Phần chia sẻ chung — phối hợp Đức Bảo & Viễn)

- **Đường dẫn (Route):** `/Account/Index`
- **Biểu mẫu / Quy định liên quan:** YCHT05, BM13, BM14

#### a. Hình ảnh giao diện

![Hình 5.3.11. Giao diện màn hình Tổng quan sau đăng nhập (Dashboard vai trò Quản lý).](screenshots/5_3_11_tong_quan.png)

*Hình 5.3.11. Giao diện màn hình Tổng quan sau đăng nhập (Dashboard vai trò Quản lý).*

#### b. Bảng mô tả các đối tượng

| STT | Tên | Kiểu | Ràng buộc | Chức năng |
|---|---|---|---|---|
| 1 | Thanh tiêu đề & Điều hướng chính (_Layout) | Navigation Bar | Hiển thị nhóm menu đúng theo vai trò đã đăng nhập | Gồm logo thương hiệu, menu thả xuống tài khoản (Tài khoản của bạn, Đổi mật khẩu, Đăng xuất) và các nhóm điều hướng: Tổng quan, Lập chứng từ (NV Bán/NV Kho), Duyệt và xác nhận (Quản lý), Tra cứu (3 vai trò), Danh mục / Xem danh mục (3 vai trò), Báo cáo (Quản lý & NV Kho), Hệ thống (Quản lý). |
| 2 | Tiêu đề chào mừng & Nhãn trạng thái kỳ | Label / Badge | Tiêu đề đổi theo vai trò: Tổng quan cửa hàng / kho hàng / bán hàng; nhãn kỳ hiển thị với Quản lý | Hiển thị tên nhân viên, tháng/ngày hiện tại và trạng thái kỳ báo cáo hiện hành (Mở / Đã chốt / Đã khóa). |
| 3 | Các thẻ chỉ số tổng quan (KPI Cards) | Metric Cards | Truy vấn trực tiếp từ SQL Server qua DashboardPageQuery, không dùng số cứng | Gồm 4 chỉ số theo vai trò:<br>- Quản lý: Doanh thu bán hàng tháng, Doanh thu dịch vụ thực thu tháng, Phiếu mua chờ duyệt, Kiểm kê chờ xác nhận.<br>- NV Bán hàng: Phiếu bán của mình trong tháng, Phiếu dịch vụ của mình trong tháng, Hạng mục chưa giao, Số dư dịch vụ còn phải thu của mình.<br>- NV Kho: Số mã SP đang kinh doanh, Số mã SP hết hàng, Phiếu mua của mình chờ duyệt, Kiểm kê của mình chờ xác nhận. |
| 4 | Khối 'Thao tác nhanh' | Action Link Grid | Gồm 4 lối tắt đúng theo nghiệp vụ chính của vai trò | Điều hướng nhanh tới các chức năng thường dùng nhất của từng vai trò. |

#### c. Bảng danh sách biến cố và xử lý tương ứng

| STT | Biến cố | Xử lý |
|---|---|---|
| 1 | Tải màn hình Tổng quan (/Account/Index) | DashboardPageQuery kiểm tra tài khoản còn đang làm việc, tổng hợp đúng 4 chỉ số từ SQL Server theo vai trò hiện hành (riêng Quản lý dùng cùng nguồn truy vấn BM14) và hiển thị các lối tắt phù hợp. |
| 2 | Chọn mục trên thanh điều hướng hoặc khối Thao tác nhanh | Chuyển đến màn hình chức năng tương ứng; script ui-shell.js tự đóng các menu thả xuống khác khi mở menu mới hoặc khi nhấn Escape/click ra ngoài. |
| 3 | Chọn 'Đăng xuất' trong menu tài khoản | Gửi HTTP POST /Account/Logout kèm AntiForgeryToken, xóa phiên Cookie và quay về /Account/Login. |

### 5.3.12. Màn hình Quản lý tài khoản nhân viên (Phần chia sẻ chung — phối hợp Đức Bảo & Viễn)

- **Đường dẫn (Route):** `/Account/Users | /AccountAdmin/Create | /AccountAdmin/Edit/{id}`
- **Biểu mẫu / Quy định liên quan:** YCHT05, Mục 4.4.6

#### a. Hình ảnh giao diện

![Hình 5.3.12. Giao diện màn hình Quản lý tài khoản nhân viên (chỉ vai trò Quản lý).](screenshots/5_3_12_quan_ly_tai_khoan.png)

*Hình 5.3.12. Giao diện màn hình Quản lý tài khoản nhân viên (chỉ vai trò Quản lý).*

#### b. Bảng mô tả các đối tượng

| STT | Tên | Kiểu | Ràng buộc | Chức năng |
|---|---|---|---|---|
| 1 | Nút 'Thêm nhân viên' & 'Quay lại tài khoản' | Link / Button | Chỉ vai trò Quản lý truy cập được | Mở biểu mẫu tạo tài khoản mới (/AccountAdmin/Create) hoặc quay về trang Hồ sơ cá nhân. |
| 2 | Bảng 'Tài khoản nhân viên' | DataGrid / Table | Gồm 7 cột; không có chức năng xóa vật lý tài khoản | Hiển thị: Mã nhân viên, Họ và tên, Tên đăng nhập, Vai trò, Tình trạng (Đang làm việc / Đã nghỉ việc), Quyền chuyển ngược trạng thái dịch vụ, Thao tác (nút 'Sửa / phân quyền' chỉ hiện cho nhân viên, tài khoản Quản lý được bảo vệ). |
| 3 | Các trường nhập khi Thêm / Sửa nhân viên | Form Inputs | Mã NV (*, tối đa 20 ký tự [A-Za-z0-9_.-], không sửa sau khi tạo), Họ và tên (*, ≤ 100), Tên đăng nhập (*, ≤ 50, duy nhất), Vai trò (*: chỉ NhanVienBanHang hoặc NhanVienKho), Tình trạng (* khi sửa: Đang làm việc / Đã nghỉ việc), Mật khẩu & Xác nhận mật khẩu (6–128 ký tự; bắt buộc khi tạo mới, khi đổi vai trò hoặc kích hoạt lại; để trống khi ngừng sử dụng) | Cấp mới hoặc cập nhật thông tin, vai trò, mật khẩu và trạng thái làm việc của nhân viên. |
| 4 | Trường ẩn 'Version' | Hidden Input | Chuỗi kiểm tra phiên bản bản ghi (64 ký tự) trên form Sửa | Phát hiện xung đột sửa đồng thời (Optimistic Concurrency), tránh ghi đè dữ liệu cũ. |
| 5 | Nút 'Lưu' / 'Lưu thay đổi' & 'Đóng' | Button / Link | Submit HTTP POST kèm AntiForgeryToken | Lưu tài khoản trong giao dịch Serializable hoặc hủy bỏ quay về /Account/Users. |

#### c. Bảng danh sách biến cố và xử lý tương ứng

| STT | Biến cố | Xử lý |
|---|---|---|
| 1 | Quản lý mở danh sách nhân viên (/Account/Users) | Kiểm tra vai trò QuanLy; tải toàn bộ tài khoản từ bảng NGUOIDUNG sắp xếp theo MaNV. |
| 2 | Quản lý thêm tài khoản nhân viên mới | Kiểm tra mã NV và tên đăng nhập không trùng (kể cả nhân viên đã nghỉ việc), vai trò hợp lệ, mật khẩu khớp và dài 6–128 ký tự; băm mật khẩu bằng PasswordHasher, đặt tình trạng 'Đang làm việc', CoQuyenChuyenNguoc = false và lưu vào CSDL. |
| 3 | Quản lý sửa / đổi vai trò / ngừng sử dụng / kích hoạt lại nhân viên | Kiểm tra Version chống ghi đè, kiểm tra không chỉnh sửa tài khoản Quản lý; nếu chuyển sang 'Đã nghỉ việc' thì xoay vòng mật khẩu ngẫu nhiên để vô hiệu hóa lập tức mọi phiên Cookie cũ; nếu đổi vai trò hoặc kích hoạt lại thì yêu cầu đặt mật khẩu mới. Toàn bộ chứng từ cũ của nhân viên vẫn được giữ nguyên. |
| 4 | Nhân viên bán hàng / NV kho truy cập trực tiếp URL quản lý tài khoản | Máy chủ từ chối và chuyển sang trang /Account/AccessDenied (HTTP 403). |
