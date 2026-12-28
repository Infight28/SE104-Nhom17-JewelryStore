# BÁO CÁO KIỂM THỬ & KỊCH BẢN KIỂM THỬ (PHẦN CỦA CƯỜNG)

- **Người thực hiện:** Bùi Quốc Cường (`24520235`)
- **Phạm vi kiểm thử:** Danh mục (Sản phẩm, Loại sản phẩm, Đơn vị tính, Nhà cung cấp, Dịch vụ), Lập/Sửa phiếu mua hàng, Duyệt/Từ chối phiếu mua hàng, Lập/Tra cứu phiếu bán hàng, Tra cứu & cập nhật tồn kho.
- **Nhánh đối chiếu & kiểm thử:** `develop` (gốc `origin/develop` commit `74dc7ff51a40f8c5c9b195834a455a7a9ee17fe4`, kèm 5 bản vá lỗi an toàn tại local)
- **Tài liệu chuẩn đối chiếu:** Báo cáo `Nhom17QLKDVBĐQ_7.docx` (BM1–BM5, BM7–BM9; QĐ1–QĐ5, QĐ7, QĐ15; mục 2.1.4; Chương 4)
- **Trạng thái kiểm thử:** **ĐÃ HOÀN TẤT KIỂM THỬ THỰC TẾ TRÊN LOCAL (SQL Server + Chrome E2E)**

---

## 1. Kết quả tổng hợp kiểm thử thực tế trên Local

1. **Môi trường kiểm thử:**
   - `.NET 10 SDK` (`10.0.405`), SQL Server local (`localhost`, CSDL `JewelryStore_Dev` khởi tạo từ EF Core Migrations `InitialCreate` + `SeedInitialSettings` + `scripts/database/SeedDemoCatalog.sql`: đủ `21 bảng, 137 cột, 21 PK, 26 FK, 87 CHECK, 14 DEFAULT`).
   - 3 tài khoản kiểm thử nội bộ: Quản lý (`ql_demo` / `QL_DEMO`), Nhân viên bán hàng (`ban_demo` / `BH_DEMO`), Nhân viên kho (`kho_demo` / `KHO_DEMO`).
   - Chuỗi kết nối lưu trong `dotnet user-secrets` (không commit vào mã nguồn).
2. **Bộ kiểm thử tự động tích hợp SQL Server (`dotnet test`):**
   - Lệnh: `dotnet test .\tests\JewelryStore.Tests\JewelryStore.Tests.csproj` (kèm `TEST_SQLSERVER_CONNECTION` trỏ tới SQL Server thật).
   - **Kết quả:** **`171 / 171 PASS` (`0 FAIL, 0 SKIP`)** — bao gồm cả test hồi quy mới `Search_ExcludesNextDayMidnight_AndNormalizesPhoneAndSupplierCode` cho BUG-01 & BUG-02.
3. **Kiểm thử giao diện trực tiếp trên trình duyệt Google Chrome (`http://localhost:5037`, viewport `1440×900`):**
   - **Kết quả:** **`39 / 39` kịch bản hợp lệ & không hợp lệ đều `PASS`** xuyên suốt 3 vai trò (`ql_demo`, `kho_demo`, `ban_demo`), kèm bộ 12 ảnh giao diện thực tế trong `docs/report/screenshots/` (đã chèn vào [Chuong5_ThietKeGiaoDien_Cuong.docx](../report/Chuong5_ThietKeGiaoDien_Cuong.docx)).
   - Các chứng từ mẫu lập thực tế qua giao diện trên `JewelryStore_Dev`:
     - Phiếu mua #1 `PMA1D22EBD1EC149588E` (`DEMO_NCC01`, lập 5,5 Chỉ SP01 + 6 Chiếc SP03 + 4 Chiếc SP04 → sửa thành 5 Chỉ SP01, tổng `109.800.000,00 đ` → Quản lý **Đã duyệt**).
     - Phiếu mua #2 `PM5813C447C8514F08A6` (`DEMO_NCC02`, 10 Chiếc SP05, tổng `6.500.000,00 đ` → Quản lý **Từ chối**, lý do *"Sai đơn giá nhập mẫu"*).
     - Phiếu mua #3 `PM31C1AF115446421390` (`DEMO_NCC03`, 3,5 Carat SP06, tổng `42.000.000,00 đ` → giữ trạng thái **Chờ duyệt**).
     - Phiếu bán #1 `PBB14B5B27279F4EC891` (`Nguyễn Văn An`, Tiền mặt, 2 Chiếc SP03 + 1,5 Chỉ SP01, tổng `24.545.000,00 đ`, nhận `25.000.000,00 đ`, thừa `455.000,00 đ`).
     - Phiếu bán #2 `PBA12F58917DB9413381` (`Khách lẻ`, Chuyển khoản, 1 Chiếc SP04, tổng `10.120.000,00 đ`, nhận đúng tổng tiền).

