using System.Globalization;
using JewelryStore.Web.Models.ViewModels;

namespace JewelryStore.Web.FrontendPreview;

/// <summary>
/// Kho dữ liệu &amp; nghiệp vụ mô phỏng trong bộ nhớ cho bản xem trước Frontend Razor MVC.
/// Không dùng localStorage; mọi kiểm tra ràng buộc (20 checklist giảng viên + phân quyền 3 vai trò
/// + tách biệt trách nhiệm) được thực thi trực tiếp phía Server.
/// </summary>
public sealed class InMemoryPreviewStore : IPreviewJewelryStore
{
    private readonly object _sync = new();

    private StoreSettingsVm _settings = new();
    private readonly List<UserRecord> _users = new();
    private readonly List<UnitRecord> _units = new();
    private readonly List<CategoryRecord> _categories = new();
    private readonly List<ProductRecord> _products = new();
    private readonly List<SupplierRecord> _suppliers = new();
    private readonly List<ServiceTypeRecord> _serviceTypes = new();
    private readonly List<PurchaseRecord> _purchases = new();
    private readonly List<SaleRecord> _sales = new();
    private readonly List<ServiceRecord> _services = new();
    private readonly List<StocktakeRecord> _stocktakes = new();
    private readonly Dictionary<string, PeriodRecord> _periods = new(StringComparer.OrdinalIgnoreCase);

    private int _nextServiceLineId = 100;

    private static readonly List<string> ProductImages = new()
    {
        "/images/gold-bar.jpg",
        "/images/gold-bullion-set.jpg",
        "/images/ring-plain-gold.jpg",
        "/images/ring-solitaire.jpg",
        "/images/ring-diamond.jpg",
        "/images/ring-gold.jpg",
        "/images/ring-ruby.jpg",
        "/images/necklace-gold.jpg",
        "/images/bracelet-gold.jpg",
        "/images/bracelet-box.jpg",
        "/images/earring-gold.jpg",
        "/images/earring-pearl.jpg",
        "/images/silver-set.jpg",
        "/images/gem-sapphire.jpg",
        "/images/gold-display.jpg",
        "/images/jewelry-luxury.jpg",
        "/images/hero-showcase.jpg"
    };

    public InMemoryPreviewStore()
    {
        SeedData();
    }

