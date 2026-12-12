# Tests .NET — chưa khởi tạo

Khi Backend bắt đầu: **tạo project .NET xUnit hoặc NUnit** (không dùng Vitest cho C#) tại `tests/JewelryStore.Tests` và thêm vào CI. Ưu tiên:
- Validation đơn giá/SL/SĐT.
- Quyền manager/staff/kho.
- Giao dịch mua/bán và sửa/hủy không âm tồn.
- Khóa kỳ, tồn kho theo ngày, phê duyệt, thu tiền dịch vụ và báo cáo.
- Integration tests dùng SQL Server test DB cô lập, dữ liệu seed riêng; không dùng DB cá nhân thật.
