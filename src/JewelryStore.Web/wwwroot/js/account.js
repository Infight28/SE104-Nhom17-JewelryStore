/* SevenTeen Jewellers — account form feedback and presentation. */
(() => {
  "use strict";

  function validateField(field, form) {
    let message = "";
    const value = field.value;
    // Check for blank input without changing the password that will be submitted.
    const empty = value.trim().length === 0;

    if (field.required && empty) {
      message = field.dataset.valRequired || "Vui lòng nhập thông tin bắt buộc.";
    } else if (field.maxLength >= 0 && value.length > field.maxLength) {
      message = field.dataset.valMaxlength || `Thông tin không được vượt quá ${field.maxLength} ký tự.`;
    } else if (field.minLength > 0 && value.length < field.minLength) {
      message = field.dataset.valMinlength || `Vui lòng nhập ít nhất ${field.minLength} ký tự.`;
    } else if (field.name === "ConfirmPassword" && value !== form.elements.namedItem("NewPassword")?.value) {
      message = field.dataset.valEqualto || "Mật khẩu xác nhận không khớp.";
    }

    const messageElement = [...form.querySelectorAll("[data-valmsg-for]")]
      .find((element) => element.dataset.valmsgFor === field.name);
    if (messageElement) {
      messageElement.textContent = message;
      messageElement.classList.toggle("field-validation-error", Boolean(message));
      messageElement.classList.toggle("field-validation-valid", !message);
    }
    field.setCustomValidity(message);
    field.classList.toggle("input-validation-error", Boolean(message));
    field.setAttribute("aria-invalid", message ? "true" : "false");
    return !message;
  }

  document.addEventListener("submit", (event) => {
    const form = event.target;
    if (!(form instanceof HTMLFormElement) || !form.matches("[data-account-form]")) return;

    form.dataset.validationStarted = "true";
    let firstInvalid = null;
    form.querySelectorAll("input[required]").forEach((field) => {
      if (!validateField(field, form) && !firstInvalid) firstInvalid = field;
    });
    if (firstInvalid) {
      event.preventDefault();
      firstInvalid.focus();
    }
  });

  document.addEventListener("input", (event) => {
    const field = event.target;
    if (!(field instanceof HTMLInputElement)) return;
    const form = field.closest("form[data-account-form]");
    if (!form || form.dataset.validationStarted !== "true") return;

    validateField(field, form);
    if (field.name === "NewPassword") {
      const confirmation = form.elements.namedItem("ConfirmPassword");
      if (confirmation instanceof HTMLInputElement) validateField(confirmation, form);
    }
  });

  document.addEventListener("click", (event) => {
    if (!(event.target instanceof Element)) return;
    event.target.closest(".alert-close")?.closest(".alert")?.remove();
  });

  function initializePresentation() {
    const invalidField = document.querySelector("input.input-validation-error");
    const validationSummary = document.querySelector(".validation-summary-errors:not(.validation-summary-valid)");
    (invalidField || validationSummary)?.focus();

    if (window.matchMedia("(prefers-reduced-motion: reduce)").matches) return;
    document.querySelectorAll(".login-3d-card").forEach((card) => {
      card.addEventListener("pointermove", (event) => {
        const bounds = card.getBoundingClientRect();
        if (!bounds.width || !bounds.height) return;
        const x = (event.clientX - bounds.left) / bounds.width;
        const y = (event.clientY - bounds.top) / bounds.height;
        card.style.setProperty("--glare-x", `${(x * 100).toFixed(1)}%`);
        card.style.setProperty("--glare-y", `${(y * 100).toFixed(1)}%`);
        card.style.transform = `rotateX(${((0.5 - y) * 10).toFixed(1)}deg) rotateY(${((x - 0.5) * 14).toFixed(1)}deg)`;
      });
      card.addEventListener("pointerleave", () => { card.style.transform = ""; });
    });
  }

  if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", initializePresentation);
  else initializePresentation();
})();