    // ==================== INTERNAL RECORDS ====================
    private sealed class UserRecord
    {
        public string EmployeeId { get; set; } = "";
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
        public string FullName { get; set; } = "";
        public string Role { get; set; } = "";
        public string Phone { get; set; } = "";
        public string Status { get; set; } = "Đang làm việc";
        public HashSet<string> Permissions { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    private sealed class UnitRecord
    {
        public string UnitId { get; set; } = "";
        public string UnitName { get; set; } = "";
        public bool AllowDecimal { get; set; }
        public string Status { get; set; } = "Đang sử dụng";
    }

    private sealed class CategoryRecord
    {
        public string CategoryId { get; set; } = "";
        public string CategoryName { get; set; } = "";
        public string UnitId { get; set; } = "";
        public decimal ProfitMarginPercent { get; set; }
        public string Status { get; set; } = "Đang hoạt động";
    }

    private sealed class ProductRecord
    {
        public string ProductId { get; set; } = "";
        public string ProductName { get; set; } = "";
        public string CategoryId { get; set; } = "";
        public decimal PurchasePrice { get; set; }
        public decimal InitialStock { get; set; }
        public string Status { get; set; } = "Đang kinh doanh";
        public string ImageUrl { get; set; } = "/images/hero-showcase.jpg";
        public string Specification { get; set; } = "";
        public string Warranty { get; set; } = "Bảo hành làm sạch & đánh bóng trọn đời";
        public string Description { get; set; } = "";
    }

    private sealed class SupplierRecord
    {
        public string SupplierId { get; set; } = "";
        public string SupplierName { get; set; } = "";
        public string Address { get; set; } = "";
        public string Phone { get; set; } = "";
        public string Status { get; set; } = "Đang hợp tác";
    }

    private sealed class ServiceTypeRecord
    {
        public string ServiceTypeId { get; set; } = "";
        public string ServiceTypeName { get; set; } = "";
        public decimal UnitPrice { get; set; }
        public string Status { get; set; } = "Đang hoạt động";
    }

    private sealed class PurchaseLineRecord
    {
        public string ProductId { get; set; } = "";
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
    }

    private sealed class PurchaseRecord
    {
        public string VoucherId { get; set; } = "";
        public string VoucherDate { get; set; } = "";
        public string SupplierId { get; set; } = "";
        public string CreatorId { get; set; } = "";
        public string Status { get; set; } = "Chờ duyệt";
        public string? ApproverId { get; set; }
        public string? ApprovedAt { get; set; }
        public string? NoteReason { get; set; }
        public List<PurchaseLineRecord> Lines { get; set; } = new();
    }

    private sealed class SaleLineRecord
    {
        public string ProductId { get; set; } = "";
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
    }

    private sealed class SaleRecord
    {
        public string VoucherId { get; set; } = "";
        public string VoucherDate { get; set; } = "";
        public string CustomerName { get; set; } = "";
        public string CustomerPhone { get; set; } = "";
        public string PaymentMethod { get; set; } = "Tiền mặt";
        public decimal AmountReceived { get; set; }
        public string CreatorId { get; set; } = "";
        public string Status { get; set; } = "Chờ duyệt";
        public string? ApproverId { get; set; }
        public string? ApprovedAt { get; set; }
        public string? NoteReason { get; set; }
        public List<SaleLineRecord> Lines { get; set; } = new();
    }

    private sealed class ServiceLineRecord
    {
        public int LineId { get; set; }
        public string ServiceTypeId { get; set; } = "";
        public decimal BaseUnitPrice { get; set; }
        public decimal ExtraCost { get; set; }
        public int Quantity { get; set; }
        public decimal PrepaidAmount { get; set; }
        public string DeliveryDate { get; set; } = "";
        public string LineStatus { get; set; } = "Chưa giao";
    }

    private sealed class ServiceRecord
    {
        public string VoucherId { get; set; } = "";
        public string VoucherDate { get; set; } = "";
        public string CustomerName { get; set; } = "";
        public string CustomerPhone { get; set; } = "";
        public string CreatorId { get; set; } = "";
        public string ApprovalStatus { get; set; } = "Chờ duyệt";
        public string? ApproverId { get; set; }
        public string? ApprovedAt { get; set; }
        public string? NoteReason { get; set; }
        public List<ServiceLineRecord> Lines { get; set; } = new();
    }

    private sealed class StocktakeLineRecord
    {
        public string ProductId { get; set; } = "";
        public decimal SystemQuantity { get; set; }
        public decimal ActualQuantity { get; set; }
        public string Reason { get; set; } = "";
    }

    private sealed class StocktakeRecord
    {
        public string VoucherId { get; set; } = "";
        public string StocktakeDate { get; set; } = "";
        public string CreatorId { get; set; } = "";
        public string Note { get; set; } = "";
        public string Status { get; set; } = "Chờ duyệt";
        public string? ApproverId { get; set; }
        public string? ApprovedAt { get; set; }
        public string? RejectReason { get; set; }
        public List<StocktakeLineRecord> Lines { get; set; } = new();
    }

    private sealed class PeriodRecord
    {
        public int Month { get; set; }
        public int Year { get; set; }
        public string Status { get; set; } = "Mở"; // Mở, Đã chốt, Đã khóa
        public string? ClosedById { get; set; }
        public string? ClosedAt { get; set; }
    }

    // ==================== SEED DATA ====================
    private void SeedData()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        string DaysAgo(int d) => today.AddDays(-d).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string DaysLater(int d) => today.AddDays(d).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string MonthDate(int monthsBack, int day)
        {
            var m = today.AddMonths(-monthsBack);
            var safeDay = Math.Min(day, DateTime.DaysInMonth(m.Year, m.Month));
            return new DateOnly(m.Year, m.Month, safeDay).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        _users.AddRange(new[]
        {
            new UserRecord
            {
                EmployeeId = "NV001", Username = "admin", Password = "admin123",
                FullName = "Nguyễn Minh Quản", Role = PreviewAuthConstants.RoleManager,
                Phone = "0909171701", Permissions = PreviewAuthConstants.DefaultPermissionsForRole(PreviewAuthConstants.RoleManager)
            },
            new UserRecord
            {
                EmployeeId = "NV002", Username = "nhanvien", Password = "nhanvien123",
                FullName = "Trần Thị Hương", Role = PreviewAuthConstants.RoleSales,
                Phone = "0909171702", Permissions = PreviewAuthConstants.DefaultPermissionsForRole(PreviewAuthConstants.RoleSales)
            },
            new UserRecord
            {
                EmployeeId = "NV003", Username = "kho", Password = "kho123",
                FullName = "Lê Quốc Khánh", Role = PreviewAuthConstants.RoleWarehouse,
                Phone = "0909171703", Permissions = PreviewAuthConstants.DefaultPermissionsForRole(PreviewAuthConstants.RoleWarehouse)
            }
        });

        _units.AddRange(new[]
        {
            new UnitRecord { UnitId = "DVT01", UnitName = "Chỉ", AllowDecimal = true },
            new UnitRecord { UnitId = "DVT02", UnitName = "Lượng", AllowDecimal = true },
            new UnitRecord { UnitId = "DVT03", UnitName = "Chiếc", AllowDecimal = false },
            new UnitRecord { UnitId = "DVT04", UnitName = "Cặp", AllowDecimal = false },
            new UnitRecord { UnitId = "DVT05", UnitName = "Viên", AllowDecimal = false }
        });

        _categories.AddRange(new[]
        {
            new CategoryRecord { CategoryId = "LSP01", CategoryName = "Vàng miếng & Nhẫn trơn 24K (Chỉ)", UnitId = "DVT01", ProfitMarginPercent = 5m },
            new CategoryRecord { CategoryId = "LSP02", CategoryName = "Nhẫn vàng & Kim cương", UnitId = "DVT03", ProfitMarginPercent = 14m },
            new CategoryRecord { CategoryId = "LSP03", CategoryName = "Dây chuyền vàng", UnitId = "DVT03", ProfitMarginPercent = 12m },
            new CategoryRecord { CategoryId = "LSP04", CategoryName = "Lắc & Vòng tay", UnitId = "DVT03", ProfitMarginPercent = 15m },
            new CategoryRecord { CategoryId = "LSP05", CategoryName = "Bông tai & Hoa tai", UnitId = "DVT04", ProfitMarginPercent = 16m },
            new CategoryRecord { CategoryId = "LSP06", CategoryName = "Trang sức bạc 925 cao cấp", UnitId = "DVT03", ProfitMarginPercent = 30m },
            new CategoryRecord { CategoryId = "LSP07", CategoryName = "Đá quý & Kim cương kiểm định GIA", UnitId = "DVT05", ProfitMarginPercent = 20m },
            new CategoryRecord { CategoryId = "LSP08", CategoryName = "Vàng miếng SJC 1 lượng", UnitId = "DVT02", ProfitMarginPercent = 5m }
        });

        _products.AddRange(new[]
        {
            new ProductRecord { ProductId = "SP001", ProductName = "Vàng miếng SJC 9999 (1 chỉ)", CategoryId = "LSP01", PurchasePrice = 8190000m, InitialStock = 24m, ImageUrl = "/images/gold-bar.jpg", Specification = "Vàng 24K 99.99% • Trọng lượng 3.75g (1 chỉ) • Ép vỉ chống giả", Description = "Vàng miếng SJC ép vỉ chuẩn 9999 giao dịch trực tiếp tại quầy SevenTeen Jewellers." },
            new ProductRecord { ProductId = "SP002", ProductName = "Nhẫn tròn trơn 24K 9999 (1 chỉ)", CategoryId = "LSP01", PurchasePrice = 8150000m, InitialStock = 18m, ImageUrl = "/images/ring-plain-gold.jpg", Specification = "Vàng 24K 99.99% • Bản tròn ép vỉ 1 chỉ", Description = "Nhẫn tròn trơn tích lũy và quà cưới truyền thống, thanh khoản cao." },
            new ProductRecord { ProductId = "SP003", ProductName = "Vàng miếng SJC 9999 (1 lượng)", CategoryId = "LSP08", PurchasePrice = 81900000m, InitialStock = 6m, ImageUrl = "/images/gold-bullion-set.jpg", Specification = "Vàng 24K 99.99% • Trọng lượng 37.5g (1 lượng = 10 chỉ) • Chuẩn đơn vị Lượng", Description = "Vàng miếng SJC nguyên lượng chuẩn 9999, thống nhất đơn vị tính Lượng (10× SP001)." },
            new ProductRecord { ProductId = "SP004", ProductName = "Nhẫn cầu hôn Solitaire Kim cương 4.5ly", CategoryId = "LSP02", PurchasePrice = 24500000m, InitialStock = 5m, ImageUrl = "/images/ring-solitaire.jpg", Specification = "Vàng trắng 18K • Viên chủ 4.5ly nước E/VVS1 • Chấu 6 ngạnh", Description = "Thiết kế Solitaire thanh thoát tôn trọn độ lấp lánh của kim cương thiên nhiên." },
            new ProductRecord { ProductId = "SP005", ProductName = "Nhẫn Kim cương Halo Hoàng Gia", CategoryId = "LSP02", PurchasePrice = 32000000m, InitialStock = 3m, ImageUrl = "/images/ring-diamond.jpg", Specification = "Vàng trắng 18K • Viên chủ 5.0ly • 16 viên tấm thiên nhiên", Description = "Vòng Halo kết tấm tinh xảo tạo hiệu ứng ánh sáng rực rỡ mọi góc nhìn." },
            new ProductRecord { ProductId = "SP006", ProductName = "Nhẫn Vàng Ý 18K Đính Đá CZ", CategoryId = "LSP02", PurchasePrice = 6800000m, InitialStock = 11m, ImageUrl = "/images/ring-gold.jpg", Specification = "Vàng Ý 750 (18K) • Đá Swarovski CZ giác cắt Hearts & Arrows", Description = "Trang sức đeo hằng ngày nhẹ nhàng, sắc vàng hồng ấm hiện đại." },
            new ProductRecord { ProductId = "SP007", ProductName = "Nhẫn Ruby Huyết Bồ Câu 18K", CategoryId = "LSP02", PurchasePrice = 28500000m, InitialStock = 2m, ImageUrl = "/images/ring-ruby.jpg", Specification = "Vàng 18K • Ruby thiên nhiên Lục Yên 1.8ct • Chứng thư PNJLab", Description = "Sắc đỏ huyết bồ câu quý hiếm kết hợp đai nhẫn chạm khắc cổ điển." },
            new ProductRecord { ProductId = "SP008", ProductName = "Dây chuyền Vàng 18K Mắt Xích Ý", CategoryId = "LSP03", PurchasePrice = 11200000m, InitialStock = 9m, ImageUrl = "/images/necklace-gold.jpg", Specification = "Vàng 18K Ý • Chiều dài 45cm • Khóa càng cua an toàn", Description = "Dây chuyền vàng Ý sáng bóng, phối hợp hoàn hảo với mặt dây đá quý." },
            new ProductRecord { ProductId = "SP009", ProductName = "Dây chuyền Vàng 24K Hoa Mai Cưới", CategoryId = "LSP03", PurchasePrice = 42000000m, InitialStock = 2m, ImageUrl = "/images/gold-display.jpg", Specification = "Vàng 24K 9999 • Trọng lượng 5 chỉ • Chế tác thủ công", Description = "Kiềng dây hoa mai cưới sang trọng cho lễ vu quy và sính lễ." },
            new ProductRecord { ProductId = "SP010", ProductName = "Lắc tay Vàng 18K Khắc Bi Kim Cương", CategoryId = "LSP04", PurchasePrice = 13500000m, InitialStock = 7m, ImageUrl = "/images/bracelet-gold.jpg", Specification = "Vàng 18K 750 • Phay máy kim cương CNC • Size 16–18cm", Description = "Mắt xích phay sáng lấp lánh, ôm gọn cổ tay thanh lịch." },
            new ProductRecord { ProductId = "SP011", ProductName = "Vòng tay Tennis Kim cương Tự nhiên", CategoryId = "LSP04", PurchasePrice = 48000000m, InitialStock = 2m, ImageUrl = "/images/bracelet-box.jpg", Specification = "Vàng trắng 18K • 42 viên kim cương 2.2ly • Khóa chốt kép", Description = "Vòng tay Tennis kinh điển với dải kim cương liên tục tinh khiết." },
            new ProductRecord { ProductId = "SP012", ProductName = "Bông tai Vàng 18K Nụ Hoa Mai", CategoryId = "LSP05", PurchasePrice = 5400000m, InitialStock = 10m, ImageUrl = "/images/earring-gold.jpg", Specification = "Vàng 18K • Chốt đẩy chắc chắn • Cặp 2 chiếc", Description = "Thiết kế nụ hoa nhỏ gọn, sáng gương mặt cho công sở và dự tiệc." },
            new ProductRecord { ProductId = "SP013", ProductName = "Bông tai Ngọc trai Akoya 18K", CategoryId = "LSP05", PurchasePrice = 9600000m, InitialStock = 6m, ImageUrl = "/images/earring-pearl.jpg", Specification = "Ngọc trai Akoya Nhật 8.0mm • Chuôi vàng trắng 18K", Description = "Ánh xà cừ tự nhiên tinh tế, kèm chứng nhận nguồn gốc Akoya." },
            new ProductRecord { ProductId = "SP014", ProductName = "Bộ trang sức Bạc Ý 925 Phủ Bạch Kim", CategoryId = "LSP06", PurchasePrice = 1450000m, InitialStock = 15m, ImageUrl = "/images/silver-set.jpg", Specification = "Bạc 925 chuẩn Ý • Xi Rhodium chống xỉn • Gồm dây và nhẫn", Description = "Bộ trang sức bạc thanh lịch, thích hợp quà tặng sinh nhật & kỷ niệm." },
            new ProductRecord { ProductId = "SP015", ProductName = "Lắc chân Bạc 925 Chuông Mini", CategoryId = "LSP06", PurchasePrice = 620000m, InitialStock = 19m, ImageUrl = "/images/silver-set.jpg", Specification = "Bạc 925 nguyên chất • Chiều dài 22cm + 3cm nối", Description = "Lắc chân nhẹ nhàng với chuông bạc mini tạo điểm nhấn duyên dáng." },
            new ProductRecord { ProductId = "SP016", ProductName = "Kim cương rời 5.4ly Kiểm định GIA (E/VVS1)", CategoryId = "LSP07", PurchasePrice = 74000000m, InitialStock = 3m, ImageUrl = "/images/jewelry-luxury.jpg", Specification = "5.4mm (0.60ct) • Color E • Clarity VVS1 • 3EX GIA", Description = "Kim cương rời kèm mã khắc laser cạnh viền khớp chứng thư GIA quốc tế." },
            new ProductRecord { ProductId = "SP017", ProductName = "Đá Sapphire Hoàng Gia Ceylon 2.1ct", CategoryId = "LSP07", PurchasePrice = 26500000m, InitialStock = 4m, ImageUrl = "/images/gem-sapphire.jpg", Specification = "Sapphire xanh Royal Blue • Nguồn gốc Sri Lanka • Giác Oval", Description = "Viên đá chủ Sapphire Ceylon sắc xanh sâu thẳm cho nhẫn thiết kế riêng." },
            new ProductRecord { ProductId = "SP018", ProductName = "Vàng nhẫn ép vỉ 9999 (0.5 chỉ)", CategoryId = "LSP01", PurchasePrice = 4095000m, InitialStock = 14m, ImageUrl = "/images/ring-plain-gold.jpg", Specification = "Vàng 24K 99.99% • Trọng lượng 0.5 chỉ (1.875g)", Description = "Lựa chọn tiết kiệm linh hoạt theo từng nửa chỉ vàng 9999." },
            new ProductRecord { ProductId = "SP019", ProductName = "Bộ Quà Cưới Vàng 18K Signature SevenTeen", CategoryId = "LSP03", PurchasePrice = 36000000m, InitialStock = 1m, ImageUrl = "/images/hero-showcase.jpg", Specification = "Vàng 18K đính đá quý • Hộp nhung Obsidian SevenTeen", Description = "Bộ sưu tập cưới giới hạn do nghệ nhân SevenTeen Jewellers chế tác." }
        });

        _suppliers.AddRange(new[]
        {
            new SupplierRecord { SupplierId = "NCC01", SupplierName = "Công ty Vàng Bạc Đá Quý SJC Miền Nam", Address = "418 Nguyễn Thị Minh Khai, Quận 3, TP.HCM", Phone = "02839293388" },
            new SupplierRecord { SupplierId = "NCC02", SupplierName = "Xưởng Chế Tác Trang Sức Ý Milano VN", Address = "112 An Dương Vương, Quận 5, TP.HCM", Phone = "0908445566" },
            new SupplierRecord { SupplierId = "NCC03", SupplierName = "Trung Tâm Đá Quý & Kim Cương GIA Sài Gòn", Address = "88 Đồng Khởi, Quận 1, TP.HCM", Phone = "0912889900" },
            new SupplierRecord { SupplierId = "NCC04", SupplierName = "Nhà Phân Phối Bạc Ý 925 & Ngọc Trai Akoya", Address = "205 Lê Văn Sỹ, Quận Phú Nhuận, TP.HCM", Phone = "0933776655" }
        });

        _serviceTypes.AddRange(new[]
        {
            new ServiceTypeRecord { ServiceTypeId = "LDV01", ServiceTypeName = "Làm sạch & Siêu âm đánh bóng trang sức", UnitPrice = 150000m },
            new ServiceTypeRecord { ServiceTypeId = "LDV02", ServiceTypeName = "Xi mạ vàng trắng Rhodium / Vàng hồng", UnitPrice = 450000m },
            new ServiceTypeRecord { ServiceTypeId = "LDV03", ServiceTypeName = "Chỉnh ni nhẫn (nới / thu size chuẩn)", UnitPrice = 350000m },
            new ServiceTypeRecord { ServiceTypeId = "LDV04", ServiceTypeName = "Hàn dây chuyền & thay khóa móc 18K", UnitPrice = 500000m },
            new ServiceTypeRecord { ServiceTypeId = "LDV05", ServiceTypeName = "Gắn lại đá tấm / kiểm tra chấu kim cương", UnitPrice = 650000m },
            new ServiceTypeRecord { ServiceTypeId = "LDV06", ServiceTypeName = "Khắc laser tên & ngày kỷ niệm", UnitPrice = 250000m },
            new ServiceTypeRecord { ServiceTypeId = "LDV07", ServiceTypeName = "Chế tác ổ nhẫn thiết kế theo yêu cầu", UnitPrice = 3500000m }
        });

        // Khóa kỳ kế toán của 2 tháng trước để demo kiểm soát kỳ đã khóa
        var prev2 = today.AddMonths(-2);
        var prev1 = today.AddMonths(-1);
        _periods[$"{prev2.Year:D4}-{prev2.Month:D2}"] = new PeriodRecord
        {
            Year = prev2.Year, Month = prev2.Month, Status = "Đã khóa", ClosedById = "NV001", ClosedAt = MonthDate(1, 2)
        };
        _periods[$"{prev1.Year:D4}-{prev1.Month:D2}"] = new PeriodRecord
        {
            Year = prev1.Year, Month = prev1.Month, Status = "Đã chốt", ClosedById = "NV001", ClosedAt = MonthDate(0, 1)
        };

        // Phiếu mua hàng lịch sử (Đã duyệt) + 1 phiếu Chờ duyệt
        _purchases.AddRange(new[]
        {
            new PurchaseRecord
            {
                VoucherId = "PM20261001", VoucherDate = MonthDate(2, 8), SupplierId = "NCC01", CreatorId = "NV003",
                Status = "Đã duyệt", ApproverId = "NV001", ApprovedAt = MonthDate(2, 8),
                Lines = new()
                {
                    new() { ProductId = "SP001", Quantity = 5m, UnitPrice = 8190000m },
                    new() { ProductId = "SP003", Quantity = 1m, UnitPrice = 81900000m }
                }
            },
            new PurchaseRecord
            {
                VoucherId = "PM20261101", VoucherDate = MonthDate(1, 10), SupplierId = "NCC02", CreatorId = "NV003",
                Status = "Đã duyệt", ApproverId = "NV001", ApprovedAt = MonthDate(1, 10),
                Lines = new()
                {
                    new() { ProductId = "SP004", Quantity = 2m, UnitPrice = 24500000m },
                    new() { ProductId = "SP008", Quantity = 3m, UnitPrice = 11200000m }
                }
            },
            new PurchaseRecord
            {
                VoucherId = "PM20261201", VoucherDate = DaysAgo(5), SupplierId = "NCC03", CreatorId = "NV003",
                Status = "Đã duyệt", ApproverId = "NV001", ApprovedAt = DaysAgo(5),
                Lines = new()
                {
                    new() { ProductId = "SP016", Quantity = 1m, UnitPrice = 74000000m },
                    new() { ProductId = "SP017", Quantity = 1m, UnitPrice = 26500000m }
                }
            },
            new PurchaseRecord
            {
                VoucherId = "PM20261202", VoucherDate = DaysAgo(1), SupplierId = "NCC01", CreatorId = "NV003",
                Status = "Chờ duyệt",
                Lines = new()
                {
                    new() { ProductId = "SP001", Quantity = 4.5m, UnitPrice = 8190000m },
                    new() { ProductId = "SP002", Quantity = 3m, UnitPrice = 8150000m }
                }
            }
        });

        // Phiếu bán hàng trải đều 6 tháng (Đã duyệt) + 1 phiếu Chờ duyệt + 1 phiếu Đã hủy để test Báo cáo doanh thu
        _sales.AddRange(new[]
        {
            new SaleRecord
            {
                VoucherId = "PB20260701", VoucherDate = MonthDate(5, 14), CustomerName = "Nguyễn Hoàng Nam", CustomerPhone = "0901111222",
                PaymentMethod = "Chuyển khoản", CreatorId = "NV002", Status = "Đã duyệt", ApproverId = "NV001", ApprovedAt = MonthDate(5, 14),
                Lines = new() { new() { ProductId = "SP001", Quantity = 4m, UnitPrice = CalcSalePrice("SP001") }, new() { ProductId = "SP008", Quantity = 1m, UnitPrice = CalcSalePrice("SP008") } },
                AmountReceived = 4m * CalcSalePrice("SP001") + CalcSalePrice("SP008")
            },
            new SaleRecord
            {
                VoucherId = "PB20260801", VoucherDate = MonthDate(4, 18), CustomerName = "Lê Thị Minh Châu", CustomerPhone = "0912333444",
                PaymentMethod = "Chuyển khoản", CreatorId = "NV002", Status = "Đã duyệt", ApproverId = "NV001", ApprovedAt = MonthDate(4, 18),
                Lines = new() { new() { ProductId = "SP004", Quantity = 1m, UnitPrice = CalcSalePrice("SP004") }, new() { ProductId = "SP013", Quantity = 1m, UnitPrice = CalcSalePrice("SP013") } },
                AmountReceived = CalcSalePrice("SP004") + CalcSalePrice("SP013")
            },
            new SaleRecord
            {
                VoucherId = "PB20260901", VoucherDate = MonthDate(3, 12), CustomerName = "Phạm Quốc Anh", CustomerPhone = "0988555666",
                PaymentMethod = "Tiền mặt", CreatorId = "NV002", Status = "Đã duyệt", ApproverId = "NV001", ApprovedAt = MonthDate(3, 12),
                Lines = new() { new() { ProductId = "SP003", Quantity = 1m, UnitPrice = CalcSalePrice("SP003") } },
                AmountReceived = CalcSalePrice("SP003") + 5000m
            },
            new SaleRecord
            {
                VoucherId = "PB20261001", VoucherDate = MonthDate(2, 20), CustomerName = "Trần Bảo Ngọc", CustomerPhone = "0934777888",
                PaymentMethod = "Chuyển khoản", CreatorId = "NV002", Status = "Đã duyệt", ApproverId = "NV001", ApprovedAt = MonthDate(2, 20),
                Lines = new() { new() { ProductId = "SP005", Quantity = 1m, UnitPrice = CalcSalePrice("SP005") }, new() { ProductId = "SP010", Quantity = 1m, UnitPrice = CalcSalePrice("SP010") } },
                AmountReceived = CalcSalePrice("SP005") + CalcSalePrice("SP010")
            },
            new SaleRecord
            {
                VoucherId = "PB20261101", VoucherDate = MonthDate(1, 16), CustomerName = "Nguyễn Hoàng Nam", CustomerPhone = "0901111222",
                PaymentMethod = "Chuyển khoản", CreatorId = "NV002", Status = "Đã duyệt", ApproverId = "NV001", ApprovedAt = MonthDate(1, 16),
                Lines = new() { new() { ProductId = "SP016", Quantity = 1m, UnitPrice = CalcSalePrice("SP016") } },
                AmountReceived = CalcSalePrice("SP016")
            },
            new SaleRecord
            {
                VoucherId = "PB20261201", VoucherDate = DaysAgo(6), CustomerName = "Nguyễn Hoàng Nam", CustomerPhone = "0901111222",
                PaymentMethod = "Tiền mặt", CreatorId = "NV002", Status = "Đã duyệt", ApproverId = "NV001", ApprovedAt = DaysAgo(6),
                Lines = new()
                {
                    new() { ProductId = "SP001", Quantity = 2.5m, UnitPrice = CalcSalePrice("SP001") },
                    new() { ProductId = "SP004", Quantity = 1m, UnitPrice = CalcSalePrice("SP004") }
                },
                AmountReceived = 50000000m
            },
            new SaleRecord
            {
                VoucherId = "PB20261202", VoucherDate = DaysAgo(3), CustomerName = "Võ Thanh Thảo", CustomerPhone = "0977222333",
                PaymentMethod = "Chuyển khoản", CreatorId = "NV002", Status = "Đã duyệt", ApproverId = "NV001", ApprovedAt = DaysAgo(3),
                Lines = new()
                {
                    new() { ProductId = "SP010", Quantity = 1m, UnitPrice = CalcSalePrice("SP010") },
                    new() { ProductId = "SP012", Quantity = 2m, UnitPrice = CalcSalePrice("SP012") }
                },
                AmountReceived = CalcSalePrice("SP010") + 2m * CalcSalePrice("SP012")
            },
            new SaleRecord
            {
                VoucherId = "PB20261203", VoucherDate = DaysAgo(1), CustomerName = "Lê Thị Minh Châu", CustomerPhone = "0912333444",
                PaymentMethod = "Chuyển khoản", CreatorId = "NV002", Status = "Chờ duyệt",
                Lines = new() { new() { ProductId = "SP011", Quantity = 1m, UnitPrice = CalcSalePrice("SP011") } },
                AmountReceived = CalcSalePrice("SP011")
            },
            new SaleRecord
            {
                VoucherId = "PB20261204", VoucherDate = DaysAgo(2), CustomerName = "Đặng Hữu Tài", CustomerPhone = "0905666777",
                PaymentMethod = "Tiền mặt", CreatorId = "NV002", Status = "Đã hủy", NoteReason = "Khách đổi sang mẫu nhẫn khác trước khi xuất hóa đơn",
                Lines = new() { new() { ProductId = "SP006", Quantity = 1m, UnitPrice = CalcSalePrice("SP006") } },
                AmountReceived = CalcSalePrice("SP006")
            }
        });

        // Phiếu dịch vụ (Đã duyệt + Chờ duyệt)
        _services.AddRange(new[]
        {
            new ServiceRecord
            {
                VoucherId = "PDV20261101", VoucherDate = MonthDate(1, 22), CustomerName = "Nguyễn Hoàng Nam", CustomerPhone = "0901111222",
                CreatorId = "NV002", ApprovalStatus = "Đã duyệt", ApproverId = "NV001", ApprovedAt = MonthDate(1, 22),
                Lines = new()
                {
                    new() { LineId = 1, ServiceTypeId = "LDV07", BaseUnitPrice = 3500000m, ExtraCost = 500000m, Quantity = 1, PrepaidAmount = 4000000m, DeliveryDate = MonthDate(1, 28), LineStatus = "Đã giao" }
                }
            },
            new ServiceRecord
            {
                VoucherId = "PDV20261201", VoucherDate = DaysAgo(4), CustomerName = "Nguyễn Hoàng Nam", CustomerPhone = "0901111222",
                CreatorId = "NV002", ApprovalStatus = "Đã duyệt", ApproverId = "NV001", ApprovedAt = DaysAgo(4),
                Lines = new()
                {
                    new() { LineId = 2, ServiceTypeId = "LDV02", BaseUnitPrice = 450000m, ExtraCost = 100000m, Quantity = 1, PrepaidAmount = 300000m, DeliveryDate = DaysLater(3), LineStatus = "Chưa giao" },
                    new() { LineId = 3, ServiceTypeId = "LDV06", BaseUnitPrice = 250000m, ExtraCost = 0m, Quantity = 2, PrepaidAmount = 500000m, DeliveryDate = DaysAgo(1), LineStatus = "Đã giao" }
                }
            },
            new ServiceRecord
            {
                VoucherId = "PDV20261202", VoucherDate = DaysAgo(1), CustomerName = "Võ Thanh Thảo", CustomerPhone = "0977222333",
                CreatorId = "NV002", ApprovalStatus = "Chờ duyệt",
                Lines = new()
                {
                    new() { LineId = 4, ServiceTypeId = "LDV03", BaseUnitPrice = 350000m, ExtraCost = 50000m, Quantity = 1, PrepaidAmount = 250000m, DeliveryDate = DaysLater(4), LineStatus = "Chưa giao" },
                    new() { LineId = 5, ServiceTypeId = "LDV05", BaseUnitPrice = 650000m, ExtraCost = 200000m, Quantity = 1, PrepaidAmount = 500000m, DeliveryDate = DaysLater(5), LineStatus = "Chưa giao" }
                }
            }
        });

        // 1 Phiếu kiểm kê Chờ duyệt
        var stockDate = DaysAgo(1);
        var sp001Sys = ComputeStockAsOfCore("SP001", stockDate);
        var sp006Sys = ComputeStockAsOfCore("SP006", stockDate);
        var sp015Sys = ComputeStockAsOfCore("SP015", stockDate);
        _stocktakes.Add(new StocktakeRecord
        {
            VoucherId = "KK20261201",
            StocktakeDate = stockDate,
            CreatorId = "NV003",
            Note = "Kiểm kê định kỳ giữa tháng khu vực tủ trưng bày chính",
            Status = "Chờ duyệt",
            Lines = new()
            {
                new() { ProductId = "SP001", SystemQuantity = sp001Sys, ActualQuantity = sp001Sys, Reason = "" },
                new() { ProductId = "SP006", SystemQuantity = sp006Sys, ActualQuantity = sp006Sys, Reason = "" },
                new() { ProductId = "SP015", SystemQuantity = sp015Sys, ActualQuantity = Math.Max(0, sp015Sys - 1m), Reason = "1 chiếc đang chuyển bộ phận xi lại mẫu trưng bày" }
            }
        });
    }

    // ==================== CORE HELPERS ====================
    private decimal CalcSalePrice(string productId)
    {
        var p = _products.FirstOrDefault(x => x.ProductId == productId);
        if (p == null) return 0m;
        var cat = _categories.FirstOrDefault(c => c.CategoryId == p.CategoryId);
        var margin = cat?.ProfitMarginPercent ?? 0m;
        return Math.Round(p.PurchasePrice * (1m + margin / 100m), 0, MidpointRounding.AwayFromZero);
    }

    private string UserName(string? empId)
    {
        if (string.IsNullOrWhiteSpace(empId)) return "—";
        return _users.FirstOrDefault(u => u.EmployeeId == empId)?.FullName ?? empId;
    }

    private bool IsPeriodLockedCore(string isoDate)
    {
        if (!FormatHelper.TryParseIsoDate(isoDate, out var d)) return false;
        var key = $"{d.Year:D4}-{d.Month:D2}";
        return _periods.TryGetValue(key, out var rec) && rec.Status == "Đã khóa";
    }

    private bool ProductHasTransactionsCore(string productId)
    {
        return _purchases.Any(p => p.Lines.Any(l => l.ProductId == productId))
            || _sales.Any(s => s.Lines.Any(l => l.ProductId == productId))
            || _stocktakes.Any(k => k.Lines.Any(l => l.ProductId == productId));
    }

    private bool SupplierHasTransactionsCore(string supplierId) =>
        _purchases.Any(p => p.SupplierId == supplierId);

    private bool ServiceTypeHasTransactionsCore(string serviceTypeId) =>
        _services.Any(s => s.Lines.Any(l => l.ServiceTypeId == serviceTypeId));

    private decimal ComputeStockAsOfCore(string productId, string? upToIsoDate = null, string? excludeSaleId = null, string? excludePurchaseId = null)
    {
        var p = _products.FirstOrDefault(x => x.ProductId == productId);
        if (p == null) return 0m;

        decimal stock = p.InitialStock;

        foreach (var pm in _purchases)
        {
            if (pm.VoucherId == excludePurchaseId) continue;
            if (pm.Status != "Đã duyệt") continue;
            if (upToIsoDate != null && string.CompareOrdinal(pm.VoucherDate, upToIsoDate) > 0) continue;
            foreach (var l in pm.Lines.Where(x => x.ProductId == productId))
                stock += l.Quantity;
        }

        foreach (var pb in _sales)
        {
            if (pb.VoucherId == excludeSaleId) continue;
            if (pb.Status != "Đã duyệt" && pb.Status != "Chờ duyệt") continue;
            // Khi xem tồn theo ngày lịch sử (kiểm kê), chỉ tính chứng từ đã duyệt <= ngày kiểm kê;
            // Khi tính tồn khả dụng hiện tại (upToIsoDate == null), giữ chỗ cả phiếu bán Chờ duyệt để chống bán âm kho.
            if (upToIsoDate != null)
            {
                if (pb.Status != "Đã duyệt") continue;
                if (string.CompareOrdinal(pb.VoucherDate, upToIsoDate) > 0) continue;
            }
            foreach (var l in pb.Lines.Where(x => x.ProductId == productId))
                stock -= l.Quantity;
        }

        foreach (var kk in _stocktakes)
        {
            if (kk.Status != "Đã duyệt") continue;
            if (upToIsoDate != null && string.CompareOrdinal(kk.StocktakeDate, upToIsoDate) > 0) continue;
            foreach (var l in kk.Lines.Where(x => x.ProductId == productId))
                stock += (l.ActualQuantity - l.SystemQuantity);
        }

        return Math.Round(stock, 3, MidpointRounding.AwayFromZero);
    }

    private ProductItemVm MapProduct(ProductRecord p)
    {
        var cat = _categories.FirstOrDefault(c => c.CategoryId == p.CategoryId);
        var unit = _units.FirstOrDefault(u => u.UnitId == cat?.UnitId);
        var margin = cat?.ProfitMarginPercent ?? 0m;
        var salePrice = Math.Round(p.PurchasePrice * (1m + margin / 100m), 0, MidpointRounding.AwayFromZero);
        return new ProductItemVm
        {
            ProductId = p.ProductId,
            ProductName = p.ProductName,
            CategoryId = p.CategoryId,
            CategoryName = cat?.CategoryName ?? "—",
            UnitId = unit?.UnitId ?? "",
            UnitName = unit?.UnitName ?? "—",
            AllowDecimal = unit?.AllowDecimal ?? false,
            ProfitMarginPercent = margin,
            PurchasePrice = p.PurchasePrice,
            SalePrice = salePrice,
            StockQuantity = ComputeStockAsOfCore(p.ProductId, null),
            Status = p.Status,
            ImageUrl = p.ImageUrl,
            Specification = p.Specification,
            Warranty = p.Warranty,
            Description = p.Description,
            HasTransactions = ProductHasTransactionsCore(p.ProductId)
        };
    }

    private CategoryItemVm MapCategory(CategoryRecord c)
    {
        var unit = _units.FirstOrDefault(u => u.UnitId == c.UnitId);
        return new CategoryItemVm
        {
            CategoryId = c.CategoryId,
            CategoryName = c.CategoryName,
            UnitId = c.UnitId,
            UnitName = unit?.UnitName ?? "—",
            AllowDecimal = unit?.AllowDecimal ?? false,
            ProfitMarginPercent = c.ProfitMarginPercent,
            Status = c.Status,
            ProductCount = _products.Count(p => p.CategoryId == c.CategoryId)
        };
    }

    private SupplierItemVm MapSupplier(SupplierRecord s) => new()
    {
        SupplierId = s.SupplierId,
        SupplierName = s.SupplierName,
        Address = s.Address,
        Phone = s.Phone,
        Status = s.Status,
        HasTransactions = SupplierHasTransactionsCore(s.SupplierId)
    };

    private ServiceTypeItemVm MapServiceType(ServiceTypeRecord st) => new()
    {
        ServiceTypeId = st.ServiceTypeId,
        ServiceTypeName = st.ServiceTypeName,
        UnitPrice = st.UnitPrice,
        Status = st.Status,
        HasTransactions = ServiceTypeHasTransactionsCore(st.ServiceTypeId)
    };

    private static string ComputeServiceProgress(ServiceRecord s)
    {
        if (s.Lines.Count == 0) return "Chưa hoàn thành";
        return s.Lines.All(l => l.LineStatus == "Đã giao") ? "Hoàn thành" : "Chưa hoàn thành";
    }

    private PurchaseSummaryVm MapPurchaseSummary(PurchaseRecord pm)
    {
        var sup = _suppliers.FirstOrDefault(s => s.SupplierId == pm.SupplierId);
        return new PurchaseSummaryVm
        {
            VoucherId = pm.VoucherId,
            VoucherDate = pm.VoucherDate,
            SupplierId = pm.SupplierId,
            SupplierName = sup?.SupplierName ?? pm.SupplierId,
            SupplierPhone = sup?.Phone ?? "",
            CreatorId = pm.CreatorId,
            CreatorName = UserName(pm.CreatorId),
            TotalAmount = pm.Lines.Sum(l => Math.Round(l.Quantity * l.UnitPrice, 0, MidpointRounding.AwayFromZero)),
            Status = pm.Status,
            ApproverName = pm.ApproverId != null ? UserName(pm.ApproverId) : null,
            ApprovedAt = pm.ApprovedAt,
            NoteReason = pm.NoteReason,
            LineCount = pm.Lines.Count
        };
    }

    private SaleSummaryVm MapSaleSummary(SaleRecord pb)
    {
        var total = pb.Lines.Sum(l => Math.Round(l.Quantity * l.UnitPrice, 0, MidpointRounding.AwayFromZero));
        return new SaleSummaryVm
        {
            VoucherId = pb.VoucherId,
            VoucherDate = pb.VoucherDate,
            CustomerName = pb.CustomerName,
            CustomerPhone = pb.CustomerPhone,
            PaymentMethod = pb.PaymentMethod,
            TotalAmount = total,
            AmountReceived = pb.AmountReceived,
            ChangeAmount = Math.Max(0m, pb.AmountReceived - total),
            CreatorId = pb.CreatorId,
            CreatorName = UserName(pb.CreatorId),
            Status = pb.Status,
            ApproverName = pb.ApproverId != null ? UserName(pb.ApproverId) : null,
            ApprovedAt = pb.ApprovedAt,
            NoteReason = pb.NoteReason,
            LineCount = pb.Lines.Count
        };
    }

    private ServiceSummaryVm MapServiceSummary(ServiceRecord dv)
    {
        var total = dv.Lines.Sum(l => (l.BaseUnitPrice + l.ExtraCost) * l.Quantity);
        var prepaid = dv.Lines.Sum(l => l.PrepaidAmount);
        return new ServiceSummaryVm
        {
            VoucherId = dv.VoucherId,
            VoucherDate = dv.VoucherDate,
            CustomerName = dv.CustomerName,
            CustomerPhone = dv.CustomerPhone,
            TotalAmount = total,
            TotalPrepaid = prepaid,
            TotalRemaining = Math.Max(0m, total - prepaid),
            ProgressStatus = ComputeServiceProgress(dv),
            ApprovalStatus = dv.ApprovalStatus,
            CreatorId = dv.CreatorId,
            CreatorName = UserName(dv.CreatorId),
            ApproverName = dv.ApproverId != null ? UserName(dv.ApproverId) : null,
            ApprovedAt = dv.ApprovedAt,
            NoteReason = dv.NoteReason,
            LineCount = dv.Lines.Count
        };
    }

    private StocktakeSummaryVm MapStocktakeSummary(StocktakeRecord kk) => new()
    {
        VoucherId = kk.VoucherId,
        StocktakeDate = kk.StocktakeDate,
        CreatorId = kk.CreatorId,
        CreatorName = UserName(kk.CreatorId),
        Note = kk.Note,
        Status = kk.Status,
        ApproverName = kk.ApproverId != null ? UserName(kk.ApproverId) : null,
        ApprovedAt = kk.ApprovedAt,
        RejectReason = kk.RejectReason,
        TotalItems = kk.Lines.Count,
        DiffCount = kk.Lines.Count(l => Math.Abs(l.ActualQuantity - l.SystemQuantity) > 0.0001m)
    };

    private HashSet<string> EffectivePermissionsCore(UserRecord u)
    {
        var perms = new HashSet<string>(u.Permissions, StringComparer.OrdinalIgnoreCase);
        if (u.Role == PreviewAuthConstants.RoleManager)
        {
            perms.ExceptWith(PreviewAuthConstants.ManagerLockedOutPermissions);
        }
        return perms;
    }

    private static bool ValidateUnitQuantity(decimal qty, bool allowDecimal, string unitName, bool allowZero, out string error)
    {
        if (allowZero ? qty < 0m : qty <= 0m)
        {
            error = allowZero ? "Số lượng không được âm." : "Số lượng phải lớn hơn 0.";
            return false;
        }
        if (!allowDecimal && Math.Abs(qty - Math.Round(qty)) > 0.00001m)
        {
            error = $"Đơn vị tính “{unitName}” chỉ chấp nhận số nguyên, không được nhập số thập phân.";
            return false;
        }
        error = "";
        return true;
    }

    private string NextVoucherId(string prefix, IEnumerable<string> existingIds)
    {
        var yyyymm = DateTime.Today.ToString("yyyyMM", CultureInfo.InvariantCulture);
        var fullPrefix = $"{prefix}{yyyymm}";
        var maxSeq = 0;
        foreach (var id in existingIds)
        {
            if (id.StartsWith(fullPrefix, StringComparison.OrdinalIgnoreCase) && int.TryParse(id[fullPrefix.Length..], out var n))
            {
                if (n > maxSeq) maxSeq = n;
            }
        }
        return $"{fullPrefix}{(maxSeq + 1):D2}";
    }

    // ==================== AUTH & PERMISSIONS ====================
    public RoleUserVm? Authenticate(string username, string password)
    {
        lock (_sync)
        {
            var u = _users.FirstOrDefault(x =>
                string.Equals(x.Username, (username ?? "").Trim(), StringComparison.OrdinalIgnoreCase)
                && x.Password == password
                && x.Status == "Đang làm việc");
            return u == null ? null : ToUserVm(u);
        }
    }

    public RoleUserVm? GetUserById(string employeeId)
    {
        lock (_sync)
        {
            var u = _users.FirstOrDefault(x => x.EmployeeId == employeeId);
            return u == null ? null : ToUserVm(u);
        }
    }

    public bool UserHasPermission(string employeeId, string permissionKey)
    {
        lock (_sync)
        {
            var u = _users.FirstOrDefault(x => x.EmployeeId == employeeId && x.Status == "Đang làm việc");
            if (u == null) return false;
            return EffectivePermissionsCore(u).Contains(permissionKey);
        }
    }

    public HashSet<string> GetEffectivePermissions(string employeeId)
    {
        lock (_sync)
        {
            var u = _users.FirstOrDefault(x => x.EmployeeId == employeeId);
            return u == null ? new HashSet<string>(StringComparer.OrdinalIgnoreCase) : EffectivePermissionsCore(u);
        }
    }

    public OperationResult ChangePassword(string employeeId, string currentPassword, string newPassword)
    {
        lock (_sync)
        {
            var u = _users.FirstOrDefault(x => x.EmployeeId == employeeId);
            if (u == null) return OperationResult.Fail("Không tìm thấy tài khoản nhân viên.");
            if (u.Password != currentPassword) return OperationResult.Fail("Mật khẩu hiện tại không chính xác.");
            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
                return OperationResult.Fail("Mật khẩu mới phải có tối thiểu 6 ký tự.");
            u.Password = newPassword;
            return OperationResult.Success("Đổi mật khẩu thành công.");
        }
    }

    public PermissionMatrixViewModel GetPermissionMatrix()
    {
        lock (_sync)
        {
            return new PermissionMatrixViewModel
            {
                AllPermissions = PreviewAuthConstants.AllPermissions.ToList(),
                ManagerLockedOutKeys = new HashSet<string>(PreviewAuthConstants.ManagerLockedOutPermissions, StringComparer.OrdinalIgnoreCase),
                Users = _users.Select(u => new UserPermissionCardVm
                {
                    EmployeeId = u.EmployeeId,
                    Username = u.Username,
                    FullName = u.FullName,
                    Role = u.Role,
                    RoleDisplay = PreviewAuthConstants.RoleDisplayName(u.Role),
                    Status = u.Status,
                    EffectivePermissions = EffectivePermissionsCore(u)
                }).ToList()
            };
        }
    }

    public OperationResult UpdateUserPermissions(string actorEmployeeId, string targetEmployeeId, IEnumerable<string> requestedPermissions)
    {
        lock (_sync)
        {
            var target = _users.FirstOrDefault(u => u.EmployeeId == targetEmployeeId);
            if (target == null) return OperationResult.Fail("Không tìm thấy nhân viên cần phân quyền.");

            var validKeys = PreviewAuthConstants.AllPermissions.Select(p => p.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var next = new HashSet<string>(requestedPermissions.Where(k => validKeys.Contains(k)), StringComparer.OrdinalIgnoreCase);

            var lockedBlocked = false;
            if (target.Role == PreviewAuthConstants.RoleManager)
            {
                if (next.Overlaps(PreviewAuthConstants.ManagerLockedOutPermissions)) lockedBlocked = true;
                next.ExceptWith(PreviewAuthConstants.ManagerLockedOutPermissions);
                next.Add(PreviewAuthConstants.PermManagePermissions); // Quản lý luôn giữ quyền phân quyền để tránh tự khóa mình
            }

            target.Permissions = next;
            var msg = lockedBlocked
                ? $"Đã cập nhật quyền cho {target.FullName}. Lưu ý: 4 quyền lập chứng từ luôn bị khóa cứng đối với Quản lý theo quy tắc tách biệt trách nhiệm."
                : $"Đã cập nhật phân quyền cho {target.FullName} ({next.Count} quyền hiệu lực).";
            return OperationResult.Success(msg);
        }
    }

    public OperationResult ResetRoleDefaultPermissions(string actorEmployeeId, string targetEmployeeId)
    {
        lock (_sync)
        {
            var target = _users.FirstOrDefault(u => u.EmployeeId == targetEmployeeId);
            if (target == null) return OperationResult.Fail("Không tìm thấy nhân viên.");
            target.Permissions = PreviewAuthConstants.DefaultPermissionsForRole(target.Role);
            return OperationResult.Success($"Đã khôi phục quyền mặc định vai trò {PreviewAuthConstants.RoleDisplayName(target.Role)} cho {target.FullName}.");
        }
    }

    private RoleUserVm ToUserVm(UserRecord u) => new()
    {
        EmployeeId = u.EmployeeId,
        Username = u.Username,
        FullName = u.FullName,
        Role = u.Role,
        RoleDisplay = PreviewAuthConstants.RoleDisplayName(u.Role),
        Phone = u.Phone,
        Status = u.Status,
        Permissions = EffectivePermissionsCore(u)
    };

    // ==================== SETTINGS ====================
    public StoreSettingsVm GetSettings()
    {
        lock (_sync)
        {
            return new StoreSettingsVm
            {
                StoreName = _settings.StoreName,
                Address = _settings.Address,
                Phone = _settings.Phone,
                TaxCode = _settings.TaxCode,
                ServiceMinPrepayPercent = _settings.ServiceMinPrepayPercent,
                LowStockThreshold = _settings.LowStockThreshold
            };
        }
    }

    public OperationResult UpdateSettings(StoreSettingsVm vm)
    {
        lock (_sync)
        {
            if (string.IsNullOrWhiteSpace(vm.StoreName)) return OperationResult.Fail("Tên cửa hàng là bắt buộc.");
            if (string.IsNullOrWhiteSpace(vm.Address)) return OperationResult.Fail("Địa chỉ cửa hàng là bắt buộc.");
            var phoneCheck = FormatHelper.ValidatePhone(vm.Phone, true);
            if (!phoneCheck.IsValid) return OperationResult.Fail(phoneCheck.Error);
            if (vm.ServiceMinPrepayPercent < 0 || vm.ServiceMinPrepayPercent > 100)
                return OperationResult.Fail("Tỷ lệ trả trước tối thiểu phải nằm trong khoảng 0% – 100%.");
            if (vm.LowStockThreshold < 0)
                return OperationResult.Fail("Ngưỡng cảnh báo tồn kho không được âm.");

            _settings = new StoreSettingsVm
            {
                StoreName = vm.StoreName.Trim(),
                Address = vm.Address.Trim(),
                Phone = vm.Phone.Trim(),
                TaxCode = (vm.TaxCode ?? "").Trim(),
                ServiceMinPrepayPercent = vm.ServiceMinPrepayPercent,
                LowStockThreshold = vm.LowStockThreshold
            };
            return OperationResult.Success("Đã lưu quy định hệ thống thành công.");
        }
    }

    // ==================== DASHBOARD & APPROVALS ====================
    private List<ApprovalItemVm> BuildApprovalItemsCore(string actorEmployeeId, string filterType)
    {
        var items = new List<ApprovalItemVm>();

        if (filterType is "all" or "purchase")
        {
            foreach (var pm in _purchases.Where(x => x.Status == "Chờ duyệt"))
            {
                var s = MapPurchaseSummary(pm);
                items.Add(new ApprovalItemVm
                {
                    VoucherType = "purchase",
                    VoucherTypeLabel = "Phiếu mua hàng",
                    VoucherId = s.VoucherId,
                    VoucherDate = s.VoucherDate,
                    PartnerName = s.SupplierName,
                    CreatorId = s.CreatorId,
                    CreatorName = s.CreatorName,
                    TotalAmount = s.TotalAmount,
                    DetailSummary = $"{s.LineCount} dòng nhập kho",
                    DetailUrl = $"/Purchases/Details/{s.VoucherId}",
                    CanCurrentUserApprove = s.CreatorId != actorEmployeeId
                });
            }
        }

        if (filterType is "all" or "sale")
        {
            foreach (var pb in _sales.Where(x => x.Status == "Chờ duyệt"))
            {
                var s = MapSaleSummary(pb);
                items.Add(new ApprovalItemVm
                {
                    VoucherType = "sale",
                    VoucherTypeLabel = "Phiếu bán hàng",
                    VoucherId = s.VoucherId,
                    VoucherDate = s.VoucherDate,
                    PartnerName = $"{s.CustomerName} ({s.CustomerPhone})",
                    CreatorId = s.CreatorId,
                    CreatorName = s.CreatorName,
                    TotalAmount = s.TotalAmount,
                    DetailSummary = $"{s.LineCount} sản phẩm • {s.PaymentMethod}",
                    DetailUrl = $"/Sales/Details/{s.VoucherId}",
                    CanCurrentUserApprove = s.CreatorId != actorEmployeeId
                });
            }
        }

        if (filterType is "all" or "service")
        {
            foreach (var dv in _services.Where(x => x.ApprovalStatus == "Chờ duyệt"))
            {
                var s = MapServiceSummary(dv);
                items.Add(new ApprovalItemVm
                {
                    VoucherType = "service",
                    VoucherTypeLabel = "Phiếu dịch vụ",
                    VoucherId = s.VoucherId,
                    VoucherDate = s.VoucherDate,
                    PartnerName = $"{s.CustomerName} ({s.CustomerPhone})",
                    CreatorId = s.CreatorId,
                    CreatorName = s.CreatorName,
                    TotalAmount = s.TotalAmount,
                    DetailSummary = $"{s.LineCount} hạng mục • Trả trước {FormatHelper.Vnd(s.TotalPrepaid)}",
                    DetailUrl = $"/Services/Details/{s.VoucherId}",
                    CanCurrentUserApprove = s.CreatorId != actorEmployeeId
                });
            }
        }

        if (filterType is "all" or "stocktake")
        {
            foreach (var kk in _stocktakes.Where(x => x.Status == "Chờ duyệt"))
            {
                var s = MapStocktakeSummary(kk);
                items.Add(new ApprovalItemVm
                {
                    VoucherType = "stocktake",
                    VoucherTypeLabel = "Phiếu kiểm kê kho",
                    VoucherId = s.VoucherId,
                    VoucherDate = s.StocktakeDate,
                    PartnerName = string.IsNullOrWhiteSpace(s.Note) ? "Kiểm kê kho định kỳ" : s.Note,
                    CreatorId = s.CreatorId,
                    CreatorName = s.CreatorName,
                    TotalAmount = 0m,
                    DetailSummary = $"{s.TotalItems} SP kiểm kê • {s.DiffCount} chênh lệch",
                    DetailUrl = $"/Stocktakes/Details/{s.VoucherId}",
                    CanCurrentUserApprove = s.CreatorId != actorEmployeeId
                });
            }
        }

        return items.OrderByDescending(i => i.VoucherDate).ThenByDescending(i => i.VoucherId).ToList();
    }

    public int GetPendingApprovalCount()
    {
        lock (_sync)
        {
            return _purchases.Count(x => x.Status == "Chờ duyệt")
                 + _sales.Count(x => x.Status == "Chờ duyệt")
                 + _services.Count(x => x.ApprovalStatus == "Chờ duyệt")
                 + _stocktakes.Count(x => x.Status == "Chờ duyệt");
        }
    }

    public ApprovalQueueViewModel GetApprovalQueue(string employeeId, string filterType)
    {
        lock (_sync)
        {
            var filter = string.IsNullOrWhiteSpace(filterType) ? "all" : filterType.Trim().ToLowerInvariant();
            return new ApprovalQueueViewModel
            {
                FilterType = filter,
                Items = BuildApprovalItemsCore(employeeId, filter),
                PurchasePendingCount = _purchases.Count(x => x.Status == "Chờ duyệt"),
                SalePendingCount = _sales.Count(x => x.Status == "Chờ duyệt"),
                ServicePendingCount = _services.Count(x => x.ApprovalStatus == "Chờ duyệt"),
                StocktakePendingCount = _stocktakes.Count(x => x.Status == "Chờ duyệt")
            };
        }
    }

    private List<MonthlyRevenuePointVm> BuildSixMonthSeriesCore()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var list = new List<MonthlyRevenuePointVm>();
        for (int i = 5; i >= 0; i--)
        {
            var dt = today.AddMonths(-i);
            var prefix = $"{dt.Year:D4}-{dt.Month:D2}";
            var saleRev = _sales
                .Where(s => s.Status == "Đã duyệt" && s.VoucherDate.StartsWith(prefix, StringComparison.Ordinal))
                .Sum(s => s.Lines.Sum(l => Math.Round(l.Quantity * l.UnitPrice, 0, MidpointRounding.AwayFromZero)));
            var svcRev = _services
                .Where(s => s.ApprovalStatus == "Đã duyệt" && s.VoucherDate.StartsWith(prefix, StringComparison.Ordinal))
                .Sum(s => s.Lines.Sum(l => (l.BaseUnitPrice + l.ExtraCost) * l.Quantity));

            list.Add(new MonthlyRevenuePointVm
            {
                Label = $"T{dt.Month:D2}/{dt.Year % 100:D2}",
                SaleRevenue = saleRev,
                ServiceRevenue = svcRev,
                IsCurrent = i == 0
            });
        }
        return list;
    }

    public DashboardViewModel GetDashboard(string employeeId)
    {
        lock (_sync)
        {
            var u = _users.FirstOrDefault(x => x.EmployeeId == employeeId) ?? _users[0];
            var perms = EffectivePermissionsCore(u);
            var today = DateOnly.FromDateTime(DateTime.Today);
            var monthPrefix = $"{today.Year:D4}-{today.Month:D2}";

            var approvedSalesMonth = _sales
                .Where(s => s.Status == "Đã duyệt" && s.VoucherDate.StartsWith(monthPrefix, StringComparison.Ordinal))
                .ToList();
            var approvedServicesMonth = _services
                .Where(s => s.ApprovalStatus == "Đã duyệt" && s.VoucherDate.StartsWith(monthPrefix, StringComparison.Ordinal))
                .ToList();

            var saleRev = approvedSalesMonth.Sum(s => s.Lines.Sum(l => Math.Round(l.Quantity * l.UnitPrice, 0, MidpointRounding.AwayFromZero)));
            var svcRev = approvedServicesMonth.Sum(s => s.Lines.Sum(l => (l.BaseUnitPrice + l.ExtraCost) * l.Quantity));

            var allProducts = _products.Select(MapProduct).ToList();
            var activeProducts = allProducts.Where(p => p.Status == "Đang kinh doanh").ToList();
            var lowStock = activeProducts.Where(p => p.StockQuantity <= _settings.LowStockThreshold).OrderBy(p => p.StockQuantity).ToList();

            var recent = new List<RecentVoucherVm>();
            recent.AddRange(_sales.Select(MapSaleSummary).Select(s => new RecentVoucherVm
            {
                TypeLabel = "Bán hàng", VoucherId = s.VoucherId, VoucherDate = s.VoucherDate,
                Partner = s.CustomerName, Amount = s.TotalAmount, Status = s.Status, DetailUrl = $"/Sales/Details/{s.VoucherId}"
            }));
            recent.AddRange(_purchases.Select(MapPurchaseSummary).Select(p => new RecentVoucherVm
            {
                TypeLabel = "Mua hàng", VoucherId = p.VoucherId, VoucherDate = p.VoucherDate,
                Partner = p.SupplierName, Amount = p.TotalAmount, Status = p.Status, DetailUrl = $"/Purchases/Details/{p.VoucherId}"
            }));
            recent.AddRange(_services.Select(MapServiceSummary).Select(v => new RecentVoucherVm
            {
                TypeLabel = "Dịch vụ", VoucherId = v.VoucherId, VoucherDate = v.VoucherDate,
                Partner = v.CustomerName, Amount = v.TotalAmount, Status = v.ApprovalStatus, DetailUrl = $"/Services/Details/{v.VoucherId}"
            }));

            var sp001 = allProducts.FirstOrDefault(p => p.ProductId == "SP001");
            var sp002 = allProducts.FirstOrDefault(p => p.ProductId == "SP002");
            var sp003 = allProducts.FirstOrDefault(p => p.ProductId == "SP003");

            return new DashboardViewModel
            {
                CurrentUserFullName = u.FullName,
                CurrentRole = u.Role,
                CurrentRoleDisplay = PreviewAuthConstants.RoleDisplayName(u.Role),
                CurrentMonthLabel = $"Tháng {today.Month:D2}/{today.Year}",
                ApprovedSaleRevenue = saleRev,
                ApprovedServiceRevenue = svcRev,
                ApprovedMonthRevenue = saleRev + svcRev,
                ApprovedSalesCount = approvedSalesMonth.Count,
                ApprovedServicesCount = approvedServicesMonth.Count,
                PendingPurchaseCount = _purchases.Count(x => x.Status == "Chờ duyệt"),
                PendingSaleCount = _sales.Count(x => x.Status == "Chờ duyệt"),
                PendingServiceCount = _services.Count(x => x.ApprovalStatus == "Chờ duyệt"),
                PendingStocktakeCount = _stocktakes.Count(x => x.Status == "Chờ duyệt"),
                PendingTotalCount = GetPendingApprovalCount(),
                TotalActiveProducts = activeProducts.Count,
                LowStockCount = lowStock.Count,
                OpenServicesCount = _services.Count(s => s.ApprovalStatus != "Đã hủy" && s.ApprovalStatus != "Từ chối" && ComputeServiceProgress(s) != "Hoàn thành"),
                InventoryAssetValue = activeProducts.Sum(p => Math.Round(p.StockQuantity * p.SalePrice, 0, MidpointRounding.AwayFromZero)),
                CanCreateSale = perms.Contains(PreviewAuthConstants.PermCreateSale),
                CanCreatePurchase = perms.Contains(PreviewAuthConstants.PermCreatePurchase),
                CanCreateService = perms.Contains(PreviewAuthConstants.PermCreateService),
                CanCreateStocktake = perms.Contains(PreviewAuthConstants.PermCreateStocktake),
                CanApprove = perms.Contains(PreviewAuthConstants.PermApproveVouchers),
                CanManagePermissions = perms.Contains(PreviewAuthConstants.PermManagePermissions),
                CanViewReports = perms.Contains(PreviewAuthConstants.PermViewReports),
                BullionQuotes = new List<BullionQuoteVm>
                {
                    new() { Name = "SJC 9999 (1 chỉ)", Unit = "Chỉ", BuyPrice = sp001?.PurchasePrice ?? 8190000m, SellPrice = sp001?.SalePrice ?? 8599500m },
                    new() { Name = "Nhẫn trơn 24K", Unit = "Chỉ", BuyPrice = sp002?.PurchasePrice ?? 8150000m, SellPrice = sp002?.SalePrice ?? 8557500m },
                    new() { Name = "SJC 9999 (1 lượng)", Unit = "Lượng", BuyPrice = sp003?.PurchasePrice ?? 81900000m, SellPrice = sp003?.SalePrice ?? 85995000m }
                },
                RevenueSeries = BuildSixMonthSeriesCore(),
                PendingPreview = BuildApprovalItemsCore(employeeId, "all").Take(6).ToList(),
                LowStockProducts = lowStock.Take(6).ToList(),
                RecentVouchers = recent.OrderByDescending(r => r.VoucherDate).ThenByDescending(r => r.VoucherId).Take(7).ToList()
            };
        }
    }

    public OperationResult ApproveVoucher(string actorEmployeeId, string voucherType, string voucherId)
    {
        lock (_sync)
        {
            var today = FormatHelper.TodayIso();
            switch ((voucherType ?? "").ToLowerInvariant())
            {
                case "purchase":
                {
                    var pm = _purchases.FirstOrDefault(x => x.VoucherId == voucherId);
                    if (pm == null) return OperationResult.Fail("Không tìm thấy phiếu mua hàng.");
                    if (pm.Status != "Chờ duyệt") return OperationResult.Fail("Chỉ duyệt được phiếu đang ở trạng thái Chờ duyệt.");
                    if (pm.CreatorId == actorEmployeeId) return OperationResult.Fail("Không được tự duyệt chứng từ do chính mình lập.");
                    if (IsPeriodLockedCore(pm.VoucherDate)) return OperationResult.Fail("Kỳ kế toán của chứng từ đã khóa sổ.");
                    pm.Status = "Đã duyệt";
                    pm.ApproverId = actorEmployeeId;
                    pm.ApprovedAt = today;
                    foreach (var line in pm.Lines)
                    {
                        var prod = _products.FirstOrDefault(p => p.ProductId == line.ProductId);
                        if (prod != null) prod.PurchasePrice = line.UnitPrice;
                    }
                    return OperationResult.Success($"Đã duyệt phiếu mua hàng {pm.VoucherId} và cập nhật tồn kho.");
                }
                case "sale":
                {
                    var pb = _sales.FirstOrDefault(x => x.VoucherId == voucherId);
                    if (pb == null) return OperationResult.Fail("Không tìm thấy phiếu bán hàng.");
                    if (pb.Status != "Chờ duyệt") return OperationResult.Fail("Chỉ duyệt được phiếu đang ở trạng thái Chờ duyệt.");
                    if (pb.CreatorId == actorEmployeeId) return OperationResult.Fail("Không được tự duyệt chứng từ do chính mình lập.");
                    if (IsPeriodLockedCore(pb.VoucherDate)) return OperationResult.Fail("Kỳ kế toán của chứng từ đã khóa sổ.");
                    foreach (var line in pb.Lines)
                    {
                        var avail = ComputeStockAsOfCore(line.ProductId, null, excludeSaleId: pb.VoucherId);
                        if (line.Quantity > avail + 0.0001m)
                            return OperationResult.Fail($"Không đủ tồn kho cho sản phẩm {line.ProductId} (khả dụng {FormatHelper.Qty(avail)}).");
                    }
                    pb.Status = "Đã duyệt";
                    pb.ApproverId = actorEmployeeId;
                    pb.ApprovedAt = today;
                    return OperationResult.Success($"Đã duyệt phiếu bán hàng {pb.VoucherId} và ghi nhận doanh thu.");
                }
                case "service":
                {
                    var dv = _services.FirstOrDefault(x => x.VoucherId == voucherId);
                    if (dv == null) return OperationResult.Fail("Không tìm thấy phiếu dịch vụ.");
                    if (dv.ApprovalStatus != "Chờ duyệt") return OperationResult.Fail("Chỉ duyệt được phiếu đang ở trạng thái Chờ duyệt.");
                    if (dv.CreatorId == actorEmployeeId) return OperationResult.Fail("Không được tự duyệt chứng từ do chính mình lập.");
                    if (IsPeriodLockedCore(dv.VoucherDate)) return OperationResult.Fail("Kỳ kế toán của chứng từ đã khóa sổ.");
                    dv.ApprovalStatus = "Đã duyệt";
                    dv.ApproverId = actorEmployeeId;
                    dv.ApprovedAt = today;
                    return OperationResult.Success($"Đã duyệt phiếu dịch vụ {dv.VoucherId}.");
                }
                case "stocktake":
                {
                    var kk = _stocktakes.FirstOrDefault(x => x.VoucherId == voucherId);
                    if (kk == null) return OperationResult.Fail("Không tìm thấy phiếu kiểm kê kho.");
                    if (kk.Status != "Chờ duyệt") return OperationResult.Fail("Chỉ duyệt được phiếu kiểm kê đang ở trạng thái Chờ duyệt.");
                    if (kk.CreatorId == actorEmployeeId) return OperationResult.Fail("Không được tự duyệt phiếu kiểm kê do chính mình lập.");
                    if (IsPeriodLockedCore(kk.StocktakeDate)) return OperationResult.Fail("Kỳ kế toán của ngày kiểm kê đã khóa sổ.");
                    kk.Status = "Đã duyệt";
                    kk.ApproverId = actorEmployeeId;
                    kk.ApprovedAt = today;
                    return OperationResult.Success($"Đã duyệt phiếu kiểm kê {kk.VoucherId} và điều chỉnh chênh lệch tồn kho.");
                }
                default:
                    return OperationResult.Fail("Loại chứng từ không hợp lệ.");
            }
        }
    }

    public OperationResult RejectVoucher(string actorEmployeeId, string voucherType, string voucherId, string reason)
    {
        lock (_sync)
        {
            var trimmed = (reason ?? "").Trim();
            if (trimmed.Length < 3) return OperationResult.Fail("Vui lòng nhập lý do từ chối (tối thiểu 3 ký tự).");
            var today = FormatHelper.TodayIso();
            switch ((voucherType ?? "").ToLowerInvariant())
            {
                case "purchase":
                {
                    var pm = _purchases.FirstOrDefault(x => x.VoucherId == voucherId);
                    if (pm == null) return OperationResult.Fail("Không tìm thấy phiếu mua hàng.");
                    if (pm.Status != "Chờ duyệt") return OperationResult.Fail("Chỉ từ chối được phiếu đang Chờ duyệt.");
                    if (pm.CreatorId == actorEmployeeId) return OperationResult.Fail("Không được tự từ chối chứng từ của mình.");
                    pm.Status = "Từ chối";
                    pm.ApproverId = actorEmployeeId;
                    pm.ApprovedAt = today;
                    pm.NoteReason = trimmed;
                    return OperationResult.Success($"Đã từ chối phiếu mua hàng {pm.VoucherId}.");
                }
                case "sale":
                {
                    var pb = _sales.FirstOrDefault(x => x.VoucherId == voucherId);
                    if (pb == null) return OperationResult.Fail("Không tìm thấy phiếu bán hàng.");
                    if (pb.Status != "Chờ duyệt") return OperationResult.Fail("Chỉ từ chối được phiếu đang Chờ duyệt.");
                    if (pb.CreatorId == actorEmployeeId) return OperationResult.Fail("Không được tự từ chối chứng từ của mình.");
                    pb.Status = "Từ chối";
                    pb.ApproverId = actorEmployeeId;
                    pb.ApprovedAt = today;
                    pb.NoteReason = trimmed;
                    return OperationResult.Success($"Đã từ chối phiếu bán hàng {pb.VoucherId} và hoàn trả số lượng giữ chỗ.");
                }
                case "service":
                {
                    var dv = _services.FirstOrDefault(x => x.VoucherId == voucherId);
                    if (dv == null) return OperationResult.Fail("Không tìm thấy phiếu dịch vụ.");
                    if (dv.ApprovalStatus != "Chờ duyệt") return OperationResult.Fail("Chỉ từ chối được phiếu đang Chờ duyệt.");
                    if (dv.CreatorId == actorEmployeeId) return OperationResult.Fail("Không được tự từ chối chứng từ của mình.");
                    dv.ApprovalStatus = "Từ chối";
                    dv.ApproverId = actorEmployeeId;
                    dv.ApprovedAt = today;
                    dv.NoteReason = trimmed;
                    return OperationResult.Success($"Đã từ chối phiếu dịch vụ {dv.VoucherId}.");
                }
                case "stocktake":
                {
                    var kk = _stocktakes.FirstOrDefault(x => x.VoucherId == voucherId);
                    if (kk == null) return OperationResult.Fail("Không tìm thấy phiếu kiểm kê.");
                    if (kk.Status != "Chờ duyệt") return OperationResult.Fail("Chỉ từ chối được phiếu kiểm kê đang Chờ duyệt.");
                    if (kk.CreatorId == actorEmployeeId) return OperationResult.Fail("Không được tự từ chối phiếu kiểm kê của mình.");
                    kk.Status = "Từ chối";
                    kk.ApproverId = actorEmployeeId;
                    kk.ApprovedAt = today;
                    kk.RejectReason = trimmed;
                    return OperationResult.Success($"Đã từ chối phiếu kiểm kê {kk.VoucherId}.");
                }
                default:
                    return OperationResult.Fail("Loại chứng từ không hợp lệ.");
            }
        }
    }

    // ==================== CATALOGS ====================
    public CategoriesIndexViewModel GetCategoriesAndUnits(bool canManageCatalog)
    {
        lock (_sync)
        {
            return new CategoriesIndexViewModel
            {
                CanManageCatalog = canManageCatalog,
                Categories = _categories.Select(MapCategory).ToList(),
                Units = _units.Select(u => new UnitItemVm
                {
                    UnitId = u.UnitId,
                    UnitName = u.UnitName,
                    AllowDecimal = u.AllowDecimal,
                    Status = u.Status,
                    UsedCount = _categories.Count(c => c.UnitId == u.UnitId)
                }).ToList()
            };
        }
    }

    public OperationResult CreateUnit(UnitFormVm vm)
    {
        lock (_sync)
        {
            var name = (vm.UnitName ?? "").Trim();
            if (string.IsNullOrEmpty(name)) return OperationResult.Fail("Tên đơn vị tính là bắt buộc.");
            if (_units.Any(u => string.Equals(u.UnitName, name, StringComparison.OrdinalIgnoreCase)))
                return OperationResult.Fail($"Đơn vị tính “{name}” đã tồn tại.");
            var id = $"DVT{(_units.Count + 1):D2}";
            _units.Add(new UnitRecord { UnitId = id, UnitName = name, AllowDecimal = vm.AllowDecimal });
            return OperationResult.Success($"Đã thêm đơn vị tính {id} – {name}.", id);
        }
    }

    public OperationResult ToggleUnitStatus(string unitId)
    {
        lock (_sync)
        {
            var u = _units.FirstOrDefault(x => x.UnitId == unitId);
            if (u == null) return OperationResult.Fail("Không tìm thấy đơn vị tính.");
            u.Status = u.Status == "Đang sử dụng" ? "Ngừng sử dụng" : "Đang sử dụng";
            return OperationResult.Success($"Đã chuyển trạng thái đơn vị tính {u.UnitName} sang “{u.Status}”.");
        }
    }

    public OperationResult CreateCategory(CategoryFormVm vm)
    {
        lock (_sync)
        {
            var name = (vm.CategoryName ?? "").Trim();
            if (string.IsNullOrEmpty(name)) return OperationResult.Fail("Tên loại sản phẩm là bắt buộc.");
            if (_categories.Any(c => string.Equals(c.CategoryName, name, StringComparison.OrdinalIgnoreCase)))
                return OperationResult.Fail($"Loại sản phẩm “{name}” đã tồn tại.");
            if (!_units.Any(u => u.UnitId == vm.UnitId))
                return OperationResult.Fail("Đơn vị tính không hợp lệ.");
            if (vm.ProfitMarginPercent < 0 || vm.ProfitMarginPercent > 500)
                return OperationResult.Fail("Phần trăm lợi nhuận phải từ 0% đến 500%.");
            var id = $"LSP{(_categories.Count + 1):D2}";
            _categories.Add(new CategoryRecord { CategoryId = id, CategoryName = name, UnitId = vm.UnitId, ProfitMarginPercent = vm.ProfitMarginPercent });
            return OperationResult.Success($"Đã thêm loại sản phẩm {id} – {name}.", id);
        }
    }

    public OperationResult UpdateCategoryMargin(string categoryId, decimal profitMarginPercent)
    {
        lock (_sync)
        {
            var c = _categories.FirstOrDefault(x => x.CategoryId == categoryId);
            if (c == null) return OperationResult.Fail("Không tìm thấy loại sản phẩm.");
            if (profitMarginPercent < 0 || profitMarginPercent > 500)
                return OperationResult.Fail("Phần trăm lợi nhuận phải từ 0% đến 500%.");
            c.ProfitMarginPercent = profitMarginPercent;
            return OperationResult.Success($"Đã cập nhật % lợi nhuận loại “{c.CategoryName}” thành {FormatHelper.Pct(profitMarginPercent)}.");
        }
    }

    public OperationResult ToggleCategoryStatus(string categoryId)
    {
        lock (_sync)
        {
            var c = _categories.FirstOrDefault(x => x.CategoryId == categoryId);
            if (c == null) return OperationResult.Fail("Không tìm thấy loại sản phẩm.");
            c.Status = c.Status == "Đang hoạt động" ? "Ngừng sử dụng" : "Đang hoạt động";
            return OperationResult.Success($"Đã chuyển trạng thái loại “{c.CategoryName}” sang “{c.Status}”.");
        }
    }

    public ProductsIndexViewModel GetProductsIndex(string query, string categoryFilter, string statusFilter, bool canManageCatalog)
    {
        lock (_sync)
        {
            var q = (query ?? "").Trim();
            var list = _products.Select(MapProduct).Where(p =>
            {
                if (!string.IsNullOrEmpty(q)
                    && !p.ProductId.Contains(q, StringComparison.OrdinalIgnoreCase)
                    && !p.ProductName.Contains(q, StringComparison.OrdinalIgnoreCase)
                    && !p.CategoryName.Contains(q, StringComparison.OrdinalIgnoreCase))
                    return false;
                if (!string.IsNullOrEmpty(categoryFilter) && p.CategoryId != categoryFilter) return false;
                if (!string.IsNullOrEmpty(statusFilter) && p.Status != statusFilter) return false;
                return true;
            }).OrderBy(p => p.ProductId).ToList();

            return new ProductsIndexViewModel
            {
                Query = q,
                CategoryFilter = categoryFilter ?? "",
                StatusFilter = statusFilter ?? "",
                LowStockThreshold = _settings.LowStockThreshold,
                CanManageCatalog = canManageCatalog,
                Products = list,
                Categories = _categories.Select(MapCategory).ToList()
            };
        }
    }

    public ProductUpsertViewModel GetProductUpsertModel(string? productId)
    {
        lock (_sync)
        {
            var cats = _categories.Where(c => c.Status == "Đang hoạt động").Select(MapCategory).ToList();
            if (!string.IsNullOrWhiteSpace(productId))
            {
                var p = _products.FirstOrDefault(x => x.ProductId == productId);
                if (p != null)
                {
                    return new ProductUpsertViewModel
                    {
                        IsEdit = true,
                        ProductId = p.ProductId,
                        ProductName = p.ProductName,
                        CategoryId = p.CategoryId,
                        PurchasePrice = p.PurchasePrice,
                        ImageUrl = p.ImageUrl,
                        Specification = p.Specification,
                        Warranty = p.Warranty,
                        Description = p.Description,
                        Status = p.Status,
                        Categories = cats,
                        AvailableImages = ProductImages
                    };
                }
            }

            return new ProductUpsertViewModel
            {
                IsEdit = false,
                ProductId = $"SP{(_products.Count + 1):D3}",
                CategoryId = cats.FirstOrDefault()?.CategoryId ?? "",
                PurchasePrice = 1000000m,
                ImageUrl = "/images/ring-solitaire.jpg",
                Categories = cats,
                AvailableImages = ProductImages
            };
        }
    }

    public OperationResult SaveProduct(ProductUpsertViewModel vm)
    {
        lock (_sync)
        {
            var name = (vm.ProductName ?? "").Trim();
            if (string.IsNullOrEmpty(name)) return OperationResult.Fail("Tên sản phẩm là bắt buộc.");
            if (!_categories.Any(c => c.CategoryId == vm.CategoryId)) return OperationResult.Fail("Vui lòng chọn loại sản phẩm hợp lệ.");
            if (vm.PurchasePrice <= 0m) return OperationResult.Fail("Đơn giá nhập chuẩn phải lớn hơn 0.");

            if (vm.IsEdit)
            {
                var p = _products.FirstOrDefault(x => x.ProductId == vm.ProductId);
                if (p == null) return OperationResult.Fail("Không tìm thấy sản phẩm cần cập nhật.");
                if (_products.Any(x => x.ProductId != p.ProductId && string.Equals(x.ProductName, name, StringComparison.OrdinalIgnoreCase)))
                    return OperationResult.Fail($"Tên sản phẩm “{name}” đã tồn tại.");
                p.ProductName = name;
                p.CategoryId = vm.CategoryId;
                p.PurchasePrice = vm.PurchasePrice;
                p.ImageUrl = string.IsNullOrWhiteSpace(vm.ImageUrl) ? p.ImageUrl : vm.ImageUrl.Trim();
                p.Specification = (vm.Specification ?? "").Trim();
                p.Warranty = (vm.Warranty ?? "").Trim();
                p.Description = (vm.Description ?? "").Trim();
                return OperationResult.Success($"Đã cập nhật sản phẩm {p.ProductId} – {p.ProductName}.", p.ProductId);
            }
            else
            {
                if (_products.Any(x => string.Equals(x.ProductName, name, StringComparison.OrdinalIgnoreCase)))
                    return OperationResult.Fail($"Tên sản phẩm “{name}” đã tồn tại.");
                var id = $"SP{(_products.Count + 1):D3}";
                _products.Add(new ProductRecord
                {
                    ProductId = id,
                    ProductName = name,
                    CategoryId = vm.CategoryId,
                    PurchasePrice = vm.PurchasePrice,
                    InitialStock = 0m,
                    Status = "Đang kinh doanh",
                    ImageUrl = string.IsNullOrWhiteSpace(vm.ImageUrl) ? "/images/ring-solitaire.jpg" : vm.ImageUrl.Trim(),
                    Specification = (vm.Specification ?? "").Trim(),
                    Warranty = string.IsNullOrWhiteSpace(vm.Warranty) ? "Bảo hành làm sạch & đánh bóng trọn đời" : vm.Warranty.Trim(),
                    Description = (vm.Description ?? "").Trim()
                });
                return OperationResult.Success($"Đã thêm sản phẩm mới {id} – {name}.", id);
            }
        }
    }

    public OperationResult ToggleProductStatus(string productId)
    {
        lock (_sync)
        {
            var p = _products.FirstOrDefault(x => x.ProductId == productId);
            if (p == null) return OperationResult.Fail("Không tìm thấy sản phẩm.");
            p.Status = p.Status == "Đang kinh doanh" ? "Ngừng kinh doanh" : "Đang kinh doanh";
            return OperationResult.Success($"Đã chuyển trạng thái {p.ProductId} sang “{p.Status}”.");
        }
    }

    public OperationResult DeleteProduct(string productId)
    {
        lock (_sync)
        {
            var p = _products.FirstOrDefault(x => x.ProductId == productId);
            if (p == null) return OperationResult.Fail("Không tìm thấy sản phẩm.");
            if (ProductHasTransactionsCore(productId))
                return OperationResult.Fail($"Sản phẩm {productId} đã phát sinh giao dịch nên không thể xóa vật lý. Vui lòng dùng “Ngừng kinh doanh”.");
            _products.Remove(p);
            return OperationResult.Success($"Đã xóa sản phẩm {productId} (chưa phát sinh giao dịch).");
        }
    }

    public SuppliersIndexViewModel GetSuppliersIndex(string query, bool canManageCatalog)
    {
        lock (_sync)
        {
            var q = (query ?? "").Trim();
            var normQ = FormatHelper.NormalizePhone(q);
            var list = _suppliers.Select(MapSupplier).Where(s =>
            {
                if (string.IsNullOrEmpty(q)) return true;
                return s.SupplierId.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || s.SupplierName.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || s.Address.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || (!string.IsNullOrEmpty(normQ) && FormatHelper.NormalizePhone(s.Phone).Contains(normQ, StringComparison.OrdinalIgnoreCase));
            }).ToList();

            return new SuppliersIndexViewModel
            {
                Query = q,
                CanManageCatalog = canManageCatalog,
                Suppliers = list
            };
        }
    }

    public OperationResult CreateSupplier(SupplierFormVm vm)
    {
        lock (_sync)
        {
            var name = (vm.SupplierName ?? "").Trim();
            var addr = (vm.Address ?? "").Trim();
            if (string.IsNullOrEmpty(name)) return OperationResult.Fail("Tên nhà cung cấp là bắt buộc.");
            if (string.IsNullOrEmpty(addr)) return OperationResult.Fail("Địa chỉ nhà cung cấp là bắt buộc.");
            var phoneCheck = FormatHelper.ValidatePhone(vm.Phone, true);
            if (!phoneCheck.IsValid) return OperationResult.Fail(phoneCheck.Error);
            if (_suppliers.Any(s => string.Equals(s.SupplierName, name, StringComparison.OrdinalIgnoreCase)))
                return OperationResult.Fail($"Nhà cung cấp “{name}” đã tồn tại.");
            var id = $"NCC{(_suppliers.Count + 1):D2}";
            _suppliers.Add(new SupplierRecord { SupplierId = id, SupplierName = name, Address = addr, Phone = phoneCheck.Normalized });
            return OperationResult.Success($"Đã thêm nhà cung cấp {id} – {name}.", id);
        }
    }

    public OperationResult ToggleSupplierStatus(string supplierId)
    {
        lock (_sync)
        {
            var s = _suppliers.FirstOrDefault(x => x.SupplierId == supplierId);
            if (s == null) return OperationResult.Fail("Không tìm thấy nhà cung cấp.");
            s.Status = s.Status == "Đang hợp tác" ? "Ngừng hợp tác" : "Đang hợp tác";
            return OperationResult.Success($"Đã chuyển trạng thái nhà cung cấp {s.SupplierName} sang “{s.Status}”.");
        }
    }

    public OperationResult DeleteSupplier(string supplierId)
    {
        lock (_sync)
        {
            var s = _suppliers.FirstOrDefault(x => x.SupplierId == supplierId);
            if (s == null) return OperationResult.Fail("Không tìm thấy nhà cung cấp.");
            if (SupplierHasTransactionsCore(supplierId))
                return OperationResult.Fail($"Nhà cung cấp {supplierId} đã phát sinh phiếu mua hàng nên không thể xóa vật lý. Vui lòng chuyển sang “Ngừng hợp tác”.");
            _suppliers.Remove(s);
            return OperationResult.Success($"Đã xóa nhà cung cấp {supplierId}.");
        }
    }

    public ServiceTypesIndexViewModel GetServiceTypesIndex(bool canManageCatalog)
    {
        lock (_sync)
        {
            return new ServiceTypesIndexViewModel
            {
                CanManageCatalog = canManageCatalog,
                ServiceTypes = _serviceTypes.Select(MapServiceType).ToList()
            };
        }
    }

    public OperationResult CreateServiceType(ServiceTypeFormVm vm)
    {
        lock (_sync)
        {
            var name = (vm.ServiceTypeName ?? "").Trim();
            if (string.IsNullOrEmpty(name)) return OperationResult.Fail("Tên loại dịch vụ là bắt buộc.");
            if (vm.UnitPrice < 0m) return OperationResult.Fail("Đơn giá dịch vụ không được âm.");
            if (_serviceTypes.Any(s => string.Equals(s.ServiceTypeName, name, StringComparison.OrdinalIgnoreCase)))
                return OperationResult.Fail($"Loại dịch vụ “{name}” đã tồn tại.");
            var id = $"LDV{(_serviceTypes.Count + 1):D2}";
            _serviceTypes.Add(new ServiceTypeRecord { ServiceTypeId = id, ServiceTypeName = name, UnitPrice = vm.UnitPrice });
            return OperationResult.Success($"Đã thêm loại dịch vụ {id} – {name}.", id);
        }
    }

    public OperationResult UpdateServiceTypePrice(string serviceTypeId, decimal unitPrice)
    {
        lock (_sync)
        {
            var st = _serviceTypes.FirstOrDefault(x => x.ServiceTypeId == serviceTypeId);
            if (st == null) return OperationResult.Fail("Không tìm thấy loại dịch vụ.");
            if (unitPrice < 0m) return OperationResult.Fail("Đơn giá dịch vụ không được âm.");
            st.UnitPrice = unitPrice;
            return OperationResult.Success($"Đã cập nhật đơn giá dịch vụ “{st.ServiceTypeName}” thành {FormatHelper.Vnd(unitPrice)}.");
        }
    }

    public OperationResult ToggleServiceTypeStatus(string serviceTypeId)
    {
        lock (_sync)
        {
            var st = _serviceTypes.FirstOrDefault(x => x.ServiceTypeId == serviceTypeId);
            if (st == null) return OperationResult.Fail("Không tìm thấy loại dịch vụ.");
            st.Status = st.Status == "Đang hoạt động" ? "Ngừng hoạt động" : "Đang hoạt động";
            return OperationResult.Success($"Đã chuyển trạng thái loại dịch vụ “{st.ServiceTypeName}” sang “{st.Status}”.");
        }
    }

    public OperationResult DeleteServiceType(string serviceTypeId)
    {
        lock (_sync)
        {
            var st = _serviceTypes.FirstOrDefault(x => x.ServiceTypeId == serviceTypeId);
            if (st == null) return OperationResult.Fail("Không tìm thấy loại dịch vụ.");
            if (ServiceTypeHasTransactionsCore(serviceTypeId))
                return OperationResult.Fail($"Loại dịch vụ {serviceTypeId} đã phát sinh phiếu dịch vụ nên không thể xóa vật lý. Hãy chuyển sang “Ngừng hoạt động”.");
            _serviceTypes.Remove(st);
            return OperationResult.Success($"Đã xóa loại dịch vụ {serviceTypeId}.");
        }
    }

    // ==================== PURCHASES ====================
    public PurchaseIndexViewModel GetPurchasesIndex(string query, string supplierFilter, string statusFilter, string fromDate, string toDate, bool canCreate)
    {
        lock (_sync)
        {
            var q = (query ?? "").Trim();
            var normQ = FormatHelper.NormalizePhone(q);
            var list = _purchases.Select(MapPurchaseSummary).Where(pm =>
            {
                if (!string.IsNullOrEmpty(q)
                    && !pm.VoucherId.Contains(q, StringComparison.OrdinalIgnoreCase)
                    && !pm.SupplierName.Contains(q, StringComparison.OrdinalIgnoreCase)
                    && !pm.CreatorName.Contains(q, StringComparison.OrdinalIgnoreCase)
                    && (string.IsNullOrEmpty(normQ) || !FormatHelper.NormalizePhone(pm.SupplierPhone).Contains(normQ, StringComparison.OrdinalIgnoreCase)))
                    return false;
                if (!string.IsNullOrEmpty(supplierFilter) && pm.SupplierId != supplierFilter) return false;
                if (!string.IsNullOrEmpty(statusFilter) && pm.Status != statusFilter) return false;
                if (!string.IsNullOrEmpty(fromDate) && string.CompareOrdinal(pm.VoucherDate, fromDate) < 0) return false;
                if (!string.IsNullOrEmpty(toDate) && string.CompareOrdinal(pm.VoucherDate, toDate) > 0) return false;
                return true;
            }).OrderByDescending(x => x.VoucherDate).ThenByDescending(x => x.VoucherId).ToList();

            return new PurchaseIndexViewModel
            {
                Query = q,
                SupplierFilter = supplierFilter ?? "",
                StatusFilter = statusFilter ?? "",
                FromDate = fromDate ?? "",
                ToDate = toDate ?? "",
                CanCreate = canCreate,
                Purchases = list,
                Suppliers = _suppliers.Select(MapSupplier).ToList()
            };
        }
    }

    public PurchaseUpsertViewModel GetPurchaseUpsertModel(string? voucherId)
    {
        lock (_sync)
        {
            var suppliers = _suppliers.Where(s => s.Status == "Đang hợp tác").Select(MapSupplier).ToList();
            var products = _products.Where(p => p.Status == "Đang kinh doanh").Select(MapProduct).OrderBy(p => p.ProductId).ToList();

            if (!string.IsNullOrWhiteSpace(voucherId))
            {
                var pm = _purchases.FirstOrDefault(x => x.VoucherId == voucherId);
                if (pm != null)
                {
                    return new PurchaseUpsertViewModel
                    {
                        IsEdit = true,
                        VoucherId = pm.VoucherId,
                        VoucherDate = pm.VoucherDate,
                        SupplierId = pm.SupplierId,
                        Items = pm.Lines.Select(l => new PurchaseLineInputVm { ProductId = l.ProductId, Quantity = l.Quantity, UnitPrice = l.UnitPrice }).ToList(),
                        Suppliers = suppliers,
                        Products = products
                    };
                }
            }

            return new PurchaseUpsertViewModel
            {
                IsEdit = false,
                VoucherId = NextVoucherId("PM", _purchases.Select(x => x.VoucherId)),
                VoucherDate = FormatHelper.TodayIso(),
                SupplierId = suppliers.FirstOrDefault()?.SupplierId ?? "",
                Items = new() { new PurchaseLineInputVm { ProductId = "", Quantity = 1m, UnitPrice = 0m } },
                Suppliers = suppliers,
                Products = products
            };
        }
    }

    public OperationResult SavePurchase(string actorEmployeeId, PurchaseUpsertViewModel vm)
    {
        lock (_sync)
        {
            if (!FormatHelper.TryParseIsoDate(vm.VoucherDate, out _))
                return OperationResult.Fail("Ngày lập phiếu mua hàng không hợp lệ.");
            if (IsPeriodLockedCore(vm.VoucherDate))
                return OperationResult.Fail($"Kỳ kế toán của ngày {FormatHelper.DateVn(vm.VoucherDate)} đã khóa sổ, không thể lưu phiếu mua hàng.");
            if (!_suppliers.Any(s => s.SupplierId == vm.SupplierId && s.Status == "Đang hợp tác"))
                return OperationResult.Fail("Vui lòng chọn nhà cung cấp đang hợp tác.");

            var validLines = new List<PurchaseLineRecord>();
            var seenProducts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var item in (vm.Items ?? new()).Where(i => !string.IsNullOrWhiteSpace(i.ProductId)))
            {
                var p = _products.FirstOrDefault(x => x.ProductId == item.ProductId);
                if (p == null) return OperationResult.Fail($"Sản phẩm {item.ProductId} không tồn tại.");
                if (!seenProducts.Add(p.ProductId))
                    return OperationResult.Fail($"Sản phẩm {p.ProductId} – {p.ProductName} bị trùng lặp dòng. Vui lòng gộp số lượng.");
                var cat = _categories.FirstOrDefault(c => c.CategoryId == p.CategoryId);
                var unit = _units.FirstOrDefault(u => u.UnitId == cat?.UnitId);
                if (!ValidateUnitQuantity(item.Quantity, unit?.AllowDecimal ?? false, unit?.UnitName ?? "", false, out var qtyErr))
                    return OperationResult.Fail($"Sản phẩm {p.ProductId}: {qtyErr}");
                if (item.UnitPrice <= 0m)
                    return OperationResult.Fail($"Sản phẩm {p.ProductId}: Đơn giá mua phải lớn hơn 0 (không được âm hoặc bằng 0).");
                validLines.Add(new PurchaseLineRecord { ProductId = p.ProductId, Quantity = item.Quantity, UnitPrice = item.UnitPrice });
            }

            if (validLines.Count == 0)
                return OperationResult.Fail("Phiếu mua hàng phải có ít nhất 1 dòng sản phẩm hợp lệ.");

            if (vm.IsEdit)
            {
                var pm = _purchases.FirstOrDefault(x => x.VoucherId == vm.VoucherId);
                if (pm == null) return OperationResult.Fail("Không tìm thấy phiếu mua hàng cần sửa.");
                if (pm.Status != "Chờ duyệt") return OperationResult.Fail("Chỉ được sửa phiếu mua hàng khi đang ở trạng thái Chờ duyệt.");
                if (IsPeriodLockedCore(pm.VoucherDate)) return OperationResult.Fail("Kỳ kế toán của phiếu gốc đã khóa sổ.");
                pm.VoucherDate = vm.VoucherDate;
                pm.SupplierId = vm.SupplierId;
                pm.Lines = validLines;
                return OperationResult.Success($"Đã cập nhật phiếu mua hàng {pm.VoucherId}.", pm.VoucherId);
            }
            else
            {
                var id = NextVoucherId("PM", _purchases.Select(x => x.VoucherId));
                _purchases.Add(new PurchaseRecord
                {
                    VoucherId = id,
                    VoucherDate = vm.VoucherDate,
                    SupplierId = vm.SupplierId,
                    CreatorId = actorEmployeeId,
                    Status = "Chờ duyệt",
                    Lines = validLines
                });
                return OperationResult.Success($"Đã lập phiếu mua hàng {id} và chuyển Quản lý duyệt.", id);
            }
        }
    }

