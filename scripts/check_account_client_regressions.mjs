// Runs the actual account.js submit/input listeners with a small DOM fixture.
// No browser or third-party packages are required; this is not a browser E2E test.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import test from 'node:test';
import { fileURLToPath } from 'node:url';
import { runInNewContext } from 'node:vm';

const clientPath = resolve(dirname(fileURLToPath(import.meta.url)), '../src/JewelryStore.Web/wwwroot/js/account.js');
const source = readFileSync(clientPath, 'utf8');

function classList() {
  const values = new Set();
  return { toggle: (name, enabled) => enabled ? values.add(name) : values.delete(name) };
}

class Input {
  constructor(name, value) {
    Object.assign(this, { name, value, type: 'password', required: true, minLength: 6, maxLength: 128,
      dataset: {}, classList: classList(), attributes: {}, validationMessage: '', focused: false });
  }
  setCustomValidity(message) { this.validationMessage = message; }
  setAttribute(name, value) { this.attributes[name] = value; }
  focus() { this.focused = true; }
  closest(selector) { return selector === 'form[data-account-form]' ? this.form : null; }
}

class Form {
  constructor(password, confirmation) {
    this.dataset = {};
    this.fields = [new Input('CurrentPassword', 'Old-pass-42!'), new Input('NewPassword', password),
      new Input('ConfirmPassword', confirmation)];
    this.fields[0].minLength = -1;
    this.messages = this.fields.map(field => ({ dataset: { valmsgFor: field.name }, textContent: '', classList: classList() }));
    this.fields.forEach(field => { field.form = this; });
    this.elements = { namedItem: name => this.fields.find(field => field.name === name) ?? null };
  }
  matches(selector) { return selector === '[data-account-form]'; }
  querySelectorAll(selector) {
    if (selector === 'input[required]') return this.fields.filter(field => field.required);
    if (selector === '[data-valmsg-for]') return this.messages;
    throw new Error(`Unexpected selector: ${selector}`);
  }
}

function setup(password, confirmation = password) {
  const listeners = new Map();
  const document = { readyState: 'loading', addEventListener: (name, listener) => listeners.set(name, listener) };
  runInNewContext(source, { document, HTMLFormElement: Form, HTMLInputElement: Input }, { filename: clientPath });
  const form = new Form(password, confirmation);
  const submit = () => {
    const event = { target: form, defaultPrevented: false, preventDefault() { this.defaultPrevented = true; } };
    listeners.get('submit')(event);
    return event;
  };
  return { form, submit, input: field => listeners.get('input')({ target: field }) };
}

test('whitespace-only new passwords are rejected without rewriting the input', () => {
  for (const password of ['      ', '\t'.repeat(6), '\u00a0'.repeat(6)]) {
    const { form, submit } = setup(password);
    assert.equal(submit().defaultPrevented, true);
    const field = form.elements.namedItem('NewPassword');
    assert.notEqual(field.validationMessage, '');
    assert.equal(field.attributes['aria-invalid'], 'true');
    assert.equal(field.focused, true);
    assert.equal(field.value, password);
  }
});

test('valid passwords retain their leading and trailing spaces', () => {
  const password = '  Next-auth-42!  ';
  const { form, submit } = setup(password);
  assert.equal(submit().defaultPrevented, false);
  assert.equal(form.elements.namedItem('NewPassword').value, password);
  assert.equal(form.elements.namedItem('ConfirmPassword').value, password);
});

test('confirmation must match the original password including spaces', () => {
  const password = '  Next-auth-42!  ';
  const { form, submit } = setup(password, password.trim());
  assert.equal(submit().defaultPrevented, true);
  assert.notEqual(form.elements.namedItem('ConfirmPassword').validationMessage, '');
  assert.equal(form.elements.namedItem('NewPassword').value, password);
});

test('password length boundaries remain 6 through 128 characters', () => {
  for (const [length, rejected] of [[5, true], [6, false], [128, false], [129, true]]) {
    assert.equal(setup('a'.repeat(length)).submit().defaultPrevented, rejected, `length ${length}`);
  }
});

test('correcting a rejected password clears the error and allows submission', () => {
  const { form, submit, input } = setup('      ');
  assert.equal(submit().defaultPrevented, true);
  const password = form.elements.namedItem('NewPassword');
  const confirmation = form.elements.namedItem('ConfirmPassword');
  password.value = 'Fixed-pass-42!';
  confirmation.value = password.value;
  input(password);
  assert.equal(password.validationMessage, '');
  assert.equal(password.attributes['aria-invalid'], 'false');
  assert.equal(confirmation.validationMessage, '');
  assert.equal(submit().defaultPrevented, false);
});
