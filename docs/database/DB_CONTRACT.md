# DATABASE CONTRACT – NHÓM 17

**Đề tài:** Quản lý cửa hàng kinh doanh vàng bạc đá quý  
**Căn cứ:** `Nhom17QLKDVBĐQ_6(1).docx` (bản V6, mục 2 và 4); ERD V2; SQL sinh từ `InitialCreate`; các quyết định cập nhật tại mục 8.  
**Triển khai:** ASP.NET Core MVC (.NET 10), SQL Server 2022, EF Core Code First 10.0.16.  
**Branch:** `feature/db-schema-tram`.  
**Cập nhật:** 21/12/2026.  
**Trạng thái:** Schema và dữ liệu cấu hình bắt buộc đã triển khai trên `JewelryStore_Dev`; 184/184 test Database đạt. Tài liệu này phản ánh schema đã triển khai và các quyết định tại mục 8, chưa phải xác nhận PR đã được nhóm duyệt hoặc toàn bộ Backend đã hoàn thành.

## 1. Phạm vi

- Giữ nguyên 21 bảng nghiệp vụ, 137 thuộc tính và 26 quan hệ khóa ngoại của ERD V2. Từ 30/12/2026 bổ sung bảng `QUYENNGUOIDUNG` cho phân quyền theo nhân viên.
- Không suy diễn schema từ Prototype JavaScript, không tự thêm bảng khách hàng, bảng vai trò hoặc bảng sổ kho riêng.
- Tên bảng/cột SQL giữ theo ERD; tên class C# có thể dùng PascalCase và ánh xạ bằng Fluent API.
- Navigation property không phải cột dữ liệu mới. Các bảng dùng khóa chính riêng; khóa ngoại không xóa dây chuyền chứng từ.

## 2. Quy ước dữ liệu

- Tiền: `decimal(19,2)`; số lượng hàng: `decimal(18,3)`; số lượng dịch vụ: `int`.
- Tỷ lệ lợi nhuận: `decimal(9,6)` (0.05 là 5%); tỷ lệ trả trước: `decimal(5,4)` (0.5000 là 50%).
- Thời điểm: `datetime2(0)`; ngày giao dự kiến: `date`. Văn bản tiếng Việt dùng `nvarchar`.
- Chuỗi bắt buộc không được rỗng hoặc chỉ có dấu cách/tab/xuống dòng; trường tùy chọn có thể NULL theo quy định. Mật khẩu chỉ lưu chuỗi băm.
- Làm tròn đơn giá trước khi nhân số lượng; làm tròn thành tiền từng dòng đến 2 chữ số, midpoint ra xa 0; tổng tiền bằng tổng các dòng đã làm tròn. C# dùng `decimal` và `MidpointRounding.AwayFromZero`.
- Trả trước tối thiểu từng dòng: `CEILING(tỷ lệ áp dụng * thành tiền * 100) / 100`.
- Dùng thời điểm hệ thống; các giao dịch liên quan nhiều bảng phải nguyên tử, kiểm tra lại dữ liệu và rollback toàn bộ nếu lỗi.

## 3. Danh sách bảng và thuộc tính

Bảng dưới đây liệt kê tên và kiểu cột theo ERD V2; `?` nghĩa là cho phép NULL. Tên cột, kiểu dữ liệu, PK, FK và tính NULL đã được đối chiếu với SQL của InitialCreate. Khi Word/DBML cũ chưa đồng bộ, áp dụng các quyết định ở mục 8 cho schema hiện tại. `ChenhLech` là cột tính toán PERSISTED, không ghi tay; `?` không có nghĩa là được NULL trong mọi trạng thái nghiệp vụ.

