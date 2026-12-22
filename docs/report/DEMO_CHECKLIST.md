# Checklist demo và nội dung báo cáo

## Chuẩn bị dữ liệu
- Có sẵn sản phẩm, loại, ĐVT, nhà cung cấp, tài khoản 3 vai trò, mua/bán, phiếu dịch vụ và thu tiền.
- Có dữ liệu tồn và doanh thu tháng 12/2026 **và tháng khác** để kiểm chứng chọn tháng báo cáo.
- Không dùng khách hàng, địa chỉ hay mật khẩu thật. Seed phải chạy lại được trên DB rỗng.

## Các tình huống kiểm thử trước buổi trình diễn
- [ ] Đăng nhập 3 vai trò, chặn URL trái quyền ở backend.
- [ ] Quản lý không tạo/sửa phiếu; người lập phiếu không tự duyệt nếu quy định cấm.
- [ ] Thêm/sửa/ngừng sử dụng danh mục; chặn xóa khi đã có FK.
- [ ] Nhập SĐT sai, đơn giá âm, ngày không hợp lệ, số lượng 0.5 chiếc → chặn.
- [ ] Nhập hàng làm tăng tồn theo **quy tắc trạng thái đã được duyệt**.
- [ ] Bán vượt tồn → chặn; sửa/hủy phiếu không được làm âm tồn.
- [ ] Kiểm kê theo mốc ngày quá khứ → tồn đúng lịch sử; không tự sửa tồn từ kiểm kê.
- [ ] Đóng/khóa kỳ → không cho sửa hoặc phát sinh giao dịch kỳ khóa.
- [ ] Tra cứu bằng mã, tên, SĐT, ngày; xem lịch sử hoạt động của khách hàng.
- [ ] Dịch vụ trả trước/thu thêm; tổng thu hợp lệ.
- [ ] Báo cáo theo tháng, chọn tháng khác và đối chiếu doanh thu/tồn kho với chứng từ hợp lệ.
- [ ] Kho thấy **Lập báo cáo tồn kho**, quản lý thấy **Xem báo cáo tồn kho**; nhân viên bán hàng bị chặn cả menu và URL/API báo cáo tồn. Kho không được xem doanh thu hoặc chốt/khóa kỳ.
- [ ] Kiểm tra form có trường `*`, Lưu/Thêm mới/Hủy/Đóng rõ ràng.

## Cách báo cáo tiến độ
Chức năng chưa làm **phải xuất hiện trong danh sách tiến độ với trạng thái thật**, kể cả 0%. **Prototype demo có giao diện không đồng nghĩa với Backend đã làm được.** Chuẩn bị trình diễn trực tiếp theo hướng dẫn của cô (ngày 30/12 hoặc 31/12/2026 tùy nhóm đăng ký).
