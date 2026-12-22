/* 다른 제작자의 모드 설정. 목록은 그 모드가 등록한 것을 그대로 받으므로 모드가 바뀌어도 이 파일은 그대로입니다. */
(function () {
  'use strict';
  const I = window.TC_I18N, t = I.t, esc = window.rcEsc, $ = id => document.getElementById(id);
  let mods = [], mod = null;
  const opened = new Set();
  try { JSON.parse(localStorage.getItem('tc-ext-open') || '[]').forEach(x => opened.add(x)); } catch (error) { /* 저장소를 못 써도 화면은 그대로 씁니다. */ }

  const same = (it, a, b) => ['int', 'float'].includes(it.kind) ? Number(a) === Number(b) : it.kind === 'bool' ? a.toLowerCase() === b.toLowerCase() : a === b;
  const changed = it => !same(it, it.value, it.default);
  const shown = (it, value) => it.kind === 'bool' ? t(value.toLowerCase() === 'true' ? 'on' : 'off') : value === '' ? t('extBlank') : value;
  const locked = it => it.readOnly || it.f12Only;

  function control(it, id) {
    if (locked(it)) return '<output id="' + id + '">' + esc(shown(it, it.value)) + '</output>';
    if (it.kind === 'bool') return '<label class="switch"><input type="checkbox" id="' + id + '"' + (it.value.toLowerCase() === 'true' ? ' checked' : '') + '><span></span></label>';
    if (it.kind === 'list') return '<select id="' + id + '">' + it.options.map(o => '<option' + (o === it.value ? ' selected' : '') + '>' + esc(o) + '</option>').join('') + '</select>';
    const number = ['int', 'float'].includes(it.kind);
    return '<input id="' + id + '" type="' + (number ? 'number' : 'text') + '" value="' + esc(it.value) + '"' + (it.min != null ? ' min="' + it.min + '"' : '') + (it.max != null ? ' max="' + it.max + '"' : '') + (number ? ' step="' + (it.kind === 'int' ? 1 : 'any') + '"' : '') + '>';
  }

  function facts(it) {
    const parts = [t('extDefault', { value: shown(it, it.default) })];
    if (it.min != null && it.max != null) parts.push(t('extRange', { min: it.min, max: it.max }));
    if (it.f12Only) parts.push(t('extF12'));
    else if (it.readOnly) parts.push(t('extReadOnly'));
    return parts.map(esc).join(' · ');
  }

  function row(it, index) {
    const id = 'ext-' + index, el = document.createElement('div');
    el.className = 'row';
    el.innerHTML = '<div><label for="' + id + '">' + esc(it.name) + '</label>' + (it.advanced ? ' <span class="chip adv">' + esc(t('extAdvancedTag')) + '</span>' : '') +
      (it.description ? '<p class="clamp">' + esc(it.description) + '</p>' : '') + '<p class="facts">' + facts(it) + '</p></div>' +
      '<div class="keys"><button type="button" class="btn small" data-reset>' + esc(t('extReset')) + '</button>' + control(it, id) + '</div>';
    const input = el.querySelector('input, select'), reset = el.querySelector('[data-reset]'), text = el.querySelector('.clamp');
    const paint = () => {
      el.classList.toggle('changed', changed(it)); reset.hidden = !changed(it) || locked(it);
      if (!input) return;
      if (input.type === 'checkbox') input.checked = it.value.toLowerCase() === 'true'; else input.value = it.value;
    };
    async function save(value) {
      el.classList.add('busy');
      try {
        const reply = await window.rcPost('api/external', { mod: mod.id, section: it.section, key: it.key, value });
        const asked = String(value);
        it.value = reply.v;
        window.tcToast(!same(it, asked, it.value) ? t('extAdjusted', { value: shown(it, it.value) }) : t(mod.state === 'live' ? 'extApplied' : 'extSaved'));
      } catch (error) { window.tcToast(t('extFailed', { reason: error.message }), true); }
      el.classList.remove('busy'); paint(); counts();
    }
    input?.addEventListener('change', () => {
      if (input.type === 'checkbox') return save(String(input.checked));
      if (input.value.trim() === '' && it.kind !== 'text') return paint();
      save(input.value);
    });
    reset.addEventListener('click', () => save(it.default));
    if (text) text.addEventListener('click', () => text.classList.toggle('open'));
    paint();
    it.el = el; it.search = (it.name + ' ' + it.key + ' ' + it.section + ' ' + (it.sectionName || '') + ' ' + it.description).toLowerCase();
    return el;
  }

  function counts() {
    if (!mod) return;
    const total = mod.settings.filter(changed).length;
    $('ext-changed-text').textContent = t('extChanged', { n: total });
    document.querySelectorAll('#ext-list details').forEach(box => {
      const n = box.items.filter(changed).length, note = box.querySelector('summary small');
      note.textContent = t('extSection', { n: box.items.length }) + (n ? ' · ' + t('extChanged', { n }) : '');
    });
  }

  function filter() {
    const words = $('ext-query').value.trim().toLowerCase().split(/\s+/).filter(Boolean), only = $('ext-changed').checked, advanced = $('ext-advanced').checked;
    let visible = 0;
    document.querySelectorAll('#ext-list details').forEach(box => {
      let here = 0;
      // 찾는 중이면 고급 항목도 보여 줍니다(있는데 못 찾는 일이 없게).
      box.items.forEach(it => { const on = words.every(w => it.search.includes(w)) && (!only || changed(it)) && (advanced || words.length > 0 || !it.advanced); it.el.hidden = !on; here += on; });
      box.hidden = !here; visible += here;
      box.open = words.length > 0 || only || opened.has(mod.id + '|' + box.dataset.section);
    });
    $('ext-none').hidden = visible > 0;
    $('ext-count').textContent = t('extCount', { n: visible, all: mod.settings.length });
  }

  function render() {
    mod = mods.find(m => m.id === location.hash.slice(1)) || mods[0];
    if (!mod) return;
    document.querySelectorAll('.nav-btn[data-mod]').forEach(a => { if (a.dataset.mod === mod.id) a.setAttribute('aria-current', 'page'); else a.removeAttribute('aria-current'); });
    $('ext-name').textContent = mod.name;
    $('ext-by').innerHTML = esc(t('extBy', { author: mod.author })) + (mod.version ? ' · ' + esc(mod.version) : '') + ' · <a href="' + esc(mod.url) + '" target="_blank" rel="noopener noreferrer">' + esc(t('extSite')) + '</a>';
    const state = $('ext-state'), kinds = { live: 'good', offline: '', installedNotLoaded: 'warn', notInstalled: '' };
    state.className = 'chip ' + kinds[mod.state]; state.textContent = t('extState_' + mod.state);
    const has = mod.settings.length > 0;
    $('ext-note').hidden = !(mod.state === 'offline' && has); $('ext-note').textContent = t('extOfflineNote');
    $('ext-empty').hidden = has; $('ext-body').hidden = !has;
    if (!has) {
      const key = mod.state === 'live' || mod.state === 'offline' ? 'extNoList' : mod.state === 'notInstalled' ? 'extMissing' : 'extNotLoaded';
      $('ext-empty-title').textContent = t(key + 'Title', { name: mod.name }); $('ext-empty-text').textContent = t(key + 'Text', { name: mod.name });
      $('ext-link').href = mod.url; $('ext-link').hidden = key === 'extNoList';
      return;
    }
    const sections = new Map();
    mod.settings.forEach(it => { if (!sections.has(it.section)) sections.set(it.section, []); sections.get(it.section).push(it); });
    if (![...sections.keys()].some(s => opened.has(mod.id + '|' + s))) opened.add(mod.id + '|' + sections.keys().next().value);
    const host = $('ext-list'); host.replaceChildren(); let index = 0;
    sections.forEach((items, name) => {
      const box = document.createElement('details'); box.className = 'card fold'; box.dataset.section = name; box.items = items;
      box.innerHTML = '<summary><span>' + esc(items[0].sectionName || name) + '</span><small></small></summary>';
      items.forEach(it => box.append(row(it, index++)));
      box.querySelector('summary').addEventListener('click', () => {
        const key = mod.id + '|' + name; if (box.open) opened.delete(key); else opened.add(key);
        try { localStorage.setItem('tc-ext-open', JSON.stringify([...opened])); } catch (error) { /* 이번 화면에서만 기억합니다. */ }
      });
      host.append(box);
    });
    $('ext-advanced-row').hidden = !mod.settings.some(it => it.advanced);
    counts(); filter();
  }

  async function load() {
    try {
      const response = await fetch('api/external', { cache: 'no-store' }), data = await response.json();
      if (!response.ok || data.error) throw new Error(data.error || String(response.status));
      mods = data; render();
    } catch (error) { $('ext-name').textContent = t('extLoadFailed'); $('ext-by').textContent = error.message; }
  }
  $('ext-query').addEventListener('input', filter);
  $('ext-changed').addEventListener('change', filter);
  $('ext-advanced').addEventListener('change', filter);
  $('ext-clear').addEventListener('click', () => { $('ext-query').value = ''; $('ext-changed').checked = false; $('ext-advanced').checked = true; filter(); });
  window.addEventListener('hashchange', () => { $('ext-query').value = ''; $('ext-changed').checked = false; render(); window.scrollTo(0, 0); });
  // F12나 원작에서 바꾼 값을 보이게, 이 창으로 돌아오면 다시 읽습니다.
  document.addEventListener('visibilitychange', () => { if (!document.hidden) load(); });
  load();
})();
