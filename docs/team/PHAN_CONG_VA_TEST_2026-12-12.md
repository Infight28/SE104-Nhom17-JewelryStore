# NHÓM 17 – PHÂN CÔNG GITHUB ISSUES VÀ LỊCH KIỂM THỬ

> Ngày lập: 12/12/2026. Phạm vi: ASP.NET Core MVC (.NET 10) + SQL Server. Đây là kế hoạch phân công **đề xuất**, quản lý repository có quyền điều chỉnh sau khi thống nhất với nhóm. Nếu lịch demo vẫn là 30–31/12/2026, ưu tiên các luồng cốt lõi trước.

## 0. Cần xác nhận một chi tiết

Nhóm có hai thành viên tên Bảo: **Hoàng Đức Bảo** và **Lê Hoàng Gia Bảo**. Bản phân công này **tạm giả định Hoàng Đức Bảo làm Frontend**, Lê Hoàng Gia Bảo làm Backend 2. Nếu thực tế ngược lại thì đổi tên hai bạn trong GitHub Issues; phạm vi nhiệm vụ giữ nguyên.

**Không đồng nhất Frontend Prototype với Frontend đã kết nối Backend**: phiên bản Prototype HTML/JS/localStorage đã có, nhưng module Razor dùng dữ liệu SQL Server chưa hoàn thành.

## 1. Phân vai, phạm vi mã nguồn và yêu cầu bàn giao

| Người | Vai trò | Công việc chính | Nơi thường chỉnh sửa / bàn giao |
|---|---|---|---|
| **Dương Thùy Trâm** (repo owner) | Integration + Auth + QA | Cấu hình repo/main/develop, đăng nhập-đăng xuất, server-side role/policy, thiết lập bộ test .NET, điều phối API contract, review PR, báo cáo, demo | `Controllers/Account*`, auth config, `tests/`, `.github/`, `docs/` |
| **Lê Văn Viễn** | Database | ERD, data dictionary, SQL Server schema, PK/FK/CHECK, EF Core entities/DbContext/migrations/seed, truy vấn hỗ trợ báo cáo | `Data/`, `Models/Entities/`, `docs/database/` |
| **Bùi Quốc Cường** | Backend 1 | Danh mục, mua hàng, bán hàng, nhập/xuất/tồn, quy trình lập-sửa/hủy/duyệt chứng từ, validation không âm tồn | `Services/Catalog*`, `Services/Sales*`, `Services/Purchases*`, Controllers tương ứng |
| **Lê Hoàng Gia Bảo** | Backend 2 | Dịch vụ, thu tiền/trả trước, kiểm kê, lịch sử kiểm kê, kỳ kế toán khóa/chốt, các điều kiện kiểm tra và test tương ứng | `Services/Service*`, `Services/Collections*`, `Services/Audit*`, `Services/Period*`, Controllers tương ứng |
| **Hoàng Đức Bảo** | Frontend | Tách Razor Views theo module, giữ thiết kế đã duyệt, validation nhập liệu, khách hàng/tra cứu, gắn với Controller + dữ liệu server, không tiếp tục dùng localStorage ở màn hình đã chuyển | `Views/`, `wwwroot/css`, `wwwroot/js`, ViewModels khi phối hợp backend |

### Nguyên tắc thực hiện