---

## 2. Danh sách lỗi / điểm bất nhất phát hiện và trạng thái xử lý

> Ghi theo đúng mẫu báo lỗi nhóm yêu cầu (**Vai trò / Tài khoản → Các bước thực hiện → Kết quả thực tế → Kết quả mong muốn → Vị trí code / Trạng thái**).

### Nhóm 2.1 — 5 lỗi đã sửa sạch trên local & kiểm chứng PASS (không ảnh hưởng schema/phân quyền)

#### BUG-01 (Trung bình) — **[ĐÃ SỬA & ĐÃ KIỂM CHỨNG]** Lọc `Đến ngày` ở Tra cứu phiếu mua có nguy cơ làm tròn `DATETIME2(0)` lọt phiếu `00:00:00` ngày hôm sau
- **Vai trò / Tài khoản:** Cả 3 vai trò (`ql_demo`, `kho_demo`, `ban_demo`).
- **Màn hình / Đường dẫn:** `/transactions/purchases` & API `GET /api/v1/purchases`.
- **Nguyên nhân cũ:** `PurchaseService.cs` dùng `r.NgayLap <= to.ToDateTime(TimeOnly.MaxValue)` (`23:59:59.9999999`), SQL Server cột `DATETIME2(0)` làm tròn lên `00:00:00` ngày hôm sau.
- **Cách sửa & Kiểm chứng:** Đổi sang `< to.AddDays(1).ToDateTime(TimeOnly.MinValue)` (có kiểm tra biên `DateOnly.MaxValue`) đồng bộ `SaleService.cs`; bổ sung `[SqlServerFact]` `Search_ExcludesNextDayMidnight_AndNormalizesPhoneAndSupplierCode` trong `PurchaseIntegrationTests.cs` → **PASS**.

#### BUG-02 (Trung bình) — **[ĐÃ SỬA & ĐÃ KIỂM CHỨNG]** Tra cứu phiếu mua theo SĐT có dấu cách/`+84` hoặc theo Mã NCC ở ô `Từ khóa` không ra kết quả
- **Vai trò / Tài khoản:** Cả 3 vai trò (`ql_demo`, `kho_demo`, `ban_demo`).
- **Màn hình / Đường dẫn:** `/transactions/purchases`.
- **Nguyên nhân cũ:** `PurchaseService.SearchAsync` chỉ so khớp `SoDienThoai.Contains(keyword)` chưa chuẩn hóa SĐT và chưa tìm theo `r.MaNCC`.
- **Cách sửa & Kiểm chứng:** Chuẩn hóa SĐT bằng `ValidationHelpers.NormalizePhone(keyword)` và bổ sung `r.MaNCC.Contains(keyword)` trong `PurchaseService.cs`; kiểm chứng bằng `dotnet test` + test trực tiếp Chrome (`PUR-10b` với `+84 901 234 567` và `DEMO_NCC01`) → **PASS**.

#### BUG-03 (Trung bình) — **[ĐÃ SỬA & ĐÃ KIỂM CHỨNG]** Chi tiết phiếu mua (`Người xử lý`) và phiếu bán (`Người lập`) thiếu Họ tên nhân viên
- **Vai trò / Tài khoản:** Cả 3 vai trò (`ql_demo`, `kho_demo`, `ban_demo`).
- **Màn hình / Đường dẫn:** `/transactions/purchases/{code}/details`, `/transactions/sales/{code}/details`.
- **Nguyên nhân cũ:** `Details.cshtml` chỉ hiển thị `@p.ProcessedBy` / `@s.CreatedBy` (chỉ có mã NV, không có họ tên như dòng `Người lập` của phiếu mua).
- **Cách sửa & Kiểm chứng:** Bổ sung `ProcessedByName` & `SaleCreatedByName` trên ViewModel `VoucherDetailPage` + nạp trong `VoucherPagesController.Details` (không đổi DTO API); kiểm chứng trên Chrome (`APP-01` hiện `Quản lý thử nghiệm (QL_DEMO)`, `SAL-01` & ảnh [5_3_9_chi_tiet_phieu_ban.png](../report/screenshots/5_3_9_chi_tiet_phieu_ban.png) hiện `Nhân viên bán hàng thử nghiệm (BH_DEMO)`) → **PASS**.