| Bảng | Khóa chính | Thuộc tính (kiểu SQL) | Khóa ngoại |
|---|---|---|---|
| `DONVITINH` | MaDVT | `MaDVT` VARCHAR(20); `TenDVT` NVARCHAR(50); `ChoPhepSoLe` BIT | — |
| `LOAISANPHAM` | MaLoaiSP | `MaLoaiSP` VARCHAR(20); `TenLoaiSP` NVARCHAR(100); `MaDVT` VARCHAR(20); `PhanTramLoiNhuan` DECIMAL(9,6) | `MaDVT` → `DONVITINH.MaDVT` |
| `SANPHAM` | MaSP | `MaSP` VARCHAR(20); `TenSP` NVARCHAR(150); `MaLoaiSP` VARCHAR(20); `DonGiaMua` DECIMAL(19,2); `SoLuongTon` DECIMAL(18,3); `TinhTrang` NVARCHAR(50) | `MaLoaiSP` → `LOAISANPHAM.MaLoaiSP` |
| `NHACUNGCAP` | MaNCC | `MaNCC` VARCHAR(20); `TenNCC` NVARCHAR(150); `DiaChi` NVARCHAR(255)?; `SoDienThoai` VARCHAR(20)?; `TinhTrang` NVARCHAR(50) | — |
| `DICHVU` | MaDichVu | `MaDichVu` VARCHAR(20); `TenDichVu` NVARCHAR(150); `DonGiaCoBan` DECIMAL(19,2); `TinhTrang` NVARCHAR(50) | — |
| `NGUOIDUNG` | MaNV | `MaNV` VARCHAR(20); `TenNV` NVARCHAR(100); `VaiTro` VARCHAR(20); `TenDangNhap` VARCHAR(50); `MatKhau` VARCHAR(255); `CoQuyenChuyenNguoc` BIT; `TinhTrang` NVARCHAR(30) | — |
| `PHIEUMUAHANG` | SoPhieuMua | `SoPhieuMua` VARCHAR(20); `NgayLap` DATETIME2(0); `MaNCC` VARCHAR(20); `MaNV_Lap` VARCHAR(20); `TrangThaiXuLy` NVARCHAR(30); `MaNV_XuLy` VARCHAR(20)?; `NgayXuLy` DATETIME2(0)?; `LyDoXuLy` NVARCHAR(255)? | `MaNCC` → `NHACUNGCAP.MaNCC`; `MaNV_Lap` → `NGUOIDUNG.MaNV`; `MaNV_XuLy` → `NGUOIDUNG.MaNV` |
| `CT_PHIEUMUAHANG` | MaCTPM | `MaCTPM` BIGINT; `SoPhieuMua` VARCHAR(20); `SoDong` INT; `MaSP` VARCHAR(20); `SoLuong` DECIMAL(18,3); `DonGiaMua` DECIMAL(19,2) | `SoPhieuMua` → `PHIEUMUAHANG.SoPhieuMua`; `MaSP` → `SANPHAM.MaSP` |
| `PHIEUBANHANG` | SoPhieuBan | `SoPhieuBan` VARCHAR(20); `NgayLap` DATETIME2(0); `TenKhachHang` NVARCHAR(100)?; `MaNV_Lap` VARCHAR(20); `PhuongThucThanhToan` NVARCHAR(30); `TongTien` DECIMAL(19,2); `SoTienNhan` DECIMAL(19,2) | `MaNV_Lap` → `NGUOIDUNG.MaNV` |
| `CT_PHIEUBANHANG` | MaCTPB | `MaCTPB` BIGINT; `SoPhieuBan` VARCHAR(20); `SoDong` INT; `MaSP` VARCHAR(20); `SoLuong` DECIMAL(18,3); `DonGiaBan` DECIMAL(19,2) | `SoPhieuBan` → `PHIEUBANHANG.SoPhieuBan`; `MaSP` → `SANPHAM.MaSP` |
| `THAMSO` | MaThamSo | `MaThamSo` TINYINT; `TiLeTraTruoc` DECIMAL(5,4) | — |
| `PHIEUDICHVU` | SoPhieuDV | `SoPhieuDV` VARCHAR(20); `NgayLap` DATETIME2(0); `TenKhachHang` NVARCHAR(100); `SoDienThoai` VARCHAR(20); `MaNV_Lap` VARCHAR(20); `TiLeTraTruocApDung` DECIMAL(5,4) | `MaNV_Lap` → `NGUOIDUNG.MaNV` |
| `CT_PHIEUDICHVU` | MaChiTiet | `MaChiTiet` BIGINT; `SoPhieuDV` VARCHAR(20); `SoDong` INT; `MaDichVu` VARCHAR(20); `DonGiaDichVu` DECIMAL(19,2); `ChiPhiRieng` DECIMAL(19,2); `SoLuong` INT; `TraTruoc` DECIMAL(19,2); `NgayGiaoDuKien` DATE; `TinhTrang` NVARCHAR(20); `GhiChu` NVARCHAR(500)?; `MoTaMonDo` NVARCHAR(500)?; `TinhTrangTiepNhan` NVARCHAR(500)? | `SoPhieuDV` → `PHIEUDICHVU.SoPhieuDV`; `MaDichVu` → `DICHVU.MaDichVu` |
| `THUTIENDICHVU` | MaPhieuThuDV | `MaPhieuThuDV` VARCHAR(20); `SoPhieuDV` VARCHAR(20); `NgayThu` DATETIME2(0); `SoTienThu` DECIMAL(19,2); `LoaiThu` NVARCHAR(50); `HinhThucThanhToan` NVARCHAR(30); `MaNV_Thu` VARCHAR(20); `GhiChu` NVARCHAR(255)? | `SoPhieuDV` → `PHIEUDICHVU.SoPhieuDV`; `MaNV_Thu` → `NGUOIDUNG.MaNV` |
| `LICHSUTINHTRANG` | MaLichSu | `MaLichSu` BIGINT; `MaChiTiet` BIGINT; `MaNV` VARCHAR(20); `ThoiDiemCapNhat` DATETIME2(0); `TinhTrangCu` NVARCHAR(20); `TinhTrangMoi` NVARCHAR(20); `LyDo` NVARCHAR(500)? | `MaChiTiet` → `CT_PHIEUDICHVU.MaChiTiet`; `MaNV` → `NGUOIDUNG.MaNV` |
| `PHIEUKIEMKE` | SoPhieuKK | `SoPhieuKK` VARCHAR(20); `NgayKiemKe` DATETIME2(0); `MaNV_KiemKe` VARCHAR(20); `TrangThaiXacNhan` NVARCHAR(30); `MaNV_XacNhan` VARCHAR(20)?; `NgayXacNhan` DATETIME2(0)?; `LyDoTuChoi` NVARCHAR(255)?; `GhiChu` NVARCHAR(255)? | `MaNV_KiemKe` → `NGUOIDUNG.MaNV`; `MaNV_XacNhan` → `NGUOIDUNG.MaNV` |
| `CT_PHIEUKIEMKE` | MaCTKK | `MaCTKK` BIGINT; `SoPhieuKK` VARCHAR(20); `MaSP` VARCHAR(20); `TonHeThong` DECIMAL(18,3); `TonThucTe` DECIMAL(18,3); `ChenhLech` DECIMAL(18,3); `LyDoChenhLech` NVARCHAR(255)? | `SoPhieuKK` → `PHIEUKIEMKE.SoPhieuKK`; `MaSP` → `SANPHAM.MaSP` |
| `KYKETOAN` | MaKy | `MaKy` BIGINT; `Thang` INT; `Nam` INT; `TrangThai` NVARCHAR(30); `NgayChot` DATETIME2(0)?; `NgayKhoa` DATETIME2(0)?; `MaNV_Chot` VARCHAR(20)?; `GhiChu` NVARCHAR(255)? | `MaNV_Chot` → `NGUOIDUNG.MaNV` |
| `BAOCAOTONKHO_THANG` | MaBCTon | `MaBCTon` BIGINT; `MaKy` BIGINT; `MaSP` VARCHAR(20); `TonDau` DECIMAL(18,3); `SoLuongMua` DECIMAL(18,3); `SoLuongBan` DECIMAL(18,3); `TonCuoi` DECIMAL(18,3) | `MaKy` → `KYKETOAN.MaKy`; `MaSP` → `SANPHAM.MaSP` |
| `BAOCAODOANHTHU_NGAY` | MaBCDT_Ngay | `MaBCDT_Ngay` BIGINT; `MaKy` BIGINT; `Ngay` DATE; `SoGiaoDichBan` INT; `DoanhThuBan` DECIMAL(19,2); `SoGiaoDichDV` INT; `DoanhThuDV` DECIMAL(19,2); `TongDoanhThuNgay` DECIMAL(19,2) | `MaKy` → `KYKETOAN.MaKy` |
| `NHATKYTHAYDOIQUYDINH` | MaNhatKy | `MaNhatKy` BIGINT; `LoaiQuyDinh` VARCHAR(40); `MaDoiTuong` VARCHAR(50); `GiaTriCu` NVARCHAR(500)?; `GiaTriMoi` NVARCHAR(500); `ThoiDiemCapNhat` DATETIME2(0); `MaNV_CapNhat` VARCHAR(20); `GhiChu` NVARCHAR(255)? | `MaNV_CapNhat` → `NGUOIDUNG.MaNV` |
| `QUYENNGUOIDUNG` | MaNV, MaQuyen | `MaNV` VARCHAR(20); `MaQuyen` VARCHAR(30) (CHECK 8 mã quyền); `DuocCap` BIT | `MaNV` → `NGUOIDUNG.MaNV` (xóa dây chuyền) |

