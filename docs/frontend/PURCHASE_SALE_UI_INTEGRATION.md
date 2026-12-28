# Tích hợp giao diện mua và bán

## Phạm vi
- Tạo các trang MVC `/transactions/purchases` và `/transactions/sales`, nối trực tiếp service hiện có. Không dùng InMemoryPreviewStore, không ghi trực tiếp vào database từ giao diện.
- Giữ nguyên schema, migrations, API, xác thực, danh mục và báo cáo tồn kho.
- Bố cục sử dụng layout và CSS chung hiện tại. Không đưa các tính năng ngoài phạm vi vào menu.

## Nghiệp vụ theo quy tắc đã thống nhất
- Kho: lập phiếu mua, sửa phiếu của chính mình khi Chờ duyệt và kỳ liên quan còn mở. Không lập hồi tố. Phiếu mua không có thao tác hủy trong backend hiện tại.
- Quản lý: duyệt/từ chối phiếu mua của người khác; từ chối bắt buộc có lý do. Duyệt cập nhật tồn và giá mua theo giao dịch, đúng một lần.
- Bán hàng: tạo phiếu bán, xem tồn/giá bán, thanh toán đủ, lưu ngay. Không duyệt/sửa/hủy phiếu bán đã ghi nhận. Không yêu cầu SĐT vì BM5 và schema không có trường này; tên khách có thể trống. Tra cứu theo mã hoặc tên khách hàng, không suy đoán danh tính khách trùng tên.
- Cả ba vai trò xem danh sách, chi tiết chứng từ theo quyền đọc hiện có. Kiểm tra quyền ở controller và service. POST yêu cầu antiforgery.
- Số lượng tối đa ba chữ số lẻ, tiền hai chữ số lẻ. JS tính dự kiến bằng số nguyên BigInt; backend vẫn là nguồn quyết định cuối cùng. Mã phiếu giữ nguyên khi lỗi hoặc gửi lại. Khi mở qua ngày mới, mở biểu mẫu mới.
- Loại sản phẩm, ĐVT và địa chỉ NCC trên phiếu lấy từ danh mục hiện tại (ghi nhãn tương ứng); đơn giá và số lượng lấy từ chứng từ. Không tuyên bố đã lưu snapshot tên/loại/địa chỉ lịch sử khi DB không có cột đó.

## Nghiệm thu thủ công
1. Quản lý tạo sản phẩm thử tồn 0, giá mua 0, loại có lợi nhuận 10%; chọn nhà cung cấp đang hoạt động. Không dùng dữ liệu nghiệp vụ thật để kiểm thử.
2. Kho nhập 10 chiếc, đơn giá 100.000 đ. Sau lưu phiếu Chờ duyệt, tồn vẫn 0. Sửa số lượng nếu muốn, trả lại 10 trước khi duyệt. Kho khác không sửa được.
3. Quản lý xem phiếu chờ, duyệt. Tồn 10, giá mua 100.000 đ. Mở lại phiếu không còn nút duyệt. Thử phiếu riêng bị từ chối có lý do, không đổi tồn.
4. Bán hàng chọn sản phẩm, giá bán 110.000 đ, bán 2 chiếc, tiền nhận 250.000 đ. Tổng 220.000 đ, tiền thừa 30.000 đ, tồn 8. Thử bán vượt tồn hoặc nhận thiếu tiền bị chặn, không lưu phiếu.
5. Mở báo cáo tồn kho tháng đang mở: lượng mua 10, lượng bán 2, tồn cuối 8 nếu sản phẩm thử không có giao dịch khác. Không chốt kỳ đang dùng để test.
6. Xem lại phiếu bán bằng tên khách; không có nút gửi duyệt/sửa/hủy. Kiểm tra quyền trực tiếp của cả ba vai trò. Thử in phiếu.

## Kiểm thử
Thêm tám ca SQL/HTTP vào bộ kiểm thử hiện có: quyền, mã phiếu và duyệt đúng một lần, sửa phiếu, từ chối, bán và tra cứu tên khách, bán không hợp lệ/chống lặp, số lẻ và làm tròn, CSRF. Dự kiến 146 ca nếu nền đã đủ 138. Không bỏ qua các SQL test. Chưa chạy .NET/SQL Server trong môi trường tạo gói; cần chạy VERIFY trên máy nhóm và CI trước merge.
