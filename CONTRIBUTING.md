# Cách cộng tác GitHub — áp dụng cho tất cả thành viên

## Quy tắc bắt buộc
- `main` chỉ nhận bản demo ổn định; `develop` là nhánh tích hợp; không push trực tiếp vào hai nhánh này.
- Branch đặt `feature/<module>-<github-username>` hoặc `fix/<issue>-<github-username>`, chữ thường, dấu gạch ngang.
- Một Issue/PR rõ phạm vi. Mô tả input/output, dữ liệu test, ảnh trước/sau cho Frontend.
- Mỗi PR **base = develop**. Tối thiểu một người khác xem PR; owner merge khi build chạy và module test được.
- Không thay đổi hợp đồng dữ liệu/chữ ký Service của module người khác nếu chưa thảo luận.
- Không đẩy `bin/`, `obj/`, `.vs/`, secrets, kết nối DB có mật khẩu, file `.bak` hay DB thật lên Git.
- Không dùng `git push --force` cho `main` và `develop`, không chia sẻ cùng 1 branch cho 2 người đang code.

## Nhận việc, clone, tạo nhánh
```powershell
git clone https://github.com/<OWNER>/SE104-Nhom17-JewelryStore.git
cd SE104-Nhom17-JewelryStore
git switch develop
git pull --ff-only origin develop
git switch -c feature/products-tengithub
```

Sau khi code và tự kiểm tra (xem `docs/testing/LOCAL_TESTING.md` để chạy `dotnet watch` và test):
```powershell
git status
git add .
git commit -m "feat(products): add product list service"
git push -u origin feature/products-tengithub
```
Vào GitHub chọn **Compare & pull request**; chọn base `develop`, compare là nhánh của mình. Ghi Issue, test, screenshot. Không tự merge khi chưa review.

## Đồng bộ mới nhất với develop
Trước mỗi buổi làm:
```powershell
git fetch origin
git switch develop
git pull --ff-only origin develop
git switch feature/products-tengithub
git merge origin/develop
```
Nếu xung đột: xử lý file, chạy lại build/test, commit merge; nhờ owner review nếu đụng chung vùng code.

## Quy tắc code/commit
- Tên C# class `PascalCase`, tên local/param `camelCase`, interface `I...`, file theo tên class.
- Controller mỏng, Service xử lý nghiệp vụ, DbContext/repository truy xuất dữ liệu, Razor View chỉ trình bày.
- Lỗi nghiệp vụ trả thông báo rõ; validate cả server và client.
- Commit ví dụ: `feat(auth): add role policy`, `fix(sales): prevent negative stock`, `docs(db): approve ERD`.
- Với một module dùng DB: có migration + seed/test + hướng dẫn chạy và rollback.