### 3.1. Ràng buộc vật lý đã triển khai

| Thành phần | Số lượng |
|---|---:|
| Bảng nghiệp vụ / thuộc tính | 21 / 137 |
| PK / FK | 21 / 26 |
| CHECK / DEFAULT | 87 / 14 |
| UNIQUE index | 11 |
| Index khai báo riêng (bao gồm UNIQUE, không tính index PK) | 31 |
| IDENTITY / computed column PERSISTED | 9 / 1 |

- Mọi FK dùng `NO ACTION` khi xóa/cập nhật khóa tham chiếu, không xóa dây chuyền.
- Các khóa `BIGINT` tự tăng (IDENTITY): `MaCTPM`, `MaCTPB`, `MaChiTiet`, `MaLichSu`, `MaCTKK`, `MaKy`, `MaBCTon`, `MaBCDT_Ngay`, `MaNhatKy`. Không tự gán giá trị cho các khóa này khi thêm bản ghi thông thường.
- Các khóa mã `VARCHAR(20)` và `THAMSO.MaThamSo` không tự tăng; Backend cung cấp mã hợp lệ, duy nhất theo quy ước nghiệp vụ.
- Cột `CT_PHIEUKIEMKE.ChenhLech`: `CONVERT(decimal(18,3), TonThucTe - TonHeThong) PERSISTED`.
- `__EFMigrationsHistory` do EF Core quản lý, không tính vào 21 bảng nghiệp vụ; không truy cập như một bảng nghiệp vụ.
- Các giá trị DEFAULT về trạng thái và số lượng được nêu trong các mục nghiệp vụ bên dưới; `CT_PHIEUDICHVU.ChiPhiRieng` mặc định 0; `LICHSUTINHTRANG.ThoiDiemCapNhat` và `NHATKYTHAYDOIQUYDINH.ThoiDiemCapNhat` mặc định `SYSDATETIME()`.
- DEFAULT chỉ áp dụng khi không truyền giá trị theo cơ chế của SQL Server/EF Core. Không thay thế kiểm tra nghiệp vụ, cũng không tự cập nhật dữ liệu cũ.