#### BUG-05 (Trung bình) — **[ĐÃ SỬA & ĐÃ KIỂM CHỨNG]** Phiếu mua `Chờ duyệt` thuộc kỳ đã chốt/khóa ẩn nút Sửa/Duyệt/Từ chối nhưng không giải thích nguyên nhân
- **Vai trò / Tài khoản:** Quản lý (`ql_demo`) và Nhân viên kho (`kho_demo`).
- **Màn hình / Đường dẫn:** `/transactions/purchases/{code}/details`.
- **Cách sửa & Kiểm chứng:** Bổ sung cờ `PendingBlockedByClosedPeriod` trong `VoucherDetailPage` / `VoucherPagesController` và dòng giải thích rõ trên `Details.cshtml`: *"Kỳ kế toán liên quan đã chốt hoặc khóa nên không thể sửa, duyệt hoặc từ chối phiếu mua này."* (`dotnet test` **PASS**).

#### BUG-06 (Thấp) — **[ĐÃ SỬA & ĐÃ KIỂM CHỨNG]** Nhãn bộ lọc Tình trạng & ô tìm kiếm NCC trên Danh mục chưa đồng bộ; thiếu chú thích khóa ĐVT trên form Sửa
- **Vai trò / Tài khoản:** Quản lý (`ql_demo`) và nhân viên xem danh mục.
- **Màn hình / Đường dẫn:** `/catalog/products`, `/catalog/suppliers`, `/catalog/services`, `/catalog/{kind}/{id}/edit`.
- **Cách sửa & Kiểm chứng:** Cập nhật `CatalogPages/Index.cshtml` hiển thị nhãn tình trạng đặc thù (`Đang/Ngừng kinh doanh`, `Đang/Ngừng hợp tác`, `Đang/Ngừng hoạt động`), nhãn tìm kiếm NCC `"Từ khóa (mã, tên, SĐT)"`, và thêm ghi chú giải thích ràng buộc đổi ĐVT trong `CatalogPages/Editor.cshtml`; kiểm chứng trên Chrome (`CAT-10`, `CAT-11b`, ảnh [5_3_1_danh_muc.png](../report/screenshots/5_3_1_danh_muc.png) & [5_3_2_them_sua_danh_muc.png](../report/screenshots/5_3_2_them_sua_danh_muc.png)) → **PASS**.

---

### Nhóm 2.2 — Điểm ghi nhận để thảo luận / gửi thành viên phụ trách (KHÔNG tự ý sửa để tránh xung đột nhóm)

#### BUG-04 (Trung bình — **Gửi Trâm / Viễn chốt quy ước**) — Sửa/thêm Đơn vị tính và sửa Tên/ĐVT của Loại SP chưa ghi vào `NHATKYTHAYDOIQUYDINH`
- **Vai trò / Tài khoản:** Quản lý (`ql_demo`) tại `/catalog/units`, `/catalog/types`.
- **Thực tế:** `ProductTypeService` chỉ ghi `NHATKYTHAYDOIQUYDINH` khi đổi `PhanTramLoiNhuan`; `UnitService` chưa ghi nhật ký.
- **Lý do chưa sửa ngay:** Bộ `CatalogIntegrationTests` hiện kiểm tra `SingleAsync()` trên `NHATKYTHAYDOIQUYDINH` theo quy ước đặt tên trường do nhóm thống nhất — cần Trâm và Viễn chốt tên tham số ghi nhật ký trước khi bổ sung.
- **Vị trí mã nguồn:** `src/JewelryStore.Web/Services/Catalog/UnitService.cs`, `ProductTypeService.cs`.

#### BUG-07 (Thấp — **Gửi Trâm / Viễn xác nhận nghiệp vụ**) — Sản phẩm chỉ mới xuất hiện trong phiếu mua `Từ chối` hoặc `Chờ duyệt` đã bị khóa chỉnh sửa `Đơn giá mua`
- **Vai trò / Tài khoản:** Quản lý (`ql_demo`) tại `/catalog/products/{id}/edit`.
- **Thực tế:** `CatalogGuards.HasProductReferencesAsync` kiểm tra mọi bản ghi `CT_PHIEUMUAHANG` kể cả khi phiếu mua bị `Từ chối` (tồn vẫn `0`). Đã giữ nguyên để đồng bộ với `CatalogPageIntegrationTests`, đề xuất nhóm xác nhận lại xem có muốn giữ bảo toàn nghiêm ngặt hay chỉ khóa giá sau phiếu mua `Đã duyệt` / phiếu bán.

