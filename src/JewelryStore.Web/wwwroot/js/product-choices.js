// Mỗi sản phẩm chỉ chọn được ở một dòng: ẩn khỏi các dòng khác, hiện lại khi dòng đó đổi sản phẩm hoặc bị xóa.
// Chỉ là hỗ trợ nhập liệu; máy chủ vẫn tự kiểm tra phiếu.
window.syncProductChoices = (body, template, addButton) => {
    'use strict';
    const selects = [...body.querySelectorAll('select[data-field="ProductId"]')];
    const chosen = new Set(selects.map(select => select.value).filter(Boolean));
    for (const select of selects) {
        for (const option of select.options) {
            const taken = option.value !== '' && option.value !== select.value && chosen.has(option.value);
            option.hidden = taken;
            option.disabled = taken;
        }
    }
    // Dòng chưa chọn cũng cần một sản phẩm, nên trừ ra khi xem còn thêm dòng được không.
    const free = [...template.content.querySelectorAll('select[data-field="ProductId"] option')]
        .filter(option => option.value !== '' && !chosen.has(option.value)).length;
    const waiting = selects.filter(select => !select.value).length;
    addButton.disabled = free <= waiting;
};
