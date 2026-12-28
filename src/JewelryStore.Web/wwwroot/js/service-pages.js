(() => {
    'use strict';
    const form = document.getElementById('service-voucher-form');
    if (!form) return;
    const lines = document.getElementById('service-lines');
    const template = document.getElementById('service-line-template');
    const maxMoney = 9999999999999999999n; // decimal(19,2) expressed in cents
    // Parse fixed point values from server attributes (data-price, data-ratio) or plain integer quantities.
    function scaled(text, places, max) {
        const normalized = String(text ?? '').trim();
        if (normalized.length > 32 || !/^\d+(?:\.\d+)?$/.test(normalized)) return null;
        const [whole, frac = ''] = normalized.split('.');
        if (frac.length > places && /[1-9]/.test(frac.slice(places))) return null;
        const result = BigInt(whole) * 10n ** BigInt(places) + (places > 0 ? BigInt(frac.slice(0, places).padEnd(places, '0')) : 0n);
        return result <= max ? result : null;
    }
    // Số tiền người dùng gõ, cùng quy tắc với TypedNumber.cs (scale=2): "100.000" là một trăm nghìn; không nhận ".5"/"5.".
    function parseTypedMoney(raw) {
        const text = String(raw ?? '').trim();
        if (!text || text.length > 32) return null;
        let plain = text;
        if (/^[1-9]\d{0,2}(\.\d{3})+(,\d+)?$/.test(text)) {
            plain = text.replaceAll('.', '');
        } else if (!/^\d+([.,]\d+)?$/.test(text)) {
            return null;
        }
        const [whole, frac = ''] = plain.replace(',', '.').split('.');
        if (frac.length > 2) return null;
        const result = BigInt(whole) * 100n + (frac ? BigInt(frac.padEnd(2, '0')) : 0n);
        return result <= maxMoney ? result : null;
    }
    const ratio = scaled(form.dataset.ratio, 4, 10000n);
    const field = (row, name) => row.querySelector(`[data-field="${name}"]`);
    const rows = () => [...lines.querySelectorAll('[data-service-line]')];
    const decimal = cents => `${cents / 100n}.${String(cents % 100n).padStart(2, '0')}`;
    const formatted = cents => `${(cents / 100n).toLocaleString('vi-VN')},${String(cents % 100n).padStart(2, '0')} đ`;
    const output = (row, key, text) => { row.querySelector(`[data-display="${key}"]`).textContent = text; };
    function evaluate(row) {
        const service = field(row, 'ServiceTypeId');
        const base = service.value ? scaled(service.selectedOptions[0]?.dataset.price, 2, maxMoney) : null;
        const extra = parseTypedMoney(field(row, 'ExtraCost').value);
        const rawQuantity = field(row, 'Quantity').value.trim();
        const qty = /^\d+$/.test(rawQuantity) ? scaled(rawQuantity, 0, 2147483647n) : null;
        const prepay = parseTypedMoney(field(row, 'PrepaidAmount').value);
        const unit = base !== null && extra !== null && base + extra <= maxMoney ? base + extra : null;
        const total = unit !== null && qty !== null && qty > 0n && unit * qty <= maxMoney ? unit * qty : null;
        const minimum = ratio !== null && total !== null ? (ratio * total + 9999n) / 10000n : null;
        const description = field(row, 'ItemDescription').value.trim();
        const condition = field(row, 'IntakeCondition').value.trim();
        let message = '';
        if (total === null || minimum === null) message = 'Chọn dịch vụ, nhập số lượng nguyên dương và chi phí hợp lệ.';
        else if (prepay === null || prepay < minimum || prepay > total) message = `Trả trước phải từ ${formatted(minimum)} đến ${formatted(total)}.`;
        if (Boolean(description) !== Boolean(condition) || (description && qty !== 1n)) message += ' Khi nhận giữ đồ, cần đủ mô tả, tình trạng và số lượng bằng 1.';
        return {base, unit, total, minimum, prepay, message};
    }
    function refresh() {
        let allValid = true, sum = 0n, received = 0n;
        for (const row of rows()) {
            const v = evaluate(row);
            for (const key of ['base', 'unit', 'total', 'minimum']) output(row, key, v[key] === null ? '—' : formatted(v[key]));
            output(row, 'remaining', v.total !== null && v.prepay !== null && v.prepay <= v.total ? `Còn lại: ${formatted(v.total - v.prepay)}` : '—');
            row.querySelector('[data-line-message]').textContent = v.message;
            row.querySelector('[data-fill-minimum]').disabled = v.minimum === null;
            if (v.message || v.total === null || v.prepay === null) allValid = false;
            else { sum += v.total; received += v.prepay; }
        }
        if (sum > maxMoney || received > maxMoney) allValid = false;
        for (const [id, value] of [['service-total', sum], ['service-prepaid', received], ['service-remaining', sum-received]]) {
            document.getElementById(id).textContent = allValid ? formatted(value) : '—';
        }
        document.getElementById('service-form-message').textContent = allValid ? 'Số tiền dự kiến; hệ thống sẽ kiểm tra lại khi lưu.' : 'Kiểm tra thông tin và mức trả trước của từng dòng.';
    }
    function reindex() {
        const current = rows();
        current.forEach((row, index) => {
            row.querySelector('[data-line-title]').textContent = `Hạng mục ${index + 1}`;
            row.querySelectorAll('[data-field]').forEach(control => { control.name = `Input.Lines[${index}].${control.dataset.field}`; });
            row.querySelector('[data-remove-service-line]').disabled = current.length === 1;
        });
        refresh();
    }
    document.getElementById('add-service-line').addEventListener('click', () => { lines.append(template.content.cloneNode(true)); reindex(); });
    lines.addEventListener('input', refresh);
    lines.addEventListener('change', refresh);
    lines.addEventListener('click', event => {
        const row = event.target.closest('[data-service-line]');
        if (!row) return;
        if (event.target.closest('[data-remove-service-line]') && rows().length > 1) { row.remove(); reindex(); }
        if (event.target.closest('[data-fill-minimum]')) {
            const {minimum} = evaluate(row);
            if (minimum !== null) { field(row, 'PrepaidAmount').value = decimal(minimum); refresh(); }
        }
    });
    reindex();
})();