#### BUG-08 (Thấp — **Phát hiện thực tế trên Chrome, gửi Gia Bảo**) — Cột `Tồn hiện tại` trên màn hình Lập phiếu bán hiển thị `6.000` dễ hiểu nhầm là sáu nghìn
- **Vai trò / Tài khoản:** Nhân viên bán hàng (`ban_demo`).
- **Màn hình / Đường dẫn:** `/transactions/sales/create` (xem ảnh [5_3_8_lap_phieu_ban.png](../report/screenshots/5_3_8_lap_phieu_ban.png)).
- **Các bước thực hiện:** Đăng nhập `ban_demo` → mở `/transactions/sales/create` → chọn `DEMO_SP03` (tồn thực tế `6` Chiếc) hoặc `DEMO_SP01` (tồn `5` Chỉ).
- **Kết quả thực tế:** Cột `Tồn hiện tại` hiển thị `6.000` và `5.000` vì `voucher-pages.js` dòng 53 gán trực tiếp `option.dataset.stock` (chuỗi `DECIMAL(18,3)` xuất bằng `InvariantCulture`), trong khi các cột tiền bên cạnh dùng dấu `.` làm dấu phân cách hàng nghìn theo chuẩn Việt Nam nên rất dễ nhìn nhầm thành 6 nghìn / 5 nghìn.
- **Kết quả mong muốn:** Định dạng `Tồn hiện tại` theo kiểu Việt Nam và bỏ số `0` thừa ở phần thập phân (ví dụ `6`, `5`, `3,5`), đồng bộ với `/stock-lookup`.
- **Vị trí mã nguồn:** `src/JewelryStore.Web/wwwroot/js/voucher-pages.js` (dòng 53).

#### BUG-09 (Thấp — **Phát hiện thực tế trên Chrome, gửi Gia Bảo**) — Một số ô `<input>` không khai báo `type="text"` thiếu viền bo góc & padding đồng bộ của `app.css`
- **Vai trò / Tài khoản:** Cả 3 vai trò.
- **Màn hình / Đường dẫn:** Ô `Từ khóa` ở `/catalog/products`, `/stock-lookup`, `/transactions/purchases`, `/transactions/sales`; ô `Mã` (readonly) ở `/catalog/.../edit`; ô `Số phiếu` & `Tên khách hàng` ở `/transactions/.../create` (thấy rõ ở ảnh [5_3_1_danh_muc.png](../report/screenshots/5_3_1_danh_muc.png), [5_3_4_danh_sach_phieu_mua.png](../report/screenshots/5_3_4_danh_sach_phieu_mua.png), [5_3_8_lap_phieu_ban.png](../report/screenshots/5_3_8_lap_phieu_ban.png)).
- **Kết quả thực tế:** Các ô `<input>` thiếu thuộc tính `type="text"` bị trình duyệt hiển thị viền xám vuông mặc định thay vì viền bo góc mềm và chiều cao chuẩn như các ô bên cạnh.
- **Kết quả mong muốn:** Bổ sung selector `input:not([type])` trong `app.css` hoặc thêm `type="text"` cho các ô nhập liệu để giao diện đồng bộ hoàn toàn.

---

## 3. Kết quả kiểm thử chi tiết theo từng nhóm kịch bản (Hợp lệ & Không hợp lệ)

### Nhóm A: Danh mục (Sản phẩm, Loại SP, ĐVT, Nhà cung cấp, Dịch vụ)

