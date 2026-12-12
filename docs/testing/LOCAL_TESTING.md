# HƯỚNG DẪN CHẠY, XEM THAY ĐỔI VÀ KIỂM THỬ TRÊN MÁY CÁ NHÂN

> Dành cho tất cả thành viên SE104 Nhóm 17. Mở PowerShell tại thư mục gốc repository (nơi có `README.md`). Chỉ dùng dữ liệu giả để test.

## A. Kiểm tra ban đầu — bắt buộc trước khi nhận việc

Cần cài Git, .NET **SDK 10**. Python 3, Node.js chỉ cần khi chạy kiểm tra tài nguyên/JS. Kiểm tra:

```powershell
dotnet --version
git --version
```

Chạy biên dịch khung MVC:

```powershell
dotnet restore .\src\JewelryStore.Web\JewelryStore.Web.csproj
dotnet build .\src\JewelryStore.Web\JewelryStore.Web.csproj
```

Nếu báo thiếu SDK hoặc `NETSDK1045`, kiểm tra/cài đúng **.NET SDK 10**, không chỉ Runtime.

## B. Chạy website và xem sửa đổi trực tiếp (khuyên dùng)

```powershell
dotnet watch run --project .\src\JewelryStore.Web\JewelryStore.Web.csproj
```

Mở URL hiện trong terminal; profile hiện đặt `http://localhost:5037`:

- `/`: giao diện Prototype dùng JavaScript + `localStorage`.
- `/Progress`: **trang mô tả tiến độ tĩnh**, không tự đếm số chức năng đã triển khai.
- `/healthz`: chỉ xác nhận server khung MVC đang phản hồi; **không** kiểm tra SQL Server hoặc các module nghiệp vụ.

Khi sửa `.cshtml`, C# hoặc CSS, `dotnet watch` thường tự cập nhật/tải lại trình duyệt. Khi sửa JavaScript, lưu file rồi thử tải lại trang. Nếu chưa thấy thay đổi, nhấn **Ctrl + F5 trong trình duyệt**; nếu cần buộc khởi động lại ứng dụng, nhấn **Ctrl + R trong terminal `dotnet watch`**, hoặc **Ctrl + C** để dừng rồi chạy lại. Thao tác cấu hình dịch vụ/route mới thường cần restart.

**Lưu ý cực quan trọng:** Code ở `Controllers/`, `Services/`, `Data/` **không tự động xuất hiện trong giao diện Prototype ở `/`**. Bạn phải tạo route/controller/view và kết nối frontend đến nghiệp vụ mới. Nếu chưa có `ProductsController`/route tương ứng thì `/Products` chưa tồn tại. Không báo cáo là đã tích hợp chỉ vì file C# build được.

## C. Xem nhanh giao diện khi chưa có .NET SDK (chỉ Prototype)

```powershell
python -m http.server 5500
```

Mở `http://localhost:5500/preview/index.html`. Đường dẫn này dùng CSS/JS tại `src/.../wwwroot/`; không chạy C# MVC, không có SQL Server và không kiểm tra backend. Nếu không có Python có thể mở file `preview/index.html` trực tiếp bằng trình duyệt, nhưng `localStorage` dưới `file://` có thể hoạt động không nhất quán.

## D. Kiểm thử thủ công mỗi khi hoàn thành một chức năng

- Đăng nhập bằng tài khoản **demo**, thử các vai trò liên quan và trường hợp bị từ chối quyền. Khi có Backend phải thử cả đường dẫn trực tiếp, không chỉ ẩn nút.
- Sản phẩm/danh mục: thêm đúng, nhập thiếu, nhập sai kiểu, sửa, ngừng sử dụng, kiểm tra không xóa khi có giao dịch.
- Mua/bán: giá âm, số lượng thập phân không hợp lệ theo đơn vị, bán quá tồn, lập/sửa/hủy phiếu và đối chiếu kho.
- Kiểm kê/kỳ: tồn theo ngày, chênh lệch cần lý do, người duyệt khác người lập, không thay đổi kỳ đã khóa.
- Tra cứu/báo cáo: mã phiếu, số điện thoại, tên khách, khoảng ngày, tháng hiện tại và tháng khác; loại đơn chưa đủ điều kiện ghi doanh thu.
- Mỗi test ghi **đầu vào → thao tác → kết quả mong đợi → kết quả thực tế**, chụp ảnh hoặc video để đính kèm PR.