- **Bản quyền mặc định theo Prototype:** Quản lý duyệt/từ chối, quản lý danh mục/báo cáo/kỳ; NV bán lập phiếu bán/dịch vụ/thu tiền; NV kho lập phiếu mua/kiểm kê. Quản lý không trực tiếp lập/sửa chứng từ theo quy tắc hiện hành. Tham chiếu `docs/requirements/ROLE_MATRIX.md`. Những quyền cấu hình động phải thống nhất policy phía server; tuyệt đối không dựa vào việc ẩn nút Frontend.
- **Cường và Gia Bảo không cùng tự sửa schema/migrations.** Đề xuất thay đổi cột hoặc quan hệ qua Issue, Viễn cập nhật DbContext/migrations. Nếu cần thay đổi `Program.cs` để đăng ký Service, trao đổi với Trâm để tránh conflict.
- **QA là trách nhiệm của tất cả thành viên**: người viết tính năng tự viết Unit/Integration test cho tính năng đó; Trâm thiết lập hạ tầng, kiểm tra kết quả và điều phối test chéo, không phải viết mọi test thay cả nhóm.
- Mỗi chức năng phải có **input/output, dữ liệu, quy tắc quyền, trạng thái chứng từ, điều kiện lỗi** được chốt trong Issue trước khi Frontend tích hợp.
- Phần tính toán tồn kho và doanh thu phải dựa trên giao dịch đủ điều kiện được ghi nhận (trạng thái chốt bởi nhóm) và bảo đảm transaction khi có nhiều thao tác cùng lúc.

## 2. Mẫu danh sách GitHub Issues — tạo ngay sau khi thêm collaborators

Mỗi dòng là một Issue; các nhánh gợi ý có thể thêm GitHub username ở cuối theo `CONTRIBUTING.md`.

| Issue | Assignee | Việc phải giao | Điều kiện nghiệm thu tối thiểu |
|---|---|---|---|
| **#01 Repo, setup, build baseline** | Trâm | Tạo `main`/`develop`, add collaborators, CI, hướng dẫn mọi người clone và build | Ít nhất 2 máy `dotnet build` đạt, mở được `/`, `/Progress`, `/healthz`; chụp log |
| **#02 Chốt ERD + hợp đồng dữ liệu/role** | Viễn (chính), Cường/Gia Bảo/Trâm (review) | ERD, data dictionary, bảng quyền, trạng thái và thời điểm tác động tồn/doanh thu, quy tắc sửa/hủy/duyệt | PR tài liệu được duyệt trước khi migration chính thức |
| **#03 SQL Server + EF Core + seed** | Viễn | DbContext, migrations, constraints, seed demo 12/2026 và 11/2026, setup local | `database update` trên DB rỗng đạt, FK/CHECK được kiểm thử, hướng dẫn không lộ password |
| **#04 Auth + phân quyền** | Trâm | Đăng nhập/đăng xuất, password hash/Identity hoặc giải pháp server an toàn, role/policy | 3 vai trò đăng nhập; truy cập trực tiếp URL trái quyền trả từ chối; không xác thực bằng JS |
| **#05 CRUD danh mục** | Cường | Sản phẩm, loại SP, ĐVT, NCC, dịch vụ danh mục phối hợp Gia Bảo | Trường bắt buộc, kiểm tra SĐT/giá/ĐVT, không xóa vật lý khi đang được tham chiếu; test pass |
| **#06 Mua/bán + tồn kho** | Cường | Lập/sửa/hủy, chờ duyệt/duyệt, sổ phát sinh hoặc tồn kho giao dịch | Không bán vượt tồn, đúng ĐVT, đơn giá không âm, người lập khác người duyệt, cập nhật DB nguyên tử |
| **#07 Phiếu dịch vụ + thu tiền** | Gia Bảo | Phiếu dịch vụ, tỷ lệ trả trước, thu bổ sung, trạng thái giao, lịch sử thu | Không vượt số phải thu; tỷ lệ theo quy định; không cập nhật trái quyền/đúng kỳ khóa |
| **#08 Kiểm kê + kỳ kế toán** | Gia Bảo; Viễn hỗ trợ truy vấn | Lập/duyệt phiếu kiểm kê, lịch sử tồn theo ngày, khóa/chốt/mở kỳ đúng quyền | Tồn theo ngày đúng; kiểm kê không tùy tiện đổi tồn; cấm thao tác kỳ khóa |
| **#09 Báo cáo + tra cứu lịch sử** | Trâm (Controller), Viễn (query), Bảo Frontend (View) | Báo cáo tồn/doanh thu theo tháng, tra cứu SĐT/mã/tên và lịch sử khách | Mặc định tháng hiện tại và đổi tháng được; không đếm đơn chờ vào doanh thu đã ghi nhận |
| **#10 Tách Razor và tích hợp từng module** | Bảo Frontend | Layout, Account, Catalog, Sales/Purchases, Services, Audit, Reports (tách PR theo màn hình) | Dữ liệu lấy từ Backend; sau khi chuyển module đó không ghi `localStorage` cùng lúc |
| **#11 Bộ test + test hồi quy + demo** | Trâm (điều phối); cả nhóm thực hiện | Tạo xUnit/NUnit project, từng người viết test của mình, kiểm thử chéo, log lỗi, dữ liệu demo | CI chạy `dotnet test` khi project test tồn tại; có bảng pass/fail, bằng chứng và ghi tiến độ thật |

