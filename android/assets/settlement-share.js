/* Capture the existing settlement in physical screen pixels, including details taller than the WebView. */
(() => {
  'use strict';
  let current, pendingTile, sequence = 0;
  const painted = () => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)));
  window.receiveBattlePictureTile = (id, offset, error) => {
    if (pendingTile?.id === id && pendingTile.offset === offset) pendingTile.finish(error);
  };
  function captureTile(id, offset, total, x, y, width, height, viewportWidth, viewportHeight) {
    return new Promise((resolve, reject) => {
      const timer = setTimeout(() => finish('CAPTURE_TIMEOUT'), 12000);
      function finish(error) {
        clearTimeout(timer);
        pendingTile = null;
        if (error) reject(new Error(error));
        else resolve();
      }
      pendingTile = {id, offset, finish};
      try { Android.captureBattlePictureTile(id, offset, total, x, y, width, height, viewportWidth, viewportHeight); }
      catch { finish('CAPTURE_BRIDGE'); }
    });
  }
  async function capture(board, id) {
    const root = document.documentElement;
    const original = {x: scrollX, y: scrollY};
    const viewport = window.visualViewport;
    const scale = devicePixelRatio * (viewport?.scale || 1);
    function bounds() {
      const r = board.getBoundingClientRect();
      const left = Math.round((r.left - (viewport?.offsetLeft || 0)) * scale);
      const top = Math.round((r.top - (viewport?.offsetTop || 0)) * scale);
      return {left, top, width: Math.round(r.width * scale), height: Math.round(r.height * scale)};
    }
    const initial = board.getBoundingClientRect();
    const hideMenus = initial.top < document.querySelector('#topControls').getBoundingClientRect().bottom ||
      initial.bottom > document.querySelector('nav.bottomNav').getBoundingClientRect().top;
    root.classList.add('capturingBattle');
    root.classList.toggle('battleCaptureHideMenus', hideMenus);
    try {
      await painted();
      const rect = bounds();
      const viewportWidth = Math.round((viewport?.width || innerWidth) * scale);
      const viewportHeight = Math.floor((viewport?.height || innerHeight) * scale);
      if (rect.width <= 0 || rect.height <= 0 || rect.width * rect.height > 16000000) throw Error('IMAGE_SIZE');
      let offset = 0;
      while (offset < rect.height) {
        let y = bounds().top + offset;
        const wanted = Math.min(viewportHeight, rect.height - offset);
        const shift = y < 0 ? y : Math.max(0, y + wanted - viewportHeight);
        if (shift) {
          window.scrollBy(0, shift / scale);
          await painted();
        }
        const now = bounds();
        if (!board.isConnected || now.width !== rect.width || now.height !== rect.height ||
            viewportWidth !== Math.round((viewport?.width || innerWidth) * scale)) throw Error('LAYOUT_CHANGED');
        y = now.top + offset;
        // Scroll offsets can round to the adjacent device pixel at fractional densities.
        if (y < 0 && y >= -Math.ceil(scale)) y = 0;
        const height = Math.min(rect.height - offset, viewportHeight - y);
        if (height <= 0 || y < 0) throw Error('SCROLL_BOUNDS');
        await captureTile(id, offset, rect.height, now.left, y, rect.width, height, viewportWidth, viewportHeight);
        offset += height;
      }
    } finally {
      root.classList.remove('capturingBattle', 'battleCaptureHideMenus');
      window.scrollTo(original.x, original.y);
    }
  }
  window.finishBattlePicture = function(message, code = '') {
    if (!current) return;
    current.querySelector('output').textContent = I18n.t(message) + (code ? ' [' + code + ']' : '');
    current.querySelectorAll('button').forEach(button => { button.disabled = false; });
    current = null;
  };
  document.addEventListener('click', async event => {
    const button = event.target.closest('[data-picture-action]');
    if (!button || current) return;
    const board = button.closest('.battleRecord').querySelector('.settlement');
    current = button.parentElement;
    current.querySelectorAll('button').forEach(el => { el.disabled = true; });
    current.querySelector('output').textContent = I18n.t('正在生成图片…');
    const id = ++sequence;
    try {
      await capture(board, id);
      Android.exportBattlePicture(button.dataset.pictureAction, id);
    } catch (error) {
      try { Android.cancelBattlePicture(id); } catch {}
      window.finishBattlePicture('无法生成或导出对局图片', /^[A-Z_0-9]+$/.test(error.message) ? error.message : 'CAPTURE_UI');
    }
  });
})();