## 4. Danh mục, người dùng và cấu hình

- `DONVITINH.ChoPhepSoLe`: 0 chỉ nhận số nguyên; 1 cho phép phần lẻ đến 3 chữ số. Không quy đổi đơn vị ngầm; kiểm tra dữ liệu tham chiếu trước khi đổi quy tắc đơn vị.
- `TenDVT`, `TenLoaiSP`, `TenDangNhap` là duy nhất. Mã của mỗi danh mục là khóa chính.
- Danh mục sản phẩm: Đang kinh doanh/Ngừng kinh doanh; nhà cung cấp: Đang hợp tác/Ngừng hợp tác; dịch vụ: Đang hoạt động/Ngừng hoạt động. Mặc định ở trạng thái hoạt động tương ứng.
- Chỉ xóa vật lý danh mục chưa phát sinh tham chiếu nghiệp vụ; không xóa chứng từ lịch sử. Giao dịch mới chỉ chọn danh mục đang hoạt động. Phiếu dịch vụ đã tiếp nhận vẫn được xử lý sau khi loại dịch vụ ngừng hoạt động.
- Sản phẩm mới có `SoLuongTon = 0`, không nhập tồn ban đầu bằng tay; tồn không âm. `SANPHAM.DonGiaMua >= 0`. Giá mua hiện hành cập nhật theo lần nhập hợp lệ gần nhất của mỗi `MaSP`.
- `NGUOIDUNG.TinhTrang`: Đang làm việc/Đã nghỉ việc; mặc định Đang làm việc. `CoQuyenChuyenNguoc` mặc định 0. Vai trò chỉ nhận `NhanVienBanHang`, `NhanVienKho`, `QuanLy`. Kiểm tra quyền và tình trạng tài khoản tại Backend, không tin quyền do client gửi. Phạm vi thao tác theo mục 8 và tài liệu phân quyền của nhóm.
- `THAMSO` có một dòng cấu hình `MaThamSo = 1`; khởi tạo `TiLeTraTruoc = 0.5000`, miền [0,1], không thêm/xóa dòng tham số qua chức năng nghiệp vụ. PK/CHECK giới hạn tối đa một dòng; migration `SeedInitialSettings` tạo dòng nếu chưa tồn tại, Backend bảo đảm luôn có cấu hình hợp lệ.
- Thay đổi tỷ lệ lợi nhuận, đơn giá dịch vụ và tỷ lệ trả trước chỉ ảnh hưởng giao dịch mới; ghi nhật ký `NHATKYTHAYDOIQUYDINH` với người, thời điểm, giá trị cũ/mới. Thời điểm `ThoiDiemCapNhat` là `datetime2(0) NOT NULL DEFAULT SYSDATETIME()`; nếu không truyền thời điểm, SQL Server dùng giờ máy chủ. Nhật ký chỉ ghi thêm; kiểm tra `MaDoiTuong` theo `LoaiQuyDinh` ở Backend và lưu nhật ký cùng giao dịch cập nhật cấu hình.

## 5. Mua – bán hàng và kiểm kê

### 5.1. Phiếu mua