**Nên tạo nhiều Issue con nhỏ:** ví dụ #06a mua hàng, #06b bán hàng, #06c duyệt/sửa/hủy và tồn. Mỗi PR chỉ nên tập trung một thay đổi kiểm chứng được.

## 3. Lịch triển khai nếu demo 30–31/12/2026

| Ngày | Đầu ra cần có | Ai phụ trách chính | Kiểm thử có thể thực hiện |
|---|---|---|---|
| **12/12** | Tạo repo, chia Issue, clone và build, xem Prototype | Trâm + cả nhóm | **Bắt đầu ngay:** build/smoke UI, xem role demo; đây chưa phải test C#/DB |
| **13/12** | Chốt chức năng tối thiểu, role matrix, ERD và trạng thái phiếu | Viễn + cả nhóm | Review tài liệu, test case checklist, xác định expected result |
| **14–16/12** | Schema/migrations bước đầu, Auth, test project mẫu, Layout/ViewModels | Viễn + Trâm + Bảo | **Unit test** Auth/validation thuần; **Integration test DB** sau khi migration hoạt động |
| **17–21/12** | Danh mục, mua/bán, phiếu dịch vụ/thu tiền, Razor từng module | Cường + Gia Bảo + Bảo | Unit test mỗi Service, integration tests, manual test theo từng màn hình đã nối |
| **22–25/12** | Kiểm kê/kỳ khóa, báo cáo/tháng, tra cứu khách, hoàn thiện kết nối | Gia Bảo + Viễn + Trâm + Bảo | **End-to-end theo luồng** đăng nhập → lập → duyệt → tồn → báo cáo |
| **26–28/12** | Test chéo tất cả vai trò, sửa lỗi và đối chiếu với BM/QĐ | Cả nhóm | Regression: giá âm, SL lẻ sai đơn vị, SĐT, kỳ khóa, sửa/hủy, tồn theo ngày, báo cáo tháng |
| **29/12** | Chốt nhánh demo, seed dữ liệu, dự phòng lỗi | Trâm + cả nhóm | Chạy demo trên ít nhất 2 máy / tài khoản, không merge chức năng mới rủi ro cao |
| **30–31/12** | Demo theo lịch đã đăng ký (nếu vẫn giữ lịch này) | Cả nhóm | Dùng bộ kịch bản đã kiểm chứng |

Nếu thiếu thời gian, ưu tiên hoàn thiện **Auth → danh mục → mua/bán → tồn kho → báo cáo** trước; các chức năng chưa hoàn thành phải ghi đúng phần trăm trong báo cáo, không tính giao diện mô phỏng là chức năng C# đã xong.

## 4. Khi nào bắt đầu test và test thế nào?

### Test ngay 12/12 — dự án khung và Prototype

```powershell
dotnet --version
dotnet restore .\src\JewelryStore.Web\JewelryStore.Web.csproj
dotnet build .\src\JewelryStore.Web\JewelryStore.Web.csproj
dotnet watch run --project .\src\JewelryStore.Web\JewelryStore.Web.csproj
```