    public PurchaseDetailViewModel? GetPurchaseDetail(string voucherId, string actorEmployeeId)
    {
        lock (_sync)
        {
            var pm = _purchases.FirstOrDefault(x => x.VoucherId == voucherId);
            if (pm == null) return null;
            var sup = _suppliers.FirstOrDefault(s => s.SupplierId == pm.SupplierId);
            var locked = IsPeriodLockedCore(pm.VoucherDate);
            var canCreate = UserHasPermission(actorEmployeeId, PreviewAuthConstants.PermCreatePurchase);
            var canApprove = UserHasPermission(actorEmployeeId, PreviewAuthConstants.PermApproveVouchers);

            return new PurchaseDetailViewModel
            {
                Voucher = MapPurchaseSummary(pm),
                SupplierAddress = sup?.Address ?? "—",
                Store = GetSettings(),
                IsPeriodLocked = locked,
                CanEdit = !locked && pm.Status == "Chờ duyệt" && canCreate,
                CanCancel = !locked && pm.Status == "Chờ duyệt" && canCreate,
                CanApprove = !locked && pm.Status == "Chờ duyệt" && canApprove && pm.CreatorId != actorEmployeeId,
                Lines = pm.Lines.Select(l =>
                {
                    var p = _products.FirstOrDefault(x => x.ProductId == l.ProductId);
                    var cat = _categories.FirstOrDefault(c => c.CategoryId == p?.CategoryId);
                    var unit = _units.FirstOrDefault(u => u.UnitId == cat?.UnitId);
                    return new PurchaseDetailLineVm
                    {
                        ProductId = l.ProductId,
                        ProductName = p?.ProductName ?? l.ProductId,
                        CategoryName = cat?.CategoryName ?? "—",
                        UnitName = unit?.UnitName ?? "—",
                        AllowDecimal = unit?.AllowDecimal ?? false,
                        Quantity = l.Quantity,
                        UnitPrice = l.UnitPrice
                    };
                }).ToList()
            };
        }
    }

