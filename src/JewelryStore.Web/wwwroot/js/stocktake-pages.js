(() => {
  'use strict';
  const form = document.querySelector('#stocktake-form');
  if (!form) return;
  const body = document.querySelector('#stocktake-lines');
  const template = document.querySelector('#stocktake-line-template');
  const message = document.querySelector('#stocktake-preview-message');
  // Exact thousandths, avoiding rounded binary floating-point differences.
  function milli(raw) {
    const match = /^([0-9]+)(?:[.,]([0-9]{1,3}))?$/.exec(String(raw).trim());
    if (!match || match[1].length > 18) return null;
    const result = BigInt(match[1]) * 1000n + BigInt((match[2] || '').padEnd(3, '0'));
    return result <= 999999999999999999n ? result : null;
  }
  // Số người dùng gõ, cùng quy tắc với TypedNumber.cs: "1.500" không rõ là 1500 hay 1,5 nên không nhận. Không dùng cho data-stock.
  function typed(text) {
    const raw = text.trim();
    if (/^[1-9]\d{0,2}\.\d{3}$/.test(raw)) return '';
    return /^[1-9]\d{0,2}(\.\d{3})+(,\d+)?$/.test(raw) ? raw.replaceAll('.', '') : raw;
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
      const option = product.selectedOptions[0];
      const stock = option && product.value ? milli(option.dataset.stock) : null;
      const qty = milli(typed(actual.value));
      const chosen = !!product.value;
      const duplicate = chosen && seen.has(product.value);
      if (chosen) seen.add(product.value);
      product.setCustomValidity(!chosen ? 'Vui lòng chọn sản phẩm.' : duplicate ? 'Sản phẩm đã xuất hiện trên phiếu.' : '');
      if (duplicate) errors.push(`Dòng ${index + 1}: trùng sản phẩm.`);
      display('unit', chosen ? (option.dataset.unit || '—') : '—');
      display('stock', stock === null ? '—' : fmt(stock));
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
      row.querySelector('[data-remove-line]').disabled = rows.length === 1;
    });
    message.textContent = errors.join(' ');
  }
  document.querySelector('#add-stocktake-line').addEventListener('click', () => { body.append(template.content.cloneNode(true)); refresh(); });
  body.addEventListener('click', e => { const button = e.target.closest('[data-remove-line]'); if (button && body.querySelectorAll('[data-stocktake-line]').length > 1) { button.closest('[data-stocktake-line]').remove(); refresh(); } });
  body.addEventListener('input', refresh);
  body.addEventListener('change', refresh);
  form.addEventListener('submit', e => { refresh(); if (!form.checkValidity()) { e.preventDefault(); form.reportValidity(); } });
  refresh();
})();
