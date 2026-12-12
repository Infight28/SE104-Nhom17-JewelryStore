# DÀNH CHO THÀNH VIÊN — 15 phút để bắt đầu đúng

**0.** Chấp nhận lời mời cộng tác GitHub. Đọc README.md, CONTRIBUTING.md, Issue được giao và phần docs tương ứng.

**1. Clone:**
```powershell
git clone https://github.com/<OWNER>/SE104-Nhom17-JewelryStore.git
cd SE104-Nhom17-JewelryStore
git switch develop
git pull --ff-only origin develop
```

**2. Chạy thử code chung:**
```powershell
dotnet --version
dotnet restore .\src\JewelryStore.Web\JewelryStore.Web.csproj
dotnet build .\src\JewelryStore.Web\JewelryStore.Web.csproj
dotnet run --project .\src\JewelryStore.Web\JewelryStore.Web.csproj
```
Mở `http://localhost:5037`. Project chưa có Database nên chạy được khung/Prototype là bình thường.

Muốn sửa code và xem thay đổi ngay: `dotnet watch run --project .\src\JewelryStore.Web\JewelryStore.Web.csproj`. Toàn bộ lệnh kiểm thử nằm ở [`docs/testing/LOCAL_TESTING.md`](../testing/LOCAL_TESTING.md).

**3. Nhận Issue** của mình, tạo branch **từ develop**:
```powershell
git switch develop
git pull --ff-only origin develop
git switch -c feature/<module>-<username>
```
Không gõ nguyên ký tự `<...>`; thay bằng tên thật, ví dụ `feature/db-schema-ducbao`.

**4. Làm code chỉ trong phạm vi Issue**. Phần DB cần chốt schema trước. Phần Frontend cần giữ Prototype gốc và giao diện có thể chạy. Không chỉnh sửa file `prototype/SevenTeenJewellers_Nhom17.html`.

**5. Test và push:** Chạy các test nghiệp vụ theo Issue và kiểm tra Git diff; xem hướng dẫn `docs/testing/LOCAL_TESTING.md`.
```powershell
dotnet build .\src\JewelryStore.Web\JewelryStore.Web.csproj
git add .
git commit -m "feat(module): describe change"
git push -u origin feature/<module>-<username>
```
Tạo Pull Request từ nhánh mình vào `develop`, dán ảnh màn hình/cách test; chờ review.

**6. Sau khi merge:** cập nhật local `develop`; tạo nhánh mới cho Issue tiếp theo. Không tái sử dụng branch cũ để làm cả đồ án.

## Nếu bị lỗi
- `dotnet` không nhận: cài .NET **SDK 10**, đóng/mở lại terminal.
- `git switch develop` không thấy: `git fetch origin`; báo owner kiểm tra branch trên GitHub.
- `401/403` khi clone repo private: kiểm tra invitation và đăng nhập GitHub.
- `non-fast-forward`: **không force push**; `git fetch origin`, hỏi owner để xử lý merge.
- Xung đột code của người khác: trao đổi trong PR/Issue trước khi sửa.
