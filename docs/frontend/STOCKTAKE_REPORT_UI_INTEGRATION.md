# Tích hợp giao diện kiểm kê, doanh thu, quy định và kỳ kế toán (BM12, BM14, QĐ15)

Baseline: `develop` e23ed843f889e393e72c7468d40794b63247348f (PR #10).

## Phạm vi

- `/stocktakes`: cả ba vai trò tra cứu theo số phiếu, người kiểm kê, ngày và trạng thái.
- `/stocktakes/create`: chỉ nhân viên kho lập phiếu. Mã phiếu lấy một lần từ service, ngày theo giờ Việt Nam. Biểu mẫu có sẵn mọi sản phẩm còn tồn (không xóa được, ô tồn thực tế để trống); chỉ thêm tay sản phẩm đang tồn 0. Mỗi dòng nhập tồn thực tế, tự nhập lý do nếu chênh lệch, và nhắc chênh lệch của lần kiểm kê đã xác nhận gần nhất. Dữ liệu tồn thật lấy lại trong `StocktakeService.CreateAsync`, không nhận tồn hệ thống từ client. Cho phép chọn cả sản phẩm ngừng kinh doanh vì có thể còn hàng thực tế. Lập phiếu và xác nhận phiếu không làm tăng/giảm tồn.
- `/stocktakes/{code}/details`: chi tiết BM12; chỉ quản lý có quyền xác nhận phiếu đang Chờ xác nhận, khác người lập và các kỳ liên quan còn mở. Quản lý có thể từ chối kèm lý do bắt buộc; phiếu bị từ chối được giữ để tra cứu, cần kiểm lại thì lập phiếu mới. POST vẫn được kiểm tra ở service.
- `/stocktakes/{code}/edit`: người lập sửa phiếu đang Chờ xác nhận khi các kỳ liên quan còn mở; giữ ngày kiểm kê và tồn hệ thống lúc lập, không lưu lịch sử sửa.
- `/reports/revenue`: chỉ quản lý; mặc định tháng hiện tại, chọn tháng khác. Hai bảng theo ngày: bán hàng và thực thu dịch vụ. Mỗi bảng chỉ hiện ngày có giao dịch; tỷ lệ (%) so với tổng doanh thu của chính nhóm đó trong tháng. Dùng chung `RevenueSnapshotQueries.ReadLiveAsync` với luồng chốt kỳ, trong cùng transaction Serializable. Kỳ đã chốt/khóa đọc `BAOCAODOANHTHU_NGAY`; không tính lại từ chứng từ. Không tính tiền mua hoặc khoản dịch vụ chưa thu vào doanh thu.
- `/reports/period`: chỉ quản lý xem và thao tác. Mở -> Đã chốt -> Đã khóa; cần xác nhận bằng checkbox khi POST. Chốt lưu đồng thời cả báo cáo tồn kho và doanh thu, khóa giữ nguyên snapshot. Không chốt kỳ tương lai, không mở lại kỳ. Vẫn cho chốt tháng hiện tại khi chưa hết tháng nhưng trang hiện cảnh báo ngừng giao dịch đến đầu tháng sau. Giữ nguyên `AccountingPeriodService` và các quy tắc kiểm soát giao dịch hiện có.
- `/settings`: chỉ quản lý. Liên kết các màn hình danh mục đơn vị tính, loại sản phẩm (tỷ lệ lợi nhuận), dịch vụ (đơn giá). Tỷ lệ trả trước hiển thị %, nhập 0–100 với tối đa 2 chữ số thập phân; chuyển sang 0–1 với tối đa 4 chữ số thập phân trước khi gọi `IServiceCatalogService.UpdateSettingsAsync`. Giữ nhật ký thay đổi quy định, không sửa tỷ lệ áp dụng trên phiếu cũ. Không thêm cấu hình hotline, ngưỡng tồn, địa chỉ hoặc các thuộc tính chưa có trong QĐ15.
- Giữ nguyên giao diện báo cáo tồn kho đã tích hợp: kho lập/xem, quản lý xem, bán hàng không được truy cập. Giữ nguyên API, schema, ERD, migrations, auth, dữ liệu mẫu, và các phần mua/bán/dịch vụ đã merge.

## Kiểm thử tự động

Bổ sung 9 ca `ClosingPagesIntegrationTests` bằng WebApplicationFactory, cookie/CSRF thật và database test riêng. Bộ kiểm thử dự kiến 163 ca (154 trước + 9 mới). Phạm vi: quyền trực tiếp, ghi nhận số tồn tại thời điểm kiểm kê, xác nhận không thay đổi tồn, nhập sai/thiếu lý do, mã trùng, khóa kỳ, tính hai nhóm doanh thu theo ngày và số lần thực thu, snapshot chốt/khóa, xác nhận thao tác, cập nhật tham số và nhật ký, giữ dữ liệu phiếu cũ.

Môi trường chuẩn bị ZIP không có .NET SDK, PowerShell hoặc SQL Server: chưa chạy build C#, Razor hay test HTTP/SQL thực tế. Đã đối chiếu chữ ký service/DTO và các đường dẫn, kiểm tra cú pháp JS, toàn vẹn gói. Phải chạy Verify trên máy trước khi merge. Không xem số ca dự kiến là kết quả đã đạt.

## Nghiệm thu thủ công trên web local

1. Tài khoản kho: chọn một sản phẩm có tồn 10, đếm 9, nhập lý do. Phiếu phải Chờ xác nhận; lưu giữ tồn hệ thống 10, tồn thực tế 9, chênh lệch -1, tồn hiện tại vẫn 10. Thử bỏ trống lý do, nhập số âm hoặc số lẻ cho đơn vị Chiếc; hệ thống phải từ chối. Chọn sản phẩm đã ngừng kinh doanh nếu còn hàng để kiểm kê. Không lập kiểm kê hồi tố.
2. Tài khoản quản lý: lọc Chờ xác nhận, mở phiếu, xác nhận. Trạng thái Đã xác nhận; có người/ngày xác nhận. Tồn không đổi; không còn nút xác nhận. Nhân viên khác chỉ xem. Không sửa trực tiếp SQL để làm sạch phiếu kiểm thử đã lưu.
3. Tài khoản quản lý: chọn tháng đang có phiếu bán và các lần thu dịch vụ, đối chiếu từng nhóm số giao dịch và tiền với chứng từ. Dịch vụ giao đồ chưa thu đủ không làm tăng doanh thu. Chọn tháng không phát sinh: không có dòng và tổng bằng 0. Nhân viên kho vẫn có báo cáo tồn kho nhưng không có báo cáo doanh thu.
4. Thay đổi quy định: kiểm tra tỷ lệ hiện tại (không giả định 50%/70%); kiểm tra lưu thử giá trị không hợp lệ. Nếu thực sự đổi tỷ lệ trong DEV, ghi nhận giá trị ban đầu để đặt lại qua UI sau khi thử; việc đổi và đặt lại đều có nhật ký hợp lệ. Kiểm tra phiếu cũ giữ tỷ lệ đã áp dụng, phiếu mới đọc tỷ lệ hiện tại.
5. Trang Kỳ kế toán: chỉ quản lý thấy, hiển thị tháng, trạng thái, người/ngày chốt, ngày khóa và ghi chú. Mở thử trang xem; không bấm chốt/khóa tháng đang nhập liệu trên `JewelryStore_Dev`. Chốt/khóa đã được kiểm thử tự động trên database riêng. Nếu cần trình diễn thao tác thật, dùng môi trường kiểm thử riêng có thể tạo lại theo quy trình triển khai, không dùng DB đang làm việc của nhóm. Không mở lại kỳ bằng cách sửa tay database.
6. Kiểm tra hồi quy: tài khoản, danh mục, phiếu mua/duyệt, phiếu bán, dịch vụ và báo cáo tồn kho vẫn mở và phân quyền đúng. Rà soát bố cục/hiển thị trình duyệt ở bước tổng hợp tiếp theo.

## Ghi chú đồng bộ báo cáo cuối kỳ

Khi cập nhật Word V6, giữ các biểu mẫu BM12–BM14/QĐ15. Sửa vai trò ở phần 1 và YCHT05; giải thích kho lập/tổng hợp báo cáo tồn và quản lý xem. Mô tả chốt kỳ dùng chung doanh thu/tồn kho, không mở lại; cập nhật ảnh thật, quyền, kiểm thử và hướng dẫn môi trường triển khai. Không thêm bảng khách hàng hoặc thông tin sản phẩm ngoài schema. Tài liệu này chưa sửa file Word.