- Trạng thái: Chờ duyệt (mặc định), Đã duyệt, Từ chối. Phiếu Chờ duyệt chưa tác động tồn, giá hoặc báo cáo nhập.
- Chờ duyệt: `MaNV_XuLy`, `NgayXuLy`, `LyDoXuLy` đều NULL. Đã duyệt: có người/ngày xử lý, lý do NULL. Từ chối: cả ba có giá trị, lý do không rỗng.
- Chỉ quản lý đang làm việc, khác người lập, được duyệt/từ chối. Ngày xử lý không trước ngày lập. Chỉ người lập có quyền sửa phiếu của mình khi Chờ duyệt; phiếu đã xử lý không sửa/xóa/duyệt lại. Từ chối thì lập phiếu mới.
- Có ít nhất một dòng; `SoLuong > 0`, phù hợp đơn vị; `SoDong > 0`; UNIQUE(SoPhieuMua, SoDong) và UNIQUE(SoPhieuMua, MaSP). `CT_PHIEUMUAHANG.DonGiaMua > 0` (đơn giá phải dương, không nhận 0). Không lập hồi tố.
- Duyệt phải kiểm tra quyền, trạng thái, danh mục, kỳ và dữ liệu hiện hành. Chuyển trạng thái, ghi người/ngày xử lý, tăng tồn và cập nhật giá hiện hành trong một transaction, đúng một lần. Từ chối không đổi tồn/giá. Lỗi rollback.
- Tổng tiền tính từ các dòng sau làm tròn, không thêm cột tổng tiền vào đầu phiếu mua. Báo cáo nhập theo `NgayXuLy` của phiếu Đã duyệt.

### 5.2. Phiếu bán

- Không duyệt, có hiệu lực khi lưu hợp lệ và thanh toán đủ. Khách lẻ có thể để NULL tên khách.
- Đơn giá bán = giá mua hiện hành × (1 + tỷ lệ lợi nhuận của loại sản phẩm); chốt giá trên chi tiết (`DonGiaBan >= 0`), không tính lại giá lịch sử. `TongTien` đầu phiếu bằng tổng dòng đã làm tròn.
- Phiếu có ít nhất một dòng; `SoDong > 0`, UNIQUE(SoPhieuBan, SoDong); số lượng dương, phù hợp đơn vị. Kiểm tra tổng số lượng của cùng `MaSP` trên phiếu.
- Tiền mặt: `SoTienNhan >= TongTien`, tiền thừa bằng hiệu; chuyển khoản: `SoTienNhan = TongTien`, tiền thừa bằng 0.
- Lưu đầu phiếu, chi tiết và giảm tồn có điều kiện đủ hàng trong một transaction. Không âm tồn, không ghi nhận lặp; lỗi rollback. Không tùy ý sửa chứng từ đã hoàn tất.
- Báo cáo doanh thu bán theo `NgayLap`, `TongTien` của phiếu hợp lệ.

### 5.3. Phiếu kiểm kê

- Trạng thái: Chờ xác nhận (mặc định), Đã xác nhận, Từ chối. Khi chờ xác nhận, người/ngày xác nhận và lý do từ chối NULL; khi xác nhận hoặc từ chối, `MaNV_XacNhan`/`NgayXacNhan` lưu quản lý xử lý (khác người kiểm kê) và thời điểm xử lý, không trước ngày kiểm kê. `LyDoTuChoi` bắt buộc có nội dung khi Từ chối, NULL ở hai trạng thái còn lại.
- Phiếu mới phải có mọi sản phẩm còn tồn (`SoLuongTon > 0`), kể cả hàng ngừng kinh doanh. Người lập được sửa phiếu Chờ xác nhận khi kỳ còn mở; ngày kiểm kê và `TonHeThong` đã ghi được giữ nguyên.
- Lưu tồn hệ thống và tồn thực tế tại thời điểm kiểm kê; tồn thực tế không âm, đúng đơn vị tính. Không kiểm kê hồi tố theo QĐ12 của V6.
- `ChenhLech = TonThucTe - TonHeThong` là cột tính, nếu khác 0 bắt buộc lý do có nội dung. UNIQUE(SoPhieuKK, MaSP).
- Phiếu đã xác nhận hoặc từ chối không sửa kết quả. Không thay đổi `SANPHAM.SoLuongTon` khi lập hoặc xác nhận kiểm kê.

## 6. Phiếu dịch vụ và thanh toán

