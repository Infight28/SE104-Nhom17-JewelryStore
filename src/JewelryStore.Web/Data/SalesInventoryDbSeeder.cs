using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Data;

/// <summary>
/// Seed dữ liệu mẫu demo (tháng 11/2026 và tháng 12/2026) phục vụ chạy thử SQL Server và kiểm thử báo cáo.
/// Chỉ sử dụng dữ liệu giả (không chứa thông tin cá nhân thật), chạy lại nhiều lần không trùng lặp (idempotent).
/// </summary>
public static class SalesInventoryDbSeeder
{
    public static async Task SeedAsync(SalesInventoryDbContext db, CancellationToken cancellationToken = default)
    {
        if (await db.Units.AnyAsync(cancellationToken))
        {
            return;
        }

        // 1. Đơn vị tính (khớp DB_CONTRACT.md & Prototype)
        var units = new List<Unit>
        {
            new() { Code = "DVT01", Name = "Chỉ", AllowDecimal = true, IsActive = true },
            new() { Code = "DVT02", Name = "Chiếc", AllowDecimal = false, IsActive = true },
            new() { Code = "DVT03", Name = "Cặp", AllowDecimal = false, IsActive = true },
            new() { Code = "DVT04", Name = "Viên", AllowDecimal = false, IsActive = true },
            new() { Code = "DVT05", Name = "Lượng", AllowDecimal = true, IsActive = true },
            new() { Code = "DVT06", Name = "Gram", AllowDecimal = true, IsActive = true },
            new() { Code = "DVT07", Name = "Carat", AllowDecimal = true, IsActive = true }
        };
        db.Units.AddRange(units);
        await db.SaveChangesAsync(cancellationToken);

        Unit GetUnit(string name) => units.Single(u => u.Name == name);

        // 2. Loại sản phẩm
        var types = new List<ProductType>
        {
            new() { Code = "LSP01", Name = "Vàng miếng & Nhẫn tròn (Chỉ)", UnitId = GetUnit("Chỉ").Id, ProfitMarginPercent = 2m, IsActive = true },
            new() { Code = "LSP02", Name = "Nhẫn trang sức", UnitId = GetUnit("Chiếc").Id, ProfitMarginPercent = 15m, IsActive = true },
            new() { Code = "LSP03", Name = "Dây chuyền", UnitId = GetUnit("Chiếc").Id, ProfitMarginPercent = 18m, IsActive = true },
            new() { Code = "LSP04", Name = "Bông tai", UnitId = GetUnit("Cặp").Id, ProfitMarginPercent = 22m, IsActive = true },
            new() { Code = "LSP05", Name = "Lắc & Vòng tay", UnitId = GetUnit("Chiếc").Id, ProfitMarginPercent = 20m, IsActive = true },
            new() { Code = "LSP06", Name = "Kim cương & Đá quý", UnitId = GetUnit("Viên").Id, ProfitMarginPercent = 28m, IsActive = true },
            new() { Code = "LSP07", Name = "Trang sức bạc", UnitId = GetUnit("Chiếc").Id, ProfitMarginPercent = 35m, IsActive = true },
            new() { Code = "LSP08", Name = "Vàng miếng 1 lượng", UnitId = GetUnit("Lượng").Id, ProfitMarginPercent = 2m, IsActive = true }
        };
        db.ProductTypes.AddRange(types);
        await db.SaveChangesAsync(cancellationToken);

        ProductType GetTypeByCode(string code) => types.Single(t => t.Code == code);

        // 3. Sản phẩm mẫu
        var products = new List<Product>
        {
            new() { Code = "SP001", Name = "Vàng miếng SJC 999.9 (1 chỉ)", ProductTypeId = GetTypeByCode("LSP01").Id, PurchasePrice = 8600000m, OpeningStock = 14m, CurrentStock = 14m, Material = "Vàng 999.9", GoldPurity = "24K (99.99%)", WeightDescription = "1 chỉ (3.75g)", ImageKey = "gold-bar.jpg", IsActive = true },
            new() { Code = "SP002", Name = "Nhẫn tròn trơn 999.9 SevenTeen (1 chỉ)", ProductTypeId = GetTypeByCode("LSP01").Id, PurchasePrice = 8450000m, OpeningStock = 12m, CurrentStock = 12m, Material = "Vàng 999.9", GoldPurity = "24K (99.99%)", WeightDescription = "1 chỉ (3.75g)", ImageKey = "ring-plain-gold.jpg", IsActive = true },
            new() { Code = "SP003", Name = "Vàng miếng SJC 999.9 (1 lượng)", ProductTypeId = GetTypeByCode("LSP08").Id, PurchasePrice = 86000000m, OpeningStock = 4m, CurrentStock = 4m, Material = "Vàng 999.9", GoldPurity = "24K (99.99%)", WeightDescription = "1 lượng (37.5g)", ImageKey = "gold-bar.jpg", IsActive = true },
            new() { Code = "SP004", Name = "Nhẫn Kim Tiền vàng 18K tài lộc", ProductTypeId = GetTypeByCode("LSP02").Id, PurchasePrice = 6300000m, OpeningStock = 9m, CurrentStock = 9m, Material = "Vàng Tây 18K", GoldPurity = "18K (75.0%)", WeightDescription = "1.2 chỉ (~4.5g)", ImageKey = "ring-gold.jpg", IsActive = true },
            new() { Code = "SP005", Name = "Nhẫn cưới vàng trắng đính kim cương tấm", ProductTypeId = GetTypeByCode("LSP02").Id, PurchasePrice = 18500000m, OpeningStock = 5m, CurrentStock = 5m, Material = "Vàng trắng 14K & Kim cương", GoldPurity = "14K (58.5%)", WeightDescription = "1.4 chỉ (~5.25g)", ImageKey = "ring-solitaire.jpg", IsActive = true },
            new() { Code = "SP006", Name = "Nhẫn nam vàng 24K mặt đá Ruby thiên nhiên", ProductTypeId = GetTypeByCode("LSP02").Id, PurchasePrice = 25800000m, OpeningStock = 3m, CurrentStock = 3m, Material = "Vàng 24K & Đá Ruby", GoldPurity = "24K (99.9%)", WeightDescription = "3.2 chỉ (~12g)", ImageKey = "ring-ruby.jpg", IsActive = true },
            new() { Code = "SP007", Name = "Nhẫn nữ Solitaire vàng trắng đính Moissanite", ProductTypeId = GetTypeByCode("LSP02").Id, PurchasePrice = 12400000m, OpeningStock = 6m, CurrentStock = 6m, Material = "Vàng trắng 18K & Moissanite", GoldPurity = "18K (75.0%)", WeightDescription = "0.95 chỉ (~3.56g)", ImageKey = "ring-diamond.jpg", IsActive = true },
            new() { Code = "SP008", Name = "Dây chuyền vàng 18K mặt trái tim đá CZ", ProductTypeId = GetTypeByCode("LSP03").Id, PurchasePrice = 9600000m, OpeningStock = 6m, CurrentStock = 6m, Material = "Vàng 18K & Đá CZ", GoldPurity = "18K (75.0%)", WeightDescription = "1.5 chỉ (~5.62g)", ImageKey = "necklace-gold.jpg", IsActive = true },
            new() { Code = "SP011", Name = "Bông tai vàng trắng ngọc trai nước ngọt", ProductTypeId = GetTypeByCode("LSP04").Id, PurchasePrice = 3800000m, OpeningStock = 8m, CurrentStock = 8m, Material = "Vàng trắng 10K & Ngọc trai", GoldPurity = "10K (41.6%)", WeightDescription = "0.8 chỉ / cặp", ImageKey = "earring-pearl.jpg", IsActive = true },
            new() { Code = "SP017", Name = "Đá Sapphire xanh hoàng gia 1.0 carat", ProductTypeId = GetTypeByCode("LSP06").Id, PurchasePrice = 21000000m, OpeningStock = 3m, CurrentStock = 3m, Material = "Sapphire thiên nhiên", GoldPurity = "Royal Blue", WeightDescription = "1.0 carat", ImageKey = "gem-sapphire.jpg", IsActive = true },
            new() { Code = "SP018", Name = "Nhẫn bạc Ý 925 xi bạch kim tối giản", ProductTypeId = GetTypeByCode("LSP07").Id, PurchasePrice = 450000m, OpeningStock = 24m, CurrentStock = 24m, Material = "Bạc Ý 925", GoldPurity = "S925 (92.5%)", WeightDescription = "3.8g", ImageKey = "jewelry-luxury.jpg", IsActive = true }
        };
        db.Products.AddRange(products);
        await db.SaveChangesAsync(cancellationToken);

        Product GetProd(string code) => products.Single(p => p.Code == code);
        decimal CalcSellPrice(Product p)
        {
            var pt = types.Single(t => t.Id == p.ProductTypeId);
            return Math.Round(p.PurchasePrice * (1m + pt.ProfitMarginPercent / 100m), 0, MidpointRounding.AwayFromZero);
        }

        // 4. Nhà cung cấp
        var suppliers = new List<Supplier>
        {
            new() { Code = "NCC001", Name = "Công ty Vàng bạc Đá quý Kim Phát", Address = "12 Trần Hưng Đạo, Quận 5, TP.HCM", Phone = "02838551234", NormalizedPhone = "02838551234", IsActive = true },
            new() { Code = "NCC002", Name = "Xưởng chế tác Trang sức Ngọc Minh", Address = "45 Lê Văn Sỹ, Quận 3, TP.HCM", Phone = "0903456789", NormalizedPhone = "0903456789", IsActive = true },
            new() { Code = "NCC003", Name = "Công ty Giám định & Đá quý Phương Nam", Address = "88 Nguyễn Trãi, Quận 1, TP.HCM", Phone = "02839205678", NormalizedPhone = "02839205678", IsActive = true }
        };
        db.Suppliers.AddRange(suppliers);
        await db.SaveChangesAsync(cancellationToken);

        // 5. Khách hàng mẫu
        var customers = new List<Customer>
        {
            new() { Code = "KH0001", Name = "Nguyễn Văn An", Phone = "0901111222", NormalizedPhone = "0901111222", IsActive = true },
            new() { Code = "KH0002", Name = "Trần Thị Bình", Phone = "0912333444", NormalizedPhone = "0912333444", IsActive = true },
            new() { Code = "KH0003", Name = "Phạm Minh Đức", Phone = "0938777888", NormalizedPhone = "0938777888", IsActive = true }
        };
        db.Customers.AddRange(customers);
        await db.SaveChangesAsync(cancellationToken);

        // 6. Kỳ kế toán tháng 11/2026 & 12/2026
        db.AccountingPeriods.AddRange(
            new AccountingPeriod { YearMonth = "2026-11", Status = AccountingPeriodStatus.Closed, UpdatedBy = "NV001", UpdatedAt = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc) },
            new AccountingPeriod { YearMonth = "2026-12", Status = AccountingPeriodStatus.Open, UpdatedBy = "NV001", UpdatedAt = new DateTime(2026, 12, 1, 9, 5, 0, DateTimeKind.Utc) }
        );

