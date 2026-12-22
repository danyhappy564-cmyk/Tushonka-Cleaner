// 현황과 원인 찾기 화면. 두 화면이 같은 자료(api/live)를 나눠 보여 줍니다.
(function () {
  'use strict';
  const I = window.TC_I18N, t = I.t, $ = id => document.getElementById(id), esc = window.rcEsc, hover = {};
  let online = false;
  ['memChart', 'fpsChart'].forEach(id => { $(id)?.addEventListener('mouseenter', () => { hover[id] = true; }); $(id)?.addEventListener('mouseleave', () => { hover[id] = false; }); });
  const put = (id, html) => { const el = $(id); if (el && el.last !== html) { el.innerHTML = html; el.last = html; } };
  function bars(id, list) {
    const none = list ? 'barsNone' : id === 'hitch' ? 'needView' : 'needProfile';
    put(id, !list?.length ? '<p>' + esc(t(none)) + '</p>' : list.map(b => '<div class="bar' + (b.c ? ' ' + esc(b.c) : '') + '"><span class="blbl" title="' + esc(b.l) + '">' + esc(b.l) + '</span><span class="track"><span class="fill" style="width:' + Math.max(1, Math.min(100, b.s * 100)).toFixed(1) + '%"></span></span><span class="bval">' + esc(b.v) + '</span></div>').join(''));
  }
  function chart(id, data, marks) {
    const box = $(id); if (!box) return;
    if (!data?.x || data.x.length < 2) box.innerHTML = '<p>' + esc(t('collecting')) + '</p>';
    else if (!hover[id]) window.rcChart(box, { ...data, marks });
  }
  function closed(text) {
    online = false; $('sub').textContent = text; $('offline-card').hidden = false; $('live-body').hidden = true;
    put('alerts', ''); window.tcLink(false);
  }
  function render(d) {
    if (d.busy) return;
    if (d.error) { closed(d.error); return; }
    if (!online) { online = true; $('offline-card').hidden = true; $('live-body').hidden = false; window.tcLink(true); }
    $('sub').textContent = d.sub; window.tcModeBanner(d.state);
    if ($('raid-freed')) $('raid-freed').textContent = d.inRaid ? Number(d.raidFreedGb).toFixed(2) + ' GB' : '—';
    put('alerts', (d.alerts || []).map(a => '<div class="alert">' + esc(a) + '</div>').join(''));
    put('tiles-play', d.tiles.filter(v => v.g === 'play').map(v => '<article class="tile lv' + v.lv + '"><p>' + esc(v.k) + '</p><strong>' + esc(v.v) + '</strong><p>' + esc(v.n) + '</p></article>').join(''));
    put('tiles-mem', d.tiles.filter(v => v.g === 'mem').map(v => '<div class="lv' + v.lv + '"><dt>' + esc(v.k) + '</dt><dd><b>' + esc(v.v) + '</b></dd><dd class="why">' + esc(v.n) + '</dd></div>').join(''));
    const marks = d.marks || [];
    chart('fpsChart', d.fps, marks); chart('memChart', d.mem, marks);
    if ($('marks-card')) $('marks-card').hidden = !marks.length;
    put('marks', marks.map((m, i) => '<li><b>' + (i + 1) + '</b><strong>' + esc(m.name) + '</strong><span>' + esc(m.from) + ' → ' + esc(m.to) + '</span><span>' + esc(m.mod) + ' · ' + esc(t('minutesAgo', { n: Math.max(0, Math.round(-m.x)) })) + '</span></li>').join(''));
    ['hitch', 'mods', 'alloc', 'heavy'].forEach(id => bars(id, d[id]));
    put('suspects', (d.suspects || []).map(s => '<li>' + esc(s) + '</li>').join('') || '<li>' + esc(t('noSuspects')) + '</li>');
    if ($('status')) $('status').textContent = d.status;
  }
  async function tick() {
    try { const response = await fetch('api/live', { cache: 'no-store' }); render(await response.json()); }
    catch (error) { closed(t('lost')); }
    finally { setTimeout(tick, document.hidden || !online ? 5000 : 1000); }
  }
  document.querySelectorAll('[data-act]').forEach(b => b.addEventListener('click', async () => {
    b.disabled = true;
    try { const reply = await window.rcPost('api/action', { name: b.dataset.act }); window.tcToast(reply.msg); } catch (error) { window.tcToast(error.message, true); }
    b.disabled = false;
  }));
  window.tcModeBanner(window.TC_BOOT);
  // 게임이 꺼져 있으면 묻지 않습니다. 게임이 켜지면 틀이 이 화면을 새로 읽습니다.
  if (window.TC_BOOT.gameRunning === false) closed(t('closedSub')); else tick();
})();