| Mã TC | Chức năng | Vai trò / TK | Loại | Tóm tắt dữ liệu & Các bước thực hiện | Kết quả mong muốn | Kết quả thực tế (Local + SQL Server) |
|---|---|---|---|---|---|---|
| **CAT-01** | Thêm ĐVT hợp lệ | `ql_demo` | Hợp lệ | `/catalog/units/create` → Tên `Hộp`, Số lẻ `Không` → **Lưu** | Tạo thành công với mã tự sinh, hiện trong danh sách | **PASS** (Chrome E2E + `dotnet test`) |
| **CAT-02** | Thêm ĐVT trùng tên / trống | `ql_demo` | Không hợp lệ | Nhập `chiếc` (trùng không phân biệt hoa thường) → **Lưu** | Chặn lưu, báo *"Tên đơn vị tính đã tồn tại."* | **PASS** (Chrome E2E + `dotnet test`) |
| **CAT-03** | Sửa ĐVT đã có chứng từ | `ql_demo` | Không hợp lệ | Đổi `Cho phép số lượng lẻ` của ĐVT đang dùng trong chứng từ | Chặn lưu (`409 Conflict`), giữ nguyên cấu hình cũ | **PASS** (`CatalogIntegrationTests`, xem ghi chú BUG-04) |
| **CAT-04** | Xóa ĐVT chưa/đã sử dụng | `ql_demo` | Hợp lệ & Sai | Xóa ĐVT `Hộp` mới tạo; kiểm tra nút Xóa của `DEMO_DVT01` (đã dùng) | Xóa `Hộp` thành công; `DEMO_DVT01` bị `disabled` nút Xóa | **PASS** (Chrome E2E + `dotnet test`) |
| **CAT-05** | Thêm/Sửa Loại SP hợp lệ | `ql_demo` | Hợp lệ | Tạo/Sửa Loại SP, đổi `% lợi nhuận` → kiểm tra `NHATKYTHAYDOIQUYDINH` | Lưu đúng tỉ lệ thập phân & ghi vết nhật ký quy định | **PASS** (`CatalogIntegrationTests`) |
| **CAT-06** | Thêm Loại SP % âm / sai định dạng | `ql_demo` | Không hợp lệ | `/catalog/types/create` → Lợi nhuận `-5` → **Lưu** | Chặn lưu, báo *"Nhập phần trăm không âm, tối đa 4 chữ số thập phân..."* | **PASS** (Chrome E2E + `dotnet test`) |
| **CAT-07** | Đổi ĐVT / Xóa Loại SP đã dùng | `ql_demo` | Không hợp lệ | Sửa ĐVT hoặc xóa Loại SP đã gắn sản phẩm tồn/chứng từ | Chặn đổi ĐVT và vô hiệu hóa/chặn xóa | **PASS** (`CatalogIntegrationTests` + chú thích BUG-06) |
| **CAT-08** | Thêm Sản phẩm mới hợp lệ | `ql_demo` | Hợp lệ | Tạo SP mới với giá mua `≥ 0` | Tạo `SPxxx`, `SoLuongTon = 0`, `Đang kinh doanh`, tính đúng Giá bán | **PASS** (`CatalogIntegrationTests`) |
| **CAT-09** | Thêm Sản phẩm giá âm / tên rỗng | `ql_demo` | Không hợp lệ | `/catalog/products/create` → Giá `-100` → **Lưu** | Chặn lưu, báo *"Nhập số tiền không âm, tối đa 2 chữ số thập phân..."* | **PASS** (Chrome E2E + `dotnet test`) |
| **CAT-10** | Sửa / Khóa giá / Khóa nút Xóa SP | `ql_demo` | Hợp lệ & Sai | Kiểm tra `DEMO_SP01` (đã có phiếu mua duyệt) vs `DEMO_SP02` (chưa dùng) | `DEMO_SP01` khóa nút Xóa & khóa `readonly` ô Giá mua; `DEMO_SP02` mở nút Xóa | **PASS** (Chrome E2E, ảnh `5_3_1`, `5_3_2`, xem BUG-07) |
| **CAT-11** | CRUD Nhà cung cấp + chuẩn hóa SĐT | `ql_demo` | Hợp lệ & Sai | Nhập SĐT `12345` → chặn; sửa `DEMO_NCC01` thành `+84 901 234 567` → lưu | Chặn `12345` (*"Số điện thoại không hợp lệ."*), chuẩn hóa thành `0901234567` | **PASS** (Chrome E2E + BUG-06 verified) |
| **CAT-12** | Phân quyền Danh mục | `kho_demo`, `ban_demo` | Không hợp lệ | Xem `/catalog/products`; truy cập thẳng `/catalog/products/create` | Không hiện nút Thêm/Sửa/Xóa; truy cập `/create` trả **403 AccessDenied** | **PASS** (Chrome E2E + `dotnet test`) |

### Nhóm B: Lập & Sửa phiếu mua hàng (BM4, BM8, QĐ4)

