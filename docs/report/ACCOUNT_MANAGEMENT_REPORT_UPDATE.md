# Ghi chú để cập nhật báo cáo V6 sau khi nghiệm thu

Giữ cấu trúc NGUOIDUNG, ERD và mã các yêu cầu hiện có. Bổ sung tối thiểu vào phạm vi quản lý và danh sách yêu cầu:

- Người quản lý được cấp tài khoản cho nhân viên bán hàng và nhân viên kho, cập nhật thông tin, vai trò, mật khẩu và tình trạng làm việc. Mã nhân viên không thay đổi. Không xóa vật lý tài khoản để bảo toàn thông tin người lập chứng từ.
- Mỗi nhân viên đăng nhập bằng tài khoản riêng; mật khẩu được băm. Người triển khai tạo một quản lý đầu tiên khi cài đặt. Tài khoản quản lý không được tạo/vô hiệu hóa qua chức năng quản lý nhân viên. Nhân viên được đổi mật khẩu của mình.
- Dữ liệu nhập: mã NV, họ tên, tên đăng nhập, vai trò, mật khẩu và xác nhận. Khi sửa, thêm tình trạng và mật khẩu mới nếu cần. Hệ thống kiểm tra quyền, dữ liệu bắt buộc, trùng lặp, rồi lưu và trả kết quả. Ngừng sử dụng tài khoản chặn đăng nhập, giữ lịch sử. Đổi vai trò hoặc kích hoạt lại tài khoản hoạt động yêu cầu mật khẩu mới.

Đồng bộ YCHT05 và mô tả Chương 1 theo ba vai trò; cập nhật BM13–QĐ13 theo phân công báo cáo tồn kho đã merge. Nếu thêm BM/QĐ cho tài khoản, chọn số tiếp theo, không đổi số các BM/QĐ cũ. Chỉ bổ sung sơ đồ/biểu mẫu và ảnh kiểm thử sau khi chức năng đã chạy đạt. File Word gốc chưa được sửa trong gói này theo yêu cầu làm sau.
