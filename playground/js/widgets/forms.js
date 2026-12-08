// Form + button behaviours: sliders (single / range), number steppers, search clear,
// indeterminate checkboxes, toggles, toggle groups, segmented controls, chips.


const clamp = (v, lo, hi) => Math.min(Math.max(v, lo), hi);
const decimals = (step) => (String(step).split('.')[1] || '').length;

function format(el, v) {
  const tpl = el.dataset.format || '{v}';
  return tpl.replace('{v}', v.toFixed(decimals(el.dataset.step || 1)));
}

/** Slider: data-min, data-max, data-step, data-value [, data-value2 for a dual-thumb range]. */
export function initSlider(el) {
  const min = Number(el.dataset.min ?? 0);
  const max = Number(el.dataset.max ?? 100);
  const step = Number(el.dataset.step ?? 1);
  const isRange = el.dataset.value2 !== undefined;
  const disabled = el.hasAttribute('data-disabled');
  const values = [Number(el.dataset.value ?? min)];
  if (isRange) values.push(Number(el.dataset.value2));
  if (disabled) el.classList.add('is-disabled');

  el.innerHTML = `<div class="uix-slider__track"><div class="uix-slider__range"></div></div>`;
  const range = el.querySelector('.uix-slider__range');
  const labels = (el.dataset.labels || (isRange ? 'Minimum,Maximum' : el.getAttribute('aria-label') || 'Value')).split(',');
  const thumbs = values.map((_, i) => {
    const t = document.createElement('div');
    t.className = 'uix-slider__thumb';
    t.dataset.uixStyle = 'slider'; // UixFormStyles.SliderClass (the thumb), CL-08
    t.setAttribute('role', 'slider');
    t.setAttribute('aria-label', labels[i] ?? 'Value');
    t.setAttribute('aria-valuemin', String(min));
    t.setAttribute('aria-valuemax', String(max));
    if (disabled) t.setAttribute('aria-disabled', 'true');
    else t.tabIndex = 0;
    t.innerHTML = '<span class="uix-slider__tip"></span>';
    el.appendChild(t);
    return t;
  });
  const output = el.dataset.output ? document.getElementById(el.dataset.output) : null;

  const snap = (v) => clamp(Math.round((v - min) / step) * step + min, min, max);
  const pct = (v) => ((v - min) / (max - min)) * 100;

  function render() {
    values.forEach((v, i) => {
      thumbs[i].style.left = `${pct(v)}%`;
      thumbs[i].setAttribute('aria-valuenow', String(v));
      thumbs[i].setAttribute('aria-valuetext', format(el, v));
      thumbs[i].firstElementChild.textContent = format(el, v);
    });
    const lo = isRange ? pct(values[0]) : 0;
    const hi = isRange ? pct(values[1]) : pct(values[0]);
    range.style.left = `${lo}%`;
    range.style.width = `${hi - lo}%`;
    if (output) output.textContent = isRange ? `${format(el, values[0])} – ${format(el, values[1])}` : format(el, values[0]);
    el.dataset.value = String(values[0]);
    if (isRange) el.dataset.value2 = String(values[1]);
  }

  function setValue(i, v, emit = true) {
    v = snap(v);
    if (isRange) v = i === 0 ? Math.min(v, values[1]) : Math.max(v, values[0]);
    if (v === values[i]) return;
    values[i] = v;
    render();
    if (emit) el.dispatchEvent(new CustomEvent('uix-change', { bubbles: true, detail: { values: [...values] } }));
  }

  function valueAt(clientX) {
    const r = el.getBoundingClientRect();
    return min + clamp((clientX - r.left) / r.width, 0, 1) * (max - min);
  }

  if (!disabled) {
    el.addEventListener('pointerdown', (e) => {
      if (e.button !== 0) return;
      e.preventDefault();
      const v = valueAt(e.clientX);
      // Nearest thumb (ties: the one that can move in that direction).
      let i = 0;
      if (isRange) {
        const d0 = Math.abs(v - values[0]);
        const d1 = Math.abs(v - values[1]);
        i = d1 < d0 || (d1 === d0 && v > values[1]) ? 1 : 0;
      }
      const thumb = thumbs[i];
      thumb.focus({ preventScroll: true });
      thumb.classList.add('is-dragging');
      el.setPointerCapture(e.pointerId);
      setValue(i, v);
      const move = (ev) => setValue(i, valueAt(ev.clientX));
      const up = () => {
        thumb.classList.remove('is-dragging');
        el.removeEventListener('pointermove', move);
        el.removeEventListener('pointerup', up);
        el.removeEventListener('pointercancel', up);
      };
      el.addEventListener('pointermove', move);
      el.addEventListener('pointerup', up);
      el.addEventListener('pointercancel', up);
    });
    thumbs.forEach((t, i) => t.addEventListener('keydown', (e) => {
      const big = (max - min) / 10;
      const map = {
        ArrowLeft: -step, ArrowDown: -step, ArrowRight: step, ArrowUp: step, PageDown: -big, PageUp: big,
      };
      if (e.key in map) setValue(i, values[i] + map[e.key] * (e.shiftKey ? 10 : 1));
      else if (e.key === 'Home') setValue(i, min);
      else if (e.key === 'End') setValue(i, max);
      else return;
      e.preventDefault();
    }));
  }
  render();
}

