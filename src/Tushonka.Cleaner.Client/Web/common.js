// 모든 화면이 쓰는 기능. 상대 주소라서 게임과 서버 어느 쪽에서 열어도 같습니다.
window.rcPost = async function (url, fields) {
  const response = await fetch(url, { method: 'POST', cache: 'no-store', headers: { 'X-RamCleaner': '1', 'Content-Type': 'application/x-www-form-urlencoded' }, body: new URLSearchParams(fields).toString() });
  const data = await response.json();
  if (!response.ok || data.error || data.ok === false) throw new Error(data.error || String(response.status));
  return data;
};
window.rcEsc = value => String(value == null ? '' : value).replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
(function () {
  'use strict';
  const boot = window.TC_BOOT || {}, I = window.TC_I18N, values = { auto: '자동 · Auto', ko: '한국어', en: 'English' };
  let toastTimer = 0;
  window.tcToast = function (text, bad) {
    const box = document.getElementById('toast');
    box.textContent = text; box.className = 'toast show' + (bad ? ' bad' : '');
    clearTimeout(toastTimer); toastTimer = setTimeout(() => { box.className = 'toast'; }, bad ? 7000 : 3000);
  };
  const language = document.querySelector('[data-language]'), theme = document.querySelector('[data-theme-select]');
  language.addEventListener('change', async () => {
    language.disabled = true;
    try { await window.rcPost('api/settings', { key: '0. Mode|Language', value: values[language.value] }); location.reload(); }
    catch (error) { language.disabled = false; language.value = boot.language || 'auto'; window.tcToast(error.message, true); }
  });
  try { theme.value = localStorage.getItem('tc-theme') || 'dark'; } catch (error) { /* 기본은 어둡게입니다. */ }
  theme.addEventListener('change', () => {
    const light = theme.value === 'light' || (theme.value === 'auto' && matchMedia('(prefers-color-scheme: light)').matches);
    document.documentElement.dataset.theme = light ? 'light' : 'dark';
    try { localStorage.setItem('tc-theme', theme.value); } catch (error) { /* 저장소를 못 써도 이번 화면에는 적용됩니다. */ }
  });
  const menu = open => { document.body.classList.toggle('menu-open', open); document.querySelector('.menu-btn').setAttribute('aria-expanded', String(document.body.classList.contains('menu-open'))); };
  document.querySelectorAll('[data-menu]').forEach(el => el.addEventListener('click', () => menu()));
  document.querySelectorAll('.drawer a').forEach(a => a.addEventListener('click', () => menu(false)));
  document.addEventListener('keydown', event => { if (event.key === 'Escape') menu(false); });
  window.tcLink = function (on) {
    document.querySelector('.drawer-foot .dot').classList.toggle('on', on);
    document.getElementById('link-state').textContent = I.t(on ? 'linkOn' : 'linkOff');
  };
  // 이 스크립트는 본문보다 먼저 실행되므로, 본문이 만들어진 뒤에 문구를 채웁니다.
  I.apply();
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', () => I.apply());

  window.tcModeBanner = function (state) {
    const host = document.getElementById('mode-banner'); if (!host) return;
    const modes = { game: 'modeGame', check: 'modeCheck', analysis: 'modeAnalysis', leak: 'modeLeak', off: 'modeOff' };
    const notes = { game: 'bannerGame', check: 'bannerCheck', analysis: 'bannerAnalysis', leak: 'bannerLeak', off: 'bannerOff' };
    let select = host.querySelector('select');
    if (!select) {
      host.className = 'mode-banner'; host.innerHTML = '<label><span>' + window.rcEsc(I.t('modeLegend')) + '</span><select></select></label><p></p>';
      select = host.querySelector('select'); Object.entries(modes).forEach(([value, label]) => select.add(new Option(I.t(label), value)));
      select.addEventListener('change', async () => {
        select.disabled = true;
        try { const reply = await window.rcPost('api/ui', { key: 'memoryMode', value: select.value }); window.tcModeBanner(reply.state); window.tcToast(I.t(reply.state.gameRunning === false ? 'savedNext' : 'savedNow')); }
        catch (error) { window.tcToast(error.message, true); }
        finally { select.disabled = !state.memoryAvailable; }
      });
    }
    if (state.memoryMode === 'custom' && !select.querySelector('[value="custom"]')) select.add(new Option(I.t('custom'), 'custom'));
    if (document.activeElement !== select) select.value = state.memoryMode;
    select.disabled = !state.memoryAvailable;
    host.querySelector('p').textContent = I.t(notes[state.memoryMode] || 'bannerCustom');
  };
})();
