# Tích hợp giao diện dịch vụ (BM6, BM10, BM11)

Nền: `develop` sau PR #9, commit `5e864858b51333f4740bac742bb995dc7325ab8f`.

## Phạm vi

- Giữ nguyên CSS và bố cục menu hiện tại. Bổ sung `ServicePagesController` và Razor Views, không chép lớp Preview, không đổi các API hiện hành. Tất cả nghiệp vụ ghi gọi `IServiceOrderService` / `IServicePaymentService`; lấy danh mục và cấu hình qua `IServiceCatalogService`.
- GET `/service-vouchers`: BM10, danh sách phiếu. Lọc theo mã phiếu, tên hoặc số điện thoại lưu trong phiếu, ngày lập, tình trạng. GET `/service-vouchers/status`: BM11, mỗi dòng dịch vụ riêng, lọc tình trạng Chưa giao/Đã giao, xem chi tiết để thao tác. Không gộp người trùng tên thành khách hàng duy nhất; không thêm bảng khách hàng. Tra cứu phiếu bán đã nối ở đợt trước theo tên.
- GET/POST `/service-vouchers/create`: BM6, chỉ NV bán hàng. Mã phiếu DV và mã thu trả trước TD giữ nguyên khi POST lỗi; ngày lập do hệ thống quy định. Mỗi hạng mục có loại dịch vụ, giá cơ bản, chi phí riêng, giá được tính, số lượng nguyên, thành tiền, trả trước, còn lại lúc lập, ngày giao, mô tả đồ nhận giữ, tình trạng tiếp nhận, ghi chú. Khi nhận giữ đồ số lượng bằng 1, cần đủ mô tả và tình trạng. Không nhận giữ thì để trống cả hai.
- Tỷ lệ trả trước lấy từ THAMSO, giá lấy từ danh mục đang hoạt động. JavaScript tính dự kiến bằng số nguyên BigInt (đơn vị 0,01 đ), mức trả trước tối thiểu làm tròn lên hai chữ số thập phân. Backend luôn tính/kiểm tra lại khi ghi nhận. Mức tối thiểu 0 hợp lệ nếu cấu hình cho phép; không tạo phiếu thu ban đầu khi tổng trả trước bằng 0. Không ép 50% hay 70%.
- GET `/service-vouchers/{code}/details`: hiển thị đủ thông tin, hạng mục, trạng thái, lịch sử trạng thái và phiếu thu; có nút in. Cả ba vai trò được tra cứu như Backend hiện tại.
- POST `/service-vouchers/{code}/collect`: chỉ NV bán hàng. Thu theo cả phiếu; phần còn lại thực tế = tổng tiền - tổng thực thu. Không phân bổ tùy ý các lần thu thêm vào từng dòng. Dòng chỉ hiển thị còn lại lúc lập phiếu, có nhãn rõ. Mã thu giữ nguyên khi lỗi; không được thu vượt số dư hoặc gửi lại cùng mã.
- POST `.../lines/{lineId}/deliver`: chỉ NV bán hàng; POST `.../lines/{lineId}/revert`: phải có quyền `CoQuyenChuyenNguoc` hiện hành và lý do, backend kiểm tra lại. Giữ quy tắc cũ: quyền chuyển ngược không mặc định thuộc một vai trò; quản lý cấp/thu hồi cho từng nhân viên ở màn hình sửa tài khoản. Người chưa được cấp không thấy nút. Không giả lập quyền để demo.
- Hoàn thành = tất cả dòng đã giao; độc lập với việc đã thu đủ tiền. Không thêm duyệt/từ chối, sửa/hủy phiếu dịch vụ đã lập. Kỳ hiện tại chốt/khóa chỉ đọc; phiếu lập kỳ trước vẫn được xử lý ở kỳ mới đang mở theo quy tắc hiện có.
- Không thêm bảng/cột, không tạo migration, không sửa dữ liệu thật; chỉ thay layout và thêm các file UI, test, tài liệu.

## Kiểm thử tự động

Tám `SqlServerFact` mới, dùng AuthWebFactory và database test có guard. Dự kiến 154 ca (=146 + 8). Kiểm tra quyền GET/POST, tạo phiếu và giữ mã, sai phone/thông tin nhận giữ/trả trước, tỷ lệ 0, thu tiền nhiều lần và chống lặp, giao/chuyển ngược ghi lịch sử, tìm theo tên/SĐT và bộ lọc dòng, khóa kỳ. Không xem kết quả dự kiến là PASS. Môi trường đóng gói không có SDK .NET 10/SQL Server; phải chạy Verify trên máy Windows hoặc CI trước khi merge.

## Nghiệm thu thủ công

1. Quản lý đăng nhập, mở danh mục dịch vụ, kiểm tra đã có dịch vụ đang hoạt động và đơn giá. Ghi nhận tỷ lệ tối thiểu hiển thị ở biểu mẫu lập phiếu (lấy từ THAMSO). Không thay cấu hình để ép test nếu chưa có màn hình quy định.
2. NV bán hàng mở Phiếu dịch vụ → Lập phiếu dịch vụ. Ví dụ đơn giá 100.000 đ, chi phí riêng 20.000 đ, số lượng 1. Mô tả nhẫn, tình trạng xước nhẹ, ngày giao >= hôm nay. Tổng 120.000 đ. Nếu tỷ lệ 50%, tối thiểu 60.000 đ; nếu 70%, tối thiểu 84.000 đ. Bấm Điền mức tối thiểu hoặc nhập hợp lệ. Lưu; kiểm tra đúng giá lịch sử, trạng thái Chưa giao, phiếu thu ban đầu nếu số tiền > 0.
3. Thử thêm 2 hạng mục; xóa một dòng rồi lưu thử. Thử thiếu mô tả/tình trạng khi nhận giữ, số lượng lẻ, điện thoại chứa chữ, ngày giao quá khứ, trả trước thiếu/vượt. Phải báo lỗi và giữ dữ liệu vừa nhập.
4. Mở chi tiết và thu thêm một khoản nhỏ hơn số dư, kiểm tra lịch sử và số dư thay đổi. Thu tiếp đúng số dư; nút thu biến mất khi đã thu đủ. Kiểm tra gửi lặp không ghi thêm khoản thu; dùng dữ liệu test để thao tác.
5. Xác nhận Đã giao; xem lịch sử trạng thái. Nếu có nhiều dòng thì chỉ Hoàn thành khi tất cả Đã giao. Kiểm tra giao không tự ghi phiếu thu. Không thấy chuyển ngược nếu tài khoản không có quyền; kiểm thử tự động sử dụng fixture có quyền trong DB test riêng.
6. Tra cứu theo tên hoặc SĐT, kiểm tra bộ lọc trạng thái BM10/BM11. Quản lý và kho xem được nhưng không có nút lập/thu/giao; direct URL/POST bị chặn.
7. Kiểm tra lại menu phiếu mua, bán, báo cáo tồn kho và tài khoản. Không dùng kỳ đóng thử trên DB dev đang làm demo vì không có mở lại; case này đã có test cô lập.

Phần Word V6 để chỉnh cuối như đã thống nhất. Ghi nhận các thay đổi về giao diện/ảnh minh chứng theo thực tế sau nghiệm thu.