- Không cần duyệt. Phiếu có ít nhất một dòng; lưu `TiLeTraTruocApDung` từ THAMSO tại thời điểm lập.
- Đơn giá được tính = đơn giá dịch vụ đã chốt + chi phí riêng; thành tiền = số lượng nguyên dương × đơn giá được tính. Đơn giá và chi phí riêng không âm; áp dụng quy tắc làm tròn chung. UNIQUE(SoPhieuDV, SoDong).
- Tiền trả trước từng dòng đạt mức tối thiểu theo tỷ lệ đã chốt, không vượt thành tiền; ngày giao dự kiến không trước phần ngày của ngày lập. CHECK của chi tiết kiểm tra trả trước không âm và không vượt thành tiền; mức tối thiểu dựa trên tỷ lệ đầu phiếu và ngày giao so với ngày lập cần Backend kiểm tra liên bảng.
- Khi nhận giữ món đồ, mỗi dòng tương ứng một món và một dịch vụ, `SoLuong = 1`, cả `MoTaMonDo` và `TinhTrangTiepNhan` có nội dung. Nếu không nhận giữ thì cả hai NULL.
- Chỉ tạo chứng từ Thu trả trước khi tổng trả trước > 0, số tiền bằng đúng tổng này, trong cùng giao dịch lập phiếu. Nếu tổng bằng 0 và hợp lệ thì không tạo chứng từ thu.
- Mỗi lần thu có số tiền dương, ngày thu không trước thời điểm lập phiếu. Loại thu: Thu trả trước/Thu phần còn lại; hình thức: Tiền mặt/Chuyển khoản. Tổng thực thu không vượt tổng giá trị phiếu. Thu sau không sửa tiền trả trước ban đầu.
- BM10 hiển thị trả trước/còn lại ban đầu; số dư thực tế truy vấn riêng: tổng giá trị phiếu trừ tổng thực thu từ THUTIENDICHVU.
- Trạng thái từng dòng: Chưa giao (mặc định), Đã giao. Hoàn thành phiếu khi có ít nhất một dòng và tất cả đã giao; không lưu cột tình trạng trùng ở đầu phiếu. Đã giao không đồng nghĩa đã thu đủ tiền.
- Chuyển ngược Đã giao → Chưa giao cần `CoQuyenChuyenNguoc = 1` và lý do không rỗng. Mỗi lần đổi trạng thái phải ghi lịch sử cũ/mới, người/thời điểm trong cùng transaction, không xóa lịch sử. `LICHSUTINHTRANG.ThoiDiemCapNhat` có DEFAULT `SYSDATETIME()`; quyền chuyển ngược được kiểm tra ở Backend.

## 7. Báo cáo và kỳ kế toán

- Báo cáo tồn kho: tồn cuối = tồn đầu + nhập − xuất; kỳ đầu tồn đầu bằng 0, kỳ sau lấy tồn cuối kỳ trước. Chỉ nhập từ phiếu mua Đã duyệt theo NgayXuLy và xuất từ phiếu bán hợp lệ theo NgayLap. Không cộng chênh lệch kiểm kê, không lấy tồn hiện hành làm tồn đầu lịch sử.
- Báo cáo doanh thu: bán hàng theo tổng TongTien và số phiếu hợp lệ theo ngày lập; dịch vụ theo tổng SoTienThu và số lần thực thu theo ngày thu. Tổng doanh thu = doanh thu bán + dịch vụ. Tỷ lệ ngày tính theo tổng nhóm trong tháng, tổng nhóm bằng 0 hiển thị 0%. Chỉ hiện ngày phát sinh, không tính khoản chưa thu.
- KYKETOAN: UNIQUE(Thang, Nam), tháng 1–12, năm >= 2000; Mở/Đã chốt/Đã khóa. Mở chưa có người/ngày chốt, ngày khóa. Đã chốt có người/ngày chốt, ngày khóa NULL. Đã khóa có đủ ba trường, ngày khóa không trước ngày chốt.
- Kỳ mở truy vấn giao dịch; chốt kỳ lưu số liệu cố định, kiểm tra quyền, công thức và nối tiếp tồn đầu; không sửa số liệu kỳ đã chốt/khóa. UNIQUE(MaKy, MaSP) cho báo cáo tồn, UNIQUE(MaKy, Ngay) cho báo cáo doanh thu. Ngày báo cáo thuộc đúng kỳ, tổng doanh thu ngày bằng tổng hai nhóm.

## 8. Quyết định cập nhật schema và phân quyền

Các quyết định sau được người phụ trách Database xác nhận ngày 21/12/2026, đã triển khai trong `InitialCreate` và được kiểm tra trên SQL Server. Đây là quy ước hiện tại để tích hợp; không còn để hai vấn đề vai trò và đơn giá ở trạng thái chờ quyết định trong DB contract.

| Nội dung | Quy ước triển khai |
|---|---|
| `NGUOIDUNG.VaiTro` | `NhanVienBanHang`, `NhanVienKho`, `QuanLy` (ba giá trị đúng theo V6 mục 4.4.6) |
| `CT_PHIEUMUAHANG.DonGiaMua` | `> 0` (theo V6 mục 4.4.8) |
| `SANPHAM.DonGiaMua` | `>= 0` (giữ nguyên V6 mục 4.4.3) |
| `NHATKYTHAYDOIQUYDINH.ThoiDiemCapNhat` | `DATETIME2(0) NOT NULL DEFAULT SYSDATETIME()` (theo V6 mục 4.4.21) |

Ràng buộc tương ứng: `CK_NGUOIDUNG_VaiTro`, `CK_CT_PHIEUMUAHANG_DonGiaMua`, `CK_SANPHAM_DonGiaMua` và DEFAULT thời điểm nhật ký. Backend phải gửi đúng chuỗi vai trò đã chốt, không gửi `NhanVien` hoặc `Admin`. Không lưu mật khẩu gốc; dùng cơ chế băm và xác minh thống nhất với Backend.