**Dữ liệu mẫu:** Hiện Prototype dùng `localStorage` trong trình duyệt. Các thao tác thử có thể được giữ lại giữa các lần tải trang trên cùng origin. Muốn dữ liệu demo sạch, ưu tiên tab ẩn danh mới hoặc xóa *site data* có chủ đích (sẽ mất dữ liệu test đã nhập). Không dùng dữ liệu cá nhân thật.

## E. Kiểm tra code và tự động hóa — hiện có và chưa có

```powershell
python .\scripts\check_static.py
node --check .\src\JewelryStore.Web\wwwroot\js\images-map.js
node --check .\src\JewelryStore.Web\wwwroot\js\prototype-app.js
dotnet build .\src\JewelryStore.Web\JewelryStore.Web.csproj
```

Có thể chạy gộp (cần Python + Node + .NET SDK):

```powershell
.\scripts\verify.ps1
```

Các kiểm tra này chỉ rà **file tĩnh, cú pháp JS và biên dịch MVC**; **không** chứng minh nghiệp vụ hoặc bảo mật hoạt động đúng.

**Chưa có .NET Unit/Integration Test:** Thư mục `tests/` hiện chỉ có README. Khi người phụ trách Backend tạo `tests/JewelryStore.Tests/JewelryStore.Tests.csproj` (xUnit/NUnit), mới chạy được:

```powershell
dotnet test .\tests\JewelryStore.Tests\JewelryStore.Tests.csproj
```

Người phụ trách phải bổ sung kiểm thử nghiệp vụ và cập nhật `.github/workflows/ci.yml` để CI **chạy `dotnet test`**. Hiện CI chỉ build và kiểm tra tệp, **CI xanh không đồng nghĩa chức năng đã đúng**. Để kiểm thử Database cần SQL Server test riêng và dữ liệu seed cố định; **hiện chưa cấu hình Database**.

## F. Xem những file đã sửa và kiểm tra trước Pull Request

Trước commit:

```powershell
git status
git diff --stat
git diff
```

Sau commit, để xem những commit của nhánh tính từ `develop`:

```powershell
git fetch origin
git diff origin/develop...HEAD
git log --oneline origin/develop..HEAD
```

Khi đã tự chạy + test đạt: commit, push **nhánh riêng** rồi tạo Pull Request vào `develop`. Tab **Files changed** cho biết thay đổi mã nguồn; tab **Checks** cho biết CI build có chạy và đạt hay không. Người quản lý cần chạy thử kịch bản nghiệp vụ trọng yếu trước khi merge. Khi muốn xem code của đồng đội đã merge, chuyển sang `develop`, `git pull --ff-only origin develop`, sau đó chạy `dotnet watch` lại.

## G. Các lỗi thường gặp

| Triệu chứng | Cách xử lý |
|---|---|
| `dotnet` not recognized | Cài .NET **SDK 10**, mở PowerShell mới, chạy `dotnet --version` |
| `NETSDK1045` | SDK hiện tại quá cũ cho `net10.0` |
| Port 5037 đang dùng | Dừng tiến trình khác hoặc chạy với `--urls http://localhost:5040` (truy cập đúng URL terminal) |
| `dotnet watch` không hiển thị code mới | Lưu file, Ctrl+F5 ở trình duyệt, Ctrl+R trong terminal, hoặc chạy lại |
| Sửa C# nhưng giao diện `/` không đổi | Prototype chưa được kết nối với controller/backend mới; tạo route/view rồi tích hợp |
| CSDL không cập nhật | Chưa có SQL Server/EF Core; cần chốt cấu hình và chạy migration sau khi DB được triển khai |
| Test chạy ổn trên máy A nhưng máy B sai | So sánh branch/commit, .NET SDK, migration, dữ liệu seed và cấu hình không chứa secret |
| `git switch` báo có thay đổi chưa lưu | Commit hoặc stash công việc của mình trước khi đổi nhánh; không xóa file của đồng đội |

## H. Điều kiện hoàn thành một Issue/PR

1. `dotnet build` thành công và app vẫn khởi chạy (nếu thay đổi ảnh hưởng app).
2. Thử **ít nhất** các trường hợp hợp lệ, không hợp lệ và thiếu quyền có liên quan.
3. Tự chạy test tự động tương ứng **nếu test đã tồn tại**; tính năng Backend mới nên kèm test.
4. Cập nhật README/docs nếu thêm lệnh chạy, cấu hình, migration hoặc thay đổi hợp đồng dữ liệu.
5. PR đính kèm bằng chứng, cách tái hiện, kết quả mong đợi và thực tế.
