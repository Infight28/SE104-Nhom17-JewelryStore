// NGUỒN: SevenTeenJewellers_Nhom17 (1).html (12/12/2026).
// CẢNH BÁO: Đây là giao diện demo với localStorage và mật khẩu mẫu phía client.
// KHÔNG dùng các hàm đăng nhập/phân quyền này để bảo vệ backend thật.
/* ============================================================================
   SEVENTEEN JEWELLERS — HỆ THỐNG QUẢN LÝ KINH DOANH VÀNG BẠC ĐÁ QUÝ (NHÓM 17)
   Giao diện Classic Obsidian & Champagne Gold — Chỉ gồm hệ thống quản lý nội bộ
   Phân quyền 3 vai trò chặt chẽ:
     - Quản lý: KHÔNG lập/sửa phiếu; CHỈ Xem, Tra cứu, Duyệt/Từ chối phiếu & Cấp phát quyền
     - NV Bán hàng: Lập Phiếu bán & Phiếu dịch vụ, Bàn giao/Thu tiền; KHÔNG lập Mua/Kiểm kê; ĐƯỢC Tra cứu
     - NV Kho: Lập Phiếu mua & Phiếu kiểm kê; KHÔNG lập Bán/Dịch vụ; ĐƯỢC Tra cứu
   ============================================================================ */

const STORE_INFO = {
  name: "SevenTeen Jewellers",
  shortCode: "17",
  slogan: "Quản lý kinh doanh Vàng Bạc Đá Quý — Minh bạch & Tách bạch trách nhiệm",
  address: "123 Lê Lợi, Phường Bến Thành, Quận 1, TP. Hồ Chí Minh",
  phone: "0909 123 456",
  email: "lienhe@seventeenjewellers.vn",
  hours: "08:30 – 21:00 (Thứ 2 – Chủ nhật)",
  minStockWarn: 3,
};

const I = {
  diamond: '<path d="m3 8 4-5h10l4 5-9 13L3 8Z"/><path d="M3 8h18M7 3l5 18 5-18M7 3l5 5 5-5"/>',
  home: '<rect x="3" y="3" width="7" height="7" rx="1"/><rect x="14" y="3" width="7" height="7" rx="1"/><rect x="3" y="14" width="7" height="7" rx="1"/><rect x="14" y="14" width="7" height="7" rx="1"/>',
  receipt: '<path d="M6 3h12v18l-3-2-3 2-3-2-3 2V3Z"/><path d="M9 7h6M9 11h6M9 15h3"/>',
  bag: '<path d="M4 7h16l-1 14H5L4 7Z"/><path d="M8 9V6a4 4 0 0 1 8 0v3"/>',
  tool: '<path d="M14 6a5 5 0 0 0-6 6L3 17a3 3 0 0 0 4 4l6-6a5 5 0 0 0 6-6l-4 3-3-3 3-4Z"/>',
  clock: '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
  box: '<path d="m3 7 9-4 9 4v10l-9 4-9-4V7Zm0 0 9 4 9-4M12 11v10M7 5l10 4"/>',
  checklist: '<rect x="5" y="4" width="14" height="17" rx="2"/><path d="M9 2h6v4H9zM8 13l3 3 5-6"/>',
  truck: '<path d="M3 5h11v12H3V5Zm11 5h4l3 4v3h-7"/><circle cx="7" cy="18" r="2"/><circle cx="17" cy="18" r="2"/>',
  chart: '<path d="M4 3v17h17M8 16v-5M13 16V6M18 16v-8"/>',
  wallet: '<rect x="3" y="5" width="18" height="15" rx="2"/><path d="M3 8h18M16 13h5v4h-5zM6 3h12"/>',
  settings: '<path d="M4 6h16M4 12h16M4 18h16"/><circle cx="9" cy="6" r="2" fill="currentColor"/><circle cx="15" cy="12" r="2" fill="currentColor"/><circle cx="9" cy="18" r="2" fill="currentColor"/>',
  plus: '<path d="M12 5v14M5 12h14"/>',
  search: '<circle cx="10.5" cy="10.5" r="6.5"/><path d="m16 16 5 5"/>',
  down: '<path d="m8 10 4 4 4-4"/>',
  calendar: '<rect x="3" y="5" width="18" height="16" rx="2"/><path d="M7 3v4M17 3v4M3 10h18"/>',
  logout: '<path d="M9 4H4v16h5M13 8l4 4-4 4M8 12h12"/>',
  book: '<path d="M3 4h6l3 2 3-2h6v16h-6l-3 2-3-2H3V4ZM12 6v16"/>',
  print: '<path d="M6 8V3h12v5M6 17H3V8h18v9h-3M6 14h12v7H6zM17 11h1"/>',
  export: '<path d="M12 3v12m-4-4 4 4 4-4M4 15v6h16v-6"/>',
  close: '<path d="m6 6 12 12M6 18 18 6"/>',
  edit: '<path d="m15 4 5 5-11 11H4v-5L15 4Zm-2 2 5 5"/>',
  trash: '<path d="M3 6h18M9 6V3h6v3M6 6l1 15h10l1-15M10 10v7M14 10v7"/>',
  shield: '<path d="m12 3 8 3v6c0 5-8 9-8 9S4 17 4 12V6l8-3Z"/><path d="m8 12 3 3 5-6"/>',
  check: '<path d="m5 12 4 4L19 6"/>',
  user: '<circle cx="12" cy="7" r="4"/><path d="M4 21v-3a8 8 0 0 1 16 0v3"/>',
  users: '<path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M22 21v-2a4 4 0 0 0-3-3.87"/><path d="M16 3.13a4 4 0 0 1 0 7.75"/>',
  key: '<circle cx="7.5" cy="15.5" r="5.5"/><path d="m21 2-9.6 9.6"/><path d="m15.5 7.5 3 3L22 7l-3-3"/>',
  lock: '<rect x="5" y="11" width="14" height="10" rx="2"/><path d="M8 11V7a4 4 0 0 1 8 0v4"/>',
  sparkle: '<path d="m12 3 2.2 6.2L20 12l-5.8 2.8L12 21l-2.2-6.2L4 12l5.8-2.8L12 3Z"/>',
  ban: '<circle cx="12" cy="12" r="9"/><path d="m6 6 12 12"/>',
};

function icon(n, s = 18) {
  return `<svg width="${s}" height="${s}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.65" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${I[n] || I.diamond}</svg>`;
}

