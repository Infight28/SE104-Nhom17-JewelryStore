(() => {
    'use strict';
    const form = document.getElementById('voucher-form');
    if (!form) return;
    const purchase = form.dataset.purchase === 'true';
    const body = document.getElementById('voucher-lines');
    const template = document.getElementById('voucher-line-template');
    const addButton = document.getElementById('add-voucher-line');
    const totalText = document.getElementById('voucher-total');
    const received = document.getElementById('received-amount');
    const change = document.getElementById('voucher-change');
    const message = document.getElementById('voucher-preview-message');
    const MAX_MONEY = 9999999999999999999n;
    const MAX_QUANTITY = 999999999999999999n;
    let validTotal = null;
    // Exact integer arithmetic: quantity in thousandths, price and money in cents.
    function parseInvariant(raw, scale, max) {
        const text = String(raw ?? '').trim();
        if (!/^\d+(?:\.\d+)?$/.test(text) || text.length > 32) return null;
        const [whole, fraction = ''] = text.split('.');
        if (fraction.slice(scale).replace(/0/g, '') !== '') return null;
        const value = BigInt(whole) * 10n ** BigInt(scale) + BigInt((fraction.slice(0, scale) + '0'.repeat(scale)).slice(0, scale));
        return value <= max ? value : null;
    }
    // Cùng quy tắc với TypedNumber.cs: "100.000" là một trăm nghìn; ở scale >= 3 chặn "1.500"/"01.500"; không nhận ".5"/"5.".
    function parseTyped(raw, scale, max) {
        const text = String(raw ?? '').trim();
        if (!text || text.length > 32) return null;
        let plain = text;
        if (/^[1-9]\d{0,2}(\.\d{3})+(,\d+)?$/.test(text)) {
            if (scale >= 3 && text.indexOf('.') === text.length - 4) return null;
            plain = text.replaceAll('.', '');
        } else {
            if (!/^\d+([.,]\d+)?$/.test(text)) return null;
            const dotIndex = text.indexOf('.');
            if (scale >= 3 && dotIndex >= 0 && dotIndex === text.length - 4 && !(dotIndex === 1 && text[0] === '0')) return null;
        }
        const [whole, fraction = ''] = plain.replace(',', '.').split('.');
        if (fraction.length > scale) return null;
        const value = BigInt(whole) * 10n ** BigInt(scale) + (fraction ? BigInt(fraction.padEnd(scale, '0')) : 0n);
        return value <= max ? value : null;
    }
    const amount = x => `${(x / 100n).toLocaleString('vi-VN')},${(x % 100n).toString().padStart(2, '0')}`;
    const exactAmount = x => `${x / 100n}.${(x % 100n).toString().padStart(2, '0')}`;
    const quantityText = x => {
        const fraction = (x % 1000n).toString().padStart(3, '0').replace(/0+$/, '');
        return (x / 1000n).toLocaleString('vi-VN') + (fraction ? ',' + fraction : '');
    };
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
        window.syncProductChoices(body, template, addButton);
    }
    function update() {
        const problems = new Set();
        const quantities = new Map();
        let total = 0n, complete = true;
        for (const [i, row] of rows().entries()) {
            const select = row.querySelector('[data-field="ProductId"]');
            const option = select.selectedOptions[0];
            const qtyRaw = row.querySelector('[data-field="Quantity"]').value.trim();
            const qty = parseTyped(qtyRaw, 3, MAX_QUANTITY);
            const priceInput = purchase ? row.querySelector('[data-field="UnitPrice"]') : null;
            const priceRaw = priceInput ? priceInput.value.trim() : '';
            const price = purchase ? parseTyped(priceRaw, 2, MAX_MONEY) : parseInvariant(option?.dataset.price, 2, MAX_MONEY);
            const stock = select.value ? parseInvariant(option?.dataset.stock, 3, MAX_QUANTITY) : null;
            show(row, 'type', option?.dataset.type || '—'); show(row, 'unit', option?.dataset.unit || '—');
            show(row, 'stock', stock === null ? '—' : quantityText(stock)); show(row, 'price', price === null ? '—' : amount(price));
            if (qtyRaw !== '' && (qty === null || qty <= 0n)) {
                problems.add(`Dòng ${i + 1}: số lượng không hợp lệ.`);
            }
            if (purchase && priceRaw !== '' && (price === null || price <= 0n)) {
                problems.add(`Dòng ${i + 1}: đơn giá mua không hợp lệ.`);
            }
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
            const receivedRaw = received.value.trim();
            const paid = parseTyped(receivedRaw, 2, MAX_MONEY);
            const isBankTransfer = document.getElementById('payment-method').value === 'BankTransfer';
            change.textContent = complete && paid !== null && (isBankTransfer ? paid === total : paid >= total)
                ? amount(paid - total)
                : '—';
            if (receivedRaw !== '' && paid === null) {
                problems.add('Số tiền nhận không hợp lệ.');
            } else if (complete && paid !== null && (paid < total || (isBankTransfer && paid !== total))) {
                problems.add('Số tiền nhận chưa đúng điều kiện thanh toán.');
            }
        }
        message.textContent = [...problems].join(' ');
    }
    addButton.addEventListener('click', () => {
        body.append(template.content.cloneNode(true)); reindex(); update();
    });
    body.addEventListener('click', event => {
        const button = event.target.closest('[data-remove-line]');
        if (button && rows().length > 1) { button.closest('[data-voucher-line]').remove(); reindex(); update(); }
    });
    form.addEventListener('input', update);
    form.addEventListener('change', event => {
        if (event.target.matches('[data-field="ProductId"]')) window.syncProductChoices(body, template, addButton);
        update();
    });
    document.getElementById('fill-total')?.addEventListener('click', () => {
        if (validTotal !== null) { received.value = exactAmount(validTotal); update(); }
    });
    reindex(); update();
})();