### 8.1. Phân quyền khi tích hợp

- `NhanVienBanHang`: vai trò nhân viên bán hàng.
- `NhanVienKho`: vai trò nhân viên kho/mua hàng.
- `QuanLy`: vai trò quản lý, duyệt/từ chối phiếu mua, xác nhận kiểm kê và thực hiện các chức năng quản lý theo quyền được cấp.
- Người lập và người duyệt/xác nhận phải khác nhau. Kiểm tra vai trò, tình trạng làm việc và quyền của từng thao tác tại Backend. CHECK của `VaiTro` chỉ giới hạn giá trị được lưu; không cấp quyền thao tác hay xác thực đăng nhập.
- Phạm vi chi tiết của từng vai trò đối với lập/sửa phiếu, dịch vụ, tra cứu, danh mục và báo cáo cần đồng bộ trong `ROLE_MATRIX.md` và policy Backend. Không tự suy diễn thêm lệnh cấm đối với quản lý, không mặc định mọi quản lý đều có `CoQuyenChuyenNguoc = 1`.

### 8.2. Tài liệu cần đồng bộ

V6 chương 1, YCHT05, mục 4.1.4 và 4.3 còn ghi hai nhóm quyền; QĐ4 và mô tả thuật toán lập phiếu mua ở mục 2.2.5 còn ghi đơn giá không âm. DBML ERD V2 cũ còn giới hạn hai giá trị vai trò và `CT_PHIEUMUAHANG.DonGiaMua >= 0`. Cần chỉnh các mô tả này, các ghi chú ERD và tài liệu phân quyền/README liên quan theo quy ước mới tại mục 8; giữ nguyên 21 bảng, tên cột, kiểu dữ liệu và quan hệ. Đây là việc đồng bộ tài liệu riêng, chưa xác nhận đã hoàn thành trong repository.

Không tự thêm trạng thái nháp/hủy hoặc chức năng điều chỉnh tồn ngoài phạm vi đã thống nhất.

## 9. Trách nhiệm và bàn giao

**Database:** Entities, DbContext, Fluent API (PK, FK, UNIQUE, CHECK, DEFAULT, NOT NULL, precision, IDENTITY, computed column), migrations, seed dữ liệu demo, kiểm thử ràng buộc và tài liệu cài đặt. Bảo toàn 21 bảng nghiệp vụ; không tính bảng lịch sử migration do EF Core quản lý vào 21 bảng.

**Backend phối hợp Database:** Kiểm tra quyền, trạng thái, quy tắc đơn vị, thanh toán, tính tiền, giao dịch nhiều bảng, chống ghi nhận lặp, kỳ chốt/khóa và ràng buộc liên bảng. Không coi việc có FK/CHECK là đủ để bảo đảm toàn bộ nghiệp vụ.

**Definition of Done:** ERD/DBML và tài liệu bảng được đồng bộ, nhóm review; project build; tạo DB DEV qua migration; seed cấu hình và dữ liệu demo; test PK/FK, các ràng buộc và rollback; hướng dẫn kết nối và tạo DB cho thành viên; PR từ feature vào develop để review. Dữ liệu giao dịch mẫu tháng 11 và 12/2026 là kế hoạch demo đã nêu trước đây, chưa được tạo; không bổ sung tính năng nhập hồi tố cho người dùng. Cần phối hợp Backend để chuẩn bị bộ giao dịch nhất quán và không tự cập nhật tồn kho rời khỏi chứng từ.

Không commit mật khẩu, dữ liệu thật hoặc file DB cá nhân. Connection string riêng máy dùng User Secrets/biến môi trường. Không push trực tiếp main/develop; trao đổi với Backend trước khi thay đổi schema.


## 10. Trạng thái triển khai và kết quả kiểm thử (21/12/2026)

### 10.1. Migration và dữ liệu khởi tạo

Database kiểm thử: `JewelryStore_Dev`, SQL Server 2022, EF Core 10.0.16.

| Migration | Trạng thái trên Database DEV đã kiểm tra |
|---|---|
| `20261221035304_InitialCreate` | Đã áp dụng, tạo 21 bảng nghiệp vụ |
| `20261221040337_SeedInitialSettings` | Đã áp dụng, tạo THAMSO nếu chưa có |
| `20261229154700_AddStocktakeRejection` | Chưa áp dụng trên DEV; thêm `PHIEUKIEMKE.LyDoTuChoi` và trạng thái Từ chối |
| `20261230094536_AddEmployeeRights` | Chưa áp dụng trên DEV; thêm bảng `QUYENNGUOIDUNG` |

