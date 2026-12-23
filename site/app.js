/* Tushonka Cleaner — buildless, offline-capable page. */
(() => {
  'use strict';

  const root = document.documentElement;
  const storageKey = 'tushonka-cleaner-language';
  const supported = value => value === 'ko' || value === 'en';
  const copy = {
    ko: {
      title: 'Tushonka Cleaner — SPT가 왜 느린지 보여 주는 모드',
      description: 'SPT 5.0의 끊김, 메모리, 모드별 부하를 재서 원인을 보여 줍니다. 레이드 기록, 메모리 정리, 다른 최적화 모드의 설정 화면이 함께 있습니다.'
    },
    en: {
      title: 'Tushonka Cleaner — see why SPT slows down',
      description: 'Measures stutter, memory and the cost of each mod in SPT 5.0 and shows you the cause. With raid reports, memory cleanup and a settings page for other performance mods.'
    }
  };

  let language;
  // A link can ask for a language with ?lang=en. It wins for this visit and is not saved.
  const requested = new URLSearchParams(location.search).get('lang');
  if (supported(requested)) language = requested;
  try {
    const saved = localStorage.getItem(storageKey);
    if (!language && supported(saved)) language = saved;
  } catch { /* Storage can be unavailable, including when opened as a file. */ }
  if (!language) {
    const browserLanguage = navigator.languages?.[0] || navigator.language || 'en';
    language = browserLanguage.toLowerCase().startsWith('ko') ? 'ko' : 'en';
  }

  // Runs in the head so the right language is selected before content is painted.
  root.lang = language;
  root.dataset.lang = language;
  document.title = copy[language].title;

  function setLanguage(next, remember = false) {
    if (!supported(next)) return;
    language = next;
    root.lang = next;
    root.dataset.lang = next;
    document.title = copy[next].title;

    for (const selector of ['meta[name="description"]', 'meta[property="og:description"]', 'meta[name="twitter:description"]']) {
      document.querySelector(selector)?.setAttribute('content', copy[next].description);
    }
    for (const selector of ['meta[property="og:title"]', 'meta[name="twitter:title"]']) {
      document.querySelector(selector)?.setAttribute('content', copy[next].title);
    }
    document.querySelector('meta[property="og:locale"]')?.setAttribute('content', next === 'ko' ? 'ko_KR' : 'en_US');
    document.querySelector('meta[property="og:locale:alternate"]')?.setAttribute('content', next === 'ko' ? 'en_US' : 'ko_KR');

    for (const [data, attribute] of [['alt', 'alt'], ['label', 'aria-label'], ['column', 'data-column']]) {
      document.querySelectorAll(`[data-${data}-${next}]`).forEach(element => {
        element.setAttribute(attribute, element.getAttribute(`data-${data}-${next}`));
      });
    }
    document.querySelectorAll('[data-language]').forEach(button => {
      button.setAttribute('aria-pressed', String(button.dataset.language === next));
    });

    if (remember) {
      try { localStorage.setItem(storageKey, next); } catch { /* The page still works without persistence. */ }
    }
  }

  function initialize() {
    document.querySelectorAll('[data-language]').forEach(button => {
      button.addEventListener('click', () => setLanguage(button.dataset.language, true));
    });

    setLanguage(language);
  }


  // 움직임
  function enhance() {
    const reduced = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    const bar = document.createElement('div');
    bar.className = 'progress';
    document.body.append(bar);
    const onScroll = () => {
      const h = document.documentElement.scrollHeight - innerHeight;
      bar.style.setProperty('--p', h > 0 ? scrollY / h : 0);
      root.classList.toggle('scrolled', scrollY > 10);
    };
    addEventListener('scroll', onScroll, { passive: true });
    onScroll();

    const targets = document.querySelectorAll('.section-heading, .feature, .stat, .level-card, .conditions, .map-explorer, .summary-table, .table-note, .evidence, .inline-note, .mode-row, .cleanup-report, .mode-keys, .server-table, .server-explanation, .notice-card, .screen-role, .screen-figure, .web-shots, .install-steps li, .migration, .credit, .disclaimer');
    targets.forEach((el, i) => { el.classList.add('rv'); el.style.setProperty('--d', (i % 4) * 0.06 + 's'); });
    const seen = new IntersectionObserver(entries => entries.forEach(e => {
      if (!e.isIntersecting) return;
      e.target.classList.add('in');
      seen.unobserve(e.target);
    }), { threshold: 0.08, rootMargin: '0px 0px -6% 0px' });
    targets.forEach(el => seen.observe(el));

    // 현재 구역 표시와 대문 사진 기울기
    const links = [...document.querySelectorAll('.main-nav a')];
    const spy = new IntersectionObserver(entries => entries.forEach(e => {
      if (e.isIntersecting) links.forEach(a => a.classList.toggle('is-here', a.getAttribute('href') === '#' + e.target.id));
    }), { rootMargin: '-45% 0px -50% 0px' });
    links.forEach(a => { const t = document.querySelector(a.getAttribute('href')); if (t) spy.observe(t); });
    const sheet = document.querySelector('.hero-media .media-sheet');
    if (sheet && !reduced) document.querySelector('.hero').addEventListener('mousemove', e => {
      const r = sheet.getBoundingClientRect();
      sheet.style.setProperty('--ry', ((e.clientX - r.left - r.width / 2) / r.width * 6).toFixed(2) + 'deg');
      sheet.style.setProperty('--rx', (-(e.clientY - r.top - r.height / 2) / r.height * 4).toFixed(2) + 'deg');
    });
  }

  const start = () => { initialize(); enhance(); };
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start, { once: true });
  else start();
})();