/** Number input with - / + steppers. Markup: .uix-number > button[data-step=-1], input, button[data-step=1]. */
export function initNumber(group) {
  const input = group.querySelector('input');
  const [dec, inc] = group.querySelectorAll('.uix-number__step');
  const min = input.min === '' ? -Infinity : Number(input.min);
  const max = input.max === '' ? Infinity : Number(input.max);
  const step = Number(input.step || 1);
  const sync = () => {
    const v = Number(input.value);
    dec.disabled = input.disabled || v <= min;
    inc.disabled = input.disabled || v >= max;
    group.setAttribute('aria-invalid', String(!input.checkValidity()));
  };
  const bump = (dir) => {
    const v = clamp((Number(input.value) || 0) + dir * step, min, max);
    input.value = String(+v.toFixed(decimals(step)));
    input.dispatchEvent(new Event('input', { bubbles: true }));
    sync();
  };
  // Press-and-hold repeats.
  for (const [btn, dir] of [[dec, -1], [inc, 1]]) {
    let timer = 0;
    const stop = () => clearTimeout(timer);
    btn.addEventListener('pointerdown', (e) => {
      if (e.button !== 0 || btn.disabled) return;
      bump(dir);
      let delay = 400;
      const repeat = () => { bump(dir); delay = Math.max(40, delay * 0.8); timer = setTimeout(repeat, delay); };
      timer = setTimeout(repeat, delay);
    });
    btn.addEventListener('pointerup', stop);
    btn.addEventListener('pointerleave', stop);
    btn.addEventListener('keydown', (e) => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); bump(dir); } });
  }
  input.addEventListener('input', sync);
  input.addEventListener('keydown', (e) => {
    if (e.key === 'ArrowUp' || e.key === 'ArrowDown') { e.preventDefault(); bump(e.key === 'ArrowUp' ? 1 : -1); }
  });
  sync();
}

/** Search input: shows the clear action when non-empty; Escape clears. */
export function initSearch(group) {
  const input = group.querySelector('input');
  const clear = group.querySelector('[data-clear]');
  const sync = () => { clear.hidden = input.value === ''; };
  clear.addEventListener('click', () => {
    input.value = '';
    input.dispatchEvent(new Event('input', { bubbles: true }));
    sync();
    input.focus();
  });
  input.addEventListener('input', sync);
  input.addEventListener('keydown', (e) => {
    if (e.key === 'Escape' && input.value) { e.preventDefault(); clear.click(); }
  });
  sync();
}

/** Tri-state "select all" checkbox: data-controls="name" of the child checkboxes in the same root. */
export function initCheckAll(box, root) {
  const children = () => [...root.querySelectorAll(`input[type=checkbox][name="${box.dataset.controls}"]`)];
  const sync = () => {
    const c = children();
    const n = c.filter((x) => x.checked).length;
    box.checked = n === c.length;
    box.indeterminate = n > 0 && n < c.length;
    syncCheckStyles(box, root); // checked set from code fires no change event: keep checkbox / checkbox.checked in step (CL-08)
  };
  box.addEventListener('change', () => {
    children().forEach((x) => { x.checked = box.checked; syncCheckStyles(x, root); });
    sync();
  });
  root.addEventListener('change', (e) => { if (e.target.name === box.dataset.controls) sync(); });
  sync();
}

/** .uix-toggle buttons flip aria-pressed. */
export function initToggle(btn) {
  btn.addEventListener('click', () => {
    if (btn.disabled) return;
    btn.setAttribute('aria-pressed', String(btn.getAttribute('aria-pressed') !== 'true'));
  });
}