    public OperationResult CancelPurchase(string actorEmployeeId, string voucherId, string reason)
    {
        lock (_sync)
        {
            var pm = _purchases.FirstOrDefault(x => x.VoucherId == voucherId);
            if (pm == null) return OperationResult.Fail("Không tìm thấy phiếu mua hàng.");
            if (pm.Status != "Chờ duyệt") return OperationResult.Fail("Chỉ được hủy phiếu mua hàng đang ở trạng thái Chờ duyệt.");
            if (IsPeriodLockedCore(pm.VoucherDate)) return OperationResult.Fail("Kỳ kế toán đã khóa sổ.");
            var trimmed = (reason ?? "").Trim();
            if (trimmed.Length < 3) return OperationResult.Fail("Vui lòng nhập lý do hủy phiếu (tối thiểu 3 ký tự).");
            pm.Status = "Đã hủy";
            pm.NoteReason = trimmed;
            return OperationResult.Success($"Đã hủy phiếu mua hàng {pm.VoucherId}.");
        }
    }

    // ==================== SALES ====================
    public SaleIndexViewModel GetSalesIndex(string query, string statusFilter, string fromDate, string toDate, bool canCreate)
    {
        lock (_sync)
        {
            var q = (query ?? "").Trim();
            var normQ = FormatHelper.NormalizePhone(q);
            var list = _sales.Select(MapSaleSummary).Where(pb =>
            {
                if (!string.IsNullOrEmpty(q))
                {
                    var matchText = pb.VoucherId.Contains(q, StringComparison.OrdinalIgnoreCase)
                        || pb.CustomerName.Contains(q, StringComparison.OrdinalIgnoreCase)
                        || pb.CreatorName.Contains(q, StringComparison.OrdinalIgnoreCase)
                        || pb.CustomerPhone.Contains(q, StringComparison.OrdinalIgnoreCase);
                    var matchPhone = !string.IsNullOrEmpty(normQ)
                        && FormatHelper.NormalizePhone(pb.CustomerPhone).Contains(normQ, StringComparison.OrdinalIgnoreCase);
                    if (!matchText && !matchPhone) return false;
                }
                if (!string.IsNullOrEmpty(statusFilter) && pb.Status != statusFilter) return false;
                if (!string.IsNullOrEmpty(fromDate) && string.CompareOrdinal(pb.VoucherDate, fromDate) < 0) return false;
                if (!string.IsNullOrEmpty(toDate) && string.CompareOrdinal(pb.VoucherDate, toDate) > 0) return false;
                return true;
            }).OrderByDescending(x => x.VoucherDate).ThenByDescending(x => x.VoucherId).ToList();

            return new SaleIndexViewModel
            {
                Query = q,
                StatusFilter = statusFilter ?? "",
                FromDate = fromDate ?? "",
                ToDate = toDate ?? "",
                CanCreate = canCreate,
                Sales = list
            };
        }
    }