| Mã TC | Chức năng | Vai trò / TK | Loại | Tóm tắt dữ liệu & Các bước thực hiện | Kết quả mong muốn | Kết quả thực tế (Local + SQL Server) |
|---|---|---|---|---|---|---|
| **PUR-01** | Lập phiếu mua hợp lệ (ĐVT lẻ & nguyên) | `kho_demo` | Hợp lệ | Lập `PMA1D22EBD1EC149588E` (`DEMO_NCC01`, `SP01` 5,5 Chỉ + `SP03` 6 Chiếc + `SP04` 4 Chiếc = `114.100.000,00 đ`) → kiểm tra `/stock-lookup` | Trạng thái `Chờ duyệt`; kiểm tra `/stock-lookup` thấy `Tồn = 0`, `Đơn giá mua = 0,00` (chưa tăng) | **PASS** (Chrome E2E, ảnh `5_3_5`) |
| **PUR-02** | Lập phiếu mua SL lẻ cho ĐVT Chiếc | `kho_demo` | Không hợp lệ | Chọn `DEMO_SP03` (Chiếc), nhập SL `0.5` → **Lưu & gửi duyệt** | Chặn lưu: *"Dòng 1: số lượng phải dương, phù hợp đơn vị tính..."* | **PASS** (Chrome E2E + `dotnet test`) |
| **PUR-03** | Lập phiếu mua SL ≤ 0 hoặc Giá ≤ 0 | `kho_demo` | Không hợp lệ | Nhập Đơn giá `0` → **Lưu & gửi duyệt** | Chặn lưu: *"Dòng 1: đơn giá mua phải dương, tối đa 2 chữ số thập phân."* | **PASS** (Chrome E2E + `dotnet test`) |
| **PUR-04** | Lập phiếu mua trùng mã SP | `kho_demo` | Không hợp lệ | Thêm 2 dòng đều chọn `DEMO_SP01` → **Lưu & gửi duyệt** | Chặn lưu: *"Mỗi sản phẩm chỉ xuất hiện một lần trên phiếu mua."* | **PASS** (Chrome E2E + `dotnet test`) |
| **PUR-05** | Lập phiếu mua với NCC / SP ngừng hoạt động | `kho_demo` | Không hợp lệ | Gửi phiếu chứa NCC ngừng hợp tác hoặc SP ngừng kinh doanh | Server chặn lưu & không thay đổi dữ liệu | **PASS** (`PurchaseIntegrationTests`) |
| **PUR-06** | Sửa phiếu mua `Chờ duyệt` của chính mình | `kho_demo` | Hợp lệ | Sửa `PMA1D22EBD1EC149588E`: đổi `DEMO_SP01` từ `5.5` → `5` → **Lưu cập nhật** | Tổng cập nhật `109.800.000,00 đ`, giữ nguyên số phiếu & trạng thái `Chờ duyệt`, tồn vẫn `0` | **PASS** (Chrome E2E + `dotnet test`) |
| **PUR-07** | Sửa phiếu mua của người khác / đã xử lý | `kho_demo` | Không hợp lệ | Truy cập sửa phiếu `Đã duyệt`, `Từ chối` hoặc của NV kho khác | Chặn sửa (`403` / báo lỗi nghiệp vụ) | **PASS** (`PurchaseIntegrationTests`) |
| **PUR-08** | Lập phiếu mua khi kỳ đã chốt/khóa | `kho_demo` | Không hợp lệ | Lập phiếu trong tháng đã chốt/khóa | Chặn lập phiếu, báo kỳ kế toán đã chốt/khóa | **PASS** (`PurchaseIntegrationTests`) |
| **PUR-09** | Phân quyền lập phiếu mua | `ql_demo`, `ban_demo` | Không hợp lệ | Truy cập trực tiếp `/transactions/purchases/create` | Trả **403 AccessDenied** | **PASS** (Chrome E2E cả 2 vai trò) |
| **PUR-10** | Tra cứu phiếu mua (ngày sai, SĐT `+84`, Mã NCC, biên ngày) | `ql_demo` | Hợp lệ & Sai | Lọc `Từ ngày > Đến ngày`; tìm `+84 901 234 567` và `DEMO_NCC01`; test mốc `00:00:00` ngày sau | Báo lỗi ngày sai; tìm khớp SĐT chuẩn hóa & Mã NCC; không lọt ngày hôm sau | **PASS** (Chrome E2E + test hồi quy BUG-01/02) |

### Nhóm C: Duyệt & Từ chối phiếu mua hàng (BM4, QĐ4)

