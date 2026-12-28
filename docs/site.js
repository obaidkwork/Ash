'use strict';
const demo = document.querySelector('#demo');
const preview = document.querySelector('#appearance-demo');
const material = document.querySelector('#material-preview');
const sidebar = document.querySelector('#toggle-sidebar');
sidebar?.addEventListener('click', () => {
  const open = demo.dataset.sidebar !== 'true';
  demo.dataset.sidebar = String(open);
  sidebar.setAttribute('aria-pressed', String(open));
});
document.querySelectorAll('[data-theme-choice]').forEach(button => {
  button.addEventListener('click', () => {
    const theme = button.dataset.themeChoice;
    demo.dataset.theme = theme;
    if (preview) preview.dataset.theme = theme;
    material.dataset.light = String(theme === 'light');
    document.querySelectorAll('[data-theme-choice]').forEach(b => b.setAttribute('aria-pressed', String(b === button)));
  });
});
const glass = document.querySelector('#glass-toggle');
glass?.addEventListener('click', () => {
  const on = glass.getAttribute('aria-checked') !== 'true';
  glass.setAttribute('aria-checked', String(on));
  demo.dataset.glass = material.dataset.glass = String(on);
  if (preview) preview.dataset.glass = String(on);
});
document.querySelectorAll('[data-tint]').forEach(button => {
  button.addEventListener('click', () => {
    document.documentElement.style.setProperty('--tint', button.dataset.tint);
    document.querySelectorAll('[data-tint]').forEach(b => b.setAttribute('aria-pressed', String(b === button)));
  });
});
document.querySelector('#year').textContent = new Date().getFullYear();

// The known, tested release is a working no-JS/offline fallback. Select only
// a real, public Ash Windows setup asset from the official repository.
const repo = 'https://github.com/obaidkwork/Ash';
async function updateRelease() {
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), 6000);
  try {
    const response = await fetch('https://api.github.com/repos/obaidkwork/Ash/releases?per_page=30', {signal: controller.signal, headers: {Accept: 'application/vnd.github+json'}});
    if (!response.ok) return;
    const releases = await response.json();
    if (!Array.isArray(releases)) return;
    const compare = (a, b) => {
      const av = a.tag_name.slice(1).split('.').map(Number);
      const bv = b.tag_name.slice(1).split('.').map(Number);
      return bv[0] - av[0] || bv[1] - av[1] || bv[2] - av[2];
    };
    const result = releases.filter(r => r && r.draft === false && /^v\d+\.\d+\.\d+$/.test(r.tag_name) && Array.isArray(r.assets)).sort(compare).map(r => {
      const name = 'Ash-' + r.tag_name.slice(1) + '-Windows-x64-Setup.exe';
      const url = repo + '/releases/download/' + r.tag_name + '/' + name;
      const asset = r.assets.find(a => a.name === name && a.state === 'uploaded' && a.browser_download_url === url && Number.isFinite(a.size) && a.size > 0 && /^sha256:[a-f0-9]{64}$/i.test(a.digest || ''));
      return asset ? {tag: r.tag_name, url, size: asset.size} : null;
    }).find(Boolean);
    if (!result) return;
    const fallback = {tag_name:'v0.1.15'};
    if(compare({tag_name:result.tag},fallback)>0)return;
    document.querySelectorAll('[data-version]').forEach(el => el.textContent = result.tag);
    document.querySelectorAll('[data-size]').forEach(el => el.textContent = (result.size/1e6).toFixed(1) + ' MB');
    document.querySelectorAll('[data-download]').forEach(el => el.href = result.url);
    document.querySelectorAll('[data-release]').forEach(el => el.href = repo + '/releases/tag/' + result.tag);
  } catch {
    // The fallback remains usable even if GitHub is rate-limited or unavailable.
  } finally {
    clearTimeout(timer);
  }
}
updateRelease();