    public SaleUpsertViewModel GetSaleUpsertModel(string? voucherId)
    {
        lock (_sync)
        {
            var products = _products.Where(p => p.Status == "Đang kinh doanh").Select(MapProduct).OrderBy(p => p.ProductId).ToList();
            var customers = BuildCustomerSummariesCore();
            SaleRecord? editing = !string.IsNullOrWhiteSpace(voucherId) ? _sales.FirstOrDefault(x => x.VoucherId == voucherId) : null;

            var stockMap = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in products)
            {
                stockMap[p.ProductId] = ComputeStockAsOfCore(p.ProductId, null, excludeSaleId: editing?.VoucherId);
            }

            if (editing != null)
            {
                return new SaleUpsertViewModel
                {
                    IsEdit = true,
                    VoucherId = editing.VoucherId,
                    VoucherDate = editing.VoucherDate,
                    CustomerName = editing.CustomerName,
                    CustomerPhone = editing.CustomerPhone,
                    PaymentMethod = editing.PaymentMethod,
                    AmountReceived = editing.AmountReceived,
                    LowStockThreshold = _settings.LowStockThreshold,
                    Items = editing.Lines.Select(l => new SaleLineInputVm { ProductId = l.ProductId, Quantity = l.Quantity }).ToList(),
                    Products = products,
                    AvailableStockMap = stockMap,
                    Customers = customers
                };
            }

            return new SaleUpsertViewModel
            {
                IsEdit = false,
                VoucherId = NextVoucherId("PB", _sales.Select(x => x.VoucherId)),
                VoucherDate = FormatHelper.TodayIso(),
                PaymentMethod = "Tiền mặt",
                LowStockThreshold = _settings.LowStockThreshold,
                Items = new() { new SaleLineInputVm { ProductId = "", Quantity = 1m } },
                Products = products,
                AvailableStockMap = stockMap,
                Customers = customers
            };
        }
    }

