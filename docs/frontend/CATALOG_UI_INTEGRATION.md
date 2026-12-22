# Tích hợp giao diện đợt 1 — Danh mục và tra cứu tồn kho

## Nền và phạm vi

- `develop`: e17b0a9a402dc6653cfb72485a01e432b748d81a (PR #7).
- Tham chiếu giao diện Gia Bảo: 05362c76985ad6e6c4c9a3edf41a197cfbe24edd.
- Đối chiếu `Nhom17QLKDVBĐQ_6.docx` (BM1/QĐ1, BM2/QĐ2, BM3/QĐ3, BM7/QĐ7, QĐ15, mục 4.4) cùng `ROLE_MATRIX.md` và API/service đã tích hợp. Quyết định đã thống nhất sau V6 (3 vai trò, báo cáo tồn kho, quản lý tài khoản) được giữ nguyên.
- Không merge toàn bộ nhánh prototype. Dùng CSS `app.css`, lớp layout và phong cách Razor đang có; viết các trang đơn giản theo dữ liệu thật, không chép `InMemoryPreviewStore` hoặc quyền mô phỏng. Không sửa Program, service nghiệp vụ, API, entity, migrations, đăng nhập hay các trang tài khoản/báo cáo hiện có.
- Cả ba vai trò được đọc danh mục và tra cứu tồn hiện hành; chỉ Quản lý được ghi. Mọi ghi qua service thật và yêu cầu antiforgery, kiểm tra role tại Controller lẫn service. Mã sửa lấy từ route, tồn và thông tin người thao tác không nhận từ form.

## Màn hình

| Đường dẫn | Nội dung |
|---|---|
| `/catalog/products` | Sản phẩm; mã, tên, loại, ĐVT, giá mua, lợi nhuận, giá bán, tồn, tình trạng. |
| `/catalog/types` | Loại sản phẩm, ĐVT, tỷ lệ lợi nhuận. |
| `/catalog/units` | Đơn vị tính, quy tắc số lượng lẻ. |
| `/catalog/suppliers` | Nhà cung cấp, địa chỉ, SĐT, tình trạng. |
| `/catalog/services` | Danh mục dịch vụ, đơn giá cơ bản, tình trạng. |
| `/stock-lookup` | Tra cứu tồn hiện tại theo mã/tên, loại, còn/hết hàng; không phải báo cáo tháng. |

Mỗi danh mục có danh sách/tra cứu, thêm và sửa. Xóa chỉ khi chưa liên kết theo service đã tích hợp; nút vô hiệu khi DTO báo đang dùng hoặc sản phẩm còn tồn. Khi đã phát sinh chứng từ, quản lý sửa tình trạng sang ngừng sử dụng thay vì xóa. Đơn vị và loại không có cột tình trạng trong schema. Mã sản phẩm, loại, đơn vị và NCC sinh tự động bằng service; mã dịch vụ nhập khi tạo, không sửa. Giá mua mới có thể 0; tồn mới luôn bằng 0. Giá mua đã phát sinh giao dịch bị khóa trên form và được kiểm tra lại ở service; không thay đổi đơn vị đã có chứng từ. Tiền hiển thị 2 số thập phân, nhập không dùng dấu phân nhóm; tỷ lệ lợi nhuận trên form là %, chuyển đúng về tỷ lệ trong DB (10% = 0.10, 10,25% = 0.1025). Các ảnh, bảo hành, chất liệu, 3D và mô tả ngoài schema không đưa vào form.

## Rà soát tích hợp các đợt sau (chưa triển khai trong gói này)

- Mua: kho tạo/sửa phiếu của mình đang chờ duyệt; mọi phiếu mua đều cần quản lý duyệt hoặc từ chối, chỉ duyệt làm tăng tồn và cập nhật giá mua; không mang thao tác hủy không có API.
- Bán: nhân viên bán hàng tạo và thanh toán đủ; giảm tồn khi lưu, không duyệt/sửa/hủy chứng từ đã lưu. Hiển thị tồn khả dụng, giá tính từ loại sản phẩm, tiền nhận và thừa; không thêm SĐT bắt buộc vào phiếu bán khi DB/V6 không có trường này.
- Dịch vụ: nhân viên bán hàng tạo phiếu, thu thực tế và giao từng dòng. Thêm mô tả món đồ/tình trạng tiếp nhận (QĐ6) nếu nhận giữ, phương thức thanh toán, lịch sử thu, lịch sử tình trạng, quyền chuyển ngược theo QĐ11. Không duyệt hoặc sửa/hủy theo prototype. Tỷ lệ trả trước đọc từ THAMSO, không hardcode.
- Tra cứu phiếu bán: BM9/mục 2.2 tương ứng theo mã, ngày, tên khách; phiếu dịch vụ BM10 theo mã, ngày, tên/SĐT, tình trạng. Có thể hiển thị chứng từ theo truy vấn; không coi trùng tên là cùng một người. V6 không đặc tả bảng KHACHHANG, phiếu bán không lưu SĐT; không thêm bảng/cột chỉ để phục vụ trang lịch sử mô phỏng. Nếu cần định danh liên thông chính xác theo yêu cầu mới, xem xét riêng và đồng bộ báo cáo/DB.
- Kiểm kê QĐ12: thời điểm hiện tại, ghi lý do khi lệch, quản lý xác nhận khác người lập, không tự điều chỉnh tồn; không mở kiểm kê hồi tố.
- Báo cáo: giữ `/reports/inventory` đã tích hợp; kho lập, quản lý xem, bán hàng không truy cập. BM14 theo tháng, ngày có giao dịch, tiền bán và dịch vụ thực thu; không nhóm theo trạng thái duyệt. Chốt rồi khóa kỳ chung; không mở lại.
- Quy định: đơn vị, loại/lợi nhuận, dịch vụ/đơn giá, tỷ lệ trả trước; không thêm hotline/thuế/ngưỡng tồn chưa có dữ liệu. Menu và dashboard chỉ hiện chức năng đã nối; không để nút giả.
- Hoàn thiện báo cáo Word sau khi code ổn định như đã hẹn; cập nhật ảnh thực tế, 3 vai trò, quyền tồn kho, tài khoản, QĐ15 và các khác biệt đã chốt. Gói này không sửa Word.

## Kiểm thử

8 SQL integration tests mới trong `CatalogPageIntegrationTests.cs`. Dùng `AuthWebFactory` và cơ sở dữ liệu tạm `JewelryStore_Test_<GUID>` qua `TestDatabaseGuard`; không sửa `JewelryStore_Dev` khi chạy tests. Kiểm tra đăng nhập, menu và truy cập trực tiếp, chống POST không token, cấm nhân viên ghi, tạo sản phẩm tồn 0, sửa/xóa bản ghi chưa dùng, giữ chứng từ/giá/đơn vị đã có giao dịch, tạo các danh mục, quy đổi phần trăm, lỗi tiền/SĐT/trùng tên.

**Trạng thái:** đọc mã nguồn API/service và đối chiếu tĩnh, kiểm tra blob nền và khả năng áp dụng package. Không có .NET SDK/SQL Server/PowerShell trong môi trường soạn gói, chưa xác nhận compile, Razor render hoặc chạy test. Cần chạy VERIFY trên máy và kiểm tra màn hình thật trước commit/PR. Số ca dự kiến tối thiểu 138 (130 cũ + 8 mới), không bỏ qua ca SQL. Không chạy migrations mới.
