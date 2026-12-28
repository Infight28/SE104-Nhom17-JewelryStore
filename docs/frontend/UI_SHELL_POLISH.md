# Hoàn thiện giao diện — đợt 5A

## Phạm vi
- Dùng lại phong cách Obsidian/Champagne Gold và CSS gốc của Gia Bảo; nhóm menu theo vai trò, giữ nguyên URL, controller và quyền nghiệp vụ.
- Tổng quan sau đăng nhập vẫn dùng `/Account/Index` để tương thích luồng đăng nhập. Thông tin tài khoản chuyển tới `/Account/Profile`.
- Quản lý xem doanh thu tháng theo cùng truy vấn BM14 (snapshot nếu đã chốt/khóa), số phiếu mua và kiểm kê chờ xử lý. NV bán hàng xem số liệu phiếu do mình lập, hạng mục chưa giao và dư nợ phiếu dịch vụ của mình; NV kho xem số mã hàng, hết hàng, phiếu mua/kiểm kê của mình còn chờ. Không gộp số lượng các đơn vị tính khác nhau.
- Bộ chọn tháng/năm tiếng Việt được nâng cấp bằng JS nhưng giữ parameter `yearMonth=yyyy-MM`; khi tắt JS, dùng input tháng gốc. Không thay đổi ngày nghiệp vụ.
- Không sửa schema, migration, tài khoản, dữ liệu hoặc logic lưu chứng từ. Không làm lại các view nghiệp vụ đã kiểm thử.
- Tên thử nghiệm/mã DEMO là dữ liệu trong DB, không phải chữ cứng của layout. Giữ nguyên DB phát triển. Cấp tài khoản riêng và chuẩn bị bộ dữ liệu minh họa trong DB dùng chung sau khi nghiệm thu UI. Không đổi PK hay xóa lịch sử.

## Nghiệm thu
1. Đăng nhập đủ 3 vai trò, kiểm tra dashboard, menu xổ xuống, thao tác nhanh và menu cá nhân. Thử trên màn hình nhỏ, bàn phím Tab/Escape và click ra ngoài.
2. So sánh doanh thu tháng hiện tại với BM14; số phiếu mua/kiểm kê chờ và số lượng phiếu cá nhân đúng nguồn dữ liệu. Không có số liệu hardcode.
3. Chọn tháng/năm tại báo cáo tồn kho, doanh thu, kỳ kế toán; kiểm tra query string và tiêu đề kỳ.
4. Kiểm tra đường dẫn cũ, chức năng lưu và in; không mở quyền ghi của nhân viên. Không chốt/khóa tháng đang phát triển để thử thủ công.
5. Sau khi đợt này ổn: rà soát từng màn hình/biểu mẫu, chuẩn hóa chữ dùng cho người vận hành, kiểm tra quyền và validation, lập dữ liệu demo sạch, web/database chung, cập nhật V6.

## Kiểm chứng
Kiểm tra static: đối chiếu chữ ký service, route và mã nguồn gói tiền nhiệm; kiểm tra cú pháp JS, kiểm tra hash và Git patch. Thêm 3 ca HTTP/SQL integration. Cần thực thi VERIFY_UI_POLISH.ps1 trên máy có .NET 10 và SQL Server để xác nhận build và toàn bộ test (dự kiến 166). Không công bố PASS trước khi chạy.