const $ = (s) => document.querySelector(s);
const $$ = (s) => [...document.querySelectorAll(s)];
const e = (s) => String(s ?? "").replace(/[&<>"']/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
const money = (n) => new Intl.NumberFormat("vi-VN", { maximumFractionDigits: 0 }).format(Math.round(Number(n) || 0)) + " ₫";
const num = (n) => new Intl.NumberFormat("vi-VN", { maximumFractionDigits: 3 }).format(Number(n) || 0);
const fmtDate = (s) => (s ? String(s).slice(0, 10).split("-").reverse().join("/") : "—");
const phoneDigits = (s) => {
  let d = String(s || "").replace(/\D/g, "");
  if (d.startsWith("84") && d.length >= 10) d = "0" + d.slice(2);
  return d;
};
function isValidVNPhone(raw, required = false) {
  const s = String(raw || "").trim();
  if (!s) return !required;
  if (!/^[0-9+\s.\-()]+$/.test(s)) return false;
  const d = phoneDigits(s);
  return /^0\d{9,10}$/.test(d);
}
function todayISO() {
  try {
    const parts = new Intl.DateTimeFormat("en-CA", { timeZone: "Asia/Ho_Chi_Minh", year: "numeric", month: "2-digit", day: "2-digit" }).formatToParts(new Date());
    return ["year", "month", "day"].map((k) => parts.find((p) => p.type === k).value).join("-");
  } catch {
    return new Date().toISOString().slice(0, 10);
  }
}
function addDays(dayISO, delta) {
  const d = new Date(dayISO + "T12:00:00Z");
  d.setUTCDate(d.getUTCDate() + delta);
  return d.toISOString().slice(0, 10);
}
function nowVN() {
  try { return new Date().toLocaleString("vi-VN", { timeZone: "Asia/Ho_Chi_Minh" }); }
  catch { return new Date().toLocaleString("vi-VN"); }
}
function prodImgSrc(imgKey) {
  return (window.IMAGES && window.IMAGES[imgKey]) || (window.IMAGES && window.IMAGES["ring-solitaire.jpg"]) || "";
}

const DB_KEY = "seventeen-classic-nhom17-v3";

const ROLE_LABELS = {
  manager: "Quản lý cửa hàng",
  staff: "Nhân viên bán hàng",
  kho: "Nhân viên kho",
};

const PERM_DEFS = [
  { key: "createSale", label: "Lập phiếu bán hàng", group: "Chứng từ", lockedOffForManager: true },
  { key: "createService", label: "Lập phiếu dịch vụ, thu tiền & bàn giao", group: "Chứng từ", lockedOffForManager: true },
  { key: "createPurchase", label: "Lập phiếu mua hàng (nhập kho)", group: "Chứng từ", lockedOffForManager: true },
  { key: "createAudit", label: "Lập phiếu kiểm kê kho", group: "Chứng từ", lockedOffForManager: true },
  { key: "approveVouchers", label: "Duyệt / Từ chối phiếu (Bán, Mua, Dịch vụ, Kiểm kê)", group: "Kiểm soát" },
  { key: "revertServiceStatus", label: "Chuyển ngược trạng thái dịch vụ (Đã giao → Chưa giao)", group: "Kiểm soát" },
  { key: "manageCatalog", label: "Quản lý Danh mục (Thêm/Sửa SP, NCC, Dịch vụ)", group: "Quản trị" },
  { key: "viewReports", label: "Xem Báo cáo Tồn kho, Doanh thu & Chốt/Khóa kỳ", group: "Quản trị" },
  { key: "manageSettings", label: "Cấu hình Quy định & Sao lưu/Phục hồi JSON", group: "Quản trị" },
  { key: "manageUsers", label: "Cấp phát quyền & Quản lý tài khoản nhân viên", group: "Quản trị" },
];

function defaultPermsForRole(role) {
  if (role === "manager") {
    return {
      createSale: false,
      createService: false,
      createPurchase: false,
      createAudit: false,
      approveVouchers: true,
      revertServiceStatus: true,
      manageCatalog: true,
      viewReports: true,
      manageSettings: true,
      manageUsers: true,
    };
  }
  if (role === "kho") {
    return {
      createSale: false,
      createService: false,
      createPurchase: true,
      createAudit: true,
      approveVouchers: false,
      revertServiceStatus: false,
      manageCatalog: false,
      viewReports: false,
      manageSettings: false,
      manageUsers: false,
    };
  }
  return {
    createSale: true,
    createService: true,
    createPurchase: false,
    createAudit: false,
    approveVouchers: false,
    revertServiceStatus: false,
    manageCatalog: false,
    viewReports: false,
    manageSettings: false,
    manageUsers: false,
  };
}

function unitObj(unitName) {
  const n = String(unitName || "").trim();
  return (db?.units || []).find((u) => (typeof u === "string" ? u : u.name) === n) || null;
}
function unitNameOf(u) {
  return typeof u === "string" ? u : u.name;
}
function unitAllowsDecimal(unitName) {
  const u = unitObj(unitName);
  if (u && typeof u === "object") return Boolean(u.allowDecimal);
  return ["Chỉ", "Lượng", "Gram", "Carat"].includes(String(unitName || "").trim());
}
function storeCfg() {
  const s = db?.settings || {};
  return {
    name: s.storeName || STORE_INFO.name,
    shortCode: STORE_INFO.shortCode,
    address: s.storeAddress || STORE_INFO.address,
    phone: s.storePhone || STORE_INFO.phone,
    minStockWarn: Number.isFinite(Number(s.minStockWarn)) ? Number(s.minStockWarn) : STORE_INFO.minStockWarn,
  };
}

const STOCK_IMAGE_OPTIONS = [
  ["gold-bar.jpg", "Vàng miếng 999.9 ép vỉ"],
  ["gold-bullion-set.jpg", "Bộ vàng miếng & đồng xu"],
  ["ring-plain-gold.jpg", "Nhẫn tròn trơn 999.9"],
  ["ring-gold.jpg", "Nhẫn trang sức vàng 18K"],
  ["ring-solitaire.jpg", "Nhẫn cưới kim cương Halo"],
  ["ring-diamond.jpg", "Nhẫn nữ Solitaire kim cương"],
  ["ring-ruby.jpg", "Nhẫn nam vàng đính Ruby"],
  ["necklace-gold.jpg", "Dây chuyền vàng 18K mặt đá"],
  ["gold-display.jpg", "Dây chuyền & Vòng vàng 24K"],
  ["earring-pearl.jpg", "Trang sức ngọc trai Akoya"],
  ["earring-gold.jpg", "Bông tai kim cương vàng 18K"],
  ["bracelet-gold.jpg", "Lắc tay vàng 18K"],
  ["bracelet-box.jpg", "Kiềng tay cưới hộp nhung"],
  ["hero-showcase.jpg", "Bộ kim cương GIA cao cấp"],
  ["gem-sapphire.jpg", "Đá Sapphire xanh hoàng gia"],
  ["jewelry-luxury.jpg", "Trang sức bạc Ý / Bạch kim"],
  ["silver-set.jpg", "Dây chuyền bạc 925 Halo"],
];

function seedDB() {
  const td = todayISO();
  const ym = td.slice(0, 7);
  const d = (offset) => addDays(td, offset);

  const accounts = [
    {
      id: "NV001", name: "Nguyễn Minh Quân", username: "admin", pass: "admin123",
      role: "manager", initials: "MQ", active: true, perms: defaultPermsForRole("manager"),
    },
    {
      id: "NV002", name: "Trần Thảo Vy", username: "nhanvien", pass: "nhanvien123",
      role: "staff", initials: "TV", active: true, perms: defaultPermsForRole("staff"),
    },
    {
      id: "NV003", name: "Lê Quốc Huy", username: "kho", pass: "kho123",
      role: "kho", initials: "QH", active: true, perms: defaultPermsForRole("kho"),
    },
  ];

  const types = [
    { id: "LSP01", name: "Vàng miếng & Nhẫn tròn (Chỉ)", unit: "Chỉ", profit: 2 },
    { id: "LSP02", name: "Nhẫn trang sức", unit: "Chiếc", profit: 15 },
    { id: "LSP03", name: "Dây chuyền", unit: "Chiếc", profit: 18 },
    { id: "LSP04", name: "Bông tai", unit: "Cặp", profit: 22 },
    { id: "LSP05", name: "Lắc & Vòng tay", unit: "Chiếc", profit: 20 },
    { id: "LSP06", name: "Kim cương & Đá quý", unit: "Viên", profit: 28 },
    { id: "LSP07", name: "Trang sức bạc", unit: "Chiếc", profit: 35 },
    { id: "LSP08", name: "Vàng miếng 1 lượng", unit: "Lượng", profit: 2 },
  ];

  const rawProducts = [
    ["SP001", "Vàng miếng SJC 999.9 (1 chỉ)", "LSP01", 8600000, 14, "Vàng 999.9", "24K (99.99%)", "1 chỉ (3.75g)", "Thu đổi theo giá niêm yết SJC toàn quốc, đầy đủ seri kiểm định", "Vàng miếng SJC 999.9 ép vỉ nguyên seal kèm số seri chính hãng, độ tinh khiết tuyệt đối.", "gold-bar.jpg"],
    ["SP002", "Nhẫn tròn trơn 999.9 SevenTeen (1 chỉ)", "LSP01", 8450000, 12, "Vàng 999.9", "24K (99.99%)", "1 chỉ (3.75g)", "Thu đổi linh hoạt, kiểm tra tuổi vàng quang phổ miễn phí", "Nhẫn tròn trơn ép vỉ chuẩn tuổi vàng 99.99%, xử lý bóng gương tinh xảo.", "ring-plain-gold.jpg"],
    ["SP003", "Vàng miếng SJC 999.9 (1 lượng)", "LSP08", 86000000, 4, "Vàng 999.9", "24K (99.99%)", "1 lượng (37.5g)", "Thu đổi minh bạch theo giá niêm yết SJC mỗi ngày", "Vàng miếng SJC trọng lượng 1 lượng (10 chỉ) nguyên bản ép vỉ chính hãng, tính thanh khoản cao.", "gold-bar.jpg"],
    ["SP004", "Nhẫn Kim Tiền vàng 18K tài lộc", "LSP02", 6300000, 9, "Vàng Tây 18K", "18K (75.0%)", "1.2 chỉ (~4.5g)", "Làm sạch siêu âm & đánh bóng miễn phí trọn đời", "Thiết kế chuỗi đồng tiền nối liền biểu trưng tài lộc sung túc trên nền vàng 18K.", "ring-gold.jpg"],
    ["SP005", "Nhẫn cưới vàng trắng đính kim cương tấm", "LSP02", 18500000, 5, "Vàng trắng 14K & Kim cương", "14K (58.5%)", "1.4 chỉ (~5.25g)", "Bảo hành gắn đá, làm mới & chỉnh ni tay trọn đời", "Kiểu dáng tinh giản sang trọng chế tác từ vàng trắng 14K, đính 12 viên kim cương tấm nước E-F.", "ring-solitaire.jpg"],
    ["SP006", "Nhẫn nam vàng 24K mặt đá Ruby thiên nhiên", "LSP02", 25800000, 3, "Vàng 24K & Đá Ruby", "24K (99.9%)", "3.2 chỉ (~12g)", "Kèm chứng thư giám định đá quý thiên nhiên & bảo hành trọn đời", "Phom nhẫn bản vuông uy nghi, nổi bật với viên Ruby sắc đỏ huyết bồ câu rực rỡ.", "ring-ruby.jpg"],
    ["SP007", "Nhẫn nữ Solitaire vàng trắng đính Moissanite", "LSP02", 12400000, 6, "Vàng trắng 18K & Moissanite", "18K (75.0%)", "0.95 chỉ (~3.56g)", "Bảo hành chấu giữ đá & làm sáng miễn phí trọn đời", "Ổ nhẫn 6 chấu thanh thoát nâng đỡ viên chủ Moissanite 6.3 ly chuẩn giác cắt Hearts & Arrows.", "ring-diamond.jpg"],
    ["SP008", "Dây chuyền vàng 18K mặt trái tim đá CZ", "LSP03", 9600000, 6, "Vàng 18K & Đá CZ", "18K (75.0%)", "1.5 chỉ (~5.62g)", "Bảo hành hàn nối dây & đánh bóng trọn đời", "Sợi dây mảnh 42cm nhẹ nhàng kết hợp mặt trái tim đính đá CZ cao cấp.", "necklace-gold.jpg"],
    ["SP009", "Dây chuyền vàng Ý 24K mắt xích thanh lịch", "LSP03", 24000000, 4, "Vàng Ý 24K", "24K (99.9%)", "3.0 chỉ (~11.25g)", "Làm sạch siêu âm & kiểm tra khóa gài miễn phí trọn đời", "Công nghệ dập cắt kim cương của Ý tạo độ bắt sáng vượt trội, mắt xích đan khít chắc chắn.", "gold-display.jpg"],
    ["SP010", "Dây chuyền ngọc trai Akoya khóa vàng 18K", "LSP03", 14500000, 5, "Ngọc trai Akoya & Vàng 18K", "18K (75.0%)", "Chuỗi 45cm", "Bảo hành dây xâu lụa & đánh bóng ngọc trai định kỳ", "Chuỗi ngọc trai biển Akoya tuyển chọn đồng đều 7.5–8mm ánh xà cừ hồng dịu.", "earring-pearl.jpg"],
    ["SP011", "Bông tai vàng trắng ngọc trai nước ngọt", "LSP04", 3800000, 8, "Vàng trắng 10K & Ngọc trai", "10K (41.6%)", "0.8 chỉ / cặp", "Bảo hành làm sạch & thay chốt khóa miễn phí trọn đời", "Sự giao hòa tinh tế giữa sắc trắng ánh kim hiện đại và viên ngọc trai tròn mượt tự nhiên.", "earring-pearl.jpg"],
    ["SP012", "Bông tai vàng 18K giọt nước đính đá CZ", "LSP04", 4200000, 9, "Vàng 18K & Đá CZ", "18K (75.0%)", "0.9 chỉ / cặp", "Bảo hành chấu đá & làm sáng miễn phí trọn đời", "Thiết kế giọt nước uyển chuyển bắt sáng rực rỡ theo từng cử động.", "earring-gold.jpg"],
    ["SP013", "Lắc tay vàng 18K hoa mai năm cánh", "LSP05", 11500000, 5, "Vàng 18K", "18K (75.0%)", "1.8 chỉ (~6.75g)", "Bảo hành hàn nối & đánh bóng miễn phí trọn đời", "Chuỗi charm hoa mai 5 cánh đan xen bi vàng phay sáng tạo điểm nhấn tinh tế.", "bracelet-gold.jpg"],
    ["SP014", "Vòng tay vàng ta 24K chạm rồng thủ công", "LSP05", 42000000, 2, "Vàng 24K nguyên chất", "24K (99.9%)", "5.0 chỉ (~18.75g)", "Chế tác thủ công, đầy đủ giấy kiểm định tuổi vàng", "Vòng tay bản tròn chạm khắc hình tượng rồng uy nghi bởi nghệ nhân kim hoàn.", "gold-display.jpg"],
    ["SP015", "Kiềng tay cưới vàng 24K long phụng sum vầy", "LSP05", 34000000, 3, "Vàng 24K", "24K (99.9%)", "4.0 chỉ (~15g)", "Thu đổi chuẩn tuổi vàng, làm mới miễn phí trọn đời", "Họa tiết long phụng sum vầy dập nổi tinh xảo trên nền vàng 24K rực rỡ.", "bracelet-box.jpg"],
    ["SP016", "Kim cương thiên nhiên 5.4 ly kiểm định GIA", "LSP06", 38000000, 3, "Kim cương thiên nhiên", "Nước D – VS1", "0.62 carat", "Đầy đủ chứng thư kiểm định quốc tế GIA khắc laser cạnh viên", "Viên kim cương tự nhiên 5.4 ly nước D trắng tinh khiết, độ sạch VS1, giác cắt 3EX.", "hero-showcase.jpg"],
    ["SP017", "Đá Sapphire xanh hoàng gia 1.0 carat", "LSP06", 21000000, 3, "Sapphire thiên nhiên", "Royal Blue", "1.0 carat", "Kèm chứng thư giám định đá quý uy tín trong nước", "Sapphire thiên nhiên sắc xanh lam hoàng gia sâu thẳm chưa xử lý nhiệt.", "gem-sapphire.jpg"],
    ["SP018", "Nhẫn bạc Ý 925 xi bạch kim tối giản", "LSP07", 450000, 24, "Bạc Ý 925", "S925 (92.5%)", "3.8g", "Làm sáng bạc miễn phí trọn đời tại cửa hàng", "Bạc Ý S925 phủ lớp Rhodium cao cấp chống oxy hóa giữ độ bóng trắng như bạch kim.", "jewelry-luxury.jpg"],
    ["SP019", "Dây chuyền bạc 925 mặt tròn Halo đá trắng", "LSP07", 680000, 18, "Bạc Ý 925 & Đá CZ", "S925 (92.5%)", "4.5g", "Bảo hành đánh bóng & thay đá tấm miễn phí", "Phong cách trẻ trung tinh tế với mặt tròn Halo viền đá trắng lấp lánh.", "silver-set.jpg"],
  ];

  const products = rawProducts.map(([id, name, type, buy, opening, chatLieu, tuoiVang, trongLuong, baoHanh, moTa, img]) => ({
    id, name, type, buy, opening, chatLieu, tuoiVang, trongLuong, baoHanh, moTa, img, active: true,
  }));

  const suppliers = [
    { id: "NCC001", name: "Công ty Vàng bạc Đá quý Kim Phát", address: "12 Trần Hưng Đạo, Quận 5, TP.HCM", phone: "02838551234", active: true },
    { id: "NCC002", name: "Xưởng chế tác Trang sức Ngọc Minh", address: "45 Lê Văn Sỹ, Quận 3, TP.HCM", phone: "0903456789", active: true },
    { id: "NCC003", name: "Công ty Giám định & Đá quý Phương Nam", address: "88 Nguyễn Trãi, Quận 1, TP.HCM", phone: "02839205678", active: true },
    { id: "NCC004", name: "Cơ sở Kim hoàn Gia Hưng", address: "210 Cách Mạng Tháng 8, Quận 10, TP.HCM", phone: "0918223344", active: true },
  ];

  const catalog = [
    { id: "DV001", name: "Đánh bóng & làm mới trang sức", price: 50000, active: true },
    { id: "DV002", name: "Làm sạch bằng sóng siêu âm", price: 30000, active: true },
    { id: "DV003", name: "Khắc chữ laser theo yêu cầu", price: 100000, active: true },
    { id: "DV004", name: "Gắn / thay đá trang sức", price: 150000, active: true },
    { id: "DV005", name: "Sửa, hàn, chỉnh ni tay nhẫn", price: 120000, active: true },
    { id: "DV006", name: "Xi mạ vàng 18K / bạch kim Rhodium", price: 250000, active: true },
    { id: "DV007", name: "Cân thử & đo tuổi vàng quang phổ", price: 80000, active: true },
  ];

  const getP = (id) => products.find((x) => x.id === id);
  const getT = (id) => types.find((x) => x.id === id);
  const sellLine = (id, qty) => {
    const p = getP(id), t = getT(p.type);
    return { id, qty, price: Math.round(p.buy * (1 + t.profit / 100)), name: p.name, type: t.name, unit: t.unit };
  };
  const buyLine = (id, qty, price) => {
    const p = getP(id), t = getT(p.type);
    return { id, qty, price: price ?? p.buy, name: p.name, type: t.name, unit: t.unit };
  };

  // Tất cả phiếu mua do Nhân viên kho (NV003) lập; Quản lý (NV001) chỉ duyệt
  const purchases = [
    {
      id: "PM0001", day: d(-10), supplier: "NCC001", actor: "NV003", actorName: "Lê Quốc Huy",
      note: "Nhập lô vàng miếng & nhẫn định kỳ",
      approvalStatus: "Đã duyệt", approver: "NV001", approverName: "Nguyễn Minh Quân", approvedAt: fmtDate(d(-10)) + " 10:15", rejectReason: "",
      lines: [buyLine("SP001", 6, 8600000), buyLine("SP004", 4, 6300000)],
    },
    {
      id: "PM0002", day: d(-5), supplier: "NCC002", actor: "NV003", actorName: "Lê Quốc Huy",
      note: "Bổ sung nhẫn Solitaire & dây chuyền 18K",
      approvalStatus: "Đã duyệt", approver: "NV001", approverName: "Nguyễn Minh Quân", approvedAt: fmtDate(d(-5)) + " 14:20", rejectReason: "",
      lines: [buyLine("SP007", 3, 12400000), buyLine("SP008", 2, 9600000)],
    },
    {
      id: "PM0003", day: td, supplier: "NCC003", actor: "NV003", actorName: "Lê Quốc Huy",
      note: "Nhập bổ sung Sapphire thiên nhiên (chờ Quản lý duyệt)",
      approvalStatus: "Chờ duyệt", approver: null, approverName: "", approvedAt: "", rejectReason: "",
      lines: [buyLine("SP017", 2, 21000000)],
    },
  ];

  // Tất cả phiếu bán do Nhân viên bán hàng (NV002) lập; Quản lý (NV001) chỉ duyệt
  const rawSales = [
    [d(-6), "Nguyễn Văn An", "0901111222", "Tiền mặt", "Đã duyệt", [["SP001", 2], ["SP004", 1]]],
    [d(-5), "Trần Thị Bình", "0912333444", "Chuyển khoản", "Đã duyệt", [["SP008", 1], ["SP011", 1]]],
    [d(-4), "Lê Hoàng Cường", "0987555666", "Tiền mặt", "Đã duyệt", [["SP005", 1]]],
    [d(-3), "Võ Thanh Hà", "0909888777", "Chuyển khoản", "Đã duyệt", [["SP013", 1], ["SP019", 1]]],
    [d(-2), "Đỗ Gia Hân", "0934567890", "Chuyển khoản", "Đã duyệt", [["SP007", 1]]],
    [td, "Phạm Minh Đức", "0938777888", "Chuyển khoản", "Chờ duyệt", [["SP001", 1], ["SP018", 2]]],
  ];
  const sales = rawSales.map(([day, customer, phone, method, approvalStatus, items], i) => {
    const lines = items.map(([id, qty]) => sellLine(id, qty));
    const sum = lines.reduce((s, l) => s + l.qty * l.price, 0);
    const approved = approvalStatus === "Đã duyệt";
    return {
      id: "PB" + String(i + 1).padStart(4, "0"),
      day, customer, phone, method, received: sum,
      actor: "NV002", actorName: "Trần Thảo Vy",
      approvalStatus,
      approver: approved ? "NV001" : null,
      approverName: approved ? "Nguyễn Minh Quân" : "",
      approvedAt: approved ? fmtDate(day) + " 17:00" : "",
      rejectReason: "",
      lines,
    };
  });

  // Tất cả phiếu dịch vụ do Nhân viên bán hàng (NV002) lập; Quản lý (NV001) chỉ duyệt
  const services = [
    {
      id: "PDV0001", day: d(-6), customer: "Trần Thị Bình", phone: "0912333444",
      actor: "NV002", actorName: "Trần Thảo Vy", rate: 50,
      approvalStatus: "Đã duyệt", approver: "NV001", approverName: "Nguyễn Minh Quân", approvedAt: fmtDate(d(-6)) + " 11:00", rejectReason: "",
      lines: [
        { id: "DV001", name: "Đánh bóng & làm mới trang sức", base: 50000, extra: 0, qty: 2, deposit: 50000, due: d(-3), status: "Đã giao", note: "Khách đã nhận lại trang sức." },
        { id: "DV003", name: "Khắc chữ laser theo yêu cầu", base: 100000, extra: 50000, qty: 1, deposit: 100000, due: d(-2), status: "Đã giao", note: "Khắc tên kỷ niệm sắc nét." },
      ],
    },
    {
      id: "PDV0002", day: d(-2), customer: "Nguyễn Văn An", phone: "0901111222",
      actor: "NV002", actorName: "Trần Thảo Vy", rate: 50,
      approvalStatus: "Đã duyệt", approver: "NV001", approverName: "Nguyễn Minh Quân", approvedAt: fmtDate(d(-2)) + " 15:30", rejectReason: "",
      lines: [
        { id: "DV005", name: "Sửa, hàn, chỉnh ni tay nhẫn", base: 120000, extra: 30000, qty: 1, deposit: 80000, due: td, status: "Chưa giao", note: "Chỉnh từ ni 14 xuống ni 12." },
        { id: "DV006", name: "Xi mạ vàng 18K / bạch kim Rhodium", base: 250000, extra: 0, qty: 1, deposit: 150000, due: d(2), status: "Chưa giao", note: "" },
      ],
    },
    {
      id: "PDV0003", day: td, customer: "Võ Thanh Hà", phone: "0909888777",
      actor: "NV002", actorName: "Trần Thảo Vy", rate: 50,
      approvalStatus: "Chờ duyệt", approver: null, approverName: "", approvedAt: "", rejectReason: "",
      lines: [
        { id: "DV004", name: "Gắn / thay đá trang sức", base: 150000, extra: 150000, qty: 1, deposit: 200000, due: d(1), status: "Chưa giao", note: "Thay viên tấm 1.5 ly." },
      ],
    },
  ];

  const collections = [
    { id: "PT0001", service: "PDV0001", day: d(-6), amount: 150000, kind: "Thu trả trước", method: "Tiền mặt", actor: "NV002" },
    { id: "PT0002", service: "PDV0001", day: d(-2), amount: 100000, kind: "Thu phần còn lại", method: "Tiền mặt", actor: "NV002" },
    { id: "PT0003", service: "PDV0002", day: d(-2), amount: 230000, kind: "Thu trả trước", method: "Chuyển khoản", actor: "NV002" },
    { id: "PT0004", service: "PDV0003", day: td, amount: 200000, kind: "Thu trả trước", method: "Tiền mặt", actor: "NV002" },
  ];

  // Phiếu kiểm kê do Nhân viên kho (NV003) lập; Quản lý (NV001) chỉ duyệt
  const audits = [
    {
      id: "KK0001", day: d(-4), actor: "NV003", actorName: "Lê Quốc Huy",
      approvalStatus: "Đã duyệt", approver: "NV001", approverName: "Nguyễn Minh Quân", approvedAt: fmtDate(d(-4)) + " 18:10", rejectReason: "",
      lines: products.slice(0, 6).map((p) => ({ id: p.id, name: p.name, system: p.opening, actual: p.opening, reason: "" })),
    },
    {
      id: "KK0002", day: td, actor: "NV003", actorName: "Lê Quốc Huy",
      approvalStatus: "Chờ duyệt", approver: null, approverName: "", approvedAt: "", rejectReason: "",
      lines: [
        { id: "SP001", name: "Vàng miếng SJC 999.9 (1 chỉ)", system: 17, actual: 17, reason: "" },
        { id: "SP003", name: "Vàng miếng SJC 999.9 (1 lượng)", system: 4, actual: 4, reason: "" },
        { id: "SP014", name: "Vòng tay vàng ta 24K chạm rồng thủ công", system: 2, actual: 2, reason: "" },
        { id: "SP018", name: "Nhẫn bạc Ý 925 xi bạch kim tối giản", system: 22, actual: 21, reason: "1 chiếc trưng bày tủ kính đang vệ sinh siêu âm" },
      ],
    },
  ];

  const periods = {};
  periods[ym] = { status: "Mở", updatedAt: td + " 08:30", updatedBy: "NV001" };

  return {
    schema: "seventeen-classic-nhom17",
    version: 3,
    settings: {
      storeName: STORE_INFO.name,
      storeAddress: STORE_INFO.address,
      storePhone: STORE_INFO.phone,
      minStockWarn: STORE_INFO.minStockWarn,
    },
    accounts,
    types,
    units: [
      { name: "Chỉ", allowDecimal: true },
      { name: "Chiếc", allowDecimal: false },
      { name: "Cặp", allowDecimal: false },
      { name: "Viên", allowDecimal: false },
      { name: "Lượng", allowDecimal: true },
    ],
    products,
    suppliers,
    catalog,
    purchases,
    sales,
    services,
    collections,
    audits,
    periods,
    rate: 50,
    logs: [
      { time: td + " 08:30", actor: "NV001", name: "Nguyễn Minh Quân", action: "Thiết lập phân quyền", detail: "Khởi tạo cơ chế tách bạch 3 vai trò SevenTeen Jewellers: Quản lý chỉ Xem/Duyệt & Cấp quyền; Bán hàng lập Bán/DV; Kho lập Mua/Kiểm kê." },
    ],
  };
}

function validDB(v) {
  return (
    v?.schema === "seventeen-classic-nhom17" &&
    v.version === 3 &&
    v.settings && typeof v.settings === "object" &&
    ["accounts", "types", "units", "products", "suppliers", "catalog", "sales", "purchases", "services", "collections", "audits", "logs"].every((k) => Array.isArray(v[k])) &&
    Number.isFinite(v.rate) && v.rate >= 0 && v.rate <= 100
  );
}

let db;
try {
  const raw = JSON.parse(localStorage.getItem(DB_KEY) || "null");
  db = validDB(raw) ? raw : seedDB();
  if (!db.periods || typeof db.periods !== "object") db.periods = {};
} catch {
  db = seedDB();
}

function persist() {
  try { localStorage.setItem(DB_KEY, JSON.stringify(db)); return true; }
  catch { toast("Trình duyệt đang hạn chế bộ nhớ lưu trữ cục bộ; thay đổi giữ trong phiên này."); return false; }
}

let userId = null;
let page = "login";
let chartDays = 7;
let reportMonth = todayISO().slice(0, 7);
let formDraft = null;
let auditDraft = [];
let auditDate = todayISO();
let savedTables = [];
let lastPrint = "";
let pendingPage = "home";
let approvalFilter = { kind: "all", status: "Chờ duyệt" };

function currentUser() {
  if (!userId) return null;
  const acc = db.accounts.find((a) => a.id === userId && a.active);
  return acc || null;
}

function can(perm) {
  const u = currentUser();
  if (!u) return false;
  // Quy tắc cứng theo yêu cầu giảng viên: Quản lý KHÔNG bao giờ được lập/sửa chứng từ để quy trách nhiệm
  if (u.role === "manager" && ["createSale", "createPurchase", "createService", "createAudit"].includes(perm)) {
    return false;
  }
  return Boolean(u.perms && u.perms[perm]);
}

function requirePerm(perm, customMsg = "") {
  if (can(perm)) return true;
  const u = currentUser();
  if (u?.role === "manager" && ["createSale", "createPurchase", "createService", "createAudit"].includes(perm)) {
    toast("Quản lý chỉ được Xem và Duyệt phiếu, không được lập hoặc chỉnh sửa nội dung chứng từ để đảm bảo quy trách nhiệm.");
    return false;
  }
  toast(customMsg || "Tài khoản của bạn không được cấp quyền thực hiện chức năng này.");
  return false;
}

function accountNameById(id) {
  return db.accounts.find((a) => a.id === id)?.name || id || "—";
}

function logAction(action, detail) {
  const u = currentUser();
  db.logs.unshift({
    time: nowVN(),
    actor: u?.id || "SYSTEM",
    name: u?.name || "Hệ thống",
    action,
    detail,
  });
  if (db.logs.length > 250) db.logs.length = 250;
  persist();
}

function toast(msg) {
  const el = $("#toast");
  if (!el) return;
  el.textContent = msg;
  el.classList.remove("hidden");
  clearTimeout(toast._t);
  toast._t = setTimeout(() => el.classList.add("hidden"), 4500);
}

// ============================================================================
// LOOKUPS & BUSINESS RULE CALCULATIONS
// ============================================================================
const getProduct = (id) => db.products.find((x) => x.id === id);
const getType = (id) => db.types.find((x) => x.id === id);
const getSupplier = (id) => db.suppliers.find((x) => x.id === id);
const getServiceType = (id) => db.catalog.find((x) => x.id === id);
const sellPrice = (p) => {
  const t = getType(p.type);
  return Math.round((p.buy || 0) * (1 + ((t?.profit || 0) / 100)));
};
const voucherTotal = (r) => r.lines.reduce((s, l) => s + l.qty * (l.price ?? (l.base + l.extra)), 0);
const voucherDeposits = (r) => r.lines.reduce((s, l) => s + l.deposit, 0);
const voucherCollected = (r) => db.collections.filter((c) => c.service === r.id).reduce((s, c) => s + c.amount, 0);
const isServiceComplete = (r) => r.lines.length > 0 && r.lines.every((l) => l.status === "Đã giao");
const isVoid = (r) => r.approvalStatus === "Từ chối" || r.approvalStatus === "Đã hủy";
const isRejected = isVoid;
const isApproved = (r) => r.approvalStatus === "Đã duyệt";

function stockOf(id, until = "9999-12-31", excludeKind = "", excludeId = "") {
  const p = getProduct(id);
  const opening = p?.opening || 0;
  const bought = db.purchases
    .filter((r) => r.day <= until && !isVoid(r) && !(excludeKind === "purchases" && r.id === excludeId))
    .reduce((s, r) => s + r.lines.filter((l) => l.id === id).reduce((a, l) => a + l.qty, 0), 0);
  const sold = db.sales
    .filter((r) => r.day <= until && !isVoid(r) && !(excludeKind === "sales" && r.id === excludeId))
    .reduce((s, r) => s + r.lines.filter((l) => l.id === id).reduce((a, l) => a + l.qty, 0), 0);
  return Math.round((opening + bought - sold) * 1000) / 1000;
}

function accountUsed(accId) {
  return (
    db.sales.some((r) => r.actor === accId || r.approver === accId || r.cancelledBy === accId) ||
    db.purchases.some((r) => r.actor === accId || r.approver === accId || r.cancelledBy === accId) ||
    db.services.some((r) => r.actor === accId || r.approver === accId || r.cancelledBy === accId) ||
    db.collections.some((c) => c.actor === accId) ||
    db.audits.some((a) => a.actor === accId || a.approver === accId) ||
    db.logs.some((l) => l.actor === accId)
  );
}
function typeUsed(typeId) { return db.products.some((p) => p.type === typeId); }
function unitUsed(unitName) { return db.types.some((t) => t.unit === unitName); }

function nextId(prefix, list, pad = 4) {
  const mx = Math.max(0, ...list.map((x) => +(String(x.id).match(/\d+$/)?.[0] || 0)));
  return prefix + String(mx + 1).padStart(pad, "0");
}

function getPeriodStatus(ym) {
  return (db.periods && db.periods[ym]?.status) || "Mở";
}
function isDateLocked(dayISO) {
  return getPeriodStatus(String(dayISO || "").slice(0, 7)) === "Đã khóa";
}

function masterUsed(kind, id) {
  if (kind === "products") return [...db.sales, ...db.purchases, ...db.audits].some((r) => r.lines.some((l) => l.id === id));
  if (kind === "suppliers") return db.purchases.some((r) => r.supplier === id);
  if (kind === "catalog") return db.services.some((r) => r.lines.some((l) => l.id === id));
  return false;
}

function pendingApprovalsList() {
  const all = [
    ...db.sales.map((r) => ({ kind: "sales", kindLabel: "Phiếu bán hàng", id: r.id, day: r.day, actor: r.actor, actorName: r.actorName || accountNameById(r.actor), party: r.customer, total: voucherTotal(r), summary: `${r.lines.length} dòng SP`, approvalStatus: r.approvalStatus, approverName: r.approverName, approvedAt: r.approvedAt, rejectReason: r.rejectReason })),
    ...db.purchases.map((r) => ({ kind: "purchases", kindLabel: "Phiếu mua hàng", id: r.id, day: r.day, actor: r.actor, actorName: r.actorName || accountNameById(r.actor), party: getSupplier(r.supplier)?.name || r.supplier, total: voucherTotal(r), summary: `${r.lines.length} dòng nhập`, approvalStatus: r.approvalStatus, approverName: r.approverName, approvedAt: r.approvedAt, rejectReason: r.rejectReason })),
    ...db.services.map((r) => ({ kind: "services", kindLabel: "Phiếu dịch vụ", id: r.id, day: r.day, actor: r.actor, actorName: r.actorName || accountNameById(r.actor), party: r.customer, total: voucherTotal(r), summary: `${r.lines.length} hạng mục DV`, approvalStatus: r.approvalStatus, approverName: r.approverName, approvedAt: r.approvedAt, rejectReason: r.rejectReason })),
    ...db.audits.map((r) => {
      const diffs = r.lines.filter((l) => Math.abs(l.actual - l.system) > 1e-6).length;
      return { kind: "audits", kindLabel: "Phiếu kiểm kê kho", id: r.id, day: r.day, actor: r.actor, actorName: r.actorName || accountNameById(r.actor), party: `${r.lines.length} sản phẩm`, total: null, summary: diffs ? `${diffs} sản phẩm lệch` : "Khớp toàn bộ", approvalStatus: r.approvalStatus, approverName: r.approverName, approvedAt: r.approvedAt, rejectReason: r.rejectReason };
    }),
  ];
  return all.sort((a, b) => (a.approvalStatus === "Chờ duyệt" ? 0 : 1) - (b.approvalStatus === "Chờ duyệt" ? 0 : 1) || b.day.localeCompare(a.day) || b.id.localeCompare(a.id));
}

function pendingApprovalCount(kind = "all") {
  return pendingApprovalsList().filter((x) => x.approvalStatus === "Chờ duyệt" && (kind === "all" || x.kind === kind)).length;
}

function queryCustomers(q = "") {
  const map = {};
  const keyOf = (name, phone) => `${String(name || "Khách lẻ").trim().toLowerCase()}__${phoneDigits(phone)}`;
  db.sales.forEach((s) => {
    const k = keyOf(s.customer, s.phone);
    if (!map[k]) map[k] = { name: s.customer || "Khách lẻ", phone: s.phone || "", saleCount: 0, saleTotal: 0, svcCount: 0, svcPaid: 0, lastDay: "" };
    map[k].saleCount += 1;
    if (!isRejected(s)) map[k].saleTotal += voucherTotal(s);
    if (s.day > map[k].lastDay) map[k].lastDay = s.day;
  });
  db.services.forEach((sv) => {
    const k = keyOf(sv.customer, sv.phone);
    if (!map[k]) map[k] = { name: sv.customer || "Khách lẻ", phone: sv.phone || "", saleCount: 0, saleTotal: 0, svcCount: 0, svcPaid: 0, lastDay: "" };
    map[k].svcCount += 1;
    if (!isRejected(sv)) map[k].svcPaid += voucherCollected(sv);
    if (sv.day > map[k].lastDay) map[k].lastDay = sv.day;
  });
  const kw = String(q || "").trim().toLowerCase();
  const qDigits = phoneDigits(q);
  return Object.values(map)
    .filter((c) => !kw || c.name.toLowerCase().includes(kw) || c.phone.toLowerCase().includes(kw) || (qDigits && phoneDigits(c.phone).includes(qDigits)))
    .sort((a, b) => b.saleTotal - a.saleTotal || b.lastDay.localeCompare(a.lastDay));
}

// ============================================================================
// UI PRIMITIVES, MODALS, EXPORT CSV, PRINT, 3D INTERACTIONS
// ============================================================================
function badge(text, kind = "") { return `<span class="badge ${kind}">${e(text)}</span>`; }
function statusBadge(s) {
  return badge(
    s,
    /^(Đã giao|Hoàn thành|Hoàn tất|Đang|Đã duyệt|Đã xác|Mở)/.test(s) ? "green"
      : /^(Từ chối|Đã hủy|Quá hẹn|Tạm khóa)/.test(s) ? "red"
      : /^(Ngừng|Đã khóa)/.test(s) ? "gray"
      : /^(Đã chốt)/.test(s) ? "blue"
      : "amber"
  );
}
function field(label, id, content, cls = "") {
  return `<div class="field ${cls}"><label for="${id}">${label}</label>${content}</div>`;
}
function inp(id, type = "text", value = "", attrs = "") {
  return `<input id="${id}" name="${id}" type="${type}" value="${e(value)}" ${attrs}>`;
}
function sel(id, options, value = "", attrs = "") {
  return `<select id="${id}" name="${id}" ${attrs}>${options.map((o) => {
    const v = Array.isArray(o) ? o[0] : o;
    const t = Array.isArray(o) ? o[1] : o;
    return `<option value="${e(v)}"${String(v) === String(value) ? " selected" : ""}>${e(t)}</option>`;
  }).join("")}</select>`;
}
function tr(cells) { return `<tr>${cells.map((c) => `<td>${c}</td>`).join("")}</tr>`; }
function table(headers, rows, id = "") {
  return `<div class="tablewrap"><table ${id ? `id="${id}"` : ""}><thead><tr>${headers.map((h) => `<th${h.startsWith("~") ? ' class="right"' : ""}>${e(h.replace(/^~/, ""))}</th>`).join("")}</tr></thead><tbody>${rows.length ? rows.join("") : `<tr><td class="empty" colspan="${headers.length}">${icon("search", 26)}<br><br>Không tìm thấy dữ liệu phù hợp.<br><span class="sub">Thử thay đổi từ khóa hoặc bộ lọc tìm kiếm.</span></td></tr>`}</tbody></table></div>`;
}
function showFormError(msg, selector = "#form-error") {
  const el = $(selector);
  if (el) { el.textContent = msg; el.classList.remove("hidden"); el.scrollIntoView({ block: "center", behavior: "smooth" }); }
  else toast(msg);
}
function modal(title, body, footer = "", width = 880) {
  const d = $("#dialog");
  if (d.open) d.close();
  d.style.width = width + "px";
  d.innerHTML = `<div class="cardhead"><h2 id="dialog-title">${title}</h2><button type="button" class="quiet icon" data-act="close-modal" aria-label="Đóng">${icon("close", 18)}</button></div><div class="dialogbody">${body}</div>${footer ? `<div class="dialogfoot">${footer}</div>` : ""}`;
  d.showModal();
  init3DEffects(d);
}
function closeModal() {
  const d = $("#dialog");
  if (d?.open) d.close();
  if (d) d.innerHTML = "";
}
let _confirmCb = null;
function confirmBox(title, desc, yesText, cb) {
  _confirmCb = cb;
  modal(title, `<p style="margin:0;line-height:1.75;color:var(--slate-700);">${e(desc)}</p>`,
    `<button type="button" data-act="close-modal">Hủy</button><button type="button" class="primary" data-act="confirm-yes">${e(yesText)}</button>`, 480);
}
function stripHTML(html) { const d = document.createElement("div"); d.innerHTML = String(html); return d.textContent.trim(); }
function downloadFile(content, filename, mime = "text/plain;charset=utf-8") {
  const blob = new Blob([content], { type: mime });
  const url = URL.createObjectURL(blob);
  const a = document.createElement("a");
  a.href = url; a.download = filename; a.click();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}
function exportCSV() {
  if (!savedTables.length) return toast("Chưa có bảng dữ liệu để xuất CSV.");
  const csv = "\uFEFF" + savedTables.map((t) =>
    [[t.title], t.headers.map((h) => h.replace(/^~/, "")), ...t.rows]
      .map((row) => row.map((cell) => '"' + String(cell ?? "").replace(/"/g, '""') + '"').join(","))
      .join("\r\n")
  ).join("\r\n\r\n");
  downloadFile(csv, `seventeen-${page}-${todayISO()}.csv`, "text/csv;charset=utf-8");
  toast("Đã xuất file CSV (hỗ trợ tiếng Việt chuẩn Excel).");
}
function printDocument(html = lastPrint, actorName = "", approverName = "") {
  const u = currentUser();
  $("#printarea").innerHTML = html + `<div class="signature"><div>Người lập phiếu<br><br><br>${e(actorName || u?.name || storeCfg().name)}</div><div>Quản lý duyệt xác nhận<br><br><br>${e(approverName || "______________________")}</div></div>`;
  window.print();
}

function init3DEffects(scope = document) {
  const reduced = window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  if (reduced) return;

  scope.querySelectorAll(".tilt-3d, .hero-3d-card, .login-3d-card").forEach((card) => {
    if (card.dataset.bound3d) return;
    card.dataset.bound3d = "1";
    if (!card.querySelector(".glare-layer")) {
      const g = document.createElement("div");
      g.className = "glare-layer";
      card.appendChild(g);
    }
    const maxAngle = card.classList.contains("login-3d-card") ? 9 : 6;
    card.addEventListener("mousemove", (ev) => {
      const r = card.getBoundingClientRect();
      const px = (ev.clientX - r.left) / r.width;
      const py = (ev.clientY - r.top) / r.height;
      const rotY = (px - 0.5) * (maxAngle * 2);
      const rotX = (0.5 - py) * (maxAngle * 2);
      card.style.transform = `perspective(1000px) rotateX(${rotX.toFixed(2)}deg) rotateY(${rotY.toFixed(2)}deg) translateY(-4px)`;
      card.style.setProperty("--glare-x", `${(px * 100).toFixed(1)}%`);
      card.style.setProperty("--glare-y", `${(py * 100).toFixed(1)}%`);
    });
    card.addEventListener("mouseleave", () => { card.style.transform = ""; });
  });

  const stage = scope.querySelector("#product-3d-stage");
  if (stage && !stage.dataset.bound3d) {
    stage.dataset.bound3d = "1";
    if (!stage.querySelector(".glare-layer")) {
      const g = document.createElement("div");
      g.className = "glare-layer";
      stage.appendChild(g);
    }
    stage.addEventListener("mousemove", (ev) => {
      const r = stage.getBoundingClientRect();
      const px = (ev.clientX - r.left) / r.width;
      const py = (ev.clientY - r.top) / r.height;
      stage.style.setProperty("--glare-x", `${(px * 100).toFixed(1)}%`);
      stage.style.setProperty("--glare-y", `${(py * 100).toFixed(1)}%`);
      stage.style.setProperty("--zoom-x", `${(px * 100).toFixed(1)}%`);
      stage.style.setProperty("--zoom-y", `${(py * 100).toFixed(1)}%`);
      if (!stage.classList.contains("is-zoomed") && !stage.classList.contains("is-auto-3d")) {
        stage.style.transform = `rotateX(${((0.5 - py) * 18).toFixed(2)}deg) rotateY(${((px - 0.5) * 24).toFixed(2)}deg) scale(1.02)`;
      }
    });
    stage.addEventListener("mouseleave", () => {
      if (!stage.classList.contains("is-auto-3d")) stage.style.transform = "";
    });
  }
}

// ============================================================================
// 1. INTERNAL LOGIN SCREEN (NO CUSTOMER STOREFRONT TAB)
// ============================================================================
function renderLoginPortal() {
  page = "login";
  history.replaceState(null, "", "#login");
  const cfg = storeCfg();

  $("#root").innerHTML = `
  <div class="login-screen">
    <div class="login-shell">
      <div class="login-showcase">
        <div class="row">
          <div class="brand-seal">${cfg.shortCode}</div>
          <div>
            <div style="font-family:var(--font-serif);font-size:1.38rem;font-weight:700;line-height:1.1;">${e(cfg.name)}</div>
            <div style="font-size:0.66rem;letter-spacing:0.15em;color:var(--gold-300);text-transform:uppercase;">VÀNG BẠC • ĐÁ QUÝ • KIM HOÀN</div>
          </div>
        </div>

        <div>
          <span class="kicker" style="color:var(--gold-300);">HỆ THỐNG QUẢN LÝ NỘI BỘ</span>
          <h1>Quản trị <em>Vàng Bạc &amp; Đá Quý</em> minh bạch từng chứng từ.</h1>
          <p>Phân quyền rõ ràng 3 vai trò: <strong>Quản lý</strong> xem, duyệt phiếu và cấp phát quyền (không lập/sửa phiếu để quy trách nhiệm); <strong>NV Bán hàng</strong> lập phiếu bán &amp; dịch vụ; <strong>NV Kho</strong> lập phiếu mua &amp; kiểm kê; cả 3 vai trò đều tra cứu đầy đủ.</p>
        </div>

        <div class="login-3d-stage">
          <div class="login-3d-card">
            <div class="diamond-3d-scene" style="top:-16px;right:16px;width:44px;height:44px;" aria-hidden="true">
              <div class="diamond-3d-spin">
                <div class="diamond-3d-facet"></div>
                <div class="diamond-3d-facet"></div>
                <div class="diamond-3d-facet"></div>
              </div>
            </div>
            <div class="login-3d-frame">
              <img src="${prodImgSrc("ring-solitaire.jpg")}" alt="${e(cfg.name)}">
              <div class="login-3d-caption">
                <div style="font-size:0.68rem;letter-spacing:0.14em;color:var(--gold-200);text-transform:uppercase;font-weight:600;">SE104.R11 · NHÓM 17</div>
                <div style="font-family:var(--font-serif);font-size:1.34rem;font-weight:600;color:#fffdf8;">${e(cfg.name)} — Tách bạch lập &amp; duyệt chứng từ</div>
              </div>
            </div>
          </div>
        </div>

        <div style="font-size:0.75rem;color:#9da8bd;">${e(cfg.address)} &nbsp;•&nbsp; ${e(cfg.phone)}</div>
      </div>

      <div class="login-form-side">
        <span class="badge dark" style="align-self:flex-start;margin-bottom:12px;">${icon("shield", 13)} Cổng đăng nhập nội bộ</span>
        <h2 style="font-size:1.95rem;color:var(--obsidian);margin-bottom:4px;">Đăng nhập hệ thống</h2>
        <p class="sub" style="margin:0 0 18px;">Dành cho Quản lý cửa hàng, Nhân viên bán hàng và Nhân viên kho.</p>
        <form id="staff-login-form" novalidate>
          <div id="staff-auth-err" class="errorbox hidden"></div>
          <div class="stack" style="gap:12px;">
            ${field('Tên đăng nhập <span class="req">*</span>', "st-user", inp("st-user", "text", "", 'required autofocus placeholder="admin, nhanvien hoặc kho"'))}
            ${field('Mật khẩu <span class="req">*</span>', "st-pass", `<div class="password-wrap">${inp("st-pass", "password", "", 'required placeholder="Nhập mật khẩu"')}<button type="button" data-toggle-pw="st-pass">Hiện</button></div>`)}
            <button type="submit" class="primary" style="width:100%;padding:12px;margin-top:2px;">Đăng nhập hệ thống quản lý</button>
          </div>
        </form>
        <div style="margin:20px 0 8px;text-align:center;font-size:0.72rem;letter-spacing:0.1em;color:var(--slate-500);font-weight:700;">HOẶC VÀO NHANH THEO VAI TRÒ ĐỂ KIỂM THỬ</div>
        <div class="demo-role-grid">
          <button type="button" class="demo-role-btn" data-staff-demo="admin"><strong>Quản lý</strong><small>Xem, Duyệt &amp; Cấp quyền</small></button>
          <button type="button" class="demo-role-btn" data-staff-demo="nhanvien"><strong>NV Bán hàng</strong><small>Lập Bán &amp; Dịch vụ</small></button>
          <button type="button" class="demo-role-btn" data-staff-demo="kho"><strong>NV Kho</strong><small>Lập Mua &amp; Kiểm kê</small></button>
        </div>
        <div class="notice neutral" style="margin-top:15px;font-size:0.77rem;">
          <div><strong>Tài khoản mẫu:</strong> <code>admin / admin123</code> · <code>nhanvien / nhanvien123</code> · <code>kho / kho123</code></div>
        </div>
      </div>
    </div>
  </div>`;
  init3DEffects();
}

// ============================================================================
// 2. ADMIN STUDIO SHELL & STRICT ROLE NAVIGATION
// ============================================================================
const HEADINGS = {
  home: ["Tổng quan hoạt động", "Theo dõi tình hình kinh doanh, chứng từ chờ duyệt, tiến độ dịch vụ và tồn kho."],
  approvals: ["Duyệt chứng từ & Quy trách nhiệm", "Quản lý kiểm tra, duyệt xác nhận hoặc từ chối (kèm lý do) các phiếu do nhân viên lập — không can thiệp sửa nội dung phiếu."],
  sales: ["Phiếu bán hàng", "Tra cứu hóa đơn bán hàng theo mã phiếu, khách hàng, SĐT, ngày lập và trạng thái duyệt."],
  purchases: ["Phiếu mua hàng", "Tra cứu và theo dõi các lô nhập vàng bạc đá quý từ nhà cung cấp."],
  services: ["Phiếu dịch vụ", "Quản lý tiếp nhận yêu cầu kim hoàn, trả trước và lịch sử thu tiền nhiều đợt."],
  status: ["Tình trạng dịch vụ", "Theo dõi lịch hẹn bàn giao từng hạng mục dịch vụ và truy vết lịch sử cập nhật."],
  stock: ["Tra cứu Sản phẩm tồn kho", "Tra cứu số lượng tồn hiện tại (Tồn đầu + Tổng mua − Tổng bán) — mở cho mọi vai trò."],
  customers: ["Tra cứu Khách hàng & Lịch sử giao dịch", "Tìm khách hàng theo tên hoặc SĐT (có/không dấu cách) và xem toàn bộ phiếu mua & dịch vụ liên quan."],
  audit: ["Kiểm kê kho", "Đối chiếu tồn hệ thống theo mốc ngày kiểm kê và tồn thực tế; Quản lý độc lập duyệt xác nhận."],
  products: ["Danh mục Sản phẩm", "Tra cứu 19 thiết kế vàng bạc đá quý, ảnh studio 3D, đơn giá mua và giá bán niêm yết."],
  suppliers: ["Danh mục Nhà cung cấp", "Tra cứu đối tác cung ứng vàng bạc đá quý và thông tin liên hệ."],
  catalog: ["Danh mục Dịch vụ", "Tra cứu tên dịch vụ kim hoàn và đơn giá cơ bản."],
  "inventory-report": ["Báo cáo Tồn kho theo tháng", "Tổng hợp tồn đầu, mua vào, bán ra, tồn cuối và quản lý trạng thái kỳ kế toán."],
  "revenue-report": ["Báo cáo Doanh thu theo tháng", "Tách bạch Doanh thu bán hàng và Doanh thu dịch vụ theo tiền thực thu (loại trừ phiếu bị từ chối)."],
  permissions: ["Cấp phát quyền & Quản lý Tài khoản", "Quản lý tạo tài khoản nhân viên, phân vai trò và cấp/thu hồi từng quyền chi tiết. Quản lý luôn bị khóa quyền lập/sửa phiếu."],
  settings: ["Thiết lập Quy định & Sao lưu", "Cấu hình tỷ lệ trả trước, loại sản phẩm, ĐVT, sao lưu/phục hồi JSON và nhật ký thao tác."],
};

function navigate(dest) {
  if (formDraft && page.startsWith("new-") && dest !== page) {
    return confirmBox("Rời khỏi phiếu đang lập?", "Dữ liệu chưa lưu trên phiếu sẽ bị hủy.", "Rời khỏi", () => {
      formDraft = null;
      closeModal();
      route(dest);
    });
  }
  route(dest);
}

function route(dest) {
  if (dest === "login") return renderLoginPortal();
  const u = currentUser();
  if (!u) { pendingPage = dest; return renderLoginPortal(); }

  // Chặn tuyệt đối đường dẫn lập phiếu nếu không có quyền (đặc biệt chặn cứng Quản lý)
  if (dest === "new-sales" && !requirePerm("createSale", "Chỉ Nhân viên bán hàng (được cấp quyền) mới được lập Phiếu bán hàng.")) return;
  if (dest === "new-purchases" && !requirePerm("createPurchase", "Chỉ Nhân viên kho (được cấp quyền) mới được lập Phiếu mua hàng.")) return;
  if (dest === "new-services" && !requirePerm("createService", "Chỉ Nhân viên bán hàng (được cấp quyền) mới được lập Phiếu dịch vụ.")) return;
  if (dest === "approvals" && !requirePerm("approveVouchers", "Chức năng Duyệt phiếu chỉ dành cho Quản lý (hoặc tài khoản được cấp quyền duyệt).")) return;
  if ((dest === "inventory-report" || dest === "revenue-report") && !requirePerm("viewReports", "Tài khoản của bạn chưa được cấp quyền xem Báo cáo.")) return;
  if (dest === "permissions" && !requirePerm("manageUsers", "Chỉ Quản lý mới được cấp phát quyền và quản lý tài khoản.")) return;
  if (dest === "settings" && !requirePerm("manageSettings", "Chỉ Quản lý mới được thay đổi quy định hệ thống.")) return;

  page = dest;
  if (!dest.startsWith("new-")) formDraft = null;
  history.replaceState(null, "", "#" + dest);
  renderAdmin();
  window.scrollTo(0, 0);
}

function adminShell(content) {
  const u = currentUser();
  const pendingAll = pendingApprovalCount("all");
  const pendingSvcLines = db.services.filter((s) => !isRejected(s)).flatMap((s) => s.lines).filter((l) => l.status === "Chưa giao").length;

  // Header primary CTA phù hợp đúng vai trò (Quản lý: Duyệt phiếu; Bán hàng: Lập phiếu bán; Kho: Lập phiếu mua)
  let topCta = "";
  if (can("approveVouchers")) {
    topCta = `<button type="button" class="btn btn-primary btn-sm" data-go="approvals">${icon("shield", 14)} Duyệt phiếu${pendingAll ? ` (${pendingAll})` : ""}</button>`;
  } else if (can("createSale")) {
    topCta = `<button type="button" class="btn btn-primary btn-sm" data-go="new-sales">${icon("plus", 14)} Lập phiếu bán</button>`;
  } else if (can("createPurchase")) {
    topCta = `<button type="button" class="btn btn-primary btn-sm" data-go="new-purchases">${icon("plus", 14)} Lập phiếu mua</button>`;
  }

  // Menu nghiệp vụ riêng theo quyền lập phiếu của vai trò
  const opsItems = [];
  if (can("createSale")) opsItems.push(["sales", "Phiếu bán hàng", "receipt", 0]);
  if (can("createService")) {
    opsItems.push(["services", "Phiếu dịch vụ", "tool", 0]);
    opsItems.push(["status", "Tình trạng dịch vụ", "clock", pendingSvcLines]);
  }
  if (can("createPurchase")) opsItems.push(["purchases", "Phiếu mua hàng", "bag", 0]);
  if (can("createAudit")) opsItems.push(["audit", "Kiểm kê kho", "checklist", 0]);

  const opsLabel = u.role === "kho" ? "Nghiệp vụ kho" : u.role === "staff" ? "Bán hàng & Dịch vụ" : "Nghiệp vụ được cấp";
  const opsActive = opsItems.some(([id]) => page === id || page === "new-" + id);
  const opsNav = opsItems.length ? `
    <details class="nav-dropdown ${opsActive ? "is-active" : ""}">
      <summary>${icon(u.role === "kho" ? "box" : "receipt", 16)} ${opsLabel} ${icon("down", 13)}</summary>
      <div class="nav-popover">
        ${opsItems.map(([id, label, ic, count]) => `<a href="#${id}" data-go="${id}" ${page === id || page === "new-" + id ? 'aria-current="page"' : ""}>${icon(ic, 16)}<span>${label}</span>${count ? `<span class="nav-pill">${count}</span>` : ""}</a>`).join("")}
      </div>
    </details>` : "";

  // Menu Duyệt phiếu trực tiếp trên thanh điều hướng cho Quản lý (hoặc người được cấp quyền duyệt)
  const approveNav = can("approveVouchers")
    ? `<a class="studio-navlink ${page === "approvals" ? "is-active" : ""}" href="#approvals" data-go="approvals">${icon("shield", 16)} Duyệt phiếu${pendingAll ? `<span class="nav-pill" style="margin-left:4px;background:var(--gold-500);color:#fff;">${pendingAll}</span>` : ""}</a>`
    : "";

  // Menu TRA CỨU — AI CŨNG LÀM ĐƯỢC ("tra cứu là ai cx lm đc")
  const lookupItems = [
    ["stock", "Tra cứu tồn kho", "box"],
    ["customers", "Tra cứu khách hàng", "users"],
    ["sales", can("createSale") ? "Tra cứu phiếu bán" : "Phiếu bán hàng (Chỉ xem)", "receipt"],
    ["purchases", can("createPurchase") ? "Tra cứu phiếu mua" : "Phiếu mua hàng (Chỉ xem)", "bag"],
    ["services", can("createService") ? "Tra cứu phiếu dịch vụ" : "Phiếu dịch vụ (Chỉ xem)", "tool"],
    ["status", "Tình trạng dịch vụ", "clock"],
    ["audit", can("createAudit") ? "Tra cứu kiểm kê kho" : "Kiểm kê kho (Chỉ xem)", "checklist"],
  ];
  const lookupIds = ["stock", "customers", "sales", "purchases", "services", "status", "audit"];
  const lookupActive = !opsActive && lookupIds.includes(page);
  const lookupNav = `
    <details class="nav-dropdown ${lookupActive ? "is-active" : ""}">
      <summary>${icon("search", 16)} Tra cứu ${icon("down", 13)}</summary>
      <div class="nav-popover" style="min-width:255px;">
        ${lookupItems.map(([id, label, ic]) => `<a href="#${id}" data-go="${id}" ${page === id ? 'aria-current="page"' : ""}>${icon(ic, 16)}<span>${label}</span></a>`).join("")}
      </div>
    </details>`;

  // Menu DANH MỤC — ai cũng tra cứu được; chỉ người có quyền manageCatalog mới thêm/sửa
  const catIds = ["products", "suppliers", "catalog"];
  const catNav = `
    <details class="nav-dropdown ${catIds.includes(page) ? "is-active" : ""}">
      <summary>${icon("diamond", 16)} Danh mục ${icon("down", 13)}</summary>
      <div class="nav-popover">
        <a href="#products" data-go="products" ${page === "products" ? 'aria-current="page"' : ""}>${icon("diamond", 16)}<span>Sản phẩm</span></a>
        <a href="#suppliers" data-go="suppliers" ${page === "suppliers" ? 'aria-current="page"' : ""}>${icon("truck", 16)}<span>Nhà cung cấp</span></a>
        <a href="#catalog" data-go="catalog" ${page === "catalog" ? 'aria-current="page"' : ""}>${icon("book", 16)}<span>Danh mục dịch vụ</span></a>
      </div>
    </details>`;

  // Menu QUẢN TRỊ — chỉ hiện các mục tài khoản hiện tại có quyền
  const adminItems = [];
  if (can("manageUsers")) adminItems.push(["permissions", "Cấp phát quyền & Tài khoản", "key"]);
  if (can("viewReports")) {
    adminItems.push(["inventory-report", "Báo cáo tồn kho", "chart"]);
    adminItems.push(["revenue-report", "Báo cáo doanh thu", "wallet"]);
  }
  if (can("manageSettings")) adminItems.push(["settings", "Quy định & Sao lưu", "settings"]);
  const adminNav = adminItems.length ? `
    <details class="nav-dropdown ${adminItems.some(([id]) => page === id) ? "is-active" : ""}">
      <summary>${icon("settings", 16)} Quản trị ${icon("down", 13)}</summary>
      <div class="nav-popover" style="min-width:255px;">
        ${adminItems.map(([id, label, ic]) => `<a href="#${id}" data-go="${id}" ${page === id ? 'aria-current="page"' : ""}>${icon(ic, 16)}<span>${label}</span></a>`).join("")}
      </div>
    </details>` : "";

  return `
  <div class="studio-app">
    <header class="studio-header">
      <div class="studio-masthead">
        <a href="#home" data-go="home" class="studio-brand">
          <div class="brand-seal" style="width:36px;height:36px;font-size:0.95rem;">${STORE_INFO.shortCode}</div>
          <span><b>${e(storeCfg().name)}</b><small>HỆ THỐNG QUẢN LÝ VÀNG BẠC ĐÁ QUÝ</small></span>
        </a>
        <div class="studio-account">
          ${topCta}
          <div class="studio-avatar">${e(u.initials || "NV")}</div>
          <div>
            <div style="font-weight:700;line-height:1.2;">${e(u.name)}</div>
            <div style="font-size:0.7rem;color:var(--gold-300);">${e(u.id)} · ${e(ROLE_LABELS[u.role] || u.role)}</div>
          </div>
          <button type="button" class="btn btn-ghost-light btn-sm" data-act="switch-portal">Đổi tài khoản</button>
          <button type="button" class="btn btn-ghost-light btn-sm" data-act="staff-logout">${icon("logout", 14)} Đăng xuất</button>
        </div>
      </div>
      <nav class="studio-nav" aria-label="Điều hướng quản trị">
        <a class="studio-navlink ${page === "home" ? "is-active" : ""}" href="#home" data-go="home">${icon("home", 16)} Tổng quan</a>
        ${approveNav}
        ${opsNav}
        ${lookupNav}
        ${catNav}
        ${adminNav}
        <span class="nav-date">${icon("calendar", 14)} ${fmtDate(todayISO())}</span>
      </nav>
    </header>
    <main class="studio-main">${content}</main>
  </div>`;
}

function pageHead(title, sub, actions = "", kicker = "SEVENTEEN JEWELLERS") {
  return `<div class="pagehead"><div><div class="kicker">${kicker}</div><h1>${title}</h1><p>${sub}</p></div><div class="actions">${actions}</div></div>`;
}

function renderAdmin() {
  savedTables = [];
  let content = "";
  if (page === "home") content = renderDashboard();
  else if (page === "approvals") content = renderApprovalsPage();
  else if (["sales", "purchases", "services"].includes(page)) content = renderReceiptsPage(page);
  else if (page.startsWith("new-")) content = renderTransactionForm(page.slice(4));
  else if (["products", "suppliers", "catalog", "stock"].includes(page)) content = renderMasterPage(page);
  else if (page === "customers") content = renderCustomersPage();
  else if (page === "status") content = renderStatusPage();
  else if (page === "audit") content = renderAuditPage();
  else if (page.endsWith("-report")) content = renderReportPage(page);
  else if (page === "permissions") content = renderPermissionsPage();
  else if (page === "settings") content = renderSettingsPage();
  else { page = "home"; content = renderDashboard(); }

  $("#root").innerHTML = adminShell(content);
  if (["products", "suppliers", "catalog", "stock"].includes(page)) filterMaster();
  if (["sales", "purchases", "services"].includes(page)) filterReceipts();
  if (page === "customers") filterCustomers();
  if (page === "status") filterStatus();
  if (page.startsWith("new-")) renderVoucherLines();
  if (page === "audit" && can("createAudit")) renderAuditRows();
}

// ============================================================================
// 3. ROLE-TAILORED DASHBOARD
// ============================================================================
function dailyStats() {
  const td = todayISO();
  return Array.from({ length: chartDays }, (_, i) => {
    const day = addDays(td, -(chartDays - 1) + i);
    const sale = db.sales.filter((r) => r.day === day && isApproved(r)).reduce((s, r) => s + voucherTotal(r), 0);
    const service = db.collections.filter((c) => {
      const sv = db.services.find((x) => x.id === c.service);
      return c.day === day && sv && isApproved(sv);
    }).reduce((s, c) => s + c.amount, 0);
    return { day, sale, service };
  });
}

function renderRevenueChart() {
  const days = dailyStats();
  const maxVal = Math.max(10000000, ...days.map((d) => d.sale + d.service));
  const step = Math.ceil(maxVal / 4000000) * 1000000;
  const high = step * 4;
  const w = 720, h = 230, left = 54, base = 192, cw = 640 / days.length;
  let svg = `<svg class="chart-svg" viewBox="0 0 ${w} ${h}" role="img" aria-label="Biểu đồ doanh thu ${chartDays} ngày">`;
  for (let i = 0; i <= 4; i++) {
    const y = base - i * 40;
    svg += `<line x1="${left}" y1="${y}" x2="704" y2="${y}" stroke="#ece3d3" stroke-dasharray="${i ? "3 4" : "0"}"/>
      <text x="46" y="${y + 4}" text-anchor="end" font-size="11" fill="#667185">${i ? num((i * step) / 1000000) + " tr" : "0"}</text>`;
  }
  days.forEach((d, i) => {
    const x = left + cw * i + cw * 0.26;
    const bw = Math.min(34, cw * 0.48);
    const a = (d.sale / high) * 160;
    const b = (d.service / high) * 160;
    svg += `<g><title>${fmtDate(d.day)} · Bán hàng: ${money(d.sale)} · Dịch vụ: ${money(d.service)}</title>
      <rect x="${x}" y="${base - a}" width="${bw}" height="${a}" rx="4" fill="${i === days.length - 1 ? "#b28222" : "#d8b56a"}"/>
      <rect x="${x}" y="${base - a - b}" width="${bw}" height="${b}" rx="3" fill="#263042"/>
      <text x="${x + bw / 2}" y="214" text-anchor="middle" font-size="11" fill="#667185">${d.day.slice(8)}/${d.day.slice(5, 7)}</text>
    </g>`;
  });
  return svg + "</svg>";
}

function renderDashboard() {
  const u = currentUser();
  const cfg = storeCfg();
  const td = todayISO(), ym = td.slice(0, 7);
  const mSales = db.sales.filter((r) => r.day.startsWith(ym) && isApproved(r));
  const mCol = db.collections.filter((c) => {
    const sv = db.services.find((x) => x.id === c.service);
    return c.day.startsWith(ym) && sv && isApproved(sv);
  });
  const income = mSales.reduce((s, r) => s + voucherTotal(r), 0) + mCol.reduce((s, c) => s + c.amount, 0);
  const todaySales = mSales.filter((r) => r.day === td);
  const waitingSvc = db.services.filter((s) => !isVoid(s) && !isServiceComplete(s));
  const lowStock = db.products.filter((p) => p.active && stockOf(p.id) <= cfg.minStockWarn);
  const pendingAll = pendingApprovalCount("all");
  const pendingSales = pendingApprovalCount("sales");
  const pendingPurchases = pendingApprovalCount("purchases");
  const pendingServices = pendingApprovalCount("services");
  const pendingAudits = pendingApprovalCount("audits");
  const mPurchases = db.purchases.filter((r) => r.day.startsWith(ym) && !isVoid(r));
  const stockCapital = db.products.filter((p) => p.active).reduce((s, p) => s + stockOf(p.id) * p.buy, 0);

  const recent = [
    ...db.sales.map((s) => ({ ...s, kind: "sales", label: "Bán hàng" })),
    ...db.services.map((s) => ({ ...s, kind: "services", label: "Dịch vụ" })),
    ...db.purchases.map((p) => ({ ...p, customer: getSupplier(p.supplier)?.name || p.supplier, kind: "purchases", label: "Mua hàng" })),
  ].sort((a, b) => b.day.localeCompare(a.day) || b.id.localeCompare(a.id)).slice(0, 6);

  const pendingLines = db.services.filter((s) => !isRejected(s)).flatMap((s) => s.lines.map((l, idx) => ({ l, s, idx })))
    .filter((x) => x.l.status === "Chưa giao")
    .sort((a, b) => a.l.due.localeCompare(b.l.due)).slice(0, 4);

  // Ô hành động bên phải đổi theo đúng vai trò — KHÔNG hiện nút lập phiếu cho người không có quyền!
  let rightCard = "";
  if (u.role === "manager") {
    rightCard = `
      <section class="desk-create">
        <div class="kicker">GIÁM SÁT, DUYỆT PHIẾU &amp; CẤP QUYỀN</div>
        <a href="#approvals" data-go="approvals" class="create-row">
          <span class="create-icon">${icon("shield", 20)}</span>
          <span><strong>Duyệt phiếu đang chờ (${pendingAll} phiếu)</strong><small>${pendingSales} bán · ${pendingPurchases} mua · ${pendingServices} dịch vụ · ${pendingAudits} kiểm kê</small></span>
          <span class="create-plus">${badge(pendingAll ? pendingAll + " chờ" : "Đã sạch", pendingAll ? "amber" : "green")}</span>
        </a>
        <a href="#permissions" data-go="permissions" class="create-row">
          <span class="create-icon">${icon("key", 20)}</span>
          <span><strong>Cấp phát quyền &amp; Tài khoản</strong><small>Phân vai trò, cấp/thu hồi quyền chi tiết cho ${db.accounts.length} nhân sự</small></span>
          <span class="create-plus">${icon("settings", 17)}</span>
        </a>
        <a href="#stock" data-go="stock" class="create-row">
          <span class="create-icon">${icon("search", 20)}</span>
          <span><strong>Tra cứu tồn kho &amp; Chứng từ</strong><small>Quản lý chỉ xem &amp; duyệt, không lập/sửa nội dung phiếu</small></span>
          <span class="create-plus">${icon("search", 17)}</span>
        </a>
      </section>`;
  } else if (u.role === "kho") {
    rightCard = `
      <section class="desk-create">
        <div class="kicker">TÁC VỤ NGHIỆP VỤ KHO</div>
        ${can("createPurchase") ? `<a href="#new-purchases" data-go="new-purchases" class="create-row">
          <span class="create-icon">${icon("bag", 20)}</span>
          <span><strong>Lập phiếu mua hàng</strong><small>Nhập lô hàng từ nhà cung cấp, cập nhật tăng tồn kho</small></span>
          <span class="create-plus">${icon("plus", 18)}</span>
        </a>` : ""}
        ${can("createAudit") ? `<a href="#audit" data-go="audit" class="create-row">
          <span class="create-icon">${icon("checklist", 20)}</span>
          <span><strong>Lập phiếu kiểm kê kho</strong><small>Đối chiếu tồn hệ thống theo ngày &amp; gửi Quản lý duyệt</small></span>
          <span class="create-plus">${icon("plus", 18)}</span>
        </a>` : ""}
        <a href="#stock" data-go="stock" class="create-row">
          <span class="create-icon">${icon("search", 20)}</span>
          <span><strong>Tra cứu tồn kho hiện tại</strong><small>Kiểm tra nhanh mã sản phẩm sắp hết để nhập bổ sung</small></span>
          <span class="create-plus">${icon("search", 17)}</span>
        </a>
      </section>`;
  } else {
    rightCard = `
      <section class="desk-create">
        <div class="kicker">TÁC VỤ QUẦY BÁN HÀNG</div>
        ${can("createSale") ? `<a href="#new-sales" data-go="new-sales" class="create-row">
          <span class="create-icon">${icon("receipt", 20)}</span>
          <span><strong>Lập phiếu bán hàng</strong><small>Tự tính giá bán theo loại, hiển thị tồn kho trực tiếp</small></span>
          <span class="create-plus">${icon("plus", 18)}</span>
        </a>` : ""}
        ${can("createService") ? `<a href="#new-services" data-go="new-services" class="create-row">
          <span class="create-icon">${icon("tool", 20)}</span>
          <span><strong>Lập phiếu dịch vụ</strong><small>Tiếp nhận gia công / sửa chữa, kiểm tra trả trước tối thiểu</small></span>
          <span class="create-plus">${icon("plus", 18)}</span>
        </a>` : ""}
        <a href="#stock" data-go="stock" class="create-row">
          <span class="create-icon">${icon("search", 20)}</span>
          <span><strong>Tra cứu tồn kho &amp; Giá bán</strong><small>Xem tồn kho &amp; hình ảnh 3D sản phẩm trực tiếp tại quầy</small></span>
          <span class="create-plus">${icon("search", 17)}</span>
        </a>
      </section>`;
  }

  // Hero sheet bên trái phù hợp vai trò
  const leftSheet = u.role === "kho" ? `
    <section class="revenue-sheet">
      <div class="sheet-label"><span>TỔNG QUAN KHO HÀNG THÁNG ${ym.slice(5)} / ${ym.slice(0, 4)}</span><span>Kỳ: ${getPeriodStatus(ym)}</span></div>
      <div style="color:#cfd6e3;font-size:0.86rem;">Tổng giá trị vốn tồn kho hiện hành (${db.products.filter((p) => p.active).length} sản phẩm đang kinh doanh)</div>
      <strong class="revenue-number mono">${money(stockCapital)}</strong>
      <div class="revenue-sheet-foot">
        <span>${icon("bag", 15)} ${mPurchases.length} phiếu mua hàng trong tháng</span>
        <span>${icon("checklist", 15)} ${pendingAudits} phiếu kiểm kê chờ Quản lý duyệt</span>
      </div>
      <div class="sheet-jewel">${icon("box", 130)}</div>
    </section>` : `
    <section class="revenue-sheet">
      <div class="sheet-label"><span>DOANH THU THÁNG ${ym.slice(5)} / ${ym.slice(0, 4)}</span><span>Kỳ: ${getPeriodStatus(ym)}</span></div>
      <div style="color:#cfd6e3;font-size:0.86rem;">Tổng doanh thu đã duyệt (chỉ tính phiếu bán &amp; dịch vụ Đã duyệt — loại trừ Chờ duyệt / Từ chối / Đã hủy)</div>
      <strong class="revenue-number mono">${money(income)}</strong>
      <div class="revenue-sheet-foot">
        <span>${icon("receipt", 15)} ${mSales.length} phiếu bán đã duyệt trong tháng</span>
        <span>${icon("tool", 15)} ${mCol.length} lượt thu dịch vụ đã duyệt</span>
      </div>
      <div class="sheet-jewel">${icon("diamond", 130)}</div>
    </section>`;

  const roleDesc = u.role === "manager"
    ? "Quản lý chỉ xem, tra cứu, duyệt/từ chối chứng từ, xem báo cáo và cấp phát quyền — không trực tiếp lập hoặc sửa phiếu để đảm bảo quy trách nhiệm."
    : u.role === "kho"
    ? "Thực hiện lập phiếu mua hàng, kiểm kê kho và tra cứu tồn kho / chứng từ toàn hệ thống."
    : "Thực hiện lập phiếu bán hàng, phiếu dịch vụ, theo dõi bàn giao và tra cứu tồn kho / khách hàng.";

  return `
    ${pageHead(`Xin chào, ${e(u.name)}`, roleDesc, "", ROLE_LABELS[u.role].toUpperCase())}
    <div class="desk-hero">${leftSheet}${rightCard}</div>

    <div class="desk-ribbon">
      <a href="#${can("approveVouchers") ? "approvals" : "sales"}" data-go="${can("approveVouchers") ? "approvals" : "sales"}" class="ribbon-card">
        <span class="ribbon-icon">${icon(can("approveVouchers") ? "shield" : "receipt", 20)}</span>
        <div><span>${can("approveVouchers") ? "Chứng từ chờ duyệt" : "Bán hàng hôm nay"}</span><b>${can("approveVouchers") ? pendingAll + " phiếu" : todaySales.length + " phiếu"}</b><small>${can("approveVouchers") ? "Bán · Mua · Dịch vụ · Kiểm kê" : money(todaySales.reduce((s, r) => s + voucherTotal(r), 0))}</small></div>
      </a>
      <a href="#purchases" data-go="purchases" class="ribbon-card">
        <span class="ribbon-icon">${icon("bag", 20)}</span>
        <div><span>Phiếu mua hàng (T${ym.slice(5)})</span><b>${mPurchases.length} phiếu</b><small>${pendingPurchases} phiếu chờ duyệt</small></div>
      </a>
      <a href="#status" data-go="status" class="ribbon-card">
        <span class="ribbon-icon">${icon("clock", 20)}</span>
        <div><span>Dịch vụ chưa bàn giao</span><b>${waitingSvc.length} phiếu</b><small>${pendingServices} phiếu chờ duyệt</small></div>
      </a>
      <a href="#stock" data-go="stock" class="ribbon-card">
        <span class="ribbon-icon">${icon("box", 20)}</span>
        <div><span>Sản phẩm sắp hết</span><b>${lowStock.length} mã</b><small>Tồn kho ≤ ${cfg.minStockWarn}</small></div>
      </a>
    </div>

    <div class="desk-2col">
      <section class="card">
        <div class="cardhead"><h2>Chứng từ gần nhất</h2><button type="button" class="link" data-go="sales">Tra cứu tất cả →</button></div>
        ${recent.map((r) => `
          <button type="button" class="ledger-row" data-detail="${r.kind}:${r.id}">
            <span class="ribbon-icon" style="width:36px;height:36px;">${icon(r.kind === "sales" ? "receipt" : r.kind === "services" ? "tool" : "bag", 17)}</span>
            <div style="min-width:0;"><strong>${e(r.customer)}</strong><div class="sub">${r.id} · ${fmtDate(r.day)} · Lập: ${e(r.actorName || accountNameById(r.actor))}</div></div>
            ${badge(r.label, r.kind === "purchases" ? "gray" : "")}
            ${statusBadge(r.approvalStatus)}
            <strong class="ledger-amount">${money(voucherTotal(r))}</strong>
          </button>`).join("")}
      </section>
      <section class="card">
        <div class="cardhead"><h2>Lịch bàn giao dịch vụ sắp tới</h2><button type="button" class="link" data-go="status">Bảng tiến độ →</button></div>
        ${pendingLines.length ? pendingLines.map(({ l, s }) => `
          <button type="button" class="ledger-row" data-detail="services:${s.id}">
            <span class="badge ${l.due < td ? "red" : l.due === td ? "amber" : "blue"}">${fmtDate(l.due)}</span>
            <div style="flex:1;min-width:0;"><strong>${e(s.customer)}</strong><div class="sub">${e(l.name)} · ${s.id}</div></div>
            ${l.due < td ? badge("Quá hẹn", "red") : l.due === td ? badge("Hôm nay", "amber") : badge("Sắp tới", "gray")}
          </button>`).join("") : `<div class="pad sub">Tất cả hạng mục dịch vụ đã được bàn giao.</div>`}
      </section>
    </div>

    <div class="desk-2col">
      <section class="card">
        <div class="cardhead">
          <h2>Biểu đồ doanh thu theo ngày</h2>
          <div class="row">
            <button type="button" class="small ${chartDays === 7 ? "primary" : "quiet"}" data-chart-days="7">7 ngày</button>
            <button type="button" class="small ${chartDays === 14 ? "primary" : "quiet"}" data-chart-days="14">14 ngày</button>
          </div>
        </div>
        <div style="padding:14px 12px 10px;">
          <div class="legend"><span><i></i>Doanh thu bán hàng</span><span><i class="secondary"></i>Doanh thu dịch vụ thực thu</span></div>
          ${renderRevenueChart()}
        </div>
      </section>
      <section class="card">
        <div class="cardhead"><h2>Cảnh báo tồn kho thấp</h2><button type="button" class="link" data-go="stock">Xem kho →</button></div>
        ${lowStock.length ? lowStock.slice(0, 6).map((p) => `
          <button type="button" class="ledger-row" data-view-product="${p.id}">
            <img src="${prodImgSrc(p.img)}" alt="" style="width:40px;height:32px;object-fit:cover;border-radius:6px;border:1px solid var(--border);">
            <div style="flex:1;min-width:0;"><strong>${e(p.name)}</strong><div class="sub">${p.id} · ${e(getType(p.type)?.name || "")}</div></div>
            <strong class="badge amber">${num(stockOf(p.id))} ${e(getType(p.type)?.unit || "")}</strong>
          </button>`).join("") : `<div class="pad sub">Tồn kho các sản phẩm đều ở mức an toàn.</div>`}
      </section>
    </div>`;
}

// ============================================================================
// 4. UNIFIED MANAGER APPROVAL QUEUE (DUYỆT PHIẾU TẬP TRUNG)
// ============================================================================
function renderApprovalsPage() {
  const all = pendingApprovalsList();
  const filtered = all.filter((x) =>
    (approvalFilter.kind === "all" || x.kind === approvalFilter.kind) &&
    (approvalFilter.status === "all" || x.approvalStatus === approvalFilter.status)
  );
  const cPending = all.filter((x) => x.approvalStatus === "Chờ duyệt").length;
  const cApproved = all.filter((x) => x.approvalStatus === "Đã duyệt").length;
  const cRejected = all.filter((x) => x.approvalStatus === "Từ chối").length;

  const headers = ["STT", "Loại chứng từ", "Số phiếu", "Ngày lập", "Người lập", "Đối tượng / Tóm tắt", "~Giá trị", "Trạng thái duyệt", "Thao tác"];
  const rows = filtered.map((x, i) => tr([
    i + 1,
    badge(x.kindLabel, x.kind === "purchases" ? "gray" : x.kind === "audits" ? "blue" : ""),
    `<button type="button" class="link" data-${x.kind === "audits" ? "audit-view" : "detail"}="${x.kind === "audits" ? x.id : `${x.kind}:${x.id}`}">${x.id}</button>`,
    fmtDate(x.day),
    `<strong>${e(x.actorName)}</strong> <span class="sub">(${e(x.actor)})</span>`,
    `<strong>${e(x.party)}</strong><div class="sub">${e(x.summary)}</div>`,
    `<div class="right mono">${x.total !== null ? money(x.total) : "—"}</div>`,
    `${statusBadge(x.approvalStatus)}${x.approverName ? `<div class="sub" style="margin-top:3px;">${e(x.approverName)}</div>` : ""}${x.rejectReason ? `<div class="sub" style="color:var(--ruby);">Lý do: ${e(x.rejectReason)}</div>` : ""}`,
    `<button type="button" class="small ${x.approvalStatus === "Chờ duyệt" ? "primary" : "quiet"}" data-${x.kind === "audits" ? "audit-view" : "detail"}="${x.kind === "audits" ? x.id : `${x.kind}:${x.id}`}">${x.approvalStatus === "Chờ duyệt" ? "Xem & Duyệt" : "Xem chi tiết"}</button>`,
  ]));
  savedTables = [{ title: "Danh sách Duyệt chứng từ", headers: headers.slice(0, -1), rows: filtered.map((x, i) => [i + 1, x.kindLabel, x.id, fmtDate(x.day), x.actorName, x.party, x.total !== null ? money(x.total) : "—", x.approvalStatus]) }];

  return pageHead(...HEADINGS.approvals, `<button type="button" data-act="export-csv">${icon("export", 15)} Xuất CSV</button>`, "KIỂM SOÁT & DUYỆT CHỨNG TỪ") + `
    <div class="notice" style="margin-bottom:18px;">
      ${icon("shield", 19)}
      <div><strong>Nguyên tắc tách bạch trách nhiệm:</strong> Nhân viên bán hàng / kho trực tiếp lập phiếu; Quản lý chỉ <strong>Xem chi tiết</strong> và <strong>Duyệt xác nhận</strong> hoặc <strong>Từ chối kèm lý do</strong> — tuyệt đối không can thiệp sửa nội dung phiếu để luôn rõ người chịu trách nhiệm nếu phát sinh sai phạm.</div>
    </div>
    <div class="desk-ribbon" style="grid-template-columns:repeat(3,minmax(0,1fr));">
      <div class="ribbon-card"><span class="ribbon-icon">${icon("clock", 20)}</span><div><span>Đang chờ duyệt</span><b>${cPending} phiếu</b><small>Cần Quản lý đối chiếu</small></div></div>
      <div class="ribbon-card"><span class="ribbon-icon">${icon("check", 20)}</span><div><span>Đã duyệt hợp lệ</span><b>${cApproved} phiếu</b><small>Đã ghi nhận người duyệt</small></div></div>
      <div class="ribbon-card"><span class="ribbon-icon">${icon("ban", 20)}</span><div><span>Đã từ chối</span><b>${cRejected} phiếu</b><small>Không tính tồn kho &amp; doanh thu</small></div></div>
    </div>
    <section class="card">
      <div class="toolbar">
        ${field("Loại chứng từ", "ap-kind", sel("ap-kind", [["all", "Tất cả chứng từ"], ["sales", "Phiếu bán hàng"], ["purchases", "Phiếu mua hàng"], ["services", "Phiếu dịch vụ"], ["audits", "Phiếu kiểm kê kho"]], approvalFilter.kind))}
        ${field("Trạng thái duyệt", "ap-status", sel("ap-status", [["Chờ duyệt", "Đang chờ duyệt"], ["all", "Tất cả trạng thái"], ["Đã duyệt", "Đã duyệt"], ["Từ chối", "Đã từ chối"], ["Đã hủy", "Đã hủy"]], approvalFilter.status))}
      </div>
      ${table(headers, rows)}
      <div class="tablefoot"><span>Hiển thị ${filtered.length} / ${all.length} chứng từ</span><span>Mọi lượt duyệt/từ chối được lưu Nhật ký thao tác</span></div>
    </section>`;
}

// ============================================================================
// 5. MASTER DATA, STOCK & CUSTOMER LOOKUP + 3D PRODUCT VIEWER
// ============================================================================
function openProductDetail3D(id) {
  const p = getProduct(id);
  if (!p) return;
  const t = getType(p.type);
  const st = stockOf(p.id);
  const pr = sellPrice(p);
  const body = `
    <div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(290px,1fr));gap:26px;align-items:start;">
      <div class="product-3d-wrap">
        <div id="product-3d-stage" class="product-3d-stage">
          <span class="viewer-3d-hint">Di chuột để xoay góc 3D</span>
          <img src="${prodImgSrc(p.img)}" alt="${e(p.name)}">
        </div>
        <div class="viewer-3d-bar">
          <button type="button" id="btn-toggle-3d" class="small" data-act="toggle-3d">Xoay trưng bày 3D</button>
          <button type="button" id="btn-toggle-zoom" class="small" data-act="toggle-zoom">Soi cận cảnh</button>
        </div>
      </div>
      <div>
        <div class="row wrap" style="margin-bottom:8px;">
          ${badge(t?.name || "", "")}
          ${badge(p.id, "dark")}
          ${st > 0 ? badge("Tồn kho: " + num(st) + " " + (t?.unit || ""), "green") : badge("Hết hàng", "red")}
        </div>
        <h2 style="font-size:1.75rem;line-height:1.22;margin-bottom:8px;">${e(p.name)}</h2>
        <div class="mono" style="font-size:1.55rem;font-weight:800;color:var(--gold-600);margin-bottom:4px;">
          Giá bán: ${money(pr)} <span style="font-size:0.86rem;font-weight:500;color:var(--slate-500);">/ ${e(t?.unit || "")}</span>
        </div>
        <div class="sub mono" style="margin-bottom:12px;">Giá nhập hiện tại: <strong>${money(p.buy)}</strong> · Tỷ lệ lợi nhuận loại SP: <strong>+${num(t?.profit || 0)}%</strong></div>
        <p style="font-size:0.88rem;color:var(--slate-700);margin:0 0 14px;">${e(p.moTa || "Thiết kế kim hoàn tiêu chuẩn SevenTeen Jewellers.")}</p>
        <div class="field-grid" style="grid-template-columns:1fr 1fr;gap:10px;background:#faf7f0;padding:13px;border-radius:12px;border:1px solid var(--border);font-size:0.82rem;">
          <div><span class="sub">Chất liệu</span><br><strong>${e(p.chatLieu || t?.name || "—")}</strong></div>
          <div><span class="sub">Hàm lượng / Tuổi vàng</span><br><strong>${e(p.tuoiVang || "Chuẩn kiểm định")}</strong></div>
          <div><span class="sub">Trọng lượng tham khảo</span><br><strong>${e(p.trongLuong || "Theo thực tế")}</strong></div>
          <div><span class="sub">Đơn vị tính</span><br><strong>${e(t?.unit || "—")} (${unitAllowsDecimal(t?.unit) ? "Cho phép thập phân" : "Số nguyên"})</strong></div>
          <div style="grid-column:1/-1;"><span class="sub">Chính sách bảo hành</span><br><strong>${e(p.baoHanh || "Làm sạch siêu âm & đánh bóng miễn phí trọn đời")}</strong></div>
        </div>
      </div>
    </div>`;
  const foot = `${can("manageCatalog") ? `<button type="button" data-edit-master="products:${p.id}">${icon("edit", 14)} Cập nhật sản phẩm</button>` : ""}<button type="button" class="primary" data-act="close-modal">Đóng</button>`;
  modal("Chi tiết sản phẩm & Trình xem 3D", body, foot, 920);
}

function renderMasterPage(kind) {
  let filters = field("Tìm kiếm", "q", inp("q", "search", "", 'placeholder="Nhập mã, tên hoặc SĐT…"'), "search");
  if (kind === "products" || kind === "stock") filters += field("Loại sản phẩm", "f-type", sel("f-type", [["", "Tất cả loại"], ...db.types.map((t) => [t.id, t.name])]));
  filters += field("Tình trạng", "f-active", sel("f-active", [["", "Tất cả"], ["yes", "Đang hoạt động"], ["no", "Ngừng sử dụng"]]));
  if (kind === "stock") filters += field("Mức tồn", "f-stock", sel("f-stock", [["", "Tất cả"], ["low", `Sắp hết (≤ ${storeCfg().minStockWarn})`], ["avail", "Còn hàng"], ["zero", "Hết hàng"]]));

  const acts = `<button type="button" data-act="export-csv">${icon("export", 15)} Xuất CSV</button>${kind !== "stock" && can("manageCatalog") ? `<button type="button" class="primary" data-add-master="${kind}">${icon("plus", 15)} Thêm mới</button>` : ""}`;
  return pageHead(...HEADINGS[kind], acts, kind === "stock" ? "TRA CỨU KHO HÀNG (TẤT CẢ VAI TRÒ)" : "DANH MỤC DÙNG CHUNG") + `
    <section class="card">
      <div class="toolbar">${filters}<button type="button" class="quiet" data-act="reset-filters">Đặt lại</button></div>
      <div id="list-result"></div>
    </section>
    <p class="sub" style="margin-top:14px;">${kind === "stock" ? "Tồn kho = Tồn đầu + Tổng mua hợp lệ − Tổng bán hợp lệ (kiểm kê kho không tự sửa số tồn). Mọi vai trò đều được tra cứu." : "Đối tượng đã phát sinh giao dịch không thể xóa vật lý (chỉ chuyển sang Ngừng sử dụng). Nhân viên không có quyền quản lý danh mục vẫn được tra cứu đầy đủ."}</p>`;
}

function filterMaster() {
  const kind = page;
  const src = kind === "stock" ? db.products : db[kind];
  const qRaw = ($("#q")?.value || "").trim();
  const q = qRaw.toLowerCase();
  const qDig = phoneDigits(qRaw);
  const act = $("#f-active")?.value || "";
  const tid = $("#f-type")?.value || "";
  const flt = $("#f-stock")?.value || "";

  const rows = src.filter((x) =>
    ((x.id + " " + x.name + " " + (x.phone || "")).toLowerCase().includes(q) || (qDig && x.phone && phoneDigits(x.phone).includes(qDig))) &&
    (!act || x.active === (act === "yes")) &&
    (!tid || x.type === tid) &&
    (!flt || (flt === "low" ? stockOf(x.id) <= storeCfg().minStockWarn : flt === "zero" ? stockOf(x.id) === 0 : stockOf(x.id) > 0))
  );

  let headers = ["STT"], cells = [];
  if (kind === "products" || kind === "stock") {
    headers.push("Ảnh", "Mã SP", "Tên sản phẩm", "Loại", "ĐVT", "~Giá mua", "~% LN", "~Giá bán");
    if (kind === "stock") headers.push("~Tồn kho");
    headers.push("Tình trạng");
    cells = rows.map((p, i) => {
      const t = getType(p.type);
      const st = stockOf(p.id);
      return [
        i + 1,
        `<button type="button" class="thumb-btn" data-view-product="${p.id}" title="Bấm xem 3D & thông số"><img src="${prodImgSrc(p.img)}" alt=""></button>`,
        `<button type="button" class="link" data-view-product="${p.id}">${p.id}</button>`,
        `<strong>${e(p.name)}</strong>`,
        e(t?.name || ""),
        e(t?.unit || ""),
        `<div class="right mono">${money(p.buy)}</div>`,
        `<div class="right">${num(t?.profit || 0)}%</div>`,
        `<div class="right mono"><strong>${money(sellPrice(p))}</strong></div>`,
        ...(kind === "stock" ? [`<div class="right">${badge(num(st), st <= storeCfg().minStockWarn ? "amber" : "green")}</div>`] : []),
        statusBadge(p.active ? "Đang kinh doanh" : "Ngừng kinh doanh"),
      ];
    });
  } else if (kind === "suppliers") {
    headers.push("Mã NCC", "Tên nhà cung cấp", "Địa chỉ", "Số điện thoại", "Tình trạng");
    cells = rows.map((s, i) => [i + 1, `<strong style="color:var(--gold-600);">${s.id}</strong>`, `<strong>${e(s.name)}</strong>`, e(s.address), `<span class="mono">${e(s.phone)}</span>`, statusBadge(s.active ? "Đang hợp tác" : "Ngừng hợp tác")]);
  } else {
    headers.push("Mã DV", "Tên dịch vụ", "~Đơn giá cơ bản", "Tình trạng");
    cells = rows.map((s, i) => [i + 1, `<strong style="color:var(--gold-600);">${s.id}</strong>`, `<strong>${e(s.name)}</strong>`, `<div class="right mono">${money(s.price)}</div>`, statusBadge(s.active ? "Đang hoạt động" : "Ngừng hoạt động")]);
  }

  if (kind !== "stock" && can("manageCatalog")) {
    headers.push("Thao tác");
    cells.forEach((c, i) => {
      const used = masterUsed(kind, rows[i].id);
      c.push(`<div class="row"><button type="button" class="small quiet" data-edit-master="${kind}:${rows[i].id}">${icon("edit", 14)} Sửa</button><button type="button" class="small quiet danger" data-del-master="${kind}:${rows[i].id}" ${used ? 'disabled title="Đã phát sinh giao dịch, không thể xóa"' : ""}>${icon("trash", 14)}</button></div>`);
    });
  }

  $("#list-result").innerHTML = table(headers, cells.map(tr)) + `<div class="tablefoot"><span>Hiển thị ${rows.length} / ${src.length} mục</span><span>Dữ liệu lưu cục bộ trên trình duyệt</span></div>`;
  const csvCols = kind === "products" || kind === "stock" ? cells.map((c) => c.filter((_, idx) => idx !== 1).map(stripHTML)) : cells.map((c) => c.map(stripHTML));
  const csvHead = kind === "products" || kind === "stock" ? headers.filter((_, idx) => idx !== 1) : headers;
  savedTables = [{ title: HEADINGS[kind][0], headers: csvHead, rows: csvCols }];
}

function openMasterDialog(kind, id = "") {
  if (!requirePerm("manageCatalog", "Chỉ Quản lý (hoặc người được cấp quyền) mới được chỉnh sửa danh mục.")) return;
  const existing = id ? db[kind].find((x) => x.id === id) : null;
  const item = existing || { id: nextId({ products: "SP", suppliers: "NCC", catalog: "DV" }[kind], db[kind], 3), name: "", active: true, img: "ring-solitaire.jpg" };
  const stLabels = kind === "products" ? ["Đang kinh doanh", "Ngừng kinh doanh"] : kind === "suppliers" ? ["Đang hợp tác", "Ngừng hợp tác"] : ["Đang hoạt động", "Ngừng hoạt động"];

  let fields = field("Mã tự sinh", "m-id", inp("m-id", "text", item.id, "readonly"))
    + field('Tên <span class="req">*</span>', "m-name", inp("m-name", "text", item.name, "required maxlength='150'"));
  if (kind === "products") {
    fields += field('Loại sản phẩm <span class="req">*</span>', "m-type", sel("m-type", db.types.map((t) => [t.id, `${t.name} (${t.unit} · +${t.profit}%)`]), item.type))
      + field('Đơn giá mua (₫) <span class="req">*</span>', "m-buy", inp("m-buy", "number", item.buy ?? 0, "required min='1' step='1000'"))
      + field("Ảnh trưng bày studio", "m-img", sel("m-img", STOCK_IMAGE_OPTIONS, item.img || "ring-solitaire.jpg"))
      + field("Chất liệu", "m-mat", inp("m-mat", "text", item.chatLieu || "", 'placeholder="Vàng 18K, Kim cương..."'))
      + field("Hàm lượng / Tuổi vàng", "m-age", inp("m-age", "text", item.tuoiVang || "", 'placeholder="18K (75%)"'))
      + field("Trọng lượng", "m-wt", inp("m-wt", "text", item.trongLuong || "", 'placeholder="1.5 chỉ"'));
  } else if (kind === "suppliers") {
    fields += field("Địa chỉ", "m-addr", inp("m-addr", "text", item.address || ""))
      + field('Số điện thoại <span class="req">*</span>', "m-phone", inp("m-phone", "tel", item.phone || "", 'required placeholder="0903 456 789 hoặc 02838551234"'));
  } else {
    fields += field('Đơn giá cơ bản (₫) <span class="req">*</span>', "m-price", inp("m-price", "number", item.price ?? 0, "required min='1' step='1000'"));
  }
  fields += field("Tình trạng", "m-active", sel("m-active", [["yes", stLabels[0]], ["no", stLabels[1]]], item.active ? "yes" : "no"));

  modal((existing ? "Cập nhật " : "Thêm mới ") + ({ products: "sản phẩm", suppliers: "nhà cung cấp", catalog: "dịch vụ" }[kind]), `
    <form id="master-form" data-kind="${kind}" data-id="${id}" novalidate>
      <div id="form-error" class="errorbox hidden"></div>
      <div class="field-grid" style="grid-template-columns:1fr 1fr;">${fields}</div>
      <div class="notice neutral" style="margin-top:16px;">Thay đổi danh mục không ảnh hưởng tới đơn giá và tên đã chốt trên các phiếu lịch sử.</div>
      <div class="actions" style="justify-content:flex-end;margin-top:18px;">
        <button type="button" data-act="close-modal">Hủy</button>
        <button type="submit" class="primary">Lưu thông tin</button>
      </div>
    </form>`, "", 740);
}

// TRA CỨU KHÁCH HÀNG & LỊCH SỬ GIAO DỊCH (TẤT CẢ VAI TRÒ)
function renderCustomersPage() {
  return pageHead(...HEADINGS.customers, `<button type="button" data-act="export-csv">${icon("export", 15)} Xuất CSV</button>`, "TRA CỨU KHÁCH HÀNG (TẤT CẢ VAI TRÒ)") + `
    <section class="card">
      <div class="toolbar">
        ${field("Tìm theo tên hoặc SĐT", "q", inp("q", "search", "", 'placeholder="Nguyễn Văn An, 0901 111 222..."'), "search")}
        <button type="button" class="quiet" data-act="reset-filters">Đặt lại</button>
      </div>
      <div id="list-result"></div>
    </section>`;
}

function filterCustomers() {
  const q = ($("#q")?.value || "").trim();
  const rows = queryCustomers(q);
  const headers = ["STT", "Khách hàng", "Số điện thoại", "~Số phiếu bán", "~Tổng mua hàng", "~Số phiếu DV", "~Đã thu DV", "Giao dịch gần nhất", "Thao tác"];
  const cells = rows.map((c, i) => [
    i + 1,
    `<strong>${e(c.name)}</strong>`,
    `<span class="mono">${e(c.phone || "—")}</span>`,
    `<div class="right">${c.saleCount}</div>`,
    `<div class="right mono"><strong>${money(c.saleTotal)}</strong></div>`,
    `<div class="right">${c.svcCount}</div>`,
    `<div class="right mono" style="color:var(--emerald);">${money(c.svcPaid)}</div>`,
    fmtDate(c.lastDay),
    `<button type="button" class="small" data-cust-history="${e(c.name)}|${e(c.phone)}">Xem lịch sử</button>`,
  ]);
  $("#list-result").innerHTML = table(headers, cells.map(tr)) + `<div class="tablefoot"><span>${rows.length} khách hàng phù hợp</span><span>Hỗ trợ tìm SĐT có hoặc không có dấu cách / +84</span></div>`;
  savedTables = [{ title: "Danh sách Khách hàng", headers: headers.slice(0, -1), rows: cells.map((c) => c.slice(0, -1).map(stripHTML)) }];
}

function openCustomerHistoryModal(name, phone) {
  const pDig = phoneDigits(phone);
  const match = (cName, cPhone) => (pDig ? phoneDigits(cPhone) === pDig : String(cName || "").toLowerCase() === String(name || "").toLowerCase());
  const sList = db.sales.filter((s) => match(s.customer, s.phone));
  const svList = db.services.filter((sv) => match(sv.customer, sv.phone));
  const body = `
    <div class="receipt-meta">
      <div><strong>Khách hàng:</strong> ${e(name)}<br><strong>Số điện thoại:</strong> ${e(phone || "—")}</div>
      <div><strong>Tổng phiếu bán:</strong> ${sList.length} phiếu (${money(sList.filter((x) => !isRejected(x)).reduce((a, b) => a + voucherTotal(b), 0))})<br><strong>Tổng phiếu dịch vụ:</strong> ${svList.length} phiếu</div>
    </div>
    <h3 style="margin:14px 0 8px;">1. Lịch sử Phiếu bán hàng (${sList.length})</h3>
    ${table(["Số phiếu", "Ngày lập", "Người lập", "~Tổng tiền", "Duyệt", "Xem"], sList.map((s) => tr([
      `<strong>${s.id}</strong>`, fmtDate(s.day), e(s.actorName || accountNameById(s.actor)),
      `<div class="right mono">${money(voucherTotal(s))}</div>`, statusBadge(s.approvalStatus),
      `<button type="button" class="small quiet" data-detail="sales:${s.id}">Chi tiết</button>`,
    ])))}
    <h3 style="margin:18px 0 8px;">2. Lịch sử Phiếu dịch vụ (${svList.length})</h3>
    ${table(["Số phiếu", "Ngày lập", "Người lập", "~Tổng tiền", "~Đã thu", "Duyệt", "Xem"], svList.map((sv) => tr([
      `<strong>${sv.id}</strong>`, fmtDate(sv.day), e(sv.actorName || accountNameById(sv.actor)),
      `<div class="right mono">${money(voucherTotal(sv))}</div>`, `<div class="right mono" style="color:var(--emerald);">${money(voucherCollected(sv))}</div>`,
      statusBadge(sv.approvalStatus), `<button type="button" class="small quiet" data-detail="services:${sv.id}">Chi tiết</button>`,
    ])))}`;
  modal(`Lịch sử hoạt động khách hàng — ${e(name)}`, body, `<button type="button" class="primary" data-act="close-modal">Đóng</button>`, 920);
}

// ============================================================================
// 6. VOUCHERS (PURCHASE, SALE, SERVICE) — CREATE BY ROLE + VIEW/APPROVE BY MANAGER
// ============================================================================
function canCreateKind(kind) {
  if (kind === "sales") return can("createSale");
  if (kind === "purchases") return can("createPurchase");
  if (kind === "services") return can("createService");
  return false;
}

function canEditOrCancelVoucher(kind, r) {
  if (!r || !canCreateKind(kind)) return false; // Quản lý luôn trả về false (không sửa/can thiệp phiếu)
  if (r.approvalStatus !== "Chờ duyệt") return false; // Chỉ được sửa/hủy khi chưa duyệt & chưa hủy
  if (isDateLocked(r.day)) return false; // Chặn tuyệt đối nếu kỳ kế toán đã khóa
  if (kind === "services" && r.lines.some((l) => l.status === "Đã giao")) return false;
  return true;
}

function renderReceiptsPage(kind) {
  const newLabel = kind === "sales" ? "Lập phiếu bán" : kind === "purchases" ? "Lập phiếu mua" : "Lập phiếu dịch vụ";
  const canCreate = canCreateKind(kind);
  const modeBadge = !canCreate
    ? badge(can("approveVouchers") ? "Quản lý: Chỉ Xem & Duyệt" : "Chế độ Tra cứu (Chỉ xem)", can("approveVouchers") ? "blue" : "gray")
    : "";
  const acts = `${modeBadge}<button type="button" data-act="export-csv">${icon("export", 15)} Xuất CSV</button>${canCreate ? `<button type="button" class="primary" data-go="new-${kind}">${icon("plus", 15)} ${newLabel}</button>` : ""}`;

  return pageHead(...HEADINGS[kind], acts, canCreate ? "CHỨNG TỪ GIAO DỊCH" : "TRA CỨU CHỨNG TỪ") + `
    <section class="card">
      <div class="toolbar">
        ${field("Tìm kiếm", "q", inp("q", "search", "", `placeholder="Số phiếu, ${kind === "purchases" ? "nhà cung cấp, SĐT" : "khách hàng, SĐT"}…"`), "search")}
        ${field("Từ ngày", "f-from", inp("f-from", "date"))}
        ${field("Đến ngày", "f-to", inp("f-to", "date"))}
        ${field("Trạng thái", "f-app", sel("f-app", [["", "Tất cả"], ["Chờ duyệt", "Chờ duyệt"], ["Đã duyệt", "Đã duyệt"], ["Từ chối", "Từ chối"], ["Đã hủy", "Đã hủy"]]))}
        ${kind === "services" ? field("Tiến độ", "f-status", sel("f-status", [["", "Tất cả"], ["done", "Hoàn thành"], ["wait", "Chưa hoàn thành"]])) : field("Tổng tiền từ (₫)", "f-min", inp("f-min", "number", "", "min='0' placeholder='0'"))}
        <button type="button" class="quiet" data-act="reset-filters">Đặt lại</button>
      </div>
      <div id="list-result"></div>
    </section>`;
}

function filterReceipts() {
  const kind = page;
  const qRaw = ($("#q")?.value || "").trim();
  const q = qRaw.toLowerCase();
  const qDig = phoneDigits(qRaw);
  const from = $("#f-from")?.value || "", to = $("#f-to")?.value || "";
  const minVal = +($("#f-min")?.value || 0), st = $("#f-status")?.value || "", appSt = $("#f-app")?.value || "";
  if (from && to && from > to) {
    $("#list-result").innerHTML = `<div class="pad"><div class="errorbox">Từ ngày không được lớn hơn Đến ngày.</div></div>`;
    return;
  }
  const rows = db[kind].filter((r) => {
    const sup = kind === "purchases" ? getSupplier(r.supplier) : null;
    const textHay = (r.id + " " + (r.customer || sup?.name || "") + " " + (r.supplier || "") + " " + (r.phone || sup?.phone || "") + " " + (r.actorName || accountNameById(r.actor))).toLowerCase();
    const phoneMatch = qDig && phoneDigits(r.phone || sup?.phone || "").includes(qDig);
    return (
      (!q || textHay.includes(q) || phoneMatch) &&
      (!from || r.day >= from) && (!to || r.day <= to) &&
      (!appSt || r.approvalStatus === appSt) &&
      voucherTotal(r) >= minVal &&
      (!st || isServiceComplete(r) === (st === "done"))
    );
  }).sort((a, b) => b.day.localeCompare(a.day) || b.id.localeCompare(a.id));

  const headers = ["STT", "Số phiếu", "Ngày lập", ...(kind === "purchases" ? ["Mã NCC", "Nhà cung cấp"] : ["Khách hàng"]), "Người lập", "~Tổng tiền",
    ...(kind === "services" ? ["~Trả trước", "~Đã thu", "~Còn lại", "Tiến độ"] : []), "Trạng thái", "Thao tác"];

  const cells = rows.map((r, i) => {
    const sup = kind === "purchases" ? getSupplier(r.supplier) : null;
    const tot = voucherTotal(r);
    const col = kind === "services" ? voucherCollected(r) : 0;
    const canModify = canEditOrCancelVoucher(kind, r);
    const actBtns = `<div class="row wrap" style="gap:5px;">
      <button type="button" class="small ${can("approveVouchers") && r.approvalStatus === "Chờ duyệt" ? "primary" : "quiet"}" data-detail="${kind}:${r.id}">${can("approveVouchers") && r.approvalStatus === "Chờ duyệt" ? "Xem & Duyệt" : "Chi tiết"}</button>
      ${canModify ? `<button type="button" class="small quiet" data-edit-voucher="${kind}:${r.id}">${icon("edit", 13)} Sửa</button>` : ""}
    </div>`;
    return [
      i + 1,
      `<button type="button" class="link" data-detail="${kind}:${r.id}">${r.id}</button>`,
      fmtDate(r.day),
      ...(kind === "purchases"
        ? [r.supplier, `<strong>${e(sup?.name || "")}</strong>${sup?.phone ? `<div class="sub mono">${e(sup.phone)}</div>` : ""}`]
        : [`<strong>${e(r.customer)}</strong>${r.phone ? `<div class="sub mono">${e(r.phone)}</div>` : ""}`]),
      e(r.actorName || accountNameById(r.actor)),
      `<div class="right mono"><strong>${money(tot)}</strong></div>`,
      ...(kind === "services" ? [
        `<div class="right mono">${money(voucherDeposits(r))}</div>`,
        `<div class="right mono" style="color:var(--emerald);">${money(col)}</div>`,
        `<div class="right mono" style="color:${tot - col > 0 ? "var(--ruby)" : "var(--slate-500)"};">${money(Math.max(0, tot - col))}</div>`,
        statusBadge(isServiceComplete(r) ? "Hoàn thành" : "Chưa hoàn thành"),
      ] : []),
      statusBadge(r.approvalStatus),
      actBtns,
    ];
  });

  const approvedSum = rows.filter((r) => isApproved(r)).reduce((s, r) => s + voucherTotal(r), 0);
  const pendingSum = rows.filter((r) => r.approvalStatus === "Chờ duyệt").reduce((s, r) => s + voucherTotal(r), 0);
  $("#list-result").innerHTML = table(headers, cells.map(tr)) + `<div class="tablefoot"><span>${rows.length} phiếu phù hợp</span><span>Đã duyệt: <strong style="color:var(--emerald);">${money(approvedSum)}</strong> · Chờ duyệt: <strong>${money(pendingSum)}</strong></span></div>`;
  savedTables = [{ title: HEADINGS[kind][0], headers: headers.slice(0, -1), rows: cells.map((c) => c.slice(0, -1).map(stripHTML)) }];
}

function openEditVoucher(kind, id) {
  const r = db[kind]?.find((x) => x.id === id);
  if (!r) return;
  if (!canCreateKind(kind)) return requirePerm(kind === "sales" ? "createSale" : kind === "purchases" ? "createPurchase" : "createService");
  if (r.approvalStatus !== "Chờ duyệt") return toast("Chỉ được sửa chứng từ khi còn ở trạng thái Chờ duyệt.");
  if (isDateLocked(r.day)) return toast("Kỳ kế toán chứa chứng từ này đã KHÓA — không thể sửa.");
  if (kind === "services" && r.lines.some((l) => l.status === "Đã giao")) return toast("Không thể sửa phiếu dịch vụ khi đã có hạng mục Đã giao.");

  formDraft = {
    kind,
    editId: r.id,
    id: r.id,
    day: r.day,
    customer: r.customer || "",
    phone: r.phone || "",
    supplier: r.supplier || "",
    method: r.method || "Tiền mặt",
    received: r.received ?? voucherTotal(r),
    lines: structuredClone(r.lines),
  };
  closeModal();
  page = "new-" + kind;
  history.replaceState(null, "", "#edit-" + r.id);
  renderAdmin();
  window.scrollTo(0, 0);
}

function openCancelVoucherModal(kind, id) {
  const r = db[kind]?.find((x) => x.id === id);
  if (!r) return;
  if (!canCreateKind(kind)) return requirePerm(kind === "sales" ? "createSale" : kind === "purchases" ? "createPurchase" : "createService");
  if (r.approvalStatus !== "Chờ duyệt") return toast("Chỉ được hủy chứng từ khi còn ở trạng thái Chờ duyệt.");
  if (isDateLocked(r.day)) return toast("Kỳ kế toán chứa chứng từ này đã KHÓA — không thể hủy.");
  if (kind === "services" && r.lines.some((l) => l.status === "Đã giao")) return toast("Không thể hủy phiếu dịch vụ đã có hạng mục Đã giao.");

  modal(`Hủy chứng từ ${id}`, `
    <form id="cancel-voucher-form" data-kind="${kind}" data-id="${id}" novalidate>
      <div id="form-error" class="errorbox hidden"></div>
      <div class="notice" style="margin-bottom:14px;">Hủy phiếu <strong>${id}</strong> sẽ chuyển trạng thái sang <strong>Đã hủy</strong>, tự động tính lại tồn kho (chặn hủy phiếu mua nếu làm tồn kho âm) và loại hoàn toàn khỏi báo cáo doanh thu.</div>
      ${field('Lý do hủy phiếu <span class="req">*</span>', "can-reason", `<textarea id="can-reason" rows="3" required placeholder="Nhập lý do hủy chứng từ..."></textarea>`)}
      <div class="actions" style="justify-content:flex-end;margin-top:16px;">
        <button type="button" data-act="close-modal">Đóng</button>
        <button type="submit" class="danger">${icon("ban", 15)} Xác nhận hủy phiếu</button>
      </div>
    </form>`, "", 560);
}

function renderTransactionForm(kind) {
  const isS = kind === "services", isP = kind === "purchases";
  if (!formDraft || formDraft.kind !== kind) {
    formDraft = {
      kind, editId: null, id: nextId(isS ? "PDV" : isP ? "PM" : "PB", db[kind]), day: todayISO(),
      customer: "", phone: "", supplier: db.suppliers.find((s) => s.active)?.id || "",
      method: "Tiền mặt", received: "", lines: [],
    };
  }
  const isEdit = Boolean(formDraft.editId);
  const title = (isEdit ? "Cập nhật " : "Lập ") + (isS ? "Phiếu dịch vụ" : isP ? "Phiếu mua hàng" : "Phiếu bán hàng");
  const choices = (isS ? db.catalog : db.products).filter((x) => x.active);
  return pageHead(title, isEdit
      ? "Chỉnh sửa chứng từ đang Chờ duyệt — hệ thống tự động tính lại tồn kho và chặn lưu nếu làm tồn kho âm."
      : isS ? `Trả trước tối thiểu ${num(db.rate)}% từng dòng dịch vụ. Sau khi lưu, phiếu ở trạng thái Chờ Quản lý duyệt.`
      : isP ? "Nhập hàng từ nhà cung cấp, cộng tồn kho và gửi Quản lý duyệt đối chiếu."
      : "Đơn giá bán tự động theo loại sản phẩm, hiển thị tồn kho trực tiếp và chặn bán vượt tồn.",
    `<button type="button" data-go="${kind}">← Danh sách phiếu</button>`, isEdit ? "SỬA CHỨNG TỪ (CHỜ DUYỆT)" : "LẬP CHỨNG TỪ") + `
    <form id="voucher-form" class="transaction-paper" novalidate>
      <div id="form-error" class="errorbox hidden"></div>
      <div class="stack">
        <section class="card">
          <div class="cardhead"><h2 class="stephead">${icon("user", 18)} Thông tin chung</h2>${badge(formDraft.id, "dark")}</div>
          <div class="pad field-grid">
            ${field("Số phiếu", "v-id", inp("v-id", "text", formDraft.id, "readonly"))}
            ${field('Ngày lập <span class="req">*</span>', "v-day", inp("v-day", "date", formDraft.day, `required max="${todayISO()}"`))}
            ${isP
              ? field('Nhà cung cấp <span class="req">*</span>', "v-sup", sel("v-sup", db.suppliers.filter((s) => s.active).map((s) => [s.id, `${s.id} · ${s.name}`]), formDraft.supplier))
              : field(`Khách hàng ${isS ? '<span class="req">*</span>' : '<span class="sub">(không bắt buộc)</span>'}`, "v-cust", inp("v-cust", "text", formDraft.customer, `placeholder="${isS ? "Họ tên khách hàng" : "Khách lẻ"}"`))}
            ${!isP ? field(`Số điện thoại ${isS ? '<span class="req">*</span>' : '<span class="sub">(tùy chọn)</span>'}`, "v-phone", inp("v-phone", "tel", formDraft.phone, 'placeholder="0909 123 456"')) : ""}
          </div>
        </section>

        <section class="card">
          <div class="cardhead"><h2 class="stephead">${icon("diamond", 18)} ${isS ? "Chi tiết dịch vụ" : "Chi tiết sản phẩm"}</h2><span class="sub">Tính toán &amp; kiểm tra tồn kho tự động</span></div>
          <div class="toolbar">
            ${field(isS ? "Chọn dịch vụ" : "Chọn sản phẩm", "v-pick", sel("v-pick", [["", isS ? "-- Chọn dịch vụ --" : "-- Chọn sản phẩm --"], ...choices.map((x) => {
              const avail = stockOf(x.id, "9999-12-31", formDraft.editId ? formDraft.kind : "", formDraft.editId || "");
              return [x.id, `${x.id} · ${x.name}${!isS && !isP ? ` (Tồn: ${num(avail)} ${getType(x.type)?.unit || ""} · ${money(sellPrice(x))})` : isS ? ` (${money(x.price)})` : ` (${getType(x.type)?.unit || ""})`}`];
            })]), "search")}
            <button type="button" class="primary" data-act="v-add-line">${icon("plus", 15)} Thêm dòng</button>
          </div>
          <div id="voucher-lines"></div>
        </section>
      </div>

      <section class="card" style="position:sticky;top:110px;">
        <div class="cardhead"><h2 class="stephead">${icon("wallet", 18)} ${isP ? "Tổng hợp phiếu" : "Thanh toán"}</h2></div>
        ${!isP ? `<div class="pad stack" style="gap:12px;">
          ${field("Phương thức thanh toán", "v-method", sel("v-method", ["Tiền mặt", "Chuyển khoản"], formDraft.method))}
          ${!isS ? `${field('Số tiền khách đưa (₫) <span class="req">*</span>', "v-received", inp("v-received", "number", formDraft.received ?? "", "min='0' step='1000' placeholder='Nhập số tiền...'"))}<button type="button" class="small quiet" data-act="v-exact">Điền nhận đủ tổng tiền</button>` : ""}
        </div>` : ""}
        <div class="summary" id="voucher-summary"></div>
        <div class="form-actions">
          <button type="button" class="quiet" data-go="${kind}">Hủy</button>
          <button type="button" class="primary" data-act="v-save">${icon("check", 16)} ${isEdit ? "Lưu thay đổi phiếu" : "Lưu phiếu (Gửi duyệt)"}</button>
        </div>
      </section>
    </form>`;
}

function renderVoucherLines() {
  if (!formDraft) return;
  const isS = formDraft.kind === "services", isP = formDraft.kind === "purchases";
  const cfg = storeCfg();
  const headers = isS
    ? ["STT", "Dịch vụ", "~Giá CB", "Chi phí riêng", "~Đơn giá tính", "SL", "~Thành tiền", "Trả trước", "~Còn lại", "Ngày giao", ""]
    : ["STT", "Sản phẩm", "Loại", "SL", "ĐVT", "~Đơn giá", "~Thành tiền", ""];

  const rows = formDraft.lines.map((l, i) => {
    const numInp = (k, t = "number", attrs = "") => `<input type="${t}" data-vline="${i}" data-vkey="${k}" value="${e(l[k])}" ${attrs}>`;
    if (isS) {
      const unit = l.base + l.extra, lineT = unit * l.qty;
      return tr([i + 1, `<strong>${e(l.name)}</strong><div class="sub">${l.id}</div>`, `<div class="right mono">${money(l.base)}</div>`,
        numInp("extra", "number", "min='0' step='1000'"), `<div class="right mono" data-vc="u-${i}">${money(unit)}</div>`,
        numInp("qty", "number", "min='1' step='1'"), `<div class="right mono" data-vc="t-${i}">${money(lineT)}</div>`,
        numInp("deposit", "number", "min='0' step='1000'"), `<div class="right mono" data-vc="r-${i}">${money(lineT - l.deposit)}</div>`,
        numInp("due", "date"), `<button type="button" class="icon quiet danger" data-vrm="${i}">${icon("trash", 15)}</button>`]);
    }
    const dec = unitAllowsDecimal(l.unit);
    const curStock = stockOf(l.id, "9999-12-31", formDraft.editId ? formDraft.kind : "", formDraft.editId || "");
    const afterStock = isP ? Math.round((curStock + l.qty) * 1000) / 1000 : Math.round((curStock - l.qty) * 1000) / 1000;
    const stockBadgeHtml = !isP
      ? `<div style="margin-top:4px;display:flex;gap:5px;flex-wrap:wrap;">${badge(`Còn ${num(curStock)} ${l.unit}`, curStock <= cfg.minStockWarn ? "amber" : "green")}<span class="sub" data-vstock="${i}" style="color:${afterStock < 0 ? "var(--ruby)" : "var(--slate-500)"};">Sau bán: còn ${num(afterStock)} ${e(l.unit)}</span></div>`
      : `<div class="sub">${l.id} · ${dec ? "Cho phép thập phân" : "Chỉ số nguyên"}${formDraft.editId ? ` · Tồn sau sửa: ${num(afterStock)} ${e(l.unit)}` : ""}</div>`;
    return tr([
      i + 1,
      `<strong>${e(l.name)}</strong>${stockBadgeHtml}`,
      e(l.type),
      numInp("qty", "number", dec ? "min='0.001' step='0.1'" : "min='1' step='1'"),
      e(l.unit),
      isP ? numInp("price", "number", "min='1' step='1000'") : `<div class="right mono">${money(l.price)}</div>`,
      `<div class="right mono" data-vc="t-${i}">${money(l.qty * l.price)}</div>`,
      `<button type="button" class="icon quiet danger" data-vrm="${i}">${icon("trash", 15)}</button>`,
    ]);
  });

  $("#voucher-lines").innerHTML = table(headers, rows);
  if (isS && $("#voucher-lines table")) $("#voucher-lines table").classList.add("servicewide");
  updateVoucherSummary();
}

function updateVoucherSummary() {
  if (!formDraft) return;
  const isS = formDraft.kind === "services", isP = formDraft.kind === "purchases";
  const tot = voucherTotal(formDraft);
  const dep = isS ? voucherDeposits(formDraft) : 0;
  const rec = +($("#v-received")?.value || 0);
  formDraft.lines.forEach((l, i) => {
    const tEl = $(`[data-vc="t-${i}"]`);
    if (tEl) tEl.textContent = money(l.qty * (l.price ?? (l.base + l.extra)));
    if (!isS && !isP) {
      const sEl = $(`[data-vstock="${i}"]`);
      if (sEl) {
        const avail = stockOf(l.id, "9999-12-31", formDraft.editId ? formDraft.kind : "", formDraft.editId || "");
        const after = Math.round((avail - l.qty) * 1000) / 1000;
        sEl.textContent = `Sau bán: còn ${num(after)} ${l.unit}`;
        sEl.style.color = after < 0 ? "var(--ruby)" : "var(--slate-500)";
      }
    }
    if (isS) {
      const uEl = $(`[data-vc="u-${i}"]`), rEl = $(`[data-vc="r-${i}"]`);
      if (uEl) uEl.textContent = money(l.base + l.extra);
      if (rEl) rEl.textContent = money(l.qty * (l.base + l.extra) - l.deposit);
    }
  });
  const sumEl = $("#voucher-summary");
  if (!sumEl) return;
  sumEl.innerHTML = `
    <div class="summary-line"><span>Số dòng chi tiết</span><strong>${formDraft.lines.length}</strong></div>
    <div class="summary-line total"><span>Tổng tiền</span><strong class="mono">${money(tot)}</strong></div>
    ${isS ? `<div class="summary-line"><span>Tổng trả trước</span><strong class="mono" style="color:var(--emerald);">${money(dep)}</strong></div><div class="summary-line"><span>Còn lại</span><strong class="mono">${money(tot - dep)}</strong></div>`
      : !isP ? `<div class="summary-line"><span>Tiền khách đưa</span><strong class="mono">${money(rec)}</strong></div><div class="summary-line"><span>${rec < tot ? "Còn thiếu" : "Tiền thừa"}</span><strong class="mono" style="color:${rec < tot ? "var(--ruby)" : "var(--emerald)"};">${money(Math.abs(rec - tot))}</strong></div>` : ""}`;
}

function saveVoucher() {
  const f = formDraft, isS = f.kind === "services", isP = f.kind === "purchases", isEdit = Boolean(f.editId);
  const perm = isS ? "createService" : isP ? "createPurchase" : "createSale";
  if (!requirePerm(perm)) return;

  const existing = isEdit ? db[f.kind].find((x) => x.id === f.editId) : null;
  if (isEdit && (!existing || existing.approvalStatus !== "Chờ duyệt")) {
    return showFormError("Phiếu không còn ở trạng thái Chờ duyệt nên không thể chỉnh sửa.");
  }

  const day = $("#v-day").value;
  if (!day || day > todayISO()) return showFormError("Ngày lập phiếu không hợp lệ hoặc vượt quá ngày hiện tại.");
  if (isDateLocked(day) || (existing && isDateLocked(existing.day))) {
    return showFormError(`Kỳ kế toán đã KHÓA — không thể lập hoặc sửa chứng từ trong kỳ này.`);
  }
  if (!f.lines.length) return showFormError("Phiếu phải có ít nhất 1 dòng chi tiết.");

  const cust = $("#v-cust")?.value.trim() || "Khách lẻ";
  const phone = $("#v-phone")?.value.trim() || "";
  if (isS && !$("#v-cust").value.trim()) return showFormError("Trường Khách hàng là bắt buộc.");
  if (isS && !isValidVNPhone(phone, true)) return showFormError("Trường Số điện thoại không hợp lệ (cần 10–11 chữ số VN, bắt đầu bằng 0 hoặc +84).");
  if (!isS && !isP && phone && !isValidVNPhone(phone, false)) return showFormError("Trường Số điện thoại khách hàng chưa đúng định dạng hợp lệ.");

  for (let i = 0; i < f.lines.length; i++) {
    const l = f.lines[i], nth = `Dòng ${i + 1} (${l.name}): `;
    if (!Number.isFinite(l.qty) || l.qty <= 0) return showFormError(nth + "Số lượng phải lớn hơn 0.");
    if (isS && !Number.isInteger(l.qty)) return showFormError(nth + "Số lượng dịch vụ phải là số nguyên dương.");
    if (!isS && !unitAllowsDecimal(l.unit) && !Number.isInteger(l.qty)) {
      return showFormError(nth + `Đơn vị tính “${l.unit}” chỉ cho phép nhập số nguyên (không nhập số thập phân).`);
    }
    if (isP && (!Number.isFinite(l.price) || l.price <= 0)) {
      return showFormError(nth + "Đơn giá mua phải lớn hơn 0 (không được nhập âm hoặc bằng 0).");
    }
    if (f.kind === "sales") {
      const avail = stockOf(l.id, "9999-12-31", isEdit ? "sales" : "", f.editId || "");
      if (l.qty > avail + 1e-9) {
        return showFormError(nth + `Số lượng bán (${num(l.qty)}) vượt tồn kho khả dụng (${num(avail)} ${l.unit}) — không cho phép tồn kho âm.`);
      }
    }
    if (isS) {
      const cost = l.qty * (l.base + l.extra);
      const minDep = Math.ceil((cost * db.rate) / 100);
      if (l.extra < 0) return showFormError(nth + "Chi phí riêng không được âm.");
      if (!l.due || l.due < day) return showFormError(nth + "Ngày giao dự kiến phải từ ngày lập phiếu trở đi.");
      if (l.deposit < minDep || l.deposit > cost) return showFormError(nth + `Tiền trả trước phải từ ${money(minDep)} (${db.rate}%) đến ${money(cost)}.`);
    }
  }

  // Khi sửa phiếu mua: kiểm tra TẤT CẢ sản phẩm (cũ + mới) xem tồn kho sau khi sửa có bị âm không
  if (isEdit && isP && existing) {
    const prodIds = new Set([...existing.lines.map((l) => l.id), ...f.lines.map((l) => l.id)]);
    for (const pid of prodIds) {
      const stockWithoutThis = stockOf(pid, "9999-12-31", "purchases", existing.id);
      const newQty = f.lines.filter((l) => l.id === pid).reduce((s, l) => s + l.qty, 0);
      if (stockWithoutThis + newQty < -1e-9) {
        const p = getProduct(pid);
        return showFormError(`Không thể giảm/xóa “${p?.name || pid}”: tồn kho sau khi sửa sẽ bị âm (${num(stockWithoutThis + newQty)}) vì hàng đã được bán ra.`);
      }
    }
  }

  const tot = voucherTotal(f);
  const method = $("#v-method")?.value || "Tiền mặt";
  const rec = +($("#v-received")?.value || 0);
  if (f.kind === "sales") {
    if (rec < tot) return showFormError(`Số tiền khách đưa chưa đủ tổng tiền phiếu (${money(tot)}).`);
    if (method === "Chuyển khoản" && rec !== tot) return showFormError("Thanh toán chuyển khoản phải ghi nhận đúng tổng tiền phiếu.");
  }

  const u = currentUser();
  const k = f.kind;
  let targetId = f.id;

  if (isEdit && existing) {
    existing.day = day;
    existing.customer = cust;
    existing.phone = phone;
    if (isP) existing.supplier = $("#v-sup").value;
    existing.method = method;
    existing.received = f.kind === "sales" ? rec : tot;
    existing.lines = structuredClone(f.lines);
    existing.updatedAt = nowVN();
    existing.updatedBy = u.id;
    if (isP) {
      existing.lines.forEach((l) => { const p = getProduct(l.id); if (p) p.buy = l.price; });
    }
    if (isS) {
      // Đồng bộ lại khoản thu trả trước ban đầu nếu chưa phát sinh thu bổ sung
      const firstCol = db.collections.find((c) => c.service === existing.id && c.kind === "Thu trả trước");
      if (firstCol) { firstCol.amount = voucherDeposits(existing); firstCol.day = day; firstCol.method = method; }
    }
    logAction("Sửa chứng từ", `${existing.id} · ${money(tot)} (Cập nhật trước khi duyệt & tính lại tồn kho)`);
    formDraft = null;
    route(k);
    openReceiptModal(k, existing.id);
    toast(`Đã cập nhật ${existing.id} và tính lại tồn kho thành công.`);
    return;
  }

  const record = {
    id: f.id, day, actor: u.id, actorName: u.name,
    customer: cust, phone, supplier: isP ? $("#v-sup").value : undefined,
    method, received: f.kind === "sales" ? rec : tot,
    rate: isS ? db.rate : undefined,
    approvalStatus: "Chờ duyệt",
    approver: null, approverName: "", approvedAt: "", rejectReason: "", cancelReason: "",
    lines: structuredClone(f.lines),
  };
  db[f.kind].push(record);
  if (isP) {
    record.lines.forEach((l) => { const p = getProduct(l.id); if (p) p.buy = l.price; });
  }
  if (isS && voucherDeposits(record) > 0) {
    db.collections.push({ id: nextId("PT", db.collections), service: record.id, day, amount: voucherDeposits(record), kind: "Thu trả trước", method, actor: u.id });
  }
  logAction("Lập chứng từ", `${record.id} · ${money(tot)} (Chờ Quản lý duyệt)`);
  formDraft = null;
  route(k);
  openReceiptModal(k, targetId);
  toast(`Đã lưu ${record.id} (trạng thái Chờ Quản lý duyệt).`);
}

function openReceiptModal(kind, id) {
  const r = db[kind].find((x) => x.id === id);
  if (!r) return;
  const u = currentUser();
  const cfg = storeCfg();
  const isS = kind === "services", isP = kind === "purchases";
  const title = isS ? "PHIẾU DỊCH VỤ KIM HOÀN" : isP ? "PHIẾU MUA HÀNG" : "HÓA ĐƠN BÁN HÀNG";
  const sup = isP ? getSupplier(r.supplier) : null;
  const actorName = r.actorName || accountNameById(r.actor);

  const isBad = isVoid(r);
  const approvalBanner = `
    <div class="notice ${isBad ? "" : "neutral"}" style="margin-bottom:14px;${isBad ? "background:var(--ruby-bg);border-color:#f2b8bc;color:var(--ruby);" : ""}">
      ${icon("shield", 18)}
      <div style="flex:1;">
        <div class="row between wrap">
          <span><strong>Trạng thái chứng từ:</strong> ${statusBadge(r.approvalStatus)}</span>
          <span class="sub">Người lập: <strong>${e(actorName)} (${e(r.actor)})</strong>${r.approverName ? ` · Duyệt bởi: <strong>${e(r.approverName)} (${e(r.approver)})</strong> lúc ${e(r.approvedAt)}` : ""}${r.cancelledBy ? ` · Hủy bởi: <strong>${e(accountNameById(r.cancelledBy))}</strong> lúc ${e(r.cancelledAt)}` : ""}</span>
        </div>
        ${r.rejectReason ? `<div style="margin-top:6px;"><strong>Lý do từ chối:</strong> ${e(r.rejectReason)}</div>` : ""}
        ${r.cancelReason ? `<div style="margin-top:6px;"><strong>Lý do hủy phiếu:</strong> ${e(r.cancelReason)}</div>` : ""}
      </div>
    </div>`;

  const html = `
    <div class="printbrand">${e(cfg.name)}</div>
    <div class="sub">${e(cfg.address)} · ${e(cfg.phone)}</div>
    <h2 style="text-align:center;margin:16px 0 14px;font-size:1.7rem;">${title}</h2>
    <div class="receipt-meta">
      <div><strong>Số phiếu:</strong> ${r.id}<br><strong>Ngày lập:</strong> ${fmtDate(r.day)}<br><strong>Người lập:</strong> ${e(actorName)} (${e(r.actor)})<br><strong>Trạng thái:</strong> ${e(r.approvalStatus)}${r.approverName ? ` — ${e(r.approverName)}` : ""}</div>
      <div>${isP ? `<strong>Nhà cung cấp:</strong> ${r.supplier} · ${e(sup?.name)}<br><strong>Địa chỉ:</strong> ${e(sup?.address)}<br><strong>SĐT:</strong> ${e(sup?.phone)}`
        : `<strong>Khách hàng:</strong> ${e(r.customer)}${r.phone ? `<br><strong>SĐT:</strong> ${e(r.phone)}` : ""}${isS ? `<br><strong>Tỷ lệ trả trước áp dụng:</strong> ${r.rate}%` : `<br><strong>Thanh toán:</strong> ${e(r.method)}`}`}</div>
    </div>
    ${isS ? table(["STT", "Dịch vụ", "~Giá CB", "~Chi phí riêng", "~Giá tính", "SL", "~Thành tiền", "~Trả trước", "Ngày giao", "Trạng thái"],
      r.lines.map((l, i) => tr([i + 1, e(l.name), `<div class="right mono">${money(l.base)}</div>`, `<div class="right mono">${money(l.extra)}</div>`, `<div class="right mono">${money(l.base + l.extra)}</div>`, l.qty, `<div class="right mono">${money(l.qty * (l.base + l.extra))}</div>`, `<div class="right mono">${money(l.deposit)}</div>`, fmtDate(l.due), statusBadge(l.status)])))
      : table(["STT", "Sản phẩm", "Loại", "SL", "ĐVT", "~Đơn giá", "~Thành tiền"],
      r.lines.map((l, i) => tr([i + 1, e(l.name), e(l.type), num(l.qty), e(l.unit), `<div class="right mono">${money(l.price)}</div>`, `<div class="right mono"><strong>${money(l.qty * l.price)}</strong></div>`])))}
    <div class="summary" style="margin-top:12px;border:1px solid var(--border);border-radius:12px;">
      <div class="summary-line total"><span>Tổng giá trị phiếu</span><strong class="mono">${money(voucherTotal(r))}</strong></div>
      ${isS ? `<div class="summary-line"><span>Trả trước ban đầu</span><strong class="mono">${money(voucherDeposits(r))}</strong></div>
               <div class="summary-line"><span>Tổng tiền đã thực thu</span><strong class="mono" style="color:var(--emerald);">${money(voucherCollected(r))}</strong></div>
               <div class="summary-line"><span>Còn phải thu hiện tại</span><strong class="mono" style="color:var(--ruby);">${money(Math.max(0, voucherTotal(r) - voucherCollected(r)))}</strong></div>`
        : !isP ? `<div class="summary-line"><span>Phương thức</span><strong>${e(r.method)}</strong></div>
                  <div class="summary-line"><span>Số tiền nhận</span><strong class="mono">${money(r.received)}</strong></div>
                  <div class="summary-line"><span>Tiền thừa</span><strong class="mono">${money(Math.max(0, r.received - voucherTotal(r)))}</strong></div>` : ""}
    </div>`;
  lastPrint = html;

  let extra = "";
  if (isS) {
    const cols = db.collections.filter((c) => c.service === id);
    extra = `<h3 style="margin:18px 0 8px;">Lịch sử thu tiền (${cols.length} lần)</h3>` +
      table(["Số phiếu thu", "Ngày thu", "Loại thu", "~Số tiền", "Hình thức", "Người thu"],
        cols.map((c) => tr([c.id, fmtDate(c.day), e(c.kind), `<div class="right mono"><strong>${money(c.amount)}</strong></div>`, e(c.method), e(accountNameById(c.actor))])));
  }

  const canModify = canEditOrCancelVoucher(kind, r);
  const canCollect = isS && can("createService") && !isVoid(r) && voucherTotal(r) > voucherCollected(r);
  const canApproveHere = can("approveVouchers") && r.approvalStatus === "Chờ duyệt" && r.actor !== u.id;
  const selfNotice = can("approveVouchers") && r.approvalStatus === "Chờ duyệt" && r.actor === u.id
    ? `<span class="sub" style="margin-right:auto;">Không được tự duyệt phiếu do chính mình lập.</span>` : "";

  const approveBtns = canApproveHere
    ? `<button type="button" class="danger" data-reject-voucher="${kind}:${id}">${icon("ban", 15)} Từ chối phiếu</button><button type="button" class="primary" data-approve-voucher="${kind}:${id}">${icon("check", 15)} Quản lý duyệt phiếu</button>`
    : selfNotice;

  const modifyBtns = canModify
    ? `<button type="button" class="secondary" data-edit-voucher="${kind}:${id}">${icon("edit", 14)} Sửa phiếu</button><button type="button" class="danger" data-cancel-voucher="${kind}:${id}">${icon("ban", 14)} Hủy phiếu</button>`
    : "";

  const custHistBtn = !isP && r.customer ? `<button type="button" class="quiet" data-cust-history="${e(r.customer)}|${e(r.phone || "")}">${icon("users", 14)} Lịch sử khách</button>` : "";

  const foot = `${approveBtns}${modifyBtns}${canCollect ? `<button type="button" class="primary" data-collect-svc="${id}">${icon("wallet", 15)} Ghi nhận thu tiền</button>` : ""}${custHistBtn}<button type="button" data-act="print-current" data-print-actor="${e(actorName)}" data-print-approver="${e(r.approverName || "")}">${icon("print", 15)} In phiếu A4</button><button type="button" class="quiet" data-act="close-modal">Đóng</button>`;
  modal(`Chi tiết chứng từ ${r.id}`, approvalBanner + html + extra, foot, isS ? 1120 : 880);
}

// ============================================================================
// 7. SERVICE STATUS BOARD (BÀN GIAO & CHUYỂN NGƯỢC)
// ============================================================================
function renderStatusPage() {
  return pageHead(...HEADINGS.status, `<button type="button" data-act="export-csv">${icon("export", 15)} Xuất CSV</button>`, "TIẾN ĐỘ DỊCH VỤ") + `
    <section class="card">
      <div class="toolbar">
        ${field("Tìm kiếm", "q", inp("q", "search", "", 'placeholder="Số phiếu, khách hàng, SĐT, dịch vụ…"'), "search")}
        ${field("Trạng thái", "f-st", sel("f-st", [["", "Tất cả"], ["Chưa giao", "Chưa giao"], ["Đã giao", "Đã giao"]]))}
        ${field("Lịch giao", "f-due", sel("f-due", [["", "Tất cả"], ["today", "Giao hôm nay"], ["late", "Quá hẹn"]]))}
        <button type="button" class="quiet" data-act="reset-filters">Đặt lại</button>
      </div>
      <div id="list-result"></div>
    </section>
    <div class="notice" style="margin-top:16px;">${icon("shield", 18)} <strong>Phân quyền bàn giao:</strong> Nhân viên bán hàng thực hiện bàn giao dịch vụ (Chưa giao → Đã giao). Chuyển ngược <strong>Đã giao → Chưa giao</strong> chỉ dành cho Quản lý hoặc nhân sự được Quản lý cấp quyền và bắt buộc ghi lý do.</div>`;
}

function filterStatus() {
  const td = todayISO(), qRaw = ($("#q")?.value || "").trim(), q = qRaw.toLowerCase(), qDig = phoneDigits(qRaw);
  const st = $("#f-st")?.value || "", due = $("#f-due")?.value || "";
  const list = db.services.filter((s) => !isRejected(s)).flatMap((s) => s.lines.map((l, i) => ({ s, l, i }))).filter(({ s, l }) =>
    ((s.id + " " + s.customer + " " + (s.phone || "") + " " + l.name).toLowerCase().includes(q) || (qDig && phoneDigits(s.phone).includes(qDig))) &&
    (!st || l.status === st) &&
    (!due || (due === "today" ? l.due === td : l.due < td && l.status === "Chưa giao"))
  ).sort((a, b) => a.l.due.localeCompare(b.l.due));

  const headers = ["STT", "Số phiếu", "Khách hàng", "Dịch vụ", "Ngày giao dự kiến", "Tình trạng", "Ghi chú", "Thao tác"];
  const cells = list.map(({ s, l, i }, k) => {
    let actHtml = `<span class="sub">Chỉ xem</span>`;
    if (l.status === "Chưa giao" && can("createService")) {
      actHtml = `<button type="button" class="small primary" data-chg-status="${s.id}:${i}">Bàn giao</button>`;
    } else if (l.status === "Đã giao" && can("revertServiceStatus")) {
      actHtml = `<button type="button" class="small quiet" data-chg-status="${s.id}:${i}">Chuyển chưa giao</button>`;
    }
    return [
      k + 1,
      `<button type="button" class="link" data-detail="services:${s.id}">${s.id}</button>`,
      `<strong>${e(s.customer)}</strong><div class="sub mono">${e(s.phone || "")}</div>`,
      e(l.name),
      `${fmtDate(l.due)}${l.due < td && l.status === "Chưa giao" ? " " + badge("Quá hẹn", "red") : ""}`,
      statusBadge(l.status),
      `<span style="font-size:0.8rem;">${e(l.note || "—")}</span>`,
      actHtml,
    ];
  });
  $("#list-result").innerHTML = table(headers, cells.map(tr));
  savedTables = [{ title: "Bảng Tình trạng dịch vụ", headers: headers.slice(0, -1), rows: cells.map((c) => c.slice(0, -1).map(stripHTML)) }];
}

// ============================================================================
// 8. STOCKTAKE (AUDIT) — NV KHO LẬP, QUẢN LÝ CHỈ XEM & DUYỆT, BÁN HÀNG CHỈ TRA CỨU
// ============================================================================
function rebuildAuditDraftForDate(dayISO) {
  auditDate = dayISO || todayISO();
  auditDraft = db.products.filter((p) => p.active).map((p) => {
    const sys = stockOf(p.id, auditDate);
    return { id: p.id, name: p.name, unit: getType(p.type)?.unit || "", system: sys, actual: sys, reason: "" };
  });
}

function renderAuditPage() {
  const u = currentUser();
  const canCreate = can("createAudit");
  if (canCreate) rebuildAuditDraftForDate(auditDate || todayISO());

  const historyCard = `
    <section class="card" style="${canCreate ? "margin-top:22px;" : ""}">
      <div class="cardhead">
        <h2>Danh sách Biên bản Kiểm kê kho (${db.audits.length})</h2>
        <span class="sub">${can("approveVouchers") ? "Quản lý xem chi tiết & duyệt xác nhận (không lập/sửa)" : "Tra cứu lịch sử kiểm kê"}</span>
      </div>
      ${table(["Số phiếu", "Ngày kiểm kê", "Người kiểm kê", "Số SP lệch", "Người duyệt", "Trạng thái", "Thao tác"],
        db.audits.slice().reverse().map((a) => {
          const diffCount = a.lines.filter((l) => Math.abs(l.actual - l.system) > 1e-6).length;
          return tr([
            `<button type="button" class="link" data-audit-view="${a.id}">${a.id}</button>`,
            fmtDate(a.day),
            `<strong>${e(a.actorName || accountNameById(a.actor))}</strong> <span class="sub">(${e(a.actor)})</span>`,
            diffCount ? badge(`${diffCount} SP lệch`, "red") : badge("Khớp toàn bộ", "green"),
            e(a.approverName || "Chờ Quản lý duyệt"),
            statusBadge(a.approvalStatus),
            `<button type="button" class="small ${can("approveVouchers") && a.approvalStatus === "Chờ duyệt" ? "primary" : "quiet"}" data-audit-view="${a.id}">${can("approveVouchers") && a.approvalStatus === "Chờ duyệt" ? "Xem & Duyệt" : "Chi tiết"}</button>`,
          ]);
        }))}
    </section>`;

  const createForm = canCreate ? `
    <form id="audit-form" class="card" novalidate>
      <div class="cardhead"><h2>Lập Phiếu kiểm kê kho mới</h2>${badge(nextId("KK", db.audits), "dark")}</div>
      <div class="pad">
        <div id="form-error" class="errorbox hidden"></div>
        <div class="field-grid" style="margin-bottom:12px;">
          ${field("Số phiếu kiểm kê", "au-id", inp("au-id", "text", nextId("KK", db.audits), "readonly"))}
          ${field('Ngày kiểm kê <span class="req">*</span>', "au-day", inp("au-day", "date", auditDate, `required max="${todayISO()}"`))}
          ${field("Người kiểm kê", "au-actor", inp("au-actor", "text", `${u.name} (${u.id})`, "readonly"))}
        </div>
        ${isDateLocked(auditDate) ? `<div class="errorbox" style="margin-bottom:0;">Kỳ kế toán tháng ${auditDate.slice(5, 7)}/${auditDate.slice(0, 4)} đã KHÓA — không thể lập phiếu kiểm kê trong kỳ này.</div>` : ""}
      </div>
      <div id="audit-rows"></div>
      <div class="pad"><div class="notice neutral">${icon("shield", 18)} Đổi ngày kiểm kê sẽ tự động tính lại đúng <strong>Tồn hệ thống tại ngày đó</strong>. Chênh lệch ≠ 0 bắt buộc ghi rõ lý do. Lưu phiếu sẽ gửi Quản lý duyệt độc lập và không tự sửa tồn kho.</div></div>
      <div class="form-actions">
        <span class="sub">Ảnh chụp tồn hệ thống tại ngày ${fmtDate(auditDate)}</span>
        <button type="submit" class="primary" ${isDateLocked(auditDate) ? "disabled" : ""}>${icon("check", 16)} Lưu phiếu kiểm kê (Gửi duyệt)</button>
      </div>
    </form>` : `
    <div class="notice" style="margin-bottom:18px;">
      ${icon("shield", 18)}
      <div>${can("approveVouchers")
        ? "<strong>Chế độ Quản lý:</strong> Bạn chỉ xem chi tiết và duyệt/từ chối phiếu kiểm kê do Nhân viên kho lập, không tự lập hoặc sửa số liệu kiểm kê."
        : "<strong>Chế độ Tra cứu:</strong> Nhân viên bán hàng chỉ được tra cứu danh sách và chi tiết biên bản kiểm kê kho (không lập kiểm kê)."}</div>
    </div>`;

  return pageHead(...HEADINGS.audit, "", canCreate ? "NGHIỆP VỤ KHO" : "TRA CỨU & DUYỆT KIỂM KÊ") + createForm + historyCard;
}

function renderAuditRows() {
  const el = $("#audit-rows");
  if (!el) return;
  el.innerHTML = table(["STT", "Sản phẩm", "~Tồn hệ thống", "Tồn thực tế", "~Chênh lệch", "Lý do chênh lệch"], auditDraft.map((l, i) => {
    const diff = Math.round((l.actual - l.system) * 1000) / 1000;
    const dec = unitAllowsDecimal(l.unit);
    return tr([
      i + 1,
      `<strong>${e(l.name)}</strong> <span class="sub">(${l.id} · ${e(l.unit)})</span>`,
      `<div class="right mono">${num(l.system)}</div>`,
      `<input type="number" step="${dec ? "0.1" : "1"}" min="0" data-au="${i}" data-aukey="actual" value="${l.actual}">`,
      `<div class="right mono" data-audiff="${i}" style="font-weight:700;color:${diff === 0 ? "var(--emerald)" : "var(--ruby)"};">${diff > 0 ? "+" : ""}${num(diff)}</div>`,
      `<input type="text" data-au="${i}" data-aukey="reason" value="${e(l.reason)}" placeholder="${diff !== 0 ? "Bắt buộc nhập lý do..." : "Khớp số liệu"}">`,
    ]);
  }));
}

function openAuditDetailModal(id) {
  const a = db.audits.find((x) => x.id === id);
  if (!a) return;
  const u = currentUser();
  const actorName = a.actorName || accountNameById(a.actor);

  const banner = `
    <div class="notice ${a.approvalStatus === "Từ chối" ? "" : "neutral"}" style="margin-bottom:14px;${a.approvalStatus === "Từ chối" ? "background:var(--ruby-bg);border-color:#f2b8bc;color:var(--ruby);" : ""}">
      ${icon("shield", 18)}
      <div style="flex:1;">
        <div class="row between wrap">
          <span><strong>Trạng thái duyệt:</strong> ${statusBadge(a.approvalStatus)}</span>
          <span class="sub">Người kiểm kê: <strong>${e(actorName)} (${e(a.actor)})</strong>${a.approverName ? ` · Duyệt bởi: <strong>${e(a.approverName)}</strong> lúc ${e(a.approvedAt)}` : ""}</span>
        </div>
        ${a.rejectReason ? `<div style="margin-top:6px;"><strong>Lý do từ chối:</strong> ${e(a.rejectReason)}</div>` : ""}
      </div>
    </div>`;

  const html = `
    <div class="printbrand">${e(storeCfg().name)}</div>
    <h2 style="text-align:center;margin:12px 0;">BIÊN BẢN KIỂM KÊ KHO</h2>
    <div class="receipt-meta">
      <div><strong>Số phiếu:</strong> ${a.id}<br><strong>Ngày kiểm kê:</strong> ${fmtDate(a.day)}</div>
      <div><strong>Người kiểm kê:</strong> ${e(actorName)} (${e(a.actor)})<br><strong>Quản lý xác nhận:</strong> ${e(a.approverName || "Chờ duyệt")}</div>
    </div>
    ${table(["STT", "Sản phẩm", "~Tồn hệ thống", "~Tồn thực tế", "~Chênh lệch", "Lý do"], a.lines.map((l, i) => {
      const diff = Math.round((l.actual - l.system) * 1000) / 1000;
      return tr([i + 1, e(l.name), `<div class="right mono">${num(l.system)}</div>`, `<div class="right mono">${num(l.actual)}</div>`, `<div class="right mono" style="color:${diff ? "var(--ruby)" : "var(--emerald)"};font-weight:700;">${diff > 0 ? "+" : ""}${num(diff)}</div>`, e(l.reason || "—")]);
    }))}`;
  lastPrint = html;

  const canApprove = can("approveVouchers") && a.approvalStatus === "Chờ duyệt" && a.actor !== u.id;
  const foot = `
    ${canApprove ? `<button type="button" class="danger" data-reject-voucher="audits:${a.id}">${icon("ban", 15)} Từ chối biên bản</button><button type="button" class="primary" data-approve-voucher="audits:${a.id}">${icon("check", 15)} Quản lý duyệt kiểm kê</button>`
      : a.approvalStatus === "Chờ duyệt" && a.actor === u.id ? `<span class="sub" style="margin-right:auto;">Người xác nhận phải là Quản lý khác người kiểm kê.</span>` : ""}
    <button type="button" data-act="print-current" data-print-actor="${e(actorName)}" data-print-approver="${e(a.approverName || "")}">${icon("print", 15)} In phiếu</button>
    <button type="button" class="quiet" data-act="close-modal">Đóng</button>`;
  modal(`Chi tiết phiếu kiểm kê ${a.id}`, banner + html, foot, 920);
}

// ============================================================================
// 9. REPORTS & ACCOUNTING PERIODS
// ============================================================================
function buildReportData(kind, ym) {
  if (kind === "inventory-report") {
    const start = ym + "-01";
    const last = new Date(+ym.slice(0, 4), +ym.slice(5, 7), 0).toISOString().slice(0, 10);
    return [{
      title: `BÁO CÁO TỒN KHO THÁNG ${ym.slice(5)}/${ym.slice(0, 4)}`,
      headers: ["STT", "Mã SP", "Sản phẩm", "ĐVT", "~Tồn đầu", "~Nhập mua", "~Xuất bán", "~Tồn cuối"],
      rows: db.products.map((p, i) => {
        const before = (arr) => arr.filter((r) => r.day < start && !isVoid(r)).flatMap((r) => r.lines).filter((l) => l.id === p.id).reduce((s, l) => s + l.qty, 0);
        const during = (arr) => arr.filter((r) => r.day >= start && r.day <= last && !isVoid(r)).flatMap((r) => r.lines).filter((l) => l.id === p.id).reduce((s, l) => s + l.qty, 0);
        const open = p.opening + before(db.purchases) - before(db.sales);
        const buy = during(db.purchases), sale = during(db.sales);
        return [i + 1, p.id, p.name, getType(p.type)?.unit || "", num(open), num(buy), num(sale), num(open + buy - sale)];
      }),
    }];
  }
  // CHỈ cộng phiếu bán ĐÃ DUYỆT và thực thu dịch vụ ĐÃ DUYỆT vào doanh thu chính thức
  const sets = [
    { title: "1. Doanh thu bán hàng (chỉ tính phiếu Đã duyệt)", src: db.sales.filter((r) => r.day.startsWith(ym) && isApproved(r)).map((r) => ({ day: r.day, amount: voucherTotal(r) })) },
    { title: "2. Doanh thu dịch vụ (tiền thực thu các phiếu Đã duyệt)", src: db.collections.filter((c) => { const sv = db.services.find((x) => x.id === c.service); return c.day.startsWith(ym) && sv && isApproved(sv); }).map((c) => ({ day: c.day, amount: c.amount })) },
  ];
  return sets.map((d) => {
    const sum = d.src.reduce((s, x) => s + x.amount, 0);
    const days = [...new Set(d.src.map((x) => x.day))].sort();
    return {
      title: d.title, total: sum,
      headers: ["STT", "Ngày", "Số giao dịch", "~Doanh thu", "~Tỷ lệ (%)"],
      rows: days.map((day, i) => {
        const list = d.src.filter((x) => x.day === day);
        const amt = list.reduce((s, x) => s + x.amount, 0);
        return [i + 1, fmtDate(day), list.length, money(amt), sum ? num((amt / sum) * 100) + "%" : "0%"];
      }),
    };
  });
}

function renderReportPage(kind) {
  const cfg = storeCfg();
  const reports = buildReportData(kind, reportMonth);
  savedTables = reports;
  const pStatus = getPeriodStatus(reportMonth);
  const periodBtns = can("manageSettings") ? (
    pStatus === "Mở"
      ? `<button type="button" class="small" data-period-act="Đã chốt">Chốt kỳ tháng ${reportMonth.slice(5)}</button>`
      : pStatus === "Đã chốt"
      ? `<button type="button" class="primary small" data-period-act="Đã khóa">${icon("lock", 14)} Khóa kỳ kế toán</button><button type="button" class="quiet small" data-period-act="Mở">Mở lại kỳ</button>`
      : `<button type="button" class="small danger" data-period-act="Mở">Mở khóa kỳ</button>`
  ) : "";

  let revSummary = "";
  if (kind === "revenue-report") {
    const mSalesAll = db.sales.filter((r) => r.day.startsWith(reportMonth));
    const sApproved = mSalesAll.filter((r) => isApproved(r));
    const sPending = mSalesAll.filter((r) => r.approvalStatus === "Chờ duyệt");
    const sVoid = mSalesAll.filter((r) => isVoid(r));
    revSummary = `
      <div class="desk-ribbon" style="grid-template-columns:repeat(3,minmax(0,1fr));margin:18px 0;">
        <div class="ribbon-card"><span class="ribbon-icon">${icon("receipt", 20)}</span><div><span>Doanh thu bán hàng (Đã duyệt)</span><b>${money(reports[0].total)}</b><small>${sApproved.length} phiếu đã duyệt</small></div></div>
        <div class="ribbon-card"><span class="ribbon-icon">${icon("tool", 20)}</span><div><span>Thực thu dịch vụ (Đã duyệt)</span><b>${money(reports[1].total)}</b><small>Chỉ tính phiếu dịch vụ đã duyệt</small></div></div>
        <div class="ribbon-card"><span class="ribbon-icon">${icon("wallet", 20)}</span><div><span>Tổng doanh thu chính thức</span><b style="color:var(--gold-600);">${money(reports[0].total + reports[1].total)}</b><small>Loại trừ Chờ duyệt / Từ chối / Đã hủy</small></div></div>
      </div>
      <section class="card" style="margin-bottom:18px;">
        <div class="cardhead"><h3>Phân loại phiếu bán hàng trong tháng theo trạng thái</h3><span class="sub">Đảm bảo không cộng nhầm phiếu đang chờ hoặc đã hủy</span></div>
        ${table(["Trạng thái chứng từ", "~Số phiếu", "~Giá trị", "Cách hạch toán doanh thu"], [
          tr([statusBadge("Đã duyệt"), `<div class="right">${sApproved.length}</div>`, `<div class="right mono"><strong>${money(sApproved.reduce((a, b) => a + voucherTotal(b), 0))}</strong></div>`, badge("Cộng vào doanh thu tháng", "green")]),
          tr([statusBadge("Chờ duyệt"), `<div class="right">${sPending.length}</div>`, `<div class="right mono">${money(sPending.reduce((a, b) => a + voucherTotal(b), 0))}</div>`, badge("Chưa cộng — chờ Quản lý duyệt", "amber")]),
          tr([statusBadge("Từ chối / Đã hủy"), `<div class="right">${sVoid.length}</div>`, `<div class="right mono">${money(sVoid.reduce((a, b) => a + voucherTotal(b), 0))}</div>`, badge("Loại trừ hoàn toàn", "red")]),
        ])}
      </section>`;
  }

  const reportHTML = `
    <div class="pad" style="text-align:center;border-bottom:1px solid var(--border);">
      <div class="printbrand">${e(cfg.name)}</div>
      <h2 style="font-size:1.7rem;margin:6px 0 2px;">${kind === "inventory-report" ? "BÁO CÁO TỒN KHO THEO THÁNG" : "BÁO CÁO DOANH THU THEO THÁNG"}</h2>
      <div class="sub">Kỳ tháng ${+reportMonth.slice(5, 7)} năm ${reportMonth.slice(0, 4)} · Trạng thái kỳ: <strong>${pStatus}</strong></div>
    </div>
    ${reports.map((r) => `
      <div>
        ${kind === "revenue-report" ? `<div class="cardhead"><h3>${r.title}</h3><strong class="mono" style="color:var(--gold-600);">${money(r.total)}</strong></div>` : ""}
        ${table(r.headers, r.rows.map((row) => tr(row.map((cell, ci) => r.headers[ci].startsWith("~") ? `<div class="right mono">${e(cell)}</div>` : e(cell)))))}
      </div>`).join("")}`;
  lastPrint = reportHTML;

  return pageHead(...HEADINGS[kind], `<button type="button" data-act="print-current">${icon("print", 15)} In báo cáo</button><button type="button" class="primary" data-act="export-csv">${icon("export", 15)} Xuất CSV</button>`, "BÁO CÁO QUẢN TRỊ") + `
    <section class="card" style="margin-bottom:18px;">
      <div class="toolbar">
        ${field("Chọn kỳ báo cáo (Tháng/Năm)", "rep-month", inp("rep-month", "month", reportMonth))}
        <button type="button" class="primary" data-act="rep-run">Lập báo cáo</button>
        <div style="margin-left:auto;" class="row wrap">
          <span class="sub">Kỳ kế toán:</span> ${statusBadge(pStatus)} ${periodBtns}
        </div>
      </div>
    </section>
    ${revSummary}
    <section class="card">${reportHTML}</section>`;
}

// ============================================================================
// 10. PERMISSION DELEGATION & USER MANAGEMENT (CẤP PHÁT QUYỀN — QUẢN LÝ)
// ============================================================================
function renderPermissionsPage() {
  const u = currentUser();
  const headers = ["Mã NV", "Họ tên & Tài khoản", "Vai trò", "Quyền đang được cấp", "Trạng thái", "Thao tác"];
  const rows = db.accounts.map((acc) => {
    const activeLabels = PERM_DEFS.filter((d) => {
      if (acc.role === "manager" && d.lockedOffForManager) return false;
      return Boolean(acc.perms && acc.perms[d.key]);
    }).map((d) => badge(d.label.split("(")[0].trim(), d.group === "Kiểm soát" ? "blue" : d.group === "Quản trị" ? "dark" : ""));
    return tr([
      `<strong style="color:var(--gold-600);">${acc.id}</strong>`,
      `<strong>${e(acc.name)}</strong><div class="sub"><code>${e(acc.username)}</code></div>`,
      badge(ROLE_LABELS[acc.role] || acc.role, acc.role === "manager" ? "dark" : acc.role === "kho" ? "blue" : ""),
      `<div class="row wrap" style="gap:5px;">${badge("Tra cứu toàn bộ", "green")}${activeLabels.join("")}</div>`,
      statusBadge(acc.active ? "Đang hoạt động" : "Tạm khóa"),
      `<div class="row wrap">
        <button type="button" class="small primary" data-edit-perms="${acc.id}">${icon("key", 14)} Cấp quyền</button>
        ${acc.id !== u.id ? `<button type="button" class="small quiet" data-toggle-acc="${acc.id}">${acc.active ? "Khóa TK" : "Mở khóa"}</button><button type="button" class="small quiet danger" data-del-acc="${acc.id}" ${accountUsed(acc.id) ? 'disabled title="Tài khoản đã phát sinh giao dịch/nhật ký, chỉ được Tạm khóa"' : ""}>${icon("trash", 14)}</button>` : `<span class="sub">(Đang đăng nhập)</span>`}
      </div>`,
    ]);
  });

  return pageHead(...HEADINGS.permissions, `<button type="button" class="primary" data-act="open-new-account">${icon("plus", 15)} Tạo tài khoản mới</button>`, "PHÂN QUYỀN & TRÁCH NHIỆM") + `
    <div class="notice" style="margin-bottom:18px;">
      ${icon("shield", 19)}
      <div><strong>Ma trận phân quyền chuẩn SevenTeen Jewellers:</strong> <strong>Tra cứu</strong> mở mặc định cho mọi tài khoản. <strong>Quản lý</strong> được cấp phát quyền cho người khác và duyệt mọi loại phiếu, nhưng luôn bị khóa cứng quyền lập/sửa chứng từ (Bán, Mua, Dịch vụ, Kiểm kê) để bảo đảm tính khách quan khi kiểm tra sai phạm.</div>
    </div>
    <section class="card">
      <div class="cardhead"><h2>Danh sách Tài khoản &amp; Quyền hạn (${db.accounts.length} nhân sự)</h2><span class="sub">Thay đổi quyền có hiệu lực ngay lập tức và được ghi Nhật ký</span></div>
      ${table(headers, rows)}
    </section>`;
}

function openEditPermsModal(accId) {
  if (!requirePerm("manageUsers")) return;
  const acc = db.accounts.find((a) => a.id === accId);
  if (!acc) return;
  const isMgr = acc.role === "manager";
  const permListHtml = PERM_DEFS.map((d) => {
    const lockedOff = isMgr && d.lockedOffForManager;
    const checked = !lockedOff && Boolean(acc.perms?.[d.key]);
    return `
      <label class="choice-card ${checked ? "selected" : ""} ${lockedOff ? "unavailable" : ""}" style="padding:10px 12px;">
        <input type="checkbox" name="perm_${d.key}" value="1" ${checked ? "checked" : ""} ${lockedOff ? "disabled" : ""}>
        <span>
          <strong>${e(d.label)}</strong>
          <small>${lockedOff ? "Khóa tắt với vai trò Quản lý (nguyên tắc tách bạch lập & duyệt)" : `Nhóm: ${d.group}`}</small>
        </span>
      </label>`;
  }).join("");

  modal(`Cấp phát quyền — ${e(acc.name)} (${acc.id})`, `
    <form id="edit-perms-form" data-acc="${acc.id}">
      <div class="field-grid" style="grid-template-columns:1fr 1fr;margin-bottom:14px;">
        ${field("Vai trò chính", "ep-role", sel("ep-role", [["manager", "Quản lý cửa hàng"], ["staff", "Nhân viên bán hàng"], ["kho", "Nhân viên kho"]], acc.role))}
        <div class="field"><label>Đặt nhanh theo mẫu vai trò</label><button type="button" class="secondary" data-act="apply-role-preset">Áp dụng bộ quyền chuẩn của vai trò</button></div>
      </div>
      <div class="notice neutral" style="margin-bottom:14px;">Quyền <strong>Tra cứu (Tồn kho, Chứng từ, Khách hàng, Danh mục)</strong> luôn được bật cho mọi vai trò.</div>
      <div id="perm-cards-grid" class="choice-grid" style="grid-template-columns:1fr 1fr;margin:0;">${permListHtml}</div>
      <div class="actions" style="justify-content:flex-end;margin-top:18px;">
        <button type="button" data-act="close-modal">Hủy</button>
        <button type="submit" class="primary">${icon("check", 15)} Lưu cấp phát quyền</button>
      </div>
    </form>`, "", 820);
}

function openNewAccountModal() {
  if (!requirePerm("manageUsers")) return;
  modal("Tạo tài khoản nhân viên mới", `
    <form id="new-account-form" novalidate>
      <div id="form-error" class="errorbox hidden"></div>
      <div class="field-grid" style="grid-template-columns:1fr 1fr;">
        ${field('Họ và tên <span class="req">*</span>', "na-name", inp("na-name", "text", "", 'required placeholder="Phạm Ngọc Anh"'))}
        ${field('Vai trò <span class="req">*</span>', "na-role", sel("na-role", [["staff", "Nhân viên bán hàng"], ["kho", "Nhân viên kho"], ["manager", "Quản lý cửa hàng"]], "staff"))}
        ${field('Tên đăng nhập <span class="req">*</span>', "na-user", inp("na-user", "text", "", 'required placeholder="ngocanh"'))}
        ${field('Mật khẩu <span class="req">*</span>', "na-pass", inp("na-pass", "password", "", 'required placeholder="Tối thiểu 6 ký tự"'))}
      </div>
      <div class="notice neutral" style="margin-top:14px;">Tài khoản mới tự động nhận bộ quyền chuẩn theo vai trò; bạn có thể tùy chỉnh chi tiết từng quyền ngay sau khi tạo.</div>
      <div class="actions" style="justify-content:flex-end;margin-top:18px;">
        <button type="button" data-act="close-modal">Hủy</button>
        <button type="submit" class="primary">Tạo tài khoản</button>
      </div>
    </form>`, "", 640);
}

// ============================================================================
// 11. SETTINGS & BACKUP/RESTORE (NO CHAPTER 7 SPEC!)
// ============================================================================
function renderSettingsPage() {
  const cfg = storeCfg();
  return pageHead(...HEADINGS.settings, "", "QUẢN TRỊ HỆ THỐNG") + `
    <div class="stack">
      <div class="notice">${icon("shield", 18)} Mọi quy định hệ thống (tỷ lệ trả trước, ngưỡng tồn thấp, thông tin cửa hàng, quy tắc ĐVT nguyên/thập phân, % lợi nhuận) đều điều chỉnh động trên giao diện theo phân quyền và không sửa ngược phiếu lịch sử.</div>
      <div class="desk-2col" style="margin-bottom:0;">
        <section class="card">
          <div class="cardhead"><h2>Quy định vận hành &amp; Thông tin cửa hàng</h2>${badge(num(db.rate) + "% cọc · ≤ " + cfg.minStockWarn + " tồn thấp", "dark")}</div>
          <form id="rate-form" class="pad" novalidate>
            <div id="settings-error" class="errorbox hidden"></div>
            <div class="field-grid" style="grid-template-columns:1fr 1fr;margin-bottom:14px;">
              ${field('Tỷ lệ trả trước tối thiểu (%) <span class="req">*</span>', "set-rate", inp("set-rate", "number", db.rate, "required min='0' max='100' step='0.5'"))}
              ${field('Ngưỡng cảnh báo tồn thấp <span class="req">*</span>', "set-warn", inp("set-warn", "number", cfg.minStockWarn, "required min='0' step='1'"))}
              ${field('Tên cửa hàng <span class="req">*</span>', "set-name", inp("set-name", "text", cfg.name, "required"))}
              ${field('Số điện thoại cửa hàng <span class="req">*</span>', "set-phone", inp("set-phone", "tel", cfg.phone, "required"))}
              ${field('Địa chỉ cửa hàng <span class="req">*</span>', "set-addr", inp("set-addr", "text", cfg.address, "required"), "full")}
            </div>
            <button type="submit" class="primary">${icon("check", 15)} Lưu toàn bộ quy định</button>
          </form>
        </section>
        <section class="card">
          <div class="cardhead"><h2>Đơn vị tính &amp; Quy tắc thập phân (${db.units.length})</h2><button type="button" class="small primary" data-act="add-unit">${icon("plus", 14)} Thêm ĐVT</button></div>
          ${table(["Đơn vị tính", "Kiểu số lượng", "Thao tác"], db.units.map((u, i) => {
            const uName = unitNameOf(u), allowDec = unitAllowsDecimal(uName), used = unitUsed(uName);
            return tr([
              `<strong>${e(uName)}</strong>`,
              allowDec ? badge("Cho phép thập phân", "blue") : badge("Chỉ số nguyên", "gray"),
              `<div class="row"><button type="button" class="small quiet" data-edit-unit="${i}">${icon("edit", 13)} Sửa</button><button type="button" class="small quiet danger" data-del-unit="${i}" ${used ? 'disabled title="ĐVT đang gắn với Loại SP, không thể xóa"' : ""}>${icon("trash", 13)}</button></div>`,
            ]);
          }))}
        </section>
      </div>

      <section class="card">
        <div class="cardhead"><h2>Loại sản phẩm &amp; Tỷ lệ lợi nhuận</h2><button type="button" class="small primary" data-edit-type="">${icon("plus", 14)} Thêm loại SP</button></div>
        ${table(["Mã loại", "Tên loại sản phẩm", "Đơn vị tính", "~% Lợi nhuận", "Thao tác"], db.types.map((t) => {
          const used = typeUsed(t.id);
          return tr([
            `<strong>${t.id}</strong>`, e(t.name), `${e(t.unit)} <span class="sub">(${unitAllowsDecimal(t.unit) ? "Thập phân" : "Nguyên"})</span>`,
            `<div class="right mono"><strong>${num(t.profit)}%</strong></div>`,
            `<div class="row"><button type="button" class="small quiet" data-edit-type="${t.id}">${icon("edit", 14)} Sửa</button><button type="button" class="small quiet danger" data-del-type="${t.id}" ${used ? 'disabled title="Loại SP đã có sản phẩm liên kết, không thể xóa"' : ""}>${icon("trash", 14)}</button></div>`,
          ]);
        }))}
      </section>

      <section class="card">
        <div class="cardhead"><h2>Sao lưu &amp; Phục hồi Dữ liệu JSON</h2>${icon("shield", 18)}</div>
        <div class="pad">
          <p class="sub" style="margin-top:0;">Xuất toàn bộ cơ sở dữ liệu cửa hàng thành tệp JSON để sao lưu an toàn, hoặc phục hồi từ tệp đã lưu trước đó.</p>
          <div class="row wrap">
            <button type="button" class="primary" data-act="backup-json">${icon("export", 15)} Tải bản sao lưu (.json)</button>
            <label class="btn" style="cursor:pointer;">${icon("export", 15)} Phục hồi từ tệp .json<input type="file" id="restore-json" accept=".json,application/json" class="hidden"></label>
            <button type="button" class="danger quiet" data-act="reset-demo">Khôi phục dữ liệu mẫu ban đầu</button>
          </div>
        </div>
      </section>

      <section class="card">
        <div class="cardhead"><h2>Nhật ký thao tác, duyệt phiếu &amp; phân quyền</h2><span class="sub">${db.logs.length} bản ghi</span></div>
        ${table(["Thời điểm", "Người thực hiện", "Hành động", "Chi tiết"], db.logs.slice(0, 40).map((l) => tr([
          e(l.time), `<strong>${e(l.name)}</strong> <span class="sub">(${e(l.actor)})</span>`, badge(l.action, "gray"), e(l.detail),
        ])))}
      </section>
    </div>`;
}

// ============================================================================
// 12. APPROVAL / REJECTION EXECUTION
// ============================================================================
function approveVoucher(kind, id) {
  if (!requirePerm("approveVouchers")) return;
  const u = currentUser();
  const list = db[kind];
  const r = list?.find((x) => x.id === id);
  if (!r) return;
  if (r.approvalStatus !== "Chờ duyệt") return toast("Phiếu này đã được xử lý duyệt trước đó.");
  if (r.actor === u.id) return toast("Người duyệt phải khác người lập phiếu để đảm bảo khách quan.");
  if (isDateLocked(r.day)) return toast("Kỳ kế toán chứa chứng từ này đã KHÓA.");

  r.approvalStatus = "Đã duyệt";
  r.approver = u.id;
  r.approverName = u.name;
  r.approvedAt = nowVN();
  r.rejectReason = "";
  logAction("Duyệt chứng từ", `${r.id} (${kind}) — duyệt bởi ${u.name}`);
  closeModal();
  renderAdmin();
  toast(`Đã duyệt xác nhận chứng từ ${r.id}.`);
}

function openRejectModal(kind, id) {
  if (!requirePerm("approveVouchers")) return;
  const r = db[kind]?.find((x) => x.id === id);
  if (!r || r.approvalStatus !== "Chờ duyệt") return;
  modal(`Từ chối chứng từ ${id}`, `
    <form id="reject-voucher-form" data-kind="${kind}" data-id="${id}" novalidate>
      <div id="form-error" class="errorbox hidden"></div>
      <div class="notice" style="margin-bottom:14px;">Từ chối <strong>${id}</strong> (lập bởi <strong>${e(r.actorName || accountNameById(r.actor))}</strong>). Nội dung phiếu được giữ nguyên làm bằng chứng và đánh dấu <strong>Từ chối</strong> (không tính vào tồn kho / doanh thu).</div>
      ${field('Lý do từ chối <span class="req">*</span>', "rej-reason", `<textarea id="rej-reason" rows="3" required placeholder="Ghi rõ sai sót cần quy trách nhiệm hoặc lý do không duyệt..."></textarea>`)}
      <div class="actions" style="justify-content:flex-end;margin-top:16px;">
        <button type="button" data-act="close-modal">Hủy</button>
        <button type="submit" class="danger">${icon("ban", 15)} Xác nhận từ chối</button>
      </div>
    </form>`, "", 560);
}

// ============================================================================
// 13. GLOBAL EVENT HANDLERS
// ============================================================================
document.addEventListener("click", (ev) => {
  const target = ev.target.closest("[data-go],[data-act],[data-view-product],[data-detail],[data-edit-voucher],[data-cancel-voucher],[data-add-master],[data-edit-master],[data-del-master],[data-vrm],[data-collect-svc],[data-chg-status],[data-audit-view],[data-approve-voucher],[data-reject-voucher],[data-period-act],[data-edit-type],[data-del-type],[data-edit-unit],[data-del-unit],[data-toggle-pw],[data-staff-demo],[data-chart-days],[data-cust-history],[data-edit-perms],[data-toggle-acc],[data-del-acc]");
  if (!target) return;
  if (target.tagName === "A") ev.preventDefault();

  if (target.dataset.togglePw) {
    const inpEl = $("#" + target.dataset.togglePw);
    if (inpEl) { inpEl.type = inpEl.type === "password" ? "text" : "password"; target.textContent = inpEl.type === "password" ? "Hiện" : "Ẩn"; }
    return;
  }

  if (target.dataset.staffDemo) {
    const uName = target.dataset.staffDemo;
    const acc = db.accounts.find((a) => a.username === uName && a.active);
    if (!acc) return toast("Tài khoản demo này hiện đang bị khóa hoặc không tồn tại.");
    userId = acc.id;
    closeModal();
    navigate("home");
    toast(`Đã đăng nhập: ${acc.name} (${ROLE_LABELS[acc.role]}).`);
    return;
  }

  if (target.dataset.go) {
    $$(".nav-dropdown[open]").forEach((d) => (d.open = false));
    return navigate(target.dataset.go);
  }
  if (target.dataset.viewProduct) return openProductDetail3D(target.dataset.viewProduct);
  if (target.dataset.custHistory) {
    const [n, p] = target.dataset.custHistory.split("|");
    return openCustomerHistoryModal(n, p);
  }
  if (target.dataset.detail) { const [k, id] = target.dataset.detail.split(":"); return openReceiptModal(k, id); }
  if (target.dataset.editVoucher) { const [k, id] = target.dataset.editVoucher.split(":"); return openEditVoucher(k, id); }
  if (target.dataset.cancelVoucher) { const [k, id] = target.dataset.cancelVoucher.split(":"); return openCancelVoucherModal(k, id); }
  if (target.dataset.auditView) return openAuditDetailModal(target.dataset.auditView);
  if (target.dataset.approveVoucher) { const [k, id] = target.dataset.approveVoucher.split(":"); return approveVoucher(k, id); }
  if (target.dataset.rejectVoucher) { const [k, id] = target.dataset.rejectVoucher.split(":"); return openRejectModal(k, id); }
  if (target.dataset.chartDays) { chartDays = Number(target.dataset.chartDays); return renderAdmin(); }
  if (target.dataset.addMaster) return openMasterDialog(target.dataset.addMaster);
  if (target.dataset.editMaster) { const [k, id] = target.dataset.editMaster.split(":"); return openMasterDialog(k, id); }
  if (target.dataset.delMaster) {
    const [k, id] = target.dataset.delMaster.split(":");
    if (!requirePerm("manageCatalog")) return;
    if (masterUsed(k, id)) return toast("Đối tượng đã phát sinh giao dịch, không thể xóa vật lý.");
    return confirmBox("Xóa khỏi danh mục?", `Bạn chắc chắn muốn xóa ${id}?`, "Xóa", () => {
      db[k] = db[k].filter((x) => x.id !== id);
      logAction("Xóa danh mục", id);
      closeModal(); renderAdmin(); toast("Đã xóa " + id);
    });
  }
  if (target.dataset.vrm !== undefined) { formDraft.lines.splice(Number(target.dataset.vrm), 1); return renderVoucherLines(); }
  if (target.dataset.collectSvc) {
    if (!requirePerm("createService", "Chỉ Nhân viên bán hàng được ghi nhận thu tiền dịch vụ.")) return;
    const id = target.dataset.collectSvc;
    const r = db.services.find((x) => x.id === id);
    const due = Math.max(0, voucherTotal(r) - voucherCollected(r));
    return modal(`Ghi nhận thu tiền · ${id}`, `
      <div class="notice" style="margin-bottom:14px;">Khách hàng: <strong>${e(r.customer)}</strong> · Còn phải thu: <strong class="mono">${money(due)}</strong></div>
      <form id="collect-form" data-id="${id}" novalidate>
        <div id="form-error" class="errorbox hidden"></div>
        <div class="field-grid">
          ${field('Ngày thu <span class="req">*</span>', "col-day", inp("col-day", "date", todayISO(), `required min="${r.day}" max="${todayISO()}"`))}
          ${field('Số tiền thu (₫) <span class="req">*</span>', "col-amt", inp("col-amt", "number", due, `required min="1" max="${due}"`))}
          ${field("Hình thức", "col-pm", sel("col-pm", ["Tiền mặt", "Chuyển khoản"]))}
        </div>
        <div class="actions" style="justify-content:flex-end;margin-top:18px;">
          <button type="button" data-act="close-modal">Hủy</button>
          <button type="submit" class="primary">Xác nhận thu tiền</button>
        </div>
      </form>`, "", 620);
  }
  if (target.dataset.chgStatus) {
    const [id, idxStr] = target.dataset.chgStatus.split(":"), idx = Number(idxStr);
    const s = db.services.find((x) => x.id === id), l = s.lines[idx], rev = l.status === "Đã giao";
    if (rev && !requirePerm("revertServiceStatus", "Chỉ Quản lý hoặc người được cấp quyền mới được chuyển ngược về Chưa giao.")) return;
    if (!rev && !requirePerm("createService", "Chỉ Nhân viên bán hàng mới được bàn giao dịch vụ.")) return;
    return modal(rev ? "Chuyển ngược về Chưa giao" : "Xác nhận Bàn giao dịch vụ", `
      <form id="status-chg-form" data-id="${id}" data-idx="${idx}" novalidate>
        <div id="form-error" class="errorbox hidden"></div>
        <p style="margin-top:0;"><strong>${e(s.customer)}</strong> (${id}) — ${e(l.name)}</p>
        <div class="notice" style="margin-bottom:14px;">${e(l.status)} → <strong>${rev ? "Chưa giao" : "Đã giao"}</strong></div>
        ${field(rev ? 'Lý do chuyển ngược <span class="req">*</span>' : "Ghi chú bàn giao", "st-note", `<textarea id="st-note" rows="3" ${rev ? "required" : ""}>${e(l.note || "")}</textarea>`)}
        <div class="actions" style="justify-content:flex-end;margin-top:16px;">
          <button type="button" data-act="close-modal">Hủy</button>
          <button type="submit" class="primary">Xác nhận</button>
        </div>
      </form>`, "", 540);
  }
  if (target.dataset.periodAct) {
    if (!requirePerm("manageSettings")) return;
    const st = target.dataset.periodAct;
    const u = currentUser();
    db.periods[reportMonth] = { status: st, updatedAt: nowVN(), updatedBy: u.id };
    logAction("Cập nhật kỳ kế toán", `Tháng ${reportMonth} → ${st}`);
    renderAdmin();
    return toast(`Kỳ tháng ${reportMonth} đã chuyển sang trạng thái "${st}".`);
  }
  if (target.dataset.editPerms) return openEditPermsModal(target.dataset.editPerms);
  if (target.dataset.toggleAcc) {
    if (!requirePerm("manageUsers")) return;
    const acc = db.accounts.find((a) => a.id === target.dataset.toggleAcc);
    if (!acc || acc.id === currentUser().id) return;
    acc.active = !acc.active;
    logAction("Trạng thái tài khoản", `${acc.id} (${acc.name}) → ${acc.active ? "Đang hoạt động" : "Tạm khóa"}`);
    renderAdmin();
    return toast(`Đã ${acc.active ? "mở khóa" : "tạm khóa"} tài khoản ${acc.name}.`);
  }
  if (target.dataset.delAcc) {
    if (!requirePerm("manageUsers")) return;
    const id = target.dataset.delAcc;
    if (id === currentUser().id) return toast("Không thể tự xóa tài khoản đang đăng nhập.");
    if (accountUsed(id)) return toast("Tài khoản đã phát sinh giao dịch/nhật ký, chỉ được Tạm khóa.");
    return confirmBox("Xóa tài khoản?", `Xác nhận xóa vĩnh viễn tài khoản ${id}?`, "Xóa", () => {
      db.accounts = db.accounts.filter((a) => a.id !== id);
      logAction("Xóa tài khoản", id);
      closeModal(); renderAdmin(); toast("Đã xóa tài khoản " + id);
    });
  }
  if (target.dataset.editType !== undefined) {
    if (!requirePerm("manageSettings")) return;
    const id = target.dataset.editType;
    const unitNames = db.units.map(unitNameOf);
    const t = id ? getType(id) : { id: nextId("LSP", db.types, 2), name: "", unit: unitNames[0] || "Chiếc", profit: 10 };
    const hasProd = id && typeUsed(id);
    return modal(id ? "Sửa loại sản phẩm" : "Thêm loại sản phẩm", `
      <form id="type-form" data-id="${id}" novalidate>
        <div id="form-error" class="errorbox hidden"></div>
        <div class="field-grid" style="grid-template-columns:1fr 1fr;">
          ${field("Mã loại", "t-id", inp("t-id", "text", t.id, "readonly"))}
          ${field('Tên loại <span class="req">*</span>', "t-name", inp("t-name", "text", t.name, "required"))}
          ${field('Đơn vị tính <span class="req">*</span>', "t-unit", sel("t-unit", unitNames, t.unit, hasProd ? "disabled" : ""))}
          ${field('% Lợi nhuận (0–500) <span class="req">*</span>', "t-prof", inp("t-prof", "number", t.profit, "required min='0' max='500' step='0.5'"))}
        </div>
        ${hasProd ? `<div class="notice neutral" style="margin-top:12px;">Loại sản phẩm đã có sản phẩm liên kết nên khóa đổi Đơn vị tính để giữ tính nhất quán.</div>` : ""}
        <div class="actions" style="justify-content:flex-end;margin-top:16px;"><button type="button" data-act="close-modal">Hủy</button><button type="submit" class="primary">Lưu loại SP</button></div>
      </form>`, "", 560);
  }
  if (target.dataset.delType) {
    if (!requirePerm("manageSettings")) return;
    const id = target.dataset.delType;
    if (typeUsed(id)) return toast("Loại sản phẩm đã có sản phẩm liên kết, không thể xóa vật lý.");
    return confirmBox("Xóa loại sản phẩm?", `Xác nhận xóa loại sản phẩm ${id}?`, "Xóa", () => {
      db.types = db.types.filter((t) => t.id !== id);
      logAction("Xóa loại SP", id);
      closeModal(); renderAdmin(); toast("Đã xóa loại SP " + id);
    });
  }
  if (target.dataset.editUnit !== undefined) {
    if (!requirePerm("manageSettings")) return;
    const idx = Number(target.dataset.editUnit);
    const uObj = db.units[idx];
    const uName = unitNameOf(uObj);
    const allowDec = unitAllowsDecimal(uName);
    return modal("Sửa Đơn vị tính & Quy tắc số lượng", `
      <form id="unit-form" data-idx="${idx}" novalidate>
        <div id="form-error" class="errorbox hidden"></div>
        <div class="stack" style="gap:12px;">
          ${field('Tên đơn vị tính <span class="req">*</span>', "u-name", inp("u-name", "text", uName, "required"))}
          ${field('Kiểu số lượng <span class="req">*</span>', "u-dec", sel("u-dec", [["0", "Chỉ số nguyên (VD: Chiếc, Cặp, Viên)"], ["1", "Cho phép số thập phân (VD: Chỉ, Lượng)"]], allowDec ? "1" : "0"))}
        </div>
        <div class="actions" style="justify-content:flex-end;margin-top:16px;"><button type="button" data-act="close-modal">Hủy</button><button type="submit" class="primary">Lưu ĐVT</button></div>
      </form>`, "", 480);
  }
  if (target.dataset.delUnit !== undefined) {
    if (!requirePerm("manageSettings")) return;
    const idx = Number(target.dataset.delUnit);
    const uName = unitNameOf(db.units[idx]);
    if (unitUsed(uName)) return toast(`Đơn vị tính “${uName}” đang được dùng trong Loại sản phẩm, không thể xóa.`);
    return confirmBox("Xóa đơn vị tính?", `Xác nhận xóa đơn vị tính "${uName}"?`, "Xóa", () => {
      db.units.splice(idx, 1);
      logAction("Xóa ĐVT", uName);
      closeModal(); renderAdmin(); toast("Đã xóa ĐVT " + uName);
    });
  }

  // Named data-act actions
  const act = target.dataset.act;
  if (!act) return;
  if (act === "close-modal") return closeModal();
  if (act === "confirm-yes") { const fn = _confirmCb; _confirmCb = null; return fn && fn(); }
  if (act === "open-new-account") return openNewAccountModal();
  if (act === "apply-role-preset") {
    const role = $("#ep-role")?.value || "staff";
    const preset = defaultPermsForRole(role);
    const isMgr = role === "manager";
    PERM_DEFS.forEach((d) => {
      const box = $(`input[name="perm_${d.key}"]`);
      if (!box) return;
      const lockedOff = isMgr && d.lockedOffForManager;
      box.disabled = lockedOff;
      box.checked = !lockedOff && Boolean(preset[d.key]);
      const card = box.closest(".choice-card");
      if (card) {
        card.classList.toggle("selected", box.checked);
        card.classList.toggle("unavailable", lockedOff);
        const sm = card.querySelector("small");
        if (sm) sm.textContent = lockedOff ? "Khóa tắt với vai trò Quản lý (nguyên tắc tách bạch lập & duyệt)" : `Nhóm: ${d.group}`;
      }
    });
    return;
  }
  if (act === "switch-portal") {
    const u = currentUser();
    return modal("Chuyển nhanh tài khoản kiểm thử phân quyền", `
      <p class="sub" style="margin-top:0;">Chuyển nhanh giữa các vai trò để kiểm tra quyền lập phiếu, duyệt phiếu, cấp quyền và tra cứu.</p>
      <div class="stack" style="gap:10px;">
        ${db.accounts.filter((a) => a.active).map((st) => `
          <button type="button" class="create-row" style="width:100%;text-align:left;cursor:pointer;" data-staff-demo="${e(st.username)}">
            <div class="studio-avatar">${e(st.initials)}</div>
            <div><strong>${e(st.name)} (${st.id})</strong><small>${e(ROLE_LABELS[st.role])} — <code>${e(st.username)} / ${e(st.pass)}</code></small></div>
            ${u?.id === st.id ? badge("Đang dùng", "green") : ""}
          </button>`).join("")}
      </div>`, `<button type="button" data-act="close-modal">Đóng</button>`, 560);
  }
  if (act === "staff-logout") {
    return confirmBox("Đăng xuất khỏi hệ thống?", "Bạn sẽ quay lại màn hình đăng nhập SevenTeen Jewellers.", "Đăng xuất", () => {
      userId = null; formDraft = null; closeModal(); renderLoginPortal(); toast("Đã đăng xuất tài khoản.");
    });
  }
  if (act === "toggle-3d") {
    const st = $("#product-3d-stage"), bz = $("#btn-toggle-zoom");
    if (!st) return;
    st.classList.remove("is-zoomed");
    if (bz) { bz.classList.remove("primary"); bz.textContent = "Soi cận cảnh"; }
    const on = st.classList.toggle("is-auto-3d");
    st.style.transform = "";
    target.classList.toggle("primary", on);
    target.textContent = on ? "Dừng xoay 3D" : "Xoay trưng bày 3D";
    return;
  }
  if (act === "toggle-zoom") {
    const st = $("#product-3d-stage"), ba = $("#btn-toggle-3d");
    if (!st) return;
    st.classList.remove("is-auto-3d");
    if (ba) { ba.classList.remove("primary"); ba.textContent = "Xoay trưng bày 3D"; }
    st.style.transform = "";
    const on = st.classList.toggle("is-zoomed");
    target.classList.toggle("primary", on);
    target.textContent = on ? "Thoát phóng to" : "Soi cận cảnh";
    return;
  }
  if (act === "export-csv") return exportCSV();
  if (act === "print-current") return printDocument(lastPrint, target.dataset.printActor || "", target.dataset.printApprover || "");
  if (act === "reset-filters") {
    $$(".toolbar input, .toolbar select").forEach((el) => (el.value = ""));
    if (["products", "suppliers", "catalog", "stock"].includes(page)) filterMaster();
    if (["sales", "purchases", "services"].includes(page)) filterReceipts();
    if (page === "customers") filterCustomers();
    if (page === "status") filterStatus();
    return;
  }
  if (act === "v-add-line") {
    const id = $("#v-pick").value;
    if (!id) return toast("Vui lòng chọn mục cần thêm.");
    if (formDraft.kind !== "services" && formDraft.lines.some((l) => l.id === id)) return toast("Sản phẩm đã có trong phiếu, hãy tăng số lượng trực tiếp.");
    if (formDraft.kind === "services") {
      const s = getServiceType(id);
      formDraft.lines.push({ id: s.id, name: s.name, base: s.price, extra: 0, qty: 1, deposit: Math.ceil((s.price * db.rate) / 100), due: $("#v-day").value || todayISO(), status: "Chưa giao", note: "" });
    } else {
      const p = getProduct(id), t = getType(p.type);
      formDraft.lines.push({ id: p.id, name: p.name, type: t.name, unit: t.unit, qty: 1, price: formDraft.kind === "sales" ? sellPrice(p) : p.buy });
    }
    return renderVoucherLines();
  }
  if (act === "v-exact") { const r = $("#v-received"); if (r) { r.value = voucherTotal(formDraft); updateVoucherSummary(); } return; }
  if (act === "v-save") return saveVoucher();
  if (act === "rep-run") { reportMonth = $("#rep-month")?.value || todayISO().slice(0, 7); return renderAdmin(); }
  if (act === "add-unit") {
    if (!requirePerm("manageSettings")) return;
    return modal("Thêm Đơn vị tính", `
      <form id="unit-form" data-idx="" novalidate>
        <div id="form-error" class="errorbox hidden"></div>
        <div class="stack" style="gap:12px;">
          ${field('Tên đơn vị tính <span class="req">*</span>', "u-name", inp("u-name", "text", "", "required placeholder='VD: Carat, Bộ, Gram...'"))}
          ${field('Kiểu số lượng <span class="req">*</span>', "u-dec", sel("u-dec", [["0", "Chỉ số nguyên (VD: Chiếc, Cặp, Viên)"], ["1", "Cho phép số thập phân (VD: Chỉ, Lượng)"]], "0"))}
        </div>
        <div class="actions" style="justify-content:flex-end;margin-top:16px;"><button type="button" data-act="close-modal">Hủy</button><button type="submit" class="primary">Thêm ĐVT</button></div>
      </form>`, "", 480);
  }
  if (act === "backup-json") {
    if (!requirePerm("manageSettings")) return;
    downloadFile(JSON.stringify(db, null, 2), `seventeen-backup-${todayISO()}.json`, "application/json;charset=utf-8");
    logAction("Sao lưu dữ liệu", "Xuất file sao lưu JSON.");
    return toast("Đã tải tệp sao lưu dữ liệu JSON.");
  }
  if (act === "reset-demo") {
    if (!requirePerm("manageSettings")) return;
    return confirmBox("Khôi phục toàn bộ dữ liệu mẫu?", "Dữ liệu hiện tại trên trình duyệt sẽ được thay bằng bộ dữ liệu khởi tạo ban đầu SevenTeen Jewellers.", "Khôi phục", () => {
      db = seedDB(); persist(); closeModal(); renderAdmin(); toast("Đã khôi phục dữ liệu mẫu ban đầu.");
    });
  }
});

document.addEventListener("input", (ev) => {
  const t = ev.target;
  if (t.dataset.vline !== undefined && formDraft) {
    const l = formDraft.lines[Number(t.dataset.vline)];
    l[t.dataset.vkey] = t.type === "number" ? +t.value : t.value;
    return updateVoucherSummary();
  }
  if (t.id === "v-received") return updateVoucherSummary();
  if (t.dataset.au !== undefined) {
    const idx = Number(t.dataset.au), row = auditDraft[idx];
    if (t.dataset.aukey === "actual") {
      row.actual = +t.value;
      const diff = Math.round((row.actual - row.system) * 1000) / 1000;
      const dEl = $(`[data-audiff="${idx}"]`);
      if (dEl) { dEl.textContent = (diff > 0 ? "+" : "") + num(diff); dEl.style.color = diff === 0 ? "var(--emerald)" : "var(--ruby)"; }
    } else row.reason = t.value;
    return;
  }
  if (t.closest(".toolbar")) {
    if (["products", "suppliers", "catalog", "stock"].includes(page)) filterMaster();
    if (["sales", "purchases", "services"].includes(page)) filterReceipts();
    if (page === "customers") filterCustomers();
    if (page === "status") filterStatus();
  }
});

document.addEventListener("change", async (ev) => {
  const t = ev.target;
  if (t.id === "ap-kind") { approvalFilter.kind = t.value; return renderAdmin(); }
  if (t.id === "ap-status") { approvalFilter.status = t.value; return renderAdmin(); }
  if (t.id === "au-day" && page === "audit" && can("createAudit")) {
    if (!/^\d{4}-\d{2}-\d{2}$/.test(t.value)) return;
    rebuildAuditDraftForDate(t.value);
    return renderAdmin();
  }
  if (t.id === "ep-role") {
    $("[data-act='apply-role-preset']")?.click();
    return;
  }
  if (t.matches("#perm-cards-grid input[type='checkbox']")) {
    t.closest(".choice-card")?.classList.toggle("selected", t.checked);
    return;
  }
  if (t.id === "v-method" && formDraft) {
    formDraft.method = t.value;
    if (t.value === "Chuyển khoản" && $("#v-received")) { $("#v-received").value = voucherTotal(formDraft); updateVoucherSummary(); }
    return;
  }
  if (t.id === "restore-json") {
    const file = t.files?.[0];
    if (!file) return;
    try {
      const parsed = JSON.parse(await file.text());
      if (!validDB(parsed)) return toast("Tệp JSON không đúng cấu trúc sao lưu của SevenTeen Jewellers.");
      confirmBox("Phục hồi dữ liệu từ tệp sao lưu?", `Tệp "${file.name}" hợp lệ. Dữ liệu hiện tại sẽ được thay thế toàn bộ.`, "Phục hồi ngay", () => {
        db = parsed; if (!db.periods) db.periods = {};
        persist(); closeModal(); renderAdmin(); toast("Đã phục hồi dữ liệu thành công.");
      });
    } catch { toast("Không thể đọc tệp JSON."); }
    t.value = "";
    return;
  }
  if (t.closest(".toolbar")) {
    if (["products", "suppliers", "catalog", "stock"].includes(page)) filterMaster();
    if (["sales", "purchases", "services"].includes(page)) filterReceipts();
    if (page === "customers") filterCustomers();
    if (page === "status") filterStatus();
  }
});

document.addEventListener("submit", (ev) => {
  ev.preventDefault();
  const f = ev.target;

  if (f.id === "staff-login-form") {
    const u = $("#st-user").value.trim().toLowerCase(), p = $("#st-pass").value;
    const found = db.accounts.find((a) => a.username.toLowerCase() === u && a.pass === p);
    if (!found) return showFormError("Tên đăng nhập hoặc mật khẩu chưa chính xác.", "#staff-auth-err");
    if (!found.active) return showFormError("Tài khoản này đang bị tạm khóa. Vui lòng liên hệ Quản lý.", "#staff-auth-err");
    userId = found.id;
    closeModal();
    navigate(pendingPage && pendingPage !== "login" ? pendingPage : "home");
    pendingPage = "home";
    toast(`Đăng nhập thành công: ${found.name} (${ROLE_LABELS[found.role]}).`);
    return;
  }

  if (f.id === "cancel-voucher-form") {
    const kind = f.dataset.kind, id = f.dataset.id;
    if (!canCreateKind(kind)) return requirePerm(kind === "sales" ? "createSale" : kind === "purchases" ? "createPurchase" : "createService");
    const reason = $("#can-reason").value.trim();
    if (reason.length < 4) return showFormError("Trường Lý do hủy phiếu là bắt buộc (tối thiểu 4 ký tự).");
    const r = db[kind]?.find((x) => x.id === id);
    if (!r || r.approvalStatus !== "Chờ duyệt") return showFormError("Chỉ được hủy chứng từ khi đang ở trạng thái Chờ duyệt.");
    if (isDateLocked(r.day)) return showFormError("Kỳ kế toán chứa chứng từ này đã KHÓA — không thể hủy.");
    if (kind === "services" && r.lines.some((l) => l.status === "Đã giao")) return showFormError("Không thể hủy phiếu dịch vụ khi đã có hạng mục Đã giao.");

    if (kind === "purchases") {
      for (const l of r.lines) {
        const cur = stockOf(l.id);
        if (cur - l.qty < -1e-9) {
          return showFormError(`Không thể hủy phiếu mua ${id}: sản phẩm “${l.name}” sẽ bị tồn kho âm (${num(cur - l.qty)}) do đã bán ra.`);
        }
      }
    }
    const u = currentUser();
    r.approvalStatus = "Đã hủy";
    r.cancelReason = reason;
    r.cancelledBy = u.id;
    r.cancelledAt = nowVN();
    logAction("Hủy chứng từ", `${r.id} (${kind}) — Lý do: ${reason}`);
    closeModal();
    renderAdmin();
    toast(`Đã hủy chứng từ ${r.id} và cập nhật lại tồn kho.`);
    return;
  }

  if (f.id === "reject-voucher-form") {
    if (!requirePerm("approveVouchers")) return;
    const kind = f.dataset.kind, id = f.dataset.id;
    const reason = $("#rej-reason").value.trim();
    if (reason.length < 4) return showFormError("Vui lòng nhập lý do từ chối cụ thể (tối thiểu 4 ký tự).");
    const r = db[kind]?.find((x) => x.id === id);
    if (!r || r.approvalStatus !== "Chờ duyệt") return;
    const u = currentUser();
    if (r.actor === u.id) return showFormError("Không được tự duyệt/từ chối chứng từ do chính mình lập.");
    if (isDateLocked(r.day)) return showFormError("Kỳ kế toán chứa chứng từ này đã KHÓA.");

    // Nếu từ chối phiếu mua, kiểm tra xem trừ lô nhập đó đi có làm tồn kho âm không
    if (kind === "purchases") {
      for (const l of r.lines) {
        const cur = stockOf(l.id);
        if (cur - l.qty < -1e-9) {
          return showFormError(`Không thể từ chối phiếu mua ${id}: sản phẩm "${l.name}" đã bán ra một phần (tồn hiện tại ${num(cur)} < SL nhập ${num(l.qty)}).`);
        }
      }
    }
    r.approvalStatus = "Từ chối";
    r.approver = u.id;
    r.approverName = u.name;
    r.approvedAt = nowVN();
    r.rejectReason = reason;
    logAction("Từ chối chứng từ", `${r.id} (${kind}) — Lý do: ${reason}`);
    closeModal();
    renderAdmin();
    toast(`Đã từ chối chứng từ ${r.id} và lưu lý do truy vết.`);
    return;
  }

  if (f.id === "edit-perms-form") {
    if (!requirePerm("manageUsers")) return;
    const acc = db.accounts.find((a) => a.id === f.dataset.acc);
    if (!acc) return;
    const newRole = $("#ep-role").value;
    const isMgr = newRole === "manager";
    const newPerms = {};
    PERM_DEFS.forEach((d) => {
      const box = f.querySelector(`input[name="perm_${d.key}"]`);
      newPerms[d.key] = isMgr && d.lockedOffForManager ? false : Boolean(box && box.checked);
    });
    const oldRole = ROLE_LABELS[acc.role];
    acc.role = newRole;
    acc.perms = newPerms;
    logAction("Cấp phát quyền", `${acc.id} (${acc.name}): ${oldRole} → ${ROLE_LABELS[newRole]}`);
    closeModal();
    renderAdmin();
    toast(`Đã cập nhật vai trò & quyền cho ${acc.name}.`);
    return;
  }

  if (f.id === "new-account-form") {
    if (!requirePerm("manageUsers")) return;
    const name = $("#na-name").value.trim();
    const role = $("#na-role").value;
    const username = $("#na-user").value.trim().toLowerCase();
    const pass = $("#na-pass").value;
    if (name.length < 2) return showFormError("Vui lòng nhập họ tên nhân viên.");
    if (username.length < 3 || /\s/.test(username)) return showFormError("Tên đăng nhập tối thiểu 3 ký tự và không chứa khoảng trắng.");
    if (pass.length < 6) return showFormError("Mật khẩu tối thiểu 6 ký tự.");
    if (db.accounts.some((a) => a.username.toLowerCase() === username)) return showFormError(`Tên đăng nhập "${username}" đã tồn tại.`);
    const parts = name.split(/\s+/);
    const initials = ((parts[parts.length - 2]?.[0] || "") + (parts[parts.length - 1]?.[0] || name[0])).toUpperCase();
    const acc = {
      id: nextId("NV", db.accounts, 3),
      name, username, pass, role, initials, active: true,
      perms: defaultPermsForRole(role),
    };
    db.accounts.push(acc);
    logAction("Tạo tài khoản", `${acc.id} · ${acc.name} (${ROLE_LABELS[role]})`);
    closeModal();
    renderAdmin();
    toast(`Đã tạo tài khoản ${acc.id} (${ROLE_LABELS[role]}).`);
    return;
  }

  if (f.id === "master-form") {
    if (!requirePerm("manageCatalog")) return;
    const kind = f.dataset.kind, id = f.dataset.id;
    const name = $("#m-name").value.trim();
    if (!name) return showFormError("Vui lòng nhập tên.");
    if (db[kind].some((x) => x.id !== (id || $("#m-id").value) && x.name.toLowerCase() === name.toLowerCase())) return showFormError("Tên này đã tồn tại trong danh mục.");
    if (kind === "products" && (+$("#m-buy").value <= 0 || !Number.isFinite(+$("#m-buy").value))) return showFormError("Đơn giá mua phải lớn hơn 0.");
    if (kind === "suppliers" && !isValidVNPhone($("#m-phone").value, true)) return showFormError("Số điện thoại nhà cung cấp không đúng định dạng Việt Nam hợp lệ.");
    if (kind === "catalog" && (+$("#m-price").value <= 0 || !Number.isFinite(+$("#m-price").value))) return showFormError("Đơn giá dịch vụ phải lớn hơn 0.");

    const item = id ? db[kind].find((x) => x.id === id) : { id: $("#m-id").value, opening: 0 };
    item.name = name; item.active = $("#m-active").value === "yes";
    if (kind === "products") {
      item.type = $("#m-type").value; item.buy = +$("#m-buy").value; item.img = $("#m-img").value;
      item.chatLieu = $("#m-mat").value.trim(); item.tuoiVang = $("#m-age").value.trim(); item.trongLuong = $("#m-wt").value.trim();
    } else if (kind === "suppliers") {
      item.address = $("#m-addr").value.trim(); item.phone = $("#m-phone").value.trim();
    } else item.price = +$("#m-price").value;
    if (!id) db[kind].push(item);
    logAction(id ? "Cập nhật danh mục" : "Thêm danh mục", `${item.id} · ${item.name}`);
    closeModal(); renderAdmin(); toast("Đã lưu " + item.name);
    return;
  }

  if (f.id === "collect-form") {
    if (!requirePerm("createService")) return;
    const id = f.dataset.id, r = db.services.find((x) => x.id === id);
    const day = $("#col-day").value, amt = +$("#col-amt").value, pm = $("#col-pm").value;
    const due = Math.max(0, voucherTotal(r) - voucherCollected(r));
    if (!day || day < r.day || day > todayISO()) return showFormError(`Ngày thu phải nằm trong khoảng từ ${fmtDate(r.day)} đến ${fmtDate(todayISO())}.`);
    if (isDateLocked(day)) return showFormError("Kỳ kế toán tháng này đã khóa.");
    if (!Number.isFinite(amt) || amt <= 0 || amt > due) return showFormError(`Số tiền thu phải từ 1 ₫ đến ${money(due)}.`);
    db.collections.push({ id: nextId("PT", db.collections), service: id, day, amount: amt, kind: amt === due ? "Thu phần còn lại" : "Thu bổ sung", method: pm, actor: currentUser().id });
    logAction("Thu tiền dịch vụ", `${id} · ${money(amt)} (${pm})`);
    closeModal(); renderAdmin(); openReceiptModal("services", id); toast("Đã ghi nhận thu tiền " + money(amt));
    return;
  }

  if (f.id === "status-chg-form") {
    const id = f.dataset.id, idx = Number(f.dataset.idx);
    const s = db.services.find((x) => x.id === id), l = s.lines[idx], rev = l.status === "Đã giao";
    if (rev && !requirePerm("revertServiceStatus")) return;
    if (!rev && !requirePerm("createService")) return;
    const note = $("#st-note").value.trim();
    if (rev && !note) return showFormError("Bắt buộc nhập lý do khi chuyển ngược trạng thái về Chưa giao.");
    const prev = l.status;
    l.status = rev ? "Chưa giao" : "Đã giao";
    l.note = note;
    logAction("Cập nhật tình trạng dịch vụ", `${id} · ${l.name}: ${prev} → ${l.status}${note ? " · " + note : ""}`);
    closeModal(); renderAdmin(); toast("Đã cập nhật trạng thái dịch vụ.");
    return;
  }

  if (f.id === "audit-form") {
    if (!requirePerm("createAudit")) return;
    const day = $("#au-day").value;
    if (!day || day > todayISO()) return showFormError("Ngày kiểm kê không hợp lệ.");
    if (isDateLocked(day)) return showFormError(`Kỳ kế toán tháng ${day.slice(5, 7)}/${day.slice(0, 4)} đã KHÓA — không thể lập kiểm kê.`);
    for (let i = 0; i < auditDraft.length; i++) {
      const l = auditDraft[i];
      if (!Number.isFinite(l.actual) || l.actual < 0) return showFormError(`Dòng ${i + 1}: Tồn thực tế phải ≥ 0.`);
      if (!unitAllowsDecimal(l.unit) && !Number.isInteger(l.actual)) return showFormError(`Dòng ${i + 1} (${l.name}): ĐVT “${l.unit}” chỉ cho phép số nguyên.`);
      if (Math.abs(l.actual - l.system) > 1e-6 && !l.reason.trim()) return showFormError(`Dòng ${i + 1} (${l.name}): Có chênh lệch tồn kho, bắt buộc ghi rõ lý do.`);
    }
    const u = currentUser();
    const rec = {
      id: $("#au-id").value, day, actor: u.id, actorName: u.name,
      approvalStatus: "Chờ duyệt", approver: null, approverName: "", approvedAt: "", rejectReason: "",
      lines: structuredClone(auditDraft),
    };
    db.audits.push(rec);
    logAction("Lập phiếu kiểm kê", `${rec.id} (${rec.lines.length} SP, ngày ${fmtDate(day)}) — Chờ Quản lý duyệt`);
    renderAdmin();
    openAuditDetailModal(rec.id);
    toast(`Đã lưu phiếu kiểm kê ${rec.id} (chờ Quản lý duyệt xác nhận).`);
    return;
  }

  if (f.id === "rate-form") {
    if (!requirePerm("manageSettings")) return;
    const val = +$("#set-rate").value;
    const warn = Number($("#set-warn").value);
    const sName = $("#set-name").value.trim();
    const sPhone = $("#set-phone").value.trim();
    const sAddr = $("#set-addr").value.trim();
    if (!Number.isFinite(val) || val < 0 || val > 100) return showFormError("Trường Tỷ lệ trả trước phải nằm trong khoảng 0% đến 100%.", "#settings-error");
    if (!Number.isInteger(warn) || warn < 0) return showFormError("Trường Ngưỡng cảnh báo tồn thấp phải là số nguyên ≥ 0.", "#settings-error");
    if (sName.length < 2) return showFormError("Trường Tên cửa hàng là bắt buộc.", "#settings-error");
    if (!isValidVNPhone(sPhone, true)) return showFormError("Trường Số điện thoại cửa hàng không đúng định dạng Việt Nam hợp lệ.", "#settings-error");
    if (sAddr.length < 4) return showFormError("Trường Địa chỉ cửa hàng là bắt buộc.", "#settings-error");
    const oldRate = db.rate, oldWarn = storeCfg().minStockWarn;
    db.rate = val;
    db.settings = { storeName: sName, storePhone: sPhone, storeAddress: sAddr, minStockWarn: warn };
    logAction("Thay đổi quy định", `Cọc: ${oldRate}%→${val}% · Ngưỡng tồn: ${oldWarn}→${warn} · Cửa hàng: ${sName}`);
    renderAdmin(); toast("Đã lưu toàn bộ quy định hệ thống.");
    return;
  }

  if (f.id === "type-form") {
    if (!requirePerm("manageSettings")) return;
    const id = f.dataset.id, name = $("#t-name").value.trim(), prof = +$("#t-prof").value, unit = $("#t-unit").value;
    if (!name) return showFormError("Trường Tên loại sản phẩm là bắt buộc.");
    if (!unit) return showFormError("Trường Đơn vị tính là bắt buộc.");
    if (!Number.isFinite(prof) || prof < 0 || prof > 500) return showFormError("Trường % Lợi nhuận phải từ 0% đến 500%.");
    if (db.types.some((t) => t.id !== (id || $("#t-id").value) && t.name.toLowerCase() === name.toLowerCase())) {
      return showFormError(`Tên loại sản phẩm “${name}” đã tồn tại.`);
    }
    if (id) {
      const t = getType(id); const oldP = t.profit;
      t.name = name; t.profit = prof; if (!typeUsed(id)) t.unit = unit;
      logAction("Cập nhật loại SP", `${id} · ${name} · LN ${oldP}% → ${prof}%`);
    } else {
      const nid = $("#t-id").value;
      db.types.push({ id: nid, name, unit, profit: prof });
      logAction("Thêm loại SP", `${nid} · ${name} (${unit} · +${prof}%)`);
    }
    closeModal(); renderAdmin(); toast("Đã lưu loại sản phẩm.");
    return;
  }

  if (f.id === "unit-form") {
    if (!requirePerm("manageSettings")) return;
    const idx = f.dataset.idx, name = $("#u-name").value.trim(), allowDecimal = $("#u-dec").value === "1";
    if (!name) return showFormError("Trường Tên đơn vị tính là bắt buộc.");
    const dupIdx = db.units.findIndex((u, i) => unitNameOf(u).toLowerCase() === name.toLowerCase() && String(i) !== String(idx));
    if (dupIdx !== -1) return showFormError(`Đơn vị tính “${name}” đã tồn tại.`);
    if (idx !== "") {
      const oldName = unitNameOf(db.units[Number(idx)]);
      db.units[Number(idx)] = { name, allowDecimal };
      db.types.forEach((t) => { if (t.unit === oldName) t.unit = name; });
      logAction("Cập nhật ĐVT", `${oldName} → ${name} (${allowDecimal ? "Thập phân" : "Số nguyên"})`);
    } else {
      db.units.push({ name, allowDecimal });
      logAction("Thêm ĐVT", `${name} (${allowDecimal ? "Thập phân" : "Số nguyên"})`);
    }
    closeModal(); renderAdmin(); toast("Đã lưu đơn vị tính.");
    return;
  }
});

// Close dropdowns on toggle / Escape & dialog backdrop click
document.addEventListener("toggle", (ev) => {
  if (ev.target.matches?.(".nav-dropdown") && ev.target.open) {
    $$(".nav-dropdown[open]").filter((d) => d !== ev.target).forEach((d) => (d.open = false));
  }
}, true);
document.addEventListener("keydown", (ev) => {
  if (ev.key === "Escape") $$(".nav-dropdown[open]").forEach((d) => (d.open = false));
});
$("#dialog").addEventListener("click", (ev) => {
  if (ev.target === $("#dialog")) closeModal();
});

// Khởi động trực tiếp vào màn hình đăng nhập nội bộ SevenTeen Jewellers
renderLoginPortal();