/** Toggle group: data-mode="single" (radio-like, may deselect) or "multiple". */
export function initToggleGroup(group) {
  const single = group.dataset.mode === 'single';
  const items = [...group.querySelectorAll('.uix-btn')];
  group.addEventListener('click', (e) => {
    const btn = e.target.closest('.uix-btn');
    if (!btn || btn.disabled) return;
    const pressed = btn.getAttribute('aria-pressed') === 'true';
    if (single) items.forEach((b) => b.setAttribute('aria-pressed', 'false'));
    btn.setAttribute('aria-pressed', String(!pressed));
  });
  group.addEventListener('keydown', (e) => {
    const i = items.indexOf(document.activeElement);
    if (i < 0) return;
    const d = e.key === 'ArrowRight' ? 1 : e.key === 'ArrowLeft' ? -1 : 0;
    if (!d) return;
    e.preventDefault();
    items[(i + d + items.length) % items.length].focus();
  });
}

/** Segmented control: role=radiogroup with role=radio buttons; arrow keys move + select. */
export function initSegmented(seg) {
  const items = [...seg.querySelectorAll(':scope > button')];
  seg.style.setProperty('--_n', String(items.length));
  if (!seg.querySelector('.uix-segmented__thumb')) {
    const thumb = document.createElement('span');
    thumb.className = 'uix-segmented__thumb';
    thumb.dataset.uixStyle = 'tabs.thumb'; // UixNavigationStyles.TabsThumbClass (CL-01 / CL-08)
    seg.prepend(thumb);
  }
  const select = (i, focus) => {
    items.forEach((b, j) => {
      b.setAttribute('aria-checked', String(i === j));
      b.tabIndex = i === j ? 0 : -1;
    });
    seg.style.setProperty('--_i', String(i));
    if (focus) items[i].focus();
    seg.dispatchEvent(new CustomEvent('uix-change', { bubbles: true, detail: { index: i, value: items[i].dataset.value ?? items[i].textContent.trim() } }));
  };
  items.forEach((b, i) => {
    b.setAttribute('role', 'radio');
    b.addEventListener('click', () => select(i, false));
  });
  seg.addEventListener('keydown', (e) => {
    const i = items.indexOf(document.activeElement);
    const d = e.key === 'ArrowRight' || e.key === 'ArrowDown' ? 1 : e.key === 'ArrowLeft' || e.key === 'ArrowUp' ? -1 : 0;
    if (i < 0 || !d) return;
    e.preventDefault();
    select((i + d + items.length) % items.length, true);
  });
  const initial = Math.max(0, items.findIndex((b) => b.getAttribute('aria-checked') === 'true'));
  items.forEach((b, j) => { b.setAttribute('aria-checked', String(j === initial)); b.tabIndex = j === initial ? 0 : -1; });
  seg.style.setProperty('--_i', String(initial));
}

/** Chips: button.uix-chip toggles aria-pressed; [data-remove] removes its chip. */
export function initChips(root) {
  root.addEventListener('click', (e) => {
    const rm = e.target.closest('.uix-chip__remove');
    if (rm && root.contains(rm) && !rm.closest('[data-uix="multiselect"]')) {
      const chip = rm.closest('.uix-chip');
      const next = chip.nextElementSibling?.querySelector?.('.uix-chip__remove') || chip.previousElementSibling?.querySelector?.('.uix-chip__remove');
      chip.remove();
      next?.focus();
      return;
    }
    const chip = e.target.closest('button.uix-chip[aria-pressed]');
    if (chip && root.contains(chip)) {
      const on = chip.getAttribute('aria-pressed') !== 'true';
      chip.setAttribute('aria-pressed', String(on));
      // chip / chip.selected follow the pressed state (CL-08).
      if (chip.dataset.uixStyle === 'chip' || chip.dataset.uixStyle === 'chip.selected') chip.dataset.uixStyle = on ? 'chip.selected' : 'chip';
    }
  });
}

const CHECK_KINDS = [['uix-checkbox', 'checkbox'], ['uix-radio', 'radio'], ['uix-switch', 'switch']];

/** Re-tags a changed checkbox / radio / switch (and, for radios, its group) with checkbox / checkbox.checked etc. */
export function syncCheckStyles(target, root) {
  if (!(target instanceof HTMLInputElement)) return;
  const kind = CHECK_KINDS.find(([cls]) => target.classList.contains(cls))?.[1];
  if (!kind) return;
  const group = target.type === 'radio' && target.name
    ? [...root.querySelectorAll(`input[type=radio][name="${CSS.escape(target.name)}"]`)]
    : [target];
  for (const el of group) {
    if (el.dataset.uixStyle === kind || el.dataset.uixStyle === `${kind}.checked`) el.dataset.uixStyle = el.checked ? `${kind}.checked` : kind;
  }
}
