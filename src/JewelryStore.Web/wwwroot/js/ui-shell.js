(() => {
    "use strict";
    const menus = [...document.querySelectorAll("details[data-shell-dropdown]")];
    const closeOthers = (current) => menus.forEach(menu => { if (menu !== current) menu.open = false; });
    menus.forEach(menu => menu.querySelector("summary")?.addEventListener("click", () => closeOthers(menu)));
    document.addEventListener("click", event => {
        if (!menus.some(menu => menu.contains(event.target))) closeOthers(null);
    });
    document.addEventListener("keydown", event => {
        if (event.key !== "Escape") return;
        const open = menus.find(menu => menu.open);
        if (open) { closeOthers(null); open.querySelector("summary")?.focus(); }
    });

    // Native month controls use browser/OS language, independent of lang=vi.
    // Progressively enhance the existing field, retaining the same yyyy-MM
    // parameter and the native control when JavaScript is disabled.
    document.querySelectorAll('input[type="month"][name="yearMonth"]').forEach((input, index) => {
        if (!input.form || !input.parentNode) return;
        const selected = /^(20\d{2}|2100)-(0[1-9]|1[0-2])$/.exec(input.value);
        const host = document.createElement("div");
        host.className = "vn-month-picker";
        const month = document.createElement("select");
        const year = document.createElement("select");
        month.id = `${input.id || "report-month"}-${index}-month`;
        year.id = `${input.id || "report-month"}-${index}-year`;
        month.setAttribute("aria-label", "Tháng");
        year.setAttribute("aria-label", "Năm");
        month.required = year.required = input.required;
        const describedBy = input.getAttribute("aria-describedby");
        if (describedBy) { month.setAttribute("aria-describedby", describedBy); year.setAttribute("aria-describedby", describedBy); }
        const option = (value, label) => { const el = document.createElement("option"); el.value = value; el.textContent = label; return el; };
        month.append(option("", "Chọn tháng"));
        year.append(option("", "Chọn năm"));
        const maxYear = Math.min(2100, Math.max(new Date().getFullYear() + 1, selected ? Number(selected[1]) : 0));
        for (let m = 1; m <= 12; m++) month.append(option(String(m).padStart(2, "0"), `Tháng ${m}`));
        for (let y = maxYear; y >= 2000; y--) year.append(option(String(y), String(y)));
        if (selected) { month.value = selected[2]; year.value = selected[1]; }
        const update = () => { input.value = month.value && year.value ? `${year.value}-${month.value}` : ""; };
        month.addEventListener("change", update);
        year.addEventListener("change", update);
        input.form.addEventListener("submit", update);
        host.append(month, year);
        input.parentNode.insertBefore(host, input);
        const originalLabel = Array.from(input.labels || []);
        originalLabel.forEach(label => { if (label.htmlFor === input.id) label.htmlFor = month.id; });
        input.type = "hidden";
        input.required = false;
        update();
    });
})();
