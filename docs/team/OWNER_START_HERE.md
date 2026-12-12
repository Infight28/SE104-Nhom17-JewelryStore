# DÀNH CHO NGƯỜI QUẢN LÝ REPOSITORY — làm theo thứ tự

## A. Tạo repo mới (không dùng repo Flask cũ)
1. GitHub → `+` → **New repository** → đặt tên `SE104-Nhom17-JewelryStore` (có thể đổi, nhưng phải sửa URL trong README).
2. Chọn **Private** trong giai đoạn làm nhóm; owner là tài khoản GitHub của bạn.
3. **KHÔNG** bật Add README / .gitignore / License trên website vì ZIP đã có sẵn. Chọn **Create repository**.
4. Tải gói ZIP đã nhận từ ChatGPT, giải nén vào một thư mục trên Windows. Mở PowerShell **trong thư mục chứa `README.md`**.

## B. Push bản khởi tạo lên main (owner làm duy nhất một lần)
```powershell
git init -b main
git add .
git commit -m "chore: initialize SE104 MVC team project"
git remote add origin https://github.com/<OWNER>/SE104-Nhom17-JewelryStore.git
git push -u origin main
```
Thay `<OWNER>` bằng username GitHub. Nếu `git commit` yêu cầu identity, chạy `git config --global user.name "Tên GitHub"` và `git config --global user.email "email dùng cho GitHub"` rồi commit lại.

## C. Tạo develop cho cả nhóm
```powershell
git switch -c develop
git push -u origin develop
```
Không cần đổi default branch khỏi `main`. `main` giữ bản ổn định.

## D. Mời thành viên
Repo → **Settings** → **Collaborators** (hoặc **Collaborators and teams**) → **Add people** → nhập GitHub username và mời từng người. Nhắc mọi người chấp nhận invitation. Không cần chia sẻ mật khẩu GitHub.

## E. Cài quy tắc review và tạo công việc
1. Repo → Settings → Branches / Rules → nếu tài khoản hỗ trợ, đặt ruleset cho `main` và `develop`: yêu cầu PR trước khi merge và CI pass. Nếu private repo không hỗ trợ, cả nhóm vẫn **bắt buộc** tuân thủ quy ước trong CONTRIBUTING.md.
2. Tab **Issues** → New issue, tạo 5–8 Issue từ `docs/team/TASKS.md`; gán đúng người phụ trách.
3. Tab **Projects** (tùy chọn): tạo bảng `To do → In progress → Review → Done`.
4. Tạo lời nhắc trong nhóm: **không ai push vào main, không force push, PR phải ghi cách test**.
5. Mỗi ngày xem tab Pull requests; review và merge vào `develop`. Chỉ trước demo mới PR `develop → main`.

## F. Kiểm tra repo chuẩn bị xong
- [ ] URL repo mới hoạt động và owner là bạn
- [ ] Root hiển thị README.md
- [ ] Có branch `main` và `develop`
- [ ] Có workflow GitHub Actions (CI) chạy và báo kết quả rõ ràng
- [ ] Các thành viên đã nhận invitation, clone và chạy local được
- [ ] Có Issue người làm DB/Backend/Frontend, deadline và acceptance
- [ ] Đã chốt quyền quản lý không tự lập phiếu và các quy tắc khóa kỳ/tồn kho

**Lưu ý:** Đừng upload tệp ZIP nguyên khối như file duy nhất trên GitHub. Phải **giải nén toàn bộ** rồi push thư mục con và tệp như cấu trúc trên.
