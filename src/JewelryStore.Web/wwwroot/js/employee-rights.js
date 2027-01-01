// Khung quyền trong form thêm/sửa nhân viên. Máy chủ vẫn kiểm tra lại toàn bộ khi lưu.
(() => {
  "use strict";
  const panel = document.querySelector("[data-rights-panel]");
  const role = document.getElementById("Role");
  if (!panel || !role) return;
  const status = document.getElementById("Status");
  const revert = document.getElementById("CanRevertService");
  const note = document.getElementById("rights-note");
  const reset = panel.querySelector("[data-rights-reset]");
  const boxes = [...panel.querySelectorAll('input[name="Rights"]')];
  const byCode = (code) => boxes.find((box) => box.value === code);
  const cost = byCode("XemGiaMua");
  const service = byCode("LapPhieuDichVu");
  const isDefault = (box) => box.dataset.defaultRoles.split(" ").includes(role.value);
  const canRevert = () => role.value === panel.dataset.salesRole && service.checked
    && (!status || status.value === panel.dataset.activeStatus);

  let savedRevert = !revert.disabled && revert.checked;
  revert.addEventListener("change", () => { savedRevert = revert.checked; });

  const paint = (message) => {
    let changed = 0;
    for (const box of boxes) {
      const custom = box.checked !== isDefault(box);
      box.closest(".rights-item").classList.toggle("is-custom", custom);
      if (custom) changed += 1;
    }
    const eligible = canRevert();
    revert.disabled = !eligible;
    revert.checked = eligible && savedRevert;
    const state = changed ? `${changed} quyền khác mặc định của vai trò (tô màu).` : "Đang theo quyền mặc định của vai trò.";
    note.textContent = message ? `${message} ${state}` : state;
  };
  const toDefaults = (message) => {
    for (const box of boxes) box.checked = isDefault(box);
    paint(message);
  };

  panel.addEventListener("change", (event) => {
    const box = event.target;
    if (!boxes.includes(box)) return;
    let message = "";
    if (box.dataset.needsCost && box.checked && !cost.checked) {
      cost.checked = true;
      message = "Đã tích thêm quyền xem giá mua vì quyền này cần thấy giá.";
    } else if (box === cost && !cost.checked && boxes.some((item) => item.dataset.needsCost && item.checked)) {
      cost.checked = true;
      message = "Không bỏ được: quyền lập phiếu mua hoặc sửa danh mục cần thấy giá mua.";
    }
    paint(message);
  });
  role.addEventListener("change", () => toDefaults("Đã đổi quyền theo vai trò mới."));
  if (status) status.addEventListener("change", () => paint());
  reset.hidden = false;
  reset.addEventListener("click", () => toDefaults("Đã đưa về mặc định."));
  paint();
})();