| Mã TC | Chức năng | Vai trò / TK | Loại | Tóm tắt dữ liệu & Các bước thực hiện | Kết quả mong muốn | Kết quả thực tế (Local + SQL Server) |
|---|---|---|---|---|---|---|
| **APP-01** | Duyệt phiếu mua hợp lệ | `ql_demo` | Hợp lệ | Duyệt `PMA1D22EBD1EC149588E` → kiểm tra chi tiết & `/stock-lookup` | Trạng thái `Đã duyệt`, `Người xử lý: Quản lý thử nghiệm (QL_DEMO)`; tồn tăng `SP01=5`, `SP03=6`, `SP04=4` và cập nhật đúng `DonGiaMua` | **PASS** (Chrome E2E + BUG-03 verified) |
| **APP-02** | Chống duyệt lặp / xử lý đồng thời | `ql_demo` | Không hợp lệ | Gửi duyệt lại phiếu đã xử lý | Chặn xử lý lặp, tồn kho chỉ cộng đúng 1 lần | **PASS** (`PurchaseIntegrationTests`) |
| **APP-03** | Từ chối phiếu mua thiếu lý do / chỉ khoảng trắng | `ql_demo` | Không hợp lệ | Nhập `"   "` vào `Lý do từ chối` trên `PM5813C447C8514F08A6` → **Từ chối** | Chặn từ chối, phiếu vẫn giữ nguyên `Chờ duyệt` | **PASS** (Chrome E2E + `dotnet test`) |
| **APP-04** | Từ chối phiếu mua có lý do hợp lệ | `ql_demo` | Hợp lệ | Nhập `"Sai đơn giá nhập mẫu"` trên `PM5813C447C8514F08A6` → **Từ chối** | Trạng thái `Từ chối`, lưu đủ lý do & người xử lý; tồn `DEMO_SP05` vẫn là `0` | **PASS** (Chrome E2E, ảnh `5_3_4`) |
| **APP-05** | Duyệt phiếu khi SP/NCC đã ngừng sử dụng | `ql_demo` | Không hợp lệ | Ngừng KD sản phẩm rồi bấm duyệt phiếu đang chờ | Chặn duyệt, rollback giao dịch, tồn không đổi | **PASS** (`PurchaseIntegrationTests`) |
| **APP-06** | NV Kho / NV Bán thử duyệt hoặc từ chối | `kho_demo`, `ban_demo` | Không hợp lệ | Mở chi tiết phiếu `PM31C1AF115446421390`; gửi POST `/approve` | Không hiện khối Xử lý phiếu mua; POST trực tiếp trả **403** | **PASS** (Chrome E2E + `dotnet test`) |
| **APP-07** | Duyệt/từ chối khi kỳ đã chốt/khóa | `ql_demo` | Không hợp lệ | Xử lý phiếu chờ duyệt trong kỳ đã chốt/khóa | Chặn xử lý ở server và hiển thị dòng giải thích trên UI | **PASS** (`PurchaseIntegrationTests` + BUG-05 fixed) |

### Nhóm D: Lập & Tra cứu phiếu bán hàng (BM5, BM9, QĐ5)

