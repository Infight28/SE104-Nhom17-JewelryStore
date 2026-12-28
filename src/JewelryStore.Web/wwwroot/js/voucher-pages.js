(() => {
    'use strict';
    const form = document.getElementById('voucher-form');
    if (!form) return;
    const purchase = form.dataset.purchase === 'true';
    const body = document.getElementById('voucher-lines');
    const template = document.getElementById('voucher-line-template');
    const totalText = document.getElementById('voucher-total');
    const received = document.getElementById('received-amount');
    const change = document.getElementById('voucher-change');
    const message = document.getElementById('voucher-preview-message');
    const MAX_MONEY = 9999999999999999999n;
    const MAX_QUANTITY = 999999999999999999n;
    let validTotal = null;
    // Exact integer arithmetic: quantity in thousandths, price and money in cents.
    function scaled(raw, scale, max) {
        const text = String(raw ?? '').trim().replace(',', '.');
        if (!/^\d+(?:\.\d+)?$/.test(text) || text.length > 32) return null;
        const [whole, fraction = ''] = text.split('.');
        if (fraction.slice(scale).replace(/0/g, '') !== '') return null;
        const value = BigInt(whole) * 10n ** BigInt(scale) + BigInt((fraction.slice(0, scale) + '0'.repeat(scale)).slice(0, scale));
        return value <= max ? value : null;
    }
    const amount = x => `${(x / 100n).toLocaleString('vi-VN')},${(x % 100n).toString().padStart(2, '0')}`;
    const exactAmount = x => `${x / 100n}.${(x % 100n).toString().padStart(2, '0')}`;
    function show(row, key, value) {
        const el = row.querySelector(`[data-display="${key}"]`);
        if (el) el.textContent = value;
    }
    function rows() { return [...body.querySelectorAll('[data-voucher-line]')]; }
    function reindex() {
        const list = rows();
        list.forEach((row, i) => {
            row.querySelectorAll('[data-field]').forEach(el => {
                el.name = `Input.Lines[${i}].${el.dataset.field}`;
                const labels = { ProductId: 'Sản phẩm', Quantity: 'Số lượng', UnitPrice: 'Đơn giá mua' };
                el.setAttribute('aria-label', `${labels[el.dataset.field]} dòng ${i + 1}`);
            });
            row.querySelector('[data-remove-line]').disabled = list.length === 1;
        });
    }
    function update() {
        const problems = new Set();
        const quantities = new Map();
        let total = 0n, complete = true;
        for (const [i, row] of rows().entries()) {
            const select = row.querySelector('[data-field="ProductId"]');
            const option = select.selectedOptions[0];
            const qty = scaled(row.querySelector('[data-field="Quantity"]').value, 3, MAX_QUANTITY);
            const price = scaled(purchase ? row.querySelector('[data-field="UnitPrice"]').value : option?.dataset.price, 2, MAX_MONEY);
            const stock = scaled(option?.dataset.stock, 3, MAX_QUANTITY);
            show(row, 'type', option?.dataset.type || '—'); show(row, 'unit', option?.dataset.unit || '—');
            show(row, 'stock', option?.dataset.stock || '—'); show(row, 'price', price === null ? '—' : amount(price));
            if (select.value && qty !== null && qty > 0n && option?.dataset.decimal !== 'true' && qty % 1000n !== 0n) {
                problems.add(`Dòng ${i + 1}: đơn vị này không cho phép số lẻ.`);
            }
            if (!select.value || qty === null || qty <= 0n || price === null || (purchase && price <= 0n)) {
                complete = false; show(row, 'total', '—'); continue;
            }
            const prev = quantities.get(select.value) ?? 0n;
            quantities.set(select.value, prev + qty);
            if (purchase && prev > 0n) problems.add('Phiếu mua không được lặp sản phẩm.');
            if (!purchase && stock !== null && prev + qty > stock) problems.add(`Dòng ${i + 1}: tổng số lượng sản phẩm vượt tồn hiển thị.`);
            const line = (qty * price + 500n) / 1000n;
            total += line;
            show(row, 'total', amount(line));
        }
        if (total > MAX_MONEY) problems.add('Tổng tiền vượt giới hạn.');
        validTotal = complete && problems.size === 0 ? total : null;
        totalText.textContent = complete ? amount(total) : '—';
        if (received) {
            const paid = scaled(received.value, 2, MAX_MONEY);
            const isBankTransfer = document.getElementById('payment-method').value === 'BankTransfer';
            change.textContent = complete && paid !== null && (isBankTransfer ? paid === total : paid >= total)
                ? amount(paid - total)
                : '—';
            if (complete && paid !== null && (paid < total || (isBankTransfer && paid !== total))) problems.add('Số tiền nhận chưa đúng điều kiện thanh toán.');
        }
        message.textContent = [...problems].join(' ');
    }
    document.getElementById('add-voucher-line').addEventListener('click', () => {
        body.append(template.content.cloneNode(true)); reindex(); update();
    });
    body.addEventListener('click', event => {
        const button = event.target.closest('[data-remove-line]');
        if (button && rows().length > 1) { button.closest('[data-voucher-line]').remove(); reindex(); update(); }
    });
    form.addEventListener('input', update);
    form.addEventListener('change', update);
    document.getElementById('fill-total')?.addEventListener('click', () => {
        if (validTotal !== null) { received.value = exactAmount(validTotal); update(); }
    });
    reindex(); update();
})();