    public OperationResult SaveSale(string actorEmployeeId, SaleUpsertViewModel vm)
    {
        lock (_sync)
        {
            if (!FormatHelper.TryParseIsoDate(vm.VoucherDate, out _))
                return OperationResult.Fail("Ngày lập phiếu bán hàng không hợp lệ.");
            if (IsPeriodLockedCore(vm.VoucherDate))
                return OperationResult.Fail($"Kỳ kế toán của ngày {FormatHelper.DateVn(vm.VoucherDate)} đã khóa sổ.");
            var custName = (vm.CustomerName ?? "").Trim();
            if (string.IsNullOrEmpty(custName)) return OperationResult.Fail("Tên khách hàng là bắt buộc.");
            var phoneCheck = FormatHelper.ValidatePhone(vm.CustomerPhone, true);
            if (!phoneCheck.IsValid) return OperationResult.Fail(phoneCheck.Error);

            SaleRecord? existing = null;
            if (vm.IsEdit)
            {
                existing = _sales.FirstOrDefault(x => x.VoucherId == vm.VoucherId);
                if (existing == null) return OperationResult.Fail("Không tìm thấy phiếu bán hàng cần sửa.");
                if (existing.Status != "Chờ duyệt") return OperationResult.Fail("Chỉ được sửa phiếu bán hàng đang ở trạng thái Chờ duyệt.");
                if (IsPeriodLockedCore(existing.VoucherDate)) return OperationResult.Fail("Kỳ kế toán của phiếu gốc đã khóa sổ.");
            }

            var validLines = new List<SaleLineRecord>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            decimal total = 0m;

            foreach (var item in (vm.Items ?? new()).Where(i => !string.IsNullOrWhiteSpace(i.ProductId)))
            {
                var p = _products.FirstOrDefault(x => x.ProductId == item.ProductId);
                if (p == null || p.Status != "Đang kinh doanh")
                    return OperationResult.Fail($"Sản phẩm {item.ProductId} không hợp lệ hoặc đã ngừng kinh doanh.");
                if (!seen.Add(p.ProductId))
                    return OperationResult.Fail($"Sản phẩm {p.ProductId} bị trùng dòng. Vui lòng gộp số lượng.");
                var cat = _categories.FirstOrDefault(c => c.CategoryId == p.CategoryId);
                var unit = _units.FirstOrDefault(u => u.UnitId == cat?.UnitId);
                if (!ValidateUnitQuantity(item.Quantity, unit?.AllowDecimal ?? false, unit?.UnitName ?? "", false, out var qtyErr))
                    return OperationResult.Fail($"Sản phẩm {p.ProductId}: {qtyErr}");

                var avail = ComputeStockAsOfCore(p.ProductId, null, excludeSaleId: existing?.VoucherId);
                if (item.Quantity > avail + 0.0001m)
                    return OperationResult.Fail($"Sản phẩm {p.ProductId} – {p.ProductName}: Không đủ tồn kho (chỉ còn {FormatHelper.Qty(avail)} {unit?.UnitName}).");

                var salePrice = CalcSalePrice(p.ProductId);
                total += Math.Round(item.Quantity * salePrice, 0, MidpointRounding.AwayFromZero);
                validLines.Add(new SaleLineRecord { ProductId = p.ProductId, Quantity = item.Quantity, UnitPrice = salePrice });
            }

            if (validLines.Count == 0)
                return OperationResult.Fail("Phiếu bán hàng phải có ít nhất 1 sản phẩm.");

            var pttt = vm.PaymentMethod == "Chuyển khoản" ? "Chuyển khoản" : "Tiền mặt";
            var received = pttt == "Chuyển khoản" ? total : vm.AmountReceived;
            if (received < total)
                return OperationResult.Fail($"Số tiền khách đưa ({FormatHelper.Vnd(received)}) nhỏ hơn tổng thanh toán ({FormatHelper.Vnd(total)}).");

            if (existing != null)
            {
                existing.VoucherDate = vm.VoucherDate;
                existing.CustomerName = custName;
                existing.CustomerPhone = phoneCheck.Normalized;
                existing.PaymentMethod = pttt;
                existing.AmountReceived = received;
                existing.Lines = validLines;
                return OperationResult.Success($"Đã cập nhật phiếu bán hàng {existing.VoucherId}.", existing.VoucherId);
            }
            else
            {
                var id = NextVoucherId("PB", _sales.Select(x => x.VoucherId));
                _sales.Add(new SaleRecord
                {
                    VoucherId = id,
                    VoucherDate = vm.VoucherDate,
                    CustomerName = custName,
                    CustomerPhone = phoneCheck.Normalized,
                    PaymentMethod = pttt,
                    AmountReceived = received,
                    CreatorId = actorEmployeeId,
                    Status = "Chờ duyệt",
                    Lines = validLines
                });
                return OperationResult.Success($"Đã lập phiếu bán hàng {id} và chuyển Quản lý duyệt.", id);
            }
        }
    }

    public SaleDetailViewModel? GetSaleDetail(string voucherId, string actorEmployeeId)
    {
        lock (_sync)
        {
            var pb = _sales.FirstOrDefault(x => x.VoucherId == voucherId);
            if (pb == null) return null;
            var locked = IsPeriodLockedCore(pb.VoucherDate);
            var canCreate = UserHasPermission(actorEmployeeId, PreviewAuthConstants.PermCreateSale);
            var canApprove = UserHasPermission(actorEmployeeId, PreviewAuthConstants.PermApproveVouchers);

            return new SaleDetailViewModel
            {
                Voucher = MapSaleSummary(pb),
                Store = GetSettings(),
                IsPeriodLocked = locked,
                CanEdit = !locked && pb.Status == "Chờ duyệt" && canCreate,
                CanCancel = !locked && pb.Status == "Chờ duyệt" && canCreate,
                CanApprove = !locked && pb.Status == "Chờ duyệt" && canApprove && pb.CreatorId != actorEmployeeId,
                Lines = pb.Lines.Select(l =>
                {
                    var p = _products.FirstOrDefault(x => x.ProductId == l.ProductId);
                    var cat = _categories.FirstOrDefault(c => c.CategoryId == p?.CategoryId);
                    var unit = _units.FirstOrDefault(u => u.UnitId == cat?.UnitId);
                    return new SaleDetailLineVm
                    {
                        ProductId = l.ProductId,
                        ProductName = p?.ProductName ?? l.ProductId,
                        CategoryName = cat?.CategoryName ?? "—",
                        UnitName = unit?.UnitName ?? "—",
                        Quantity = l.Quantity,
                        UnitPrice = l.UnitPrice
                    };
                }).ToList()
            };
        }
    }

    public OperationResult CancelSale(string actorEmployeeId, string voucherId, string reason)
    {
        lock (_sync)
        {
            var pb = _sales.FirstOrDefault(x => x.VoucherId == voucherId);
            if (pb == null) return OperationResult.Fail("Không tìm thấy phiếu bán hàng.");
            if (pb.Status != "Chờ duyệt") return OperationResult.Fail("Chỉ được hủy phiếu bán hàng đang ở trạng thái Chờ duyệt.");
            if (IsPeriodLockedCore(pb.VoucherDate)) return OperationResult.Fail("Kỳ kế toán đã khóa sổ.");
            var trimmed = (reason ?? "").Trim();
            if (trimmed.Length < 3) return OperationResult.Fail("Vui lòng nhập lý do hủy phiếu (tối thiểu 3 ký tự).");
            pb.Status = "Đã hủy";
            pb.NoteReason = trimmed;
            return OperationResult.Success($"Đã hủy phiếu bán hàng {pb.VoucherId} và hoàn trả tồn kho giữ chỗ.");
        }
    }

    // ==================== SERVICES ====================
    public ServiceIndexViewModel GetServicesIndex(string query, string approvalFilter, string progressFilter, string fromDate, string toDate, bool canCreate)
    {
        lock (_sync)
        {
            var q = (query ?? "").Trim();
            var normQ = FormatHelper.NormalizePhone(q);
            var list = _services.Select(MapServiceSummary).Where(dv =>
            {
                if (!string.IsNullOrEmpty(q))
                {
                    var matchText = dv.VoucherId.Contains(q, StringComparison.OrdinalIgnoreCase)
                        || dv.CustomerName.Contains(q, StringComparison.OrdinalIgnoreCase)
                        || dv.CustomerPhone.Contains(q, StringComparison.OrdinalIgnoreCase);
                    var matchPhone = !string.IsNullOrEmpty(normQ)
                        && FormatHelper.NormalizePhone(dv.CustomerPhone).Contains(normQ, StringComparison.OrdinalIgnoreCase);
                    if (!matchText && !matchPhone) return false;
                }
                if (!string.IsNullOrEmpty(approvalFilter) && dv.ApprovalStatus != approvalFilter) return false;
                if (!string.IsNullOrEmpty(progressFilter) && dv.ProgressStatus != progressFilter) return false;
                if (!string.IsNullOrEmpty(fromDate) && string.CompareOrdinal(dv.VoucherDate, fromDate) < 0) return false;
                if (!string.IsNullOrEmpty(toDate) && string.CompareOrdinal(dv.VoucherDate, toDate) > 0) return false;
                return true;
            }).OrderByDescending(x => x.VoucherDate).ThenByDescending(x => x.VoucherId).ToList();

            return new ServiceIndexViewModel
            {
                Query = q,
                ApprovalFilter = approvalFilter ?? "",
                ProgressFilter = progressFilter ?? "",
                FromDate = fromDate ?? "",
                ToDate = toDate ?? "",
                CanCreate = canCreate,
                Services = list
            };
        }
    }