| Mã TC | Chức năng | Vai trò / TK | Loại | Tóm tắt dữ liệu & Các bước thực hiện | Kết quả mong muốn | Kết quả thực tế (Local + SQL Server) |
|---|---|---|---|---|---|---|
| **SAL-01** | Lập phiếu bán Tiền mặt có tiền thừa | `ban_demo` | Hợp lệ | Lập `PBB14B5B27279F4EC891` (`Nguyễn Văn An`, Tiền mặt, `SP03`×2 + `SP01`×1,5, nhận `25.000.000 đ`) | Tổng `24.545.000,00 đ`, tiền thừa `455.000,00 đ`, `Người lập: Nhân viên bán hàng thử nghiệm (BH_DEMO)`, hiệu lực ngay | **PASS** (Chrome E2E, ảnh `5_3_8`, `5_3_9`, BUG-03 verified) |
| **SAL-02** | Lập phiếu bán Chuyển khoản + khách lẻ | `ban_demo` | Hợp lệ | Lập `PBA12F58917DB9413381` (trống tên KH, Chuyển khoản, `SP04`×1, bấm `Nhận đúng tổng tiền`) | Khách hàng hiển thị `Khách lẻ`, tổng `10.120.000,00 đ`, tiền thừa `0,00 đ` | **PASS** (Chrome E2E, ảnh `5_3_7`) |
| **SAL-03** | Nhiều dòng cùng 1 mã SP vượt tổng tồn | `ban_demo` | Không hợp lệ | `DEMO_SP03` tồn `6` → dòng 1 SL `4` + dòng 2 SL `3` (tổng 7 > 6) | Server cộng dồn chặn lưu: *"Sản phẩm Nhẫn vàng 18K không đủ tồn kho."* | **PASS** (Chrome E2E + `dotnet test`) |
| **SAL-04** | Bán vượt tồn / sản phẩm tồn = 0 | `ban_demo` | Không hợp lệ | Chọn `DEMO_SP03` nhập SL `99` → **Lưu phiếu bán** | Chặn lưu, rollback transaction, tồn kho không âm | **PASS** (Chrome E2E + `dotnet test`) |
| **SAL-05** | Bán SL lẻ cho ĐVT Chiếc | `ban_demo` | Không hợp lệ | Chọn `DEMO_SP03` (Chiếc) nhập SL `0.5` → **Lưu phiếu bán** | Chặn lưu: *"Số lượng Nhẫn vàng 18K không phù hợp đơn vị tính."* | **PASS** (Chrome E2E + `dotnet test`) |
| **SAL-06** | Thanh toán sai quy định (TM thiếu / CK dư) | `ban_demo` | Không hợp lệ | (a) Tiền mặt nhập `1.000.000` < `5.500.000`; (b) Chuyển khoản nhập `6.000.000` > `5.500.000` | Cả 2 trường hợp bị chặn: *"Tiền mặt phải nhận đủ; chuyển khoản phải đúng tổng tiền."* | **PASS** (Chrome E2E + `dotnet test`) |
| **SAL-07** | Giá bán lịch sử không đổi khi sửa % lợi nhuận / giá mua | `ban_demo` + `ql_demo` | Hợp lệ | Đổi % lợi nhuận hoặc nhập giá mới sau khi đã bán | Phiếu bán cũ giữ nguyên `DonGiaBan` đã chốt | **PASS** (`SaleIntegrationTests`) |
| **SAL-08** | Phân quyền lập phiếu bán & kỳ khóa | `ql_demo`, `kho_demo`, `ban_demo` | Không hợp lệ | `kho_demo` / `ql_demo` vào `/transactions/sales/create`; `ban_demo` lập khi kỳ khóa | Vai trò ngoài quyền trả **403**; kỳ khóa bị chặn lập phiếu | **PASS** (Chrome E2E + `SaleIntegrationTests`) |
| **SAL-09** | Tra cứu & In phiếu bán (BM9, BM5) | 3 vai trò | Hợp lệ & Sai | Mở `/transactions/sales` kiểm tra cả 2 phiếu Tiền mặt & Chuyển khoản | Hiển thị đúng bộ lọc, tổng tiền và giao diện in A4 | **PASS** (Chrome E2E, ảnh `5_3_7`, `5_3_9`) |

### Nhóm E: Tra cứu & Cập nhật tồn kho (BM7, QĐ7)

| Mã TC | Chức năng | Vai trò / TK | Loại | Tóm tắt dữ liệu & Các bước thực hiện | Kết quả mong muốn | Kết quả thực tế (Local + SQL Server) |
|---|---|---|---|---|---|---|
| **INV-01** | Tra cứu tồn kho cơ bản cho cả 3 vai trò | 3 vai trò | Hợp lệ | Mở `/stock-lookup` với cả 3 vai trò | Cả 3 vai trò đều tra cứu được, hiển thị đủ 10 cột chuẩn BM7 | **PASS** (Chrome E2E, ảnh `5_3_3`) |
| **INV-02** | Bộ lọc nâng cao với số thập phân dấu phẩy `3,5` | `ban_demo` | Hợp lệ | Mở `/stock-lookup?quantity=3,5` sau khi đã bán 1,5 Chỉ `DEMO_SP01` | Trả về chính xác 1 kết quả `DEMO_SP01` (`Tồn hiện tại = 3,5`) | **PASS** (Chrome E2E + `dotnet test`) |
| **INV-03** | Nhập sai định dạng ở bộ lọc nâng cao | `ban_demo` | Không hợp lệ | Mở `/stock-lookup?purchasePrice=-100` | Chặn lọc, báo *"Đơn giá mua không hợp lệ. Nhập số không âm, tối đa 2 chữ số thập phân."* | **PASS** (Chrome E2E + `dotnet test`) |
| **INV-04** | Đối chiếu vòng đời cập nhật tồn kho liên hoàn | `kho_demo` → `ql_demo` → `ban_demo` | Hợp lệ | Tồn `0` → Lập PM1 (tồn vẫn `0`) → Sửa PM1 (tồn vẫn `0`) → Duyệt PM1 (`SP01=5, SP03=6, SP04=4`) → Từ chối PM2 (`SP05=0`) → Bán PB1 & PB2 (`SP01=3,5, SP03=4, SP04=3`) | Khớp tuyệt đối từng bước theo QĐ4, QĐ5, QĐ7; Dashboard Quản lý tự cập nhật doanh thu `34.665.000,00 đ` & `1` phiếu mua chờ duyệt | **PASS** (Chrome E2E, ảnh `5_3_3`, `5_3_11`) |
