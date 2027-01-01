(() => {
  'use strict';
  const form = document.querySelector('#stocktake-form');
  if (!form) return;
  const body = document.querySelector('#stocktake-lines');
  const template = document.querySelector('#stocktake-line-template');
  const message = document.querySelector('#stocktake-preview-message');
  const addButton = document.querySelector('#add-stocktake-line');
  const MAX_QUANTITY = 999999999999999999n;
  // Exact thousandths from invariant server attributes (data-stock), avoiding binary float rounding.
  function milli(raw) {
    const text = String(raw ?? '').trim();
    if (!/^\d+(?:\.\d+)?$/.test(text) || text.length > 32) return null;
    const [whole, fraction = ''] = text.split('.');
    if (fraction.slice(3).replace(/0/g, '') !== '') return null;
    const result = BigInt(whole) * 1000n + BigInt((fraction.slice(0, 3) + '000').slice(0, 3));
    return result <= MAX_QUANTITY ? result : null;
  }
  // Số người dùng gõ, cùng quy tắc với TypedNumber.cs: chặn "1.500"/"01.500", ".5"/"5.". Không dùng cho data-stock.
  function parseTypedQuantity(raw) {
    const text = String(raw ?? '').trim();
    if (!text || text.length > 32) return null;
    let plain = text;
    if (/^[1-9]\d{0,2}(\.\d{3})+(,\d+)?$/.test(text)) {
      if (text.indexOf('.') === text.length - 4) return null;
      plain = text.replaceAll('.', '');
    } else {
      if (!/^\d+([.,]\d+)?$/.test(text)) return null;
      const dotIndex = text.indexOf('.');
      if (dotIndex >= 0 && dotIndex === text.length - 4 && !(dotIndex === 1 && text[0] === '0')) return null;
    }
    const [whole, fraction = ''] = plain.replace(',', '.').split('.');
    if (fraction.length > 3) return null;
    const result = BigInt(whole) * 1000n + (fraction ? BigInt(fraction.padEnd(3, '0')) : 0n);
    return result <= MAX_QUANTITY ? result : null;
  }
  function fmt(amount) {
    const negative = amount < 0n;
    const a = negative ? -amount : amount;
    const fraction = (a % 1000n).toString().padStart(3, '0').replace(/0+$/, '');
    return (negative ? '-' : '') + (a / 1000n).toLocaleString('vi-VN') + (fraction ? ',' + fraction : '');
  }
  function refresh() {
    const rows = Array.from(body.querySelectorAll('[data-stocktake-line]'));
    const seen = new Set();
    const errors = [];
    rows.forEach((row, index) => {
      const display = (key, value) => { row.querySelector(`[data-display="${key}"]`).textContent = value; };
      const product = row.querySelector('[data-field="ProductId"]');
      const actual = row.querySelector('[data-field="ActualQuantity"]');
      const reason = row.querySelector('[data-field="Reason"]');
      for (const field of row.querySelectorAll('[data-field]')) field.name = `Input.Lines[${index}].${field.dataset.field}`;
      display('number', String(index + 1));
      // Dòng có sẵn là input ẩn, dòng thêm tay là select; cả hai mang cùng thuộc tính data-*.
      const option = product.selectedOptions ? product.selectedOptions[0] : product;
      const stock = option && product.value ? milli(option.dataset.stock) : null;
      const qty = parseTypedQuantity(actual.value);
      const chosen = !!product.value;
      const duplicate = chosen && seen.has(product.value);
      if (chosen) seen.add(product.value);
      product.setCustomValidity(!chosen ? 'Vui lòng chọn sản phẩm.' : duplicate ? 'Sản phẩm đã xuất hiện trên phiếu.' : '');
      if (duplicate) errors.push(`Dòng ${index + 1}: trùng sản phẩm.`);
      display('unit', chosen ? (option.dataset.unit || '—') : '—');
      display('stock', stock === null ? '—' : fmt(stock));
      display('previous', chosen ? (option.dataset.previous || '') : '');
      const emptyQty = actual.value.trim() === '';
      const invalidQty = !emptyQty && (qty === null || (chosen && option.dataset.decimal !== 'true' && qty % 1000n !== 0n));
      const hint = qty === null ? ' Viết 1500 hoặc 1,5, không viết 1.500.' : '';
      actual.setCustomValidity(emptyQty ? 'Vui lòng nhập tồn thực tế.' : invalidQty ? 'Tồn thực tế phải không âm, phù hợp đơn vị tính.' + hint : '');
      if (invalidQty) errors.push(`Dòng ${index + 1}: số lượng không hợp lệ.${hint}`);
      const diff = stock !== null && qty !== null ? qty - stock : null;
      display('difference', diff === null ? '—' : fmt(diff));
      reason.required = diff !== null && diff !== 0n;
      reason.setCustomValidity(reason.required && !reason.value.trim() ? 'Vui lòng nhập lý do chênh lệch.' : '');
      if (reason.required && !reason.value.trim()) errors.push(`Dòng ${index + 1}: cần lý do chênh lệch.`);
      const remove = row.querySelector('[data-remove-line]');
      if (remove) remove.disabled = rows.length === 1;
    });
    message.textContent = errors.join(' ');
    window.syncProductChoices(body, template, addButton);
  }
  addButton.addEventListener('click', () => { body.append(template.content.cloneNode(true)); refresh(); });
  body.addEventListener('click', e => { const button = e.target.closest('[data-remove-line]'); if (button && body.querySelectorAll('[data-stocktake-line]').length > 1) { button.closest('[data-stocktake-line]').remove(); refresh(); } });
  body.addEventListener('input', refresh);
  body.addEventListener('change', refresh);
  form.addEventListener('submit', e => { refresh(); if (!form.checkValidity()) { e.preventDefault(); form.reportValidity(); } });
  refresh();
})();