    public ServiceUpsertViewModel GetServiceUpsertModel(string? voucherId)
    {
        lock (_sync)
        {
            var types = _serviceTypes.Where(t => t.Status == "Đang hoạt động").Select(MapServiceType).ToList();
            var customers = BuildCustomerSummariesCore();
            var defaultDelivery = DateOnly.FromDateTime(DateTime.Today.AddDays(3)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            if (!string.IsNullOrWhiteSpace(voucherId))
            {
                var dv = _services.FirstOrDefault(x => x.VoucherId == voucherId);
                if (dv != null)
                {
                    return new ServiceUpsertViewModel
                    {
                        IsEdit = true,
                        VoucherId = dv.VoucherId,
                        VoucherDate = dv.VoucherDate,
                        CustomerName = dv.CustomerName,
                        CustomerPhone = dv.CustomerPhone,
                        MinPrepayPercent = _settings.ServiceMinPrepayPercent,
                        Items = dv.Lines.Select(l => new ServiceLineInputVm
                        {
                            ServiceTypeId = l.ServiceTypeId,
                            ExtraCost = l.ExtraCost,
                            Quantity = l.Quantity,
                            PrepaidAmount = l.PrepaidAmount,
                            DeliveryDate = l.DeliveryDate
                        }).ToList(),
                        ServiceTypes = types,
                        Customers = customers
                    };
                }
            }

            return new ServiceUpsertViewModel
            {
                IsEdit = false,
                VoucherId = NextVoucherId("PDV", _services.Select(x => x.VoucherId)),
                VoucherDate = FormatHelper.TodayIso(),
                MinPrepayPercent = _settings.ServiceMinPrepayPercent,
                Items = new() { new ServiceLineInputVm { ServiceTypeId = "", ExtraCost = 0m, Quantity = 1, PrepaidAmount = 0m, DeliveryDate = defaultDelivery } },
                ServiceTypes = types,
                Customers = customers
            };
        }
    }

    public OperationResult SaveService(string actorEmployeeId, ServiceUpsertViewModel vm)
    {
        lock (_sync)
        {
            if (!FormatHelper.TryParseIsoDate(vm.VoucherDate, out var voucherDt))
                return OperationResult.Fail("Ngày lập phiếu dịch vụ không hợp lệ.");
            if (IsPeriodLockedCore(vm.VoucherDate))
                return OperationResult.Fail($"Kỳ kế toán của ngày {FormatHelper.DateVn(vm.VoucherDate)} đã khóa sổ.");
            var custName = (vm.CustomerName ?? "").Trim();
            if (string.IsNullOrEmpty(custName)) return OperationResult.Fail("Tên khách hàng là bắt buộc.");
            var phoneCheck = FormatHelper.ValidatePhone(vm.CustomerPhone, true);
            if (!phoneCheck.IsValid) return OperationResult.Fail(phoneCheck.Error);

            var validLines = new List<ServiceLineRecord>();
            var minPct = _settings.ServiceMinPrepayPercent;

            foreach (var item in (vm.Items ?? new()).Where(i => !string.IsNullOrWhiteSpace(i.ServiceTypeId)))
            {
                var st = _serviceTypes.FirstOrDefault(x => x.ServiceTypeId == item.ServiceTypeId && x.Status == "Đang hoạt động");
                if (st == null) return OperationResult.Fail($"Loại dịch vụ {item.ServiceTypeId} không tồn tại hoặc đã ngừng.");
                if (item.ExtraCost < 0m) return OperationResult.Fail($"Dịch vụ “{st.ServiceTypeName}”: Chi phí riêng không được âm.");
                if (item.Quantity <= 0) return OperationResult.Fail($"Dịch vụ “{st.ServiceTypeName}”: Số lượng phải là số nguyên lớn hơn 0.");
                if (!FormatHelper.TryParseIsoDate(item.DeliveryDate, out var deliveryDt) || deliveryDt < voucherDt)
                    return OperationResult.Fail($"Dịch vụ “{st.ServiceTypeName}”: Ngày giao phải từ ngày lập phiếu trở đi.");

                var lineTotal = (st.UnitPrice + item.ExtraCost) * item.Quantity;
                var minPrepay = Math.Round(lineTotal * minPct / 100m, 0, MidpointRounding.AwayFromZero);
                if (item.PrepaidAmount < minPrepay)
                    return OperationResult.Fail($"Dịch vụ “{st.ServiceTypeName}”: Trả trước tối thiểu {FormatHelper.Pct(minPct)} ({FormatHelper.Vnd(minPrepay)}).");
                if (item.PrepaidAmount > lineTotal)
                    return OperationResult.Fail($"Dịch vụ “{st.ServiceTypeName}”: Số tiền trả trước không được vượt quá thành tiền ({FormatHelper.Vnd(lineTotal)}).");

                validLines.Add(new ServiceLineRecord
                {
                    LineId = ++_nextServiceLineId,
                    ServiceTypeId = st.ServiceTypeId,
                    BaseUnitPrice = st.UnitPrice,
                    ExtraCost = item.ExtraCost,
                    Quantity = item.Quantity,
                    PrepaidAmount = item.PrepaidAmount,
                    DeliveryDate = item.DeliveryDate,
                    LineStatus = "Chưa giao"
                });
            }

            if (validLines.Count == 0)
                return OperationResult.Fail("Phiếu dịch vụ phải có ít nhất 1 hạng mục dịch vụ.");

            if (vm.IsEdit)
            {
                var dv = _services.FirstOrDefault(x => x.VoucherId == vm.VoucherId);
                if (dv == null) return OperationResult.Fail("Không tìm thấy phiếu dịch vụ.");
                if (dv.ApprovalStatus != "Chờ duyệt") return OperationResult.Fail("Chỉ được sửa phiếu dịch vụ đang ở trạng thái Chờ duyệt.");
                if (IsPeriodLockedCore(dv.VoucherDate)) return OperationResult.Fail("Kỳ kế toán của phiếu gốc đã khóa sổ.");
                dv.VoucherDate = vm.VoucherDate;
                dv.CustomerName = custName;
                dv.CustomerPhone = phoneCheck.Normalized;
                dv.Lines = validLines;
                return OperationResult.Success($"Đã cập nhật phiếu dịch vụ {dv.VoucherId}.", dv.VoucherId);
            }
            else
            {
                var id = NextVoucherId("PDV", _services.Select(x => x.VoucherId));
                _services.Add(new ServiceRecord
                {
                    VoucherId = id,
                    VoucherDate = vm.VoucherDate,
                    CustomerName = custName,
                    CustomerPhone = phoneCheck.Normalized,
                    CreatorId = actorEmployeeId,
                    ApprovalStatus = "Chờ duyệt",
                    Lines = validLines
                });
                return OperationResult.Success($"Đã lập phiếu dịch vụ {id} và chuyển Quản lý duyệt.", id);
            }
        }
    }

    public ServiceDetailViewModel? GetServiceDetail(string voucherId, string actorEmployeeId)
    {
        lock (_sync)
        {
            var dv = _services.FirstOrDefault(x => x.VoucherId == voucherId);
            if (dv == null) return null;
            var locked = IsPeriodLockedCore(dv.VoucherDate);
            var canCreate = UserHasPermission(actorEmployeeId, PreviewAuthConstants.PermCreateService);
            var canApprove = UserHasPermission(actorEmployeeId, PreviewAuthConstants.PermApproveVouchers);

            return new ServiceDetailViewModel
            {
                Voucher = MapServiceSummary(dv),
                Store = GetSettings(),
                IsPeriodLocked = locked,
                CanEdit = !locked && dv.ApprovalStatus == "Chờ duyệt" && canCreate,
                CanCancel = !locked && dv.ApprovalStatus == "Chờ duyệt" && canCreate,
                CanApprove = !locked && dv.ApprovalStatus == "Chờ duyệt" && canApprove && dv.CreatorId != actorEmployeeId,
                CanProcessService = !locked && dv.ApprovalStatus == "Đã duyệt" && canCreate,
                Lines = dv.Lines.Select(l =>
                {
                    var st = _serviceTypes.FirstOrDefault(x => x.ServiceTypeId == l.ServiceTypeId);
                    return new ServiceDetailLineVm
                    {
                        LineId = l.LineId,
                        ServiceTypeId = l.ServiceTypeId,
                        ServiceTypeName = st?.ServiceTypeName ?? l.ServiceTypeId,
                        BaseUnitPrice = l.BaseUnitPrice,
                        ExtraCost = l.ExtraCost,
                        Quantity = l.Quantity,
                        PrepaidAmount = l.PrepaidAmount,
                        DeliveryDate = l.DeliveryDate,
                        LineStatus = l.LineStatus
                    };
                }).ToList()
            };
        }
    }

    public OperationResult CancelService(string actorEmployeeId, string voucherId, string reason)
    {
        lock (_sync)
        {
            var dv = _services.FirstOrDefault(x => x.VoucherId == voucherId);
            if (dv == null) return OperationResult.Fail("Không tìm thấy phiếu dịch vụ.");
            if (dv.ApprovalStatus != "Chờ duyệt") return OperationResult.Fail("Chỉ được hủy phiếu dịch vụ đang ở trạng thái Chờ duyệt.");
            if (IsPeriodLockedCore(dv.VoucherDate)) return OperationResult.Fail("Kỳ kế toán đã khóa sổ.");
            var trimmed = (reason ?? "").Trim();
            if (trimmed.Length < 3) return OperationResult.Fail("Vui lòng nhập lý do hủy phiếu (tối thiểu 3 ký tự).");
            dv.ApprovalStatus = "Đã hủy";
            dv.NoteReason = trimmed;
            return OperationResult.Success($"Đã hủy phiếu dịch vụ {dv.VoucherId}.");
        }
    }

    public OperationResult CollectServicePayment(string actorEmployeeId, string voucherId, int lineId, decimal additionalAmount)
    {
        lock (_sync)
        {
            var dv = _services.FirstOrDefault(x => x.VoucherId == voucherId);
            if (dv == null) return OperationResult.Fail("Không tìm thấy phiếu dịch vụ.");
            if (dv.ApprovalStatus != "Đã duyệt") return OperationResult.Fail("Phiếu dịch vụ cần được Quản lý duyệt trước khi thu tiền bổ sung.");
            var line = dv.Lines.FirstOrDefault(l => l.LineId == lineId);
            if (line == null) return OperationResult.Fail("Không tìm thấy dòng dịch vụ.");
            var lineTotal = (line.BaseUnitPrice + line.ExtraCost) * line.Quantity;
            var remaining = lineTotal - line.PrepaidAmount;
            if (additionalAmount <= 0m) return OperationResult.Fail("Số tiền thu bổ sung phải lớn hơn 0.");
            if (additionalAmount > remaining) return OperationResult.Fail($"Số tiền thu không được vượt quá phần còn lại ({FormatHelper.Vnd(remaining)}).");
            line.PrepaidAmount += additionalAmount;
            return OperationResult.Success($"Đã thu thêm {FormatHelper.Vnd(additionalAmount)} cho phiếu {dv.VoucherId}.");
        }
    }

    public OperationResult DeliverServiceLine(string actorEmployeeId, string voucherId, int lineId)
    {
        lock (_sync)
        {
            var dv = _services.FirstOrDefault(x => x.VoucherId == voucherId);
            if (dv == null) return OperationResult.Fail("Không tìm thấy phiếu dịch vụ.");
            if (dv.ApprovalStatus != "Đã duyệt") return OperationResult.Fail("Chỉ được bàn giao hạng mục của phiếu dịch vụ Đã duyệt.");
            var line = dv.Lines.FirstOrDefault(l => l.LineId == lineId);
            if (line == null) return OperationResult.Fail("Không tìm thấy dòng dịch vụ.");
            var lineTotal = (line.BaseUnitPrice + line.ExtraCost) * line.Quantity;
            if (line.PrepaidAmount < lineTotal)
                return OperationResult.Fail($"Khách hàng còn thiếu {FormatHelper.Vnd(lineTotal - line.PrepaidAmount)}. Vui lòng thu đủ trước khi xác nhận Đã giao.");
            line.LineStatus = "Đã giao";
            return OperationResult.Success($"Đã xác nhận bàn giao hoàn tất hạng mục thuộc phiếu {dv.VoucherId}.");
        }
    }

    public ServiceStatusBoardViewModel GetServiceStatusBoard(string query, string lineStatusFilter, bool canProcessService)
    {
        lock (_sync)
        {
            var q = (query ?? "").Trim();
            var normQ = FormatHelper.NormalizePhone(q);
            var rows = new List<ServiceStatusBoardItemVm>();

            foreach (var dv in _services.Where(s => s.ApprovalStatus != "Đã hủy" && s.ApprovalStatus != "Từ chối"))
            {
                var progress = ComputeServiceProgress(dv);
                foreach (var l in dv.Lines)
                {
                    var st = _serviceTypes.FirstOrDefault(x => x.ServiceTypeId == l.ServiceTypeId);
                    var total = (l.BaseUnitPrice + l.ExtraCost) * l.Quantity;
                    var rem = Math.Max(0m, total - l.PrepaidAmount);
                    var row = new ServiceStatusBoardItemVm
                    {
                        VoucherId = dv.VoucherId,
                        VoucherDate = dv.VoucherDate,
                        CustomerName = dv.CustomerName,
                        CustomerPhone = dv.CustomerPhone,
                        ApprovalStatus = dv.ApprovalStatus,
                        ProgressStatus = progress,
                        LineId = l.LineId,
                        ServiceTypeName = st?.ServiceTypeName ?? l.ServiceTypeId,
                        Quantity = l.Quantity,
                        LineTotal = total,
                        PrepaidAmount = l.PrepaidAmount,
                        RemainingAmount = rem,
                        DeliveryDate = l.DeliveryDate,
                        LineStatus = l.LineStatus,
                        CanDeliver = canProcessService && dv.ApprovalStatus == "Đã duyệt" && l.LineStatus != "Đã giao"
                    };

                    if (!string.IsNullOrEmpty(q))
                    {
                        var match = row.VoucherId.Contains(q, StringComparison.OrdinalIgnoreCase)
                            || row.CustomerName.Contains(q, StringComparison.OrdinalIgnoreCase)
                            || row.ServiceTypeName.Contains(q, StringComparison.OrdinalIgnoreCase)
                            || (!string.IsNullOrEmpty(normQ) && FormatHelper.NormalizePhone(row.CustomerPhone).Contains(normQ, StringComparison.OrdinalIgnoreCase));
                        if (!match) continue;
                    }
                    if (!string.IsNullOrEmpty(lineStatusFilter) && row.LineStatus != lineStatusFilter) continue;
                    rows.Add(row);
                }
            }

            return new ServiceStatusBoardViewModel
            {
                Query = q,
                LineStatusFilter = lineStatusFilter ?? "",
                CanProcessService = canProcessService,
                Rows = rows.OrderBy(r => r.LineStatus == "Đã giao").ThenBy(r => r.DeliveryDate).ToList()
            };
        }
    }

    // ==================== STOCKTAKES ====================
    public StocktakeIndexViewModel GetStocktakesIndex(string query, string statusFilter, bool canCreate)
    {
        lock (_sync)
        {
            var q = (query ?? "").Trim();
            var list = _stocktakes.Select(MapStocktakeSummary).Where(kk =>
            {
                if (!string.IsNullOrEmpty(q)
                    && !kk.VoucherId.Contains(q, StringComparison.OrdinalIgnoreCase)
                    && !kk.CreatorName.Contains(q, StringComparison.OrdinalIgnoreCase)
                    && !kk.Note.Contains(q, StringComparison.OrdinalIgnoreCase))
                    return false;
                if (!string.IsNullOrEmpty(statusFilter) && kk.Status != statusFilter) return false;
                return true;
            }).OrderByDescending(x => x.StocktakeDate).ThenByDescending(x => x.VoucherId).ToList();

            return new StocktakeIndexViewModel
            {
                Query = q,
                StatusFilter = statusFilter ?? "",
                CanCreate = canCreate,
                Stocktakes = list
            };
        }
    }

    public StocktakeCreateViewModel GetStocktakeCreateModel(string? isoDate)
    {
        lock (_sync)
        {
            var date = FormatHelper.TryParseIsoDate(isoDate, out _) ? isoDate!.Trim() : FormatHelper.TodayIso();
            var lines = _products.OrderBy(p => p.ProductId).Select(p =>
            {
                var cat = _categories.FirstOrDefault(c => c.CategoryId == p.CategoryId);
                var unit = _units.FirstOrDefault(u => u.UnitId == cat?.UnitId);
                var sys = ComputeStockAsOfCore(p.ProductId, date);
                return new StocktakeDetailLineVm
                {
                    ProductId = p.ProductId,
                    ProductName = p.ProductName,
                    CategoryName = cat?.CategoryName ?? "—",
                    UnitName = unit?.UnitName ?? "—",
                    AllowDecimal = unit?.AllowDecimal ?? false,
                    SystemQuantity = sys,
                    ActualQuantity = sys,
                    Reason = ""
                };
            }).ToList();

            return new StocktakeCreateViewModel
            {
                StocktakeDate = date,
                IsPeriodLocked = IsPeriodLockedCore(date),
                Lines = lines
            };
        }
    }

    public (bool Ok, bool Locked, string NormalizedDate, string? Error, List<StockAsOfItemDto> Items) GetStockAsOfDate(string isoDate)
    {
        lock (_sync)
        {
            if (!FormatHelper.TryParseIsoDate(isoDate, out var d))
                return (false, false, "", "Ngày kiểm kê không hợp lệ.", new());
            var norm = d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var locked = IsPeriodLockedCore(norm);
            var items = _products.OrderBy(p => p.ProductId).Select(p =>
            {
                var val = ComputeStockAsOfCore(p.ProductId, norm);
                return new StockAsOfItemDto
                {
                    ProductId = p.ProductId,
                    StockAsOfDate = val,
                    StockText = FormatHelper.Qty(val)
                };
            }).ToList();
            return (true, locked, norm, null, items);
        }
    }

    public OperationResult CreateStocktake(string actorEmployeeId, string stocktakeDate, string note, List<StocktakeLineInputVm> lines)
    {
        lock (_sync)
        {
            if (!FormatHelper.TryParseIsoDate(stocktakeDate, out _))
                return OperationResult.Fail("Ngày kiểm kê không hợp lệ.");
            if (IsPeriodLockedCore(stocktakeDate))
                return OperationResult.Fail($"Kỳ kế toán của ngày {FormatHelper.DateVn(stocktakeDate)} đã khóa sổ, không thể lưu phiếu kiểm kê.");

            var records = new List<StocktakeLineRecord>();
            foreach (var item in lines ?? new())
            {
                var p = _products.FirstOrDefault(x => x.ProductId == item.ProductId);
                if (p == null) continue;
                var cat = _categories.FirstOrDefault(c => c.CategoryId == p.CategoryId);
                var unit = _units.FirstOrDefault(u => u.UnitId == cat?.UnitId);
                if (!ValidateUnitQuantity(item.ActualQuantity, unit?.AllowDecimal ?? false, unit?.UnitName ?? "", true, out var qtyErr))
                    return OperationResult.Fail($"Sản phẩm {p.ProductId}: {qtyErr}");

                var sys = ComputeStockAsOfCore(p.ProductId, stocktakeDate);
                var diff = Math.Round(item.ActualQuantity - sys, 3, MidpointRounding.AwayFromZero);
                var reason = (item.Reason ?? "").Trim();
                if (Math.Abs(diff) > 0.0001m && string.IsNullOrEmpty(reason))
                    return OperationResult.Fail($"Sản phẩm {p.ProductId} – {p.ProductName} có chênh lệch {FormatHelper.Qty(diff)}: bắt buộc nhập lý do.");

                records.Add(new StocktakeLineRecord
                {
                    ProductId = p.ProductId,
                    SystemQuantity = sys,
                    ActualQuantity = item.ActualQuantity,
                    Reason = reason
                });
            }

            if (records.Count == 0)
                return OperationResult.Fail("Phiếu kiểm kê không có dòng sản phẩm nào.");

            var id = NextVoucherId("KK", _stocktakes.Select(x => x.VoucherId));
            _stocktakes.Add(new StocktakeRecord
            {
                VoucherId = id,
                StocktakeDate = stocktakeDate,
                CreatorId = actorEmployeeId,
                Note = (note ?? "").Trim(),
                Status = "Chờ duyệt",
                Lines = records
            });
            return OperationResult.Success($"Đã lập phiếu kiểm kê {id} theo tồn kho ngày {FormatHelper.DateVn(stocktakeDate)} và gửi Quản lý duyệt.", id);
        }
    }

    public StocktakeDetailViewModel? GetStocktakeDetail(string voucherId, string actorEmployeeId)
    {
        lock (_sync)
        {
            var kk = _stocktakes.FirstOrDefault(x => x.VoucherId == voucherId);
            if (kk == null) return null;
            var locked = IsPeriodLockedCore(kk.StocktakeDate);
            var canApprove = UserHasPermission(actorEmployeeId, PreviewAuthConstants.PermApproveVouchers);

            return new StocktakeDetailViewModel
            {
                Voucher = MapStocktakeSummary(kk),
                Store = GetSettings(),
                IsPeriodLocked = locked,
                CanApprove = !locked && kk.Status == "Chờ duyệt" && canApprove && kk.CreatorId != actorEmployeeId,
                Lines = kk.Lines.Select(l =>
                {
                    var p = _products.FirstOrDefault(x => x.ProductId == l.ProductId);
                    var cat = _categories.FirstOrDefault(c => c.CategoryId == p?.CategoryId);
                    var unit = _units.FirstOrDefault(u => u.UnitId == cat?.UnitId);
                    return new StocktakeDetailLineVm
                    {
                        ProductId = l.ProductId,
                        ProductName = p?.ProductName ?? l.ProductId,
                        CategoryName = cat?.CategoryName ?? "—",
                        UnitName = unit?.UnitName ?? "—",
                        AllowDecimal = unit?.AllowDecimal ?? false,
                        SystemQuantity = l.SystemQuantity,
                        ActualQuantity = l.ActualQuantity,
                        Reason = l.Reason
                    };
                }).ToList()
            };
        }
    }

    // ==================== LOOKUPS & REPORTS ====================
    public InventoryLookupViewModel GetInventoryLookup(string query, string categoryFilter, string stockFilter)
    {
        lock (_sync)
        {
            var q = (query ?? "").Trim();
            var filter = string.IsNullOrWhiteSpace(stockFilter) ? "all" : stockFilter.Trim().ToLowerInvariant();
            var today = DateOnly.FromDateTime(DateTime.Today);
            var monthStart = new DateOnly(today.Year, today.Month, 1).AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var monthPrefix = $"{today.Year:D4}-{today.Month:D2}";

            var rows = new List<InventoryLookupRowVm>();
            foreach (var p in _products.OrderBy(x => x.ProductId))
            {
                var vm = MapProduct(p);
                if (!string.IsNullOrEmpty(q)
                    && !vm.ProductId.Contains(q, StringComparison.OrdinalIgnoreCase)
                    && !vm.ProductName.Contains(q, StringComparison.OrdinalIgnoreCase)
                    && !vm.CategoryName.Contains(q, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!string.IsNullOrEmpty(categoryFilter) && vm.CategoryId != categoryFilter) continue;
                if (filter == "low" && (vm.StockQuantity <= 0m || vm.StockQuantity > _settings.LowStockThreshold)) continue;
                if (filter == "out" && vm.StockQuantity > 0m) continue;

                var opening = ComputeStockAsOfCore(p.ProductId, monthStart);
                var purchased = _purchases
                    .Where(pm => pm.Status == "Đã duyệt" && pm.VoucherDate.StartsWith(monthPrefix, StringComparison.Ordinal))
                    .SelectMany(pm => pm.Lines).Where(l => l.ProductId == p.ProductId).Sum(l => l.Quantity);
                var sold = _sales
                    .Where(pb => pb.Status == "Đã duyệt" && pb.VoucherDate.StartsWith(monthPrefix, StringComparison.Ordinal))
                    .SelectMany(pb => pb.Lines).Where(l => l.ProductId == p.ProductId).Sum(l => l.Quantity);

                rows.Add(new InventoryLookupRowVm
                {
                    Product = vm,
                    OpeningStock = opening,
                    PurchasedInMonth = purchased,
                    SoldInMonth = sold,
                    ClosingStock = vm.StockQuantity
                });
            }

            return new InventoryLookupViewModel
            {
                Query = q,
                CategoryFilter = categoryFilter ?? "",
                StockFilter = filter,
                LowStockThreshold = _settings.LowStockThreshold,
                TotalMatching = rows.Count,
                TotalInventoryValue = rows.Sum(r => Math.Round(r.ClosingStock * r.Product.SalePrice, 0, MidpointRounding.AwayFromZero)),
                Items = rows,
                Categories = _categories.Select(MapCategory).ToList()
            };
        }
    }

    private List<CustomerSummaryVm> BuildCustomerSummariesCore()
    {
        var map = new Dictionary<string, CustomerSummaryVm>(StringComparer.OrdinalIgnoreCase);

        void Touch(string rawPhone, string name, string date)
        {
            var norm = FormatHelper.NormalizePhone(rawPhone);
            if (string.IsNullOrEmpty(norm)) norm = name.Trim().ToLowerInvariant();
            if (!map.TryGetValue(norm, out var c))
            {
                c = new CustomerSummaryVm
                {
                    NormalizedPhone = norm,
                    DisplayPhone = string.IsNullOrWhiteSpace(rawPhone) ? "—" : rawPhone,
                    CustomerName = name,
                    LastActivityDate = date
                };
                map[norm] = c;
            }
            if (string.CompareOrdinal(date, c.LastActivityDate) >= 0)
            {
                c.LastActivityDate = date;
                if (!string.IsNullOrWhiteSpace(name)) c.CustomerName = name;
            }
        }

        foreach (var pb in _sales)
        {
            var s = MapSaleSummary(pb);
            var norm = FormatHelper.NormalizePhone(s.CustomerPhone);
            Touch(s.CustomerPhone, s.CustomerName, s.VoucherDate);
            var c = map[norm];
            c.SaleCount++;
            if (s.Status == "Đã duyệt") c.ApprovedSaleTotal += s.TotalAmount;
            else if (s.Status == "Chờ duyệt") c.PendingTotal += s.TotalAmount;
        }

        foreach (var dv in _services)
        {
            var s = MapServiceSummary(dv);
            var norm = FormatHelper.NormalizePhone(s.CustomerPhone);
            Touch(s.CustomerPhone, s.CustomerName, s.VoucherDate);
            var c = map[norm];
            c.ServiceCount++;
            if (s.ApprovalStatus == "Đã duyệt") c.ApprovedServiceTotal += s.TotalAmount;
            else if (s.ApprovalStatus == "Chờ duyệt") c.PendingTotal += s.TotalAmount;
        }

        return map.Values.OrderByDescending(c => c.LastActivityDate).ToList();
    }

    public CustomersIndexViewModel GetCustomersIndex(string query)
    {
        lock (_sync)
        {
            var q = (query ?? "").Trim();
            var normQ = FormatHelper.NormalizePhone(q);
            var list = BuildCustomerSummariesCore().Where(c =>
            {
                if (string.IsNullOrEmpty(q)) return true;
                return c.CustomerName.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || c.DisplayPhone.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || (!string.IsNullOrEmpty(normQ) && c.NormalizedPhone.Contains(normQ, StringComparison.OrdinalIgnoreCase));
            }).ToList();

            return new CustomersIndexViewModel { Query = q, Customers = list };
        }
    }

    public CustomerHistoryViewModel? GetCustomerHistory(string normalizedPhone)
    {
        lock (_sync)
        {
            var norm = FormatHelper.NormalizePhone(normalizedPhone);
            var cust = BuildCustomerSummariesCore().FirstOrDefault(c => c.NormalizedPhone == norm);
            if (cust == null) return null;

            var sales = _sales
                .Where(s => FormatHelper.NormalizePhone(s.CustomerPhone) == norm)
                .Select(MapSaleSummary)
                .OrderByDescending(s => s.VoucherDate).ThenByDescending(s => s.VoucherId)
                .ToList();

            var services = _services
                .Where(s => FormatHelper.NormalizePhone(s.CustomerPhone) == norm)
                .Select(MapServiceSummary)
                .OrderByDescending(s => s.VoucherDate).ThenByDescending(s => s.VoucherId)
                .ToList();

            return new CustomerHistoryViewModel
            {
                Customer = cust,
                Sales = sales,
                Services = services
            };
        }
    }

    public InventoryReportViewModel GetInventoryReport(int month, int year, bool canManagePeriod)
    {
        lock (_sync)
        {
            var safeYear = year is >= 2020 and <= 2035 ? year : DateTime.Today.Year;
            var safeMonth = month is >= 1 and <= 12 ? month : DateTime.Today.Month;
            var key = $"{safeYear:D4}-{safeMonth:D2}";
            var periodPrefix = key;
            var openingDate = new DateOnly(safeYear, safeMonth, 1).AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var closingDate = new DateOnly(safeYear, safeMonth, DateTime.DaysInMonth(safeYear, safeMonth)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            _periods.TryGetValue(key, out var period);

            var rows = new List<InventoryReportRowVm>();
            foreach (var p in _products.OrderBy(x => x.ProductId))
            {
                var cat = _categories.FirstOrDefault(c => c.CategoryId == p.CategoryId);
                var unit = _units.FirstOrDefault(u => u.UnitId == cat?.UnitId);
                var opening = ComputeStockAsOfCore(p.ProductId, openingDate);
                var purchased = _purchases
                    .Where(pm => pm.Status == "Đã duyệt" && pm.VoucherDate.StartsWith(periodPrefix, StringComparison.Ordinal))
                    .SelectMany(pm => pm.Lines).Where(l => l.ProductId == p.ProductId).Sum(l => l.Quantity);
                var sold = _sales
                    .Where(pb => pb.Status == "Đã duyệt" && pb.VoucherDate.StartsWith(periodPrefix, StringComparison.Ordinal))
                    .SelectMany(pb => pb.Lines).Where(l => l.ProductId == p.ProductId).Sum(l => l.Quantity);
                var closing = ComputeStockAsOfCore(p.ProductId, closingDate);

                rows.Add(new InventoryReportRowVm
                {
                    ProductId = p.ProductId,
                    ProductName = p.ProductName,
                    CategoryName = cat?.CategoryName ?? "—",
                    UnitName = unit?.UnitName ?? "—",
                    OpeningStock = opening,
                    PurchasedQuantity = purchased,
                    SoldQuantity = sold,
                    ClosingStock = closing,
                    UnitSalePrice = CalcSalePrice(p.ProductId)
                });
            }

            return new InventoryReportViewModel
            {
                Month = safeMonth,
                Year = safeYear,
                PeriodStatus = period?.Status ?? "Mở",
                ClosedByName = period?.ClosedById != null ? UserName(period.ClosedById) : null,
                ClosedAt = period?.ClosedAt,
                CanManagePeriod = canManagePeriod,
                Store = GetSettings(),
                Rows = rows,
                TotalOpening = rows.Sum(r => r.OpeningStock),
                TotalPurchased = rows.Sum(r => r.PurchasedQuantity),
                TotalSold = rows.Sum(r => r.SoldQuantity),
                TotalClosing = rows.Sum(r => r.ClosingStock),
                TotalClosingValue = rows.Sum(r => r.ClosingValue)
            };
        }
    }

    public OperationResult ChangePeriodStatus(string actorEmployeeId, int month, int year, string targetAction)
    {
        lock (_sync)
        {
            var key = $"{year:D4}-{month:D2}";
            if (!_periods.TryGetValue(key, out var rec))
            {
                rec = new PeriodRecord { Month = month, Year = year, Status = "Mở" };
                _periods[key] = rec;
            }

            var today = FormatHelper.TodayIso();
            switch ((targetAction ?? "").ToLowerInvariant())
            {
                case "close":
                    rec.Status = "Đã chốt";
                    rec.ClosedById = actorEmployeeId;
                    rec.ClosedAt = today;
                    return OperationResult.Success($"Đã chốt kỳ báo cáo tháng {month:D2}/{year}.");
                case "lock":
                    rec.Status = "Đã khóa";
                    rec.ClosedById = actorEmployeeId;
                    rec.ClosedAt = today;
                    return OperationResult.Success($"Đã khóa sổ kỳ kế toán tháng {month:D2}/{year}. Mọi giao dịch phát sinh trong kỳ này sẽ bị chặn.");
                case "reopen":
                    rec.Status = "Mở";
                    rec.ClosedById = actorEmployeeId;
                    rec.ClosedAt = today;
                    return OperationResult.Success($"Đã mở lại kỳ kế toán tháng {month:D2}/{year}.");
                default:
                    return OperationResult.Fail("Thao tác kỳ kế toán không hợp lệ.");
            }
        }
    }

    public RevenueReportViewModel GetRevenueReport(string fromDate, string toDate)
    {
        lock (_sync)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var start = FormatHelper.TryParseIsoDate(fromDate, out _)
                ? fromDate.Trim()
                : new DateOnly(today.Year, today.Month, 1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var end = FormatHelper.TryParseIsoDate(toDate, out _)
                ? toDate.Trim()
                : today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            var salesInRange = _sales
                .Where(s => string.CompareOrdinal(s.VoucherDate, start) >= 0 && string.CompareOrdinal(s.VoucherDate, end) <= 0)
                .Select(MapSaleSummary).ToList();
            var servicesInRange = _services
                .Where(s => string.CompareOrdinal(s.VoucherDate, start) >= 0 && string.CompareOrdinal(s.VoucherDate, end) <= 0)
                .Select(MapServiceSummary).ToList();
            var purchasesInRange = _purchases
                .Where(p => p.Status == "Đã duyệt" && string.CompareOrdinal(p.VoucherDate, start) >= 0 && string.CompareOrdinal(p.VoucherDate, end) <= 0)
                .Select(MapPurchaseSummary).ToList();

            var statuses = new[] { "Đã duyệt", "Chờ duyệt", "Từ chối", "Đã hủy" };
            var breakdown = statuses.Select(st =>
            {
                var ss = salesInRange.Where(x => x.Status == st).ToList();
                var sv = servicesInRange.Where(x => x.ApprovalStatus == st).ToList();
                return new RevenueStatusBreakdownVm
                {
                    Status = st,
                    SaleCount = ss.Count,
                    SaleAmount = ss.Sum(x => x.TotalAmount),
                    ServiceCount = sv.Count,
                    ServiceAmount = sv.Sum(x => x.TotalAmount)
                };
            }).ToList();

            var approvedSaleRev = breakdown[0].SaleAmount;
            var approvedSvcRev = breakdown[0].ServiceAmount;
            var pendingRev = breakdown[1].TotalAmount;
            var rejectedOrCancelled = breakdown[2].TotalAmount + breakdown[3].TotalAmount;

            var topProducts = _sales
                .Where(s => s.Status == "Đã duyệt" && string.CompareOrdinal(s.VoucherDate, start) >= 0 && string.CompareOrdinal(s.VoucherDate, end) <= 0)
                .SelectMany(s => s.Lines)
                .GroupBy(l => l.ProductId)
                .Select(g =>
                {
                    var p = _products.FirstOrDefault(x => x.ProductId == g.Key);
                    var cat = _categories.FirstOrDefault(c => c.CategoryId == p?.CategoryId);
                    var unit = _units.FirstOrDefault(u => u.UnitId == cat?.UnitId);
                    return new TopProductRevenueVm
                    {
                        ProductId = g.Key,
                        ProductName = p?.ProductName ?? g.Key,
                        UnitName = unit?.UnitName ?? "—",
                        QuantitySold = g.Sum(x => x.Quantity),
                        Revenue = g.Sum(x => Math.Round(x.Quantity * x.UnitPrice, 0, MidpointRounding.AwayFromZero))
                    };
                })
                .OrderByDescending(x => x.Revenue)
                .Take(8)
                .ToList();

            var topServices = _services
                .Where(s => s.ApprovalStatus == "Đã duyệt" && string.CompareOrdinal(s.VoucherDate, start) >= 0 && string.CompareOrdinal(s.VoucherDate, end) <= 0)
                .SelectMany(s => s.Lines)
                .GroupBy(l => l.ServiceTypeId)
                .Select(g =>
                {
                    var st = _serviceTypes.FirstOrDefault(x => x.ServiceTypeId == g.Key);
                    return new TopServiceRevenueVm
                    {
                        ServiceTypeId = g.Key,
                        ServiceTypeName = st?.ServiceTypeName ?? g.Key,
                        Quantity = g.Sum(x => x.Quantity),
                        Revenue = g.Sum(x => (x.BaseUnitPrice + x.ExtraCost) * x.Quantity)
                    };
                })
                .OrderByDescending(x => x.Revenue)
                .Take(8)
                .ToList();

            return new RevenueReportViewModel
            {
                FromDate = start,
                ToDate = end,
                Store = GetSettings(),
                ApprovedSaleRevenue = approvedSaleRev,
                ApprovedServiceRevenue = approvedSvcRev,
                ApprovedPurchaseCost = purchasesInRange.Sum(p => p.TotalAmount),
                PendingRevenue = pendingRev,
                RejectedOrCancelledRevenue = rejectedOrCancelled,
                StatusBreakdown = breakdown,
                TopProducts = topProducts,
                TopServices = topServices,
                SixMonthSeries = BuildSixMonthSeriesCore()
            };
        }
    }
}