- Mở URL được in ở terminal (mặc định có thể là `http://localhost:5037`), đăng nhập thử 3 vai trò **demo**.
- Có thể chạy thêm `python .\scripts\check_static.py` và `node --check .\src\JewelryStore.Web\wwwroot\js\prototype-app.js` nếu đã cài Python/Node.
- **Chưa thể test tính đúng của Backend/.NET hay Database, vì hiện chưa được triển khai**.

### Unit test — bắt đầu khi có Service/validation bằng C#

**Hiện `tests/` chỉ có README, chưa có `.csproj` kiểm thử.** Trâm tạo test project, sau đó mỗi Backend Dev bổ sung file test cho module của mình:

```powershell
dotnet new xunit -n JewelryStore.Tests -o .\tests\JewelryStore.Tests
dotnet add .\tests\JewelryStore.Tests\JewelryStore.Tests.csproj reference .\src\JewelryStore.Web\JewelryStore.Web.csproj
dotnet test .\tests\JewelryStore.Tests\JewelryStore.Tests.csproj
```

Các lệnh trên được chạy sau khi cài đúng SDK, có thể cần tải gói NuGet. Không tạo project test trùng nhau ở nhiều nhánh. Chỉ dùng `dotnet test` để kết luận đạt khi **đã viết test nghiệp vụ có assertions**.

### Integration test — sau khi có Database

- Dùng **SQL Server test** riêng, migration chạy trên DB rỗng, seed ổn định; không dùng DB demo thật để chạy test phá dữ liệu.
- Kiểm thử FK/CHECK, transaction rollback, khả năng chặn thao tác trái quyền, không âm tồn khi sửa/hủy.
- Trước khi chạy integration tests, đặt connection string trong user-secrets/environment **ngoài Git**.

### Kiểm thử luồng đầy đủ — ngay khi module đầu tiên đã kết nối

Ví dụ module bán hàng: đăng nhập NV bán → lập phiếu → nhập dữ liệu sai/đúng → quản lý duyệt (tài khoản khác) → đối chiếu tồn → xem báo cáo. Không phải chờ các module khác mới test được luồng này.

## 5. Trước khi Trâm chấp nhận một Pull Request

- [ ] Thành viên dẫn link Issue, mô tả đầu vào/kết quả và danh sách file đã sửa.
- [ ] `dotnet build` đạt; nếu có test C# thì `dotnet test` đạt.
- [ ] Tính năng được chạy thử trên máy người viết, có ảnh/video/log hoặc kết quả test.
- [ ] Trường hợp thiếu quyền, nhập sai, trạng thái kỳ khóa được thử nếu liên quan.
- [ ] Nếu thay đổi DB: có migration, update tài liệu, hướng dẫn chạy lại và không lộ secrets.
- [ ] Nếu thay đổi thông tin đầu vào/đầu ra: Frontend/Backend/DB đã cập nhật API contract hoặc tạo Issue liên kết.
- [ ] Trâm hoặc người khác review trước khi merge `develop`.

Chỉ merge `develop` → `main` khi một luồng nghiệp vụ tích hợp chạy đúng và bộ test hồi quy đạt. Không dùng `git push --force` trên nhánh chung.

## 6. Cách thành viên làm việc trên GitHub

1. Vào tab **Issues**, nhận Issue được gán; đọc tiêu chí nghiệm thu và tài liệu module.
2. Cập nhật `develop` rồi tạo nhánh `feature/<module>-<username>` (không code trên `main`).
3. Viết code + test, chạy `dotnet build`/`dotnet test` và thử trực tiếp trên `dotnet watch`.
4. Commit, push nhánh, mở PR **vào `develop`**, ghi cách test và ảnh/log.
5. Sau review và merge, cập nhật lại `develop` trước khi nhận Issue tiếp theo.

**Cả nhóm đọc:** README → `docs/team/MEMBER_START_HERE.md` → `docs/team/PHAN_CONG_VA_TEST_2026-12-12.md` → tài liệu module.
