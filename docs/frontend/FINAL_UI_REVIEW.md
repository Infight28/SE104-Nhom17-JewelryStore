# Rà soát giao diện theo V6 (đợt 5B)

Nền đối chiếu: commit `0478864d40b3c9f8e4974f106b395508e70e9e54`, báo cáo `Nhom17QLKDVBĐQ_6.docx`, các quyết định phân quyền và nghiệp vụ đã tích hợp. Đây là rà soát source và bản sửa, chưa phải nghiệm thu trình duyệt/SQL Server.

| Yêu cầu | Kết quả rà soát / thay đổi |
|---|---|
| BM1–BM3 | Danh mục đủ trường chính, có CRUD theo điều kiện; chỉnh lời dẫn danh mục. Giữ giá mua ban đầu không âm, tồn ban đầu 0. |
| BM4–BM5 | Giữ nghiệp vụ phiếu mua cần duyệt, phiếu bán thanh toán đủ có hiệu lực trực tiếp. Bổ sung tên cửa hàng khi in; không thêm sửa/hủy phiếu bán. |
| BM6 | Giữ thông tin tiếp nhận, tỷ lệ trả trước áp dụng, các lần thu; bổ sung bản in dạng bảng, gồm số còn lại lúc lập và số dư thực tế toàn phiếu. Lịch sử và thao tác ở màn hình xem. |
| BM7 / 2.2.8 | Bổ sung đơn giá mua, tỷ lệ lợi nhuận; giữ giá bán hữu ích; thêm lọc chính xác theo đơn vị, tình trạng, giá mua, tỷ lệ lợi nhuận, số lượng tồn. Các tiêu chí nâng cao thu gọn. |
| BM8 / 2.2.9 | Bổ sung STT và lọc mã nhà cung cấp, dùng SupplierId đã có. |
| BM9 / 2.2.10 | Bổ sung STT và lọc phương thức thanh toán, giữ tra cứu tên khách. Không tạo bảng khách hàng hoặc số điện thoại bán hàng không có trong V6. |
| BM10–BM11 | Giữ tìm phiếu dịch vụ theo tên, SĐT, số phiếu và trạng thái; chỉnh lời dẫn. |
| BM12 | Giữ thông tin kiểm kê và xác nhận, không điều chỉnh tồn; thêm tên cửa hàng trên bản in. |
| BM13–BM14 | Bổ sung in tồn kho, thống nhất phần đầu bản in, ẩn bộ lọc khi in. Quyền báo cáo và kỳ đã chốt/khóa giữ nguyên. |
| QĐ15 | Giữ các tham số đúng phạm vi; thông báo lỗi thân thiện, không nhắc database. |

## Cần nghiệm thu
- Chạy toàn bộ test SQL Server trên cơ sở dữ liệu riêng. Dự kiến 170 test (166 cũ + 4 mới); không chấp nhận skip.
- Kiểm tra giao diện 3 vai trò trên desktop, mở Print Preview A4 cho BM4/BM5/BM6/BM12/BM13/BM14 (đặc biệt phiếu nhiều dòng, tên dài). CSS đã được bổ sung nhưng chưa xác nhận bản in từ Razor thật.
- Kiểm tra dữ liệu tìm kiếm mới với số 0, dấu thập phân phẩy/chấm, bộ lọc trống, kết quả rỗng; không sửa dữ liệu chứng từ.
- Các tên/mã demo là dữ liệu local. Chuẩn hóa khi tạo database kiểm thử chung; không sửa PK đang có tham chiếu, không xóa database local.
- Chưa sửa báo cáo Word. Các điểm V6 cần đồng bộ trước khi nộp gồm ba vai trò, báo cáo tồn kho, quản lý tài khoản và dữ liệu demo.