        // 7. Phiếu mua mẫu (tháng 11/2026 đã duyệt, tháng 12/2026 có cả đã duyệt và chờ duyệt)
        async Task AddSeedPurchaseAsync(string code, DateOnly date, Supplier sup, VoucherStatus status, string note, params (string prodCode, decimal qty, decimal price)[] items)
        {
            var receipt = new PurchaseReceipt
            {
                VoucherCode = code,
                ReceiptDate = date,
                SupplierId = sup.Id,
                Note = note,
                Status = status,
                CreatedBy = "NV003",
                CreatedByName = "Lê Quốc Huy",
                CreatedAt = date.ToDateTime(new TimeOnly(9, 0), DateTimeKind.Utc),
                SubmittedAt = date.ToDateTime(new TimeOnly(9, 5), DateTimeKind.Utc),
                ApprovedBy = status == VoucherStatus.Approved ? "NV001" : null,
                ApprovedByName = status == VoucherStatus.Approved ? "Nguyễn Minh Quân" : null,
                ApprovedAt = status == VoucherStatus.Approved ? date.ToDateTime(new TimeOnly(10, 30), DateTimeKind.Utc) : null
            };

            decimal total = 0m;
            foreach (var (prodCode, qty, price) in items)
            {
                var p = GetProd(prodCode);
                var pt = types.Single(t => t.Id == p.ProductTypeId);
                var u = units.Single(x => x.Id == pt.UnitId);
                var lineTotal = Math.Round(qty * price, 2, MidpointRounding.AwayFromZero);
                total += lineTotal;

                receipt.Lines.Add(new PurchaseReceiptLine
                {
                    ProductId = p.Id,
                    ProductCodeSnapshot = p.Code,
                    ProductNameSnapshot = p.Name,
                    ProductTypeNameSnapshot = pt.Name,
                    UnitNameSnapshot = u.Name,
                    AllowDecimalSnapshot = u.AllowDecimal,
                    Quantity = qty,
                    UnitPrice = price,
                    LineTotal = lineTotal
                });
            }

            receipt.TotalAmount = total;
            db.PurchaseReceipts.Add(receipt);
            await db.SaveChangesAsync(cancellationToken);

            if (status.AffectsStock())
            {
                foreach (var line in receipt.Lines)
                {
                    var p = products.Single(x => x.Id == line.ProductId);
                    p.CurrentStock = Math.Round(p.CurrentStock + line.Quantity, 3, MidpointRounding.AwayFromZero);
                    p.ConcurrencyVersion++;
                    db.StockLedgerEntries.Add(new StockLedgerEntry
                    {
                        ProductId = p.Id,
                        TransactionDate = date,
                        VoucherKind = VoucherKind.Purchase,
                        VoucherId = receipt.Id,
                        VoucherCode = receipt.VoucherCode,
                        MovementType = StockMovementType.PurchaseIn,
                        QuantityChange = line.Quantity,
                        UnitPrice = line.UnitPrice,
                        BalanceAfter = p.CurrentStock,
                        ActorId = receipt.CreatedBy,
                        Note = "Seed phiếu mua hàng"
                    });
                }
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        await AddSeedPurchaseAsync("PM0001", new DateOnly(2026, 11, 15), suppliers[0], VoucherStatus.Approved,
            "Nhập lô vàng miếng tháng 11/2026", ("SP001", 5m, 8600000m), ("SP004", 3m, 6300000m));
        await AddSeedPurchaseAsync("PM0002", new DateOnly(2026, 12, 5), suppliers[1], VoucherStatus.Approved,
            "Bổ sung nhẫn Solitaire & dây chuyền 18K tháng 12/2026", ("SP007", 3m, 12400000m), ("SP008", 2m, 9600000m));
        await AddSeedPurchaseAsync("PM0003", new DateOnly(2026, 12, 12), suppliers[2], VoucherStatus.PendingApproval,
            "Nhập bổ sung Sapphire thiên nhiên (chờ Quản lý duyệt)", ("SP017", 2m, 21000000m));

        // 8. Phiếu bán mẫu (tháng 11/2026 đã duyệt, tháng 12/2026 gồm cả đã duyệt và chờ duyệt)
        async Task AddSeedSaleAsync(string code, DateOnly date, Customer cust, PaymentMethod method, VoucherStatus status, params (string prodCode, decimal qty)[] items)
        {
            var receipt = new SaleReceipt
            {
                VoucherCode = code,
                ReceiptDate = date,
                CustomerId = cust.Id,
                CustomerNameSnapshot = cust.Name,
                CustomerPhoneSnapshot = cust.Phone,
                PaymentMethod = method,
                Status = status,
                CreatedBy = "NV002",
                CreatedByName = "Trần Thảo Vy",
                CreatedAt = date.ToDateTime(new TimeOnly(14, 0), DateTimeKind.Utc),
                SubmittedAt = date.ToDateTime(new TimeOnly(14, 5), DateTimeKind.Utc),
                ApprovedBy = status == VoucherStatus.Approved ? "NV001" : null,
                ApprovedByName = status == VoucherStatus.Approved ? "Nguyễn Minh Quân" : null,
                ApprovedAt = status == VoucherStatus.Approved ? date.ToDateTime(new TimeOnly(16, 0), DateTimeKind.Utc) : null
            };

            decimal total = 0m;
            foreach (var (prodCode, qty) in items)
            {
                var p = GetProd(prodCode);
                var pt = types.Single(t => t.Id == p.ProductTypeId);
                var u = units.Single(x => x.Id == pt.UnitId);
                var unitPrice = CalcSellPrice(p);
                var lineTotal = Math.Round(qty * unitPrice, 2, MidpointRounding.AwayFromZero);
                total += lineTotal;

                receipt.Lines.Add(new SaleReceiptLine
                {
                    ProductId = p.Id,
                    ProductCodeSnapshot = p.Code,
                    ProductNameSnapshot = p.Name,
                    ProductTypeNameSnapshot = pt.Name,
                    UnitNameSnapshot = u.Name,
                    AllowDecimalSnapshot = u.AllowDecimal,
                    Quantity = qty,
                    UnitPrice = unitPrice,
                    LineTotal = lineTotal
                });
            }

            receipt.TotalAmount = total;
            receipt.ReceivedAmount = total;
            receipt.ChangeAmount = 0m;

            db.SaleReceipts.Add(receipt);
            await db.SaveChangesAsync(cancellationToken);

            if (status.AffectsStock())
            {
                foreach (var line in receipt.Lines)
                {
                    var p = products.Single(x => x.Id == line.ProductId);
                    p.CurrentStock = Math.Round(p.CurrentStock - line.Quantity, 3, MidpointRounding.AwayFromZero);
                    p.ConcurrencyVersion++;
                    db.StockLedgerEntries.Add(new StockLedgerEntry
                    {
                        ProductId = p.Id,
                        TransactionDate = date,
                        VoucherKind = VoucherKind.Sale,
                        VoucherId = receipt.Id,
                        VoucherCode = receipt.VoucherCode,
                        MovementType = StockMovementType.SaleOut,
                        QuantityChange = -line.Quantity,
                        UnitPrice = line.UnitPrice,
                        BalanceAfter = p.CurrentStock,
                        ActorId = receipt.CreatedBy,
                        Note = "Seed phiếu bán hàng"
                    });
                }
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        await AddSeedSaleAsync("PB0001", new DateOnly(2026, 11, 20), customers[0], PaymentMethod.Cash, VoucherStatus.Approved, ("SP001", 2.5m), ("SP004", 1m));
        await AddSeedSaleAsync("PB0002", new DateOnly(2026, 12, 8), customers[1], PaymentMethod.BankTransfer, VoucherStatus.Approved, ("SP008", 1m), ("SP011", 1m));
        await AddSeedSaleAsync("PB0003", new DateOnly(2026, 12, 12), customers[2], PaymentMethod.BankTransfer, VoucherStatus.PendingApproval, ("SP001", 1m), ("SP018", 2m));
    }
}