- `THAMSO`: bản ghi `MaThamSo = 1`, `TiLeTraTruoc = 0.5000` đã được xác nhận sau khi áp dụng migration. Không ghi đè cấu hình đang tồn tại khi khởi tạo lại.
- `scripts/database/SeedDemoCatalog.sql`: dữ liệu danh mục DEV đã được tạo gồm 5 đơn vị tính, 4 loại sản phẩm, 6 sản phẩm, 3 nhà cung cấp, 4 dịch vụ. Các bản ghi demo có mã `DEMO_`; tồn kho và giá mua sản phẩm mẫu ban đầu bằng 0. Thông tin nhà cung cấp mẫu đã được bổ sung theo xác nhận của người thực hiện.
- Không đưa dữ liệu demo vào migration chính thức. Chỉ chạy script demo trên môi trường DEV, không dùng dữ liệu thật. Tài khoản demo ba vai trò và dữ liệu giao dịch mẫu đang chờ phối hợp Backend về cơ chế băm mật khẩu và quy trình nghiệp vụ; chưa xác nhận đăng nhập hoặc giao dịch đầu-cuối.

### 10.2. Kết quả kiểm thử thực tế

Bộ kiểm thử SQL đầy đủ (184 trường hợp) được chạy trong SSMS trên Database DEV. Kết quả tổng hợp từ CSV xuất ra:

| Nhóm kiểm thử | Tổng test | PASS | FAIL |
|---|---:|---:|---:|
| CHECK | 98 | 98 | 0 |
| COMPUTED | 1 | 1 | 0 |
| DEFAULT | 11 | 11 | 0 |
| DELETE | 1 | 1 | 0 |
| FK | 26 | 26 | 0 |
| METADATA | 8 | 8 | 0 |
| NOT NULL | 2 | 2 | 0 |
| PK | 12 | 12 | 0 |
| SEED | 1 | 1 | 0 |
| UNIQUE | 11 | 11 | 0 |
| VALID | 13 | 13 | 0 |
| **Tổng** | **184** | **184** | **0** |

- Tỷ lệ PASS: 100.00%; số transaction còn mở sau kiểm thử: 0.
- Bộ test kiểm tra các trường hợp dữ liệu đúng/sai, PK/FK, CHECK, UNIQUE, NOT NULL, DEFAULT, cột tính toán, metadata và cấu hình. Test dữ liệu dùng transaction và rollback; bộ đếm IDENTITY vẫn có thể tăng.
- 98 test thuộc nhóm CHECK không có nghĩa là có 98 CHECK vật lý: schema có 87 CHECK; một số điều kiện được kiểm tra bằng nhiều tình huống.
- Kết quả chỉ chứng minh các trường hợp đã chạy đạt yêu cầu. Không thay thế kiểm thử quyền truy cập, concurrency, duyệt phiếu mua đúng một lần, giảm tồn có điều kiện, tổng hợp thanh toán, báo cáo và giao dịch nhiều bảng của Backend.

### 10.3. Phạm vi bàn giao và việc còn lại

| Hạng mục | Vị trí hoặc trạng thái |
|---|---|
| Entities | `src/JewelryStore.Web/Models/Entities/` |
| DbContext | `src/JewelryStore.Web/Data/ApplicationDbContext.cs` |
| Fluent API | `src/JewelryStore.Web/Data/Configurations/` |
| EF migrations | `src/JewelryStore.Web/Data/Migrations/` |
| Database contract | `docs/database/DB_CONTRACT.md` (tài liệu này) |
| Script danh mục demo | `scripts/database/SeedDemoCatalog.sql` |
| Script kiểm thử | `scripts/database/TestDatabaseConstraints_Full184.sql` (cần bảo đảm là bản đầy đủ 184 test đã chạy, không phải bản TC01–TC04 cũ) |
| Bằng chứng kiểm thử | `docs/database/database-evidence/` (ba CSV tổng hợp, theo nhóm, chi tiết đã được người thực hiện lưu) |
| Báo cáo test | `docs/database/DB_TEST_REPORT.md` (kiểm tra đã lưu và cập nhật đường dẫn trước khi bàn giao) |
| Hướng dẫn tạo Database | Cần hoàn thiện; sử dụng User Secrets/biến môi trường cho connection string riêng từng máy, migration là nguồn tạo schema |
| ERD/DBML, Word, ROLE_MATRIX | Cần đồng bộ theo mục 8 |
| Tài khoản và giao dịch demo | Cần phối hợp Backend; không lưu mật khẩu gốc hoặc cập nhật tồn trực tiếp |
| GitHub | Commit/push branch `feature/db-schema-tram`, mở PR vào `develop` để nhóm review; chưa xác nhận đã bàn giao/merge |

Không chạy migration cũ thủ công để tạo lại bảng khi đã áp dụng migrations. Mọi thay đổi schema sau khi thống nhất phải có migration mới và được trao đổi với các thành viên Backend.
