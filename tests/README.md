# Kiểm thử nhóm 17

- Database: `scripts/database/TestDatabaseConstraints_Full184.sql`; bằng chứng trong `docs/database/database-evidence/`.
- Backend: `tests/JewelryStore.Tests`, gồm test vai trò, làm tròn, bảo vệ database test và các luồng SQL Server dùng migrations chính thức.
- Hai bộ test có phạm vi khác nhau; kết quả Database không thay thế test Backend.

Chạy:
```powershell
dotnet test .\tests\JewelryStore.Tests\JewelryStore.Tests.csproj
```

Để chạy các ca SQL Server, cấu hình `TEST_SQLSERVER_CONNECTION` trỏ `Database=master` trên instance test/local phát triển. Harness tạo và xóa database tạm riêng cho từng ca; từ chối connection trỏ database của người dùng. Xem [hướng dẫn Backend](../docs/backend/BACKEND_SALES_INVENTORY_CUONG.md).

Workflow `Backend SQL Server tests` chạy build và toàn bộ test trên SQL Server 2022; job thất bại nếu test SQL bị bỏ qua. File TRX được lưu ở artifact `backend-test-results`.
