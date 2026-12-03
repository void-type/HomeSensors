// Regression suite: Ctrl+S saves from inside a field on the admin list pages and the utility bills grid, and is ignored while a
// dialog is open.
// Run with tests/e2e/run.ps1 (see README.md). Executed by `playwright-cli run-code`, so `page` is a Playwright Page.
// Edits and saves an existing seeded record on each page, then puts the original value back.
async (page) => {
  page.on('dialog', d => d.accept());
  page.setDefaultTimeout(8000);

  const base = new URL(page.url()).origin;
  const out = [];
  const log = (name, ok, detail = '') => out.push(`${ok ? 'PASS' : 'FAIL'} ${name}${detail ? ` -- ${detail}` : ''}`);
  // The CLI can return before the script finishes, so results are persisted where the runner can poll them.
  const flush = () => page.evaluate(o => localStorage.setItem('e2eResults', o), out.join('\n')).catch(() => {});
  const nav = 'a.nav-link[href="/time-series"]';
  const only = (await page.evaluate(() => localStorage.getItem('e2eOnly')) || '').split(',').filter(Boolean);

  const pages = [
    { key: 'category', path: '/categories', seg: 'categories', field: 'name' },
    { key: 'email', path: '/email-recipients', seg: 'email-recipients', field: 'email' },
    { key: 'utility', path: '/utility-admin', seg: 'utilities', field: 'name' },
    { key: 'location', path: '/temperature-locations', seg: 'temperature-locations', field: 'name' },
    { key: 'device', path: '/temperature-devices', seg: 'temperature-devices', field: 'name' },
    { key: 'waterleak', path: '/water-leak-devices', seg: 'water-leak-devices', field: 'name' },
    { key: 'camera', path: '/cameras', seg: 'cameras', field: 'name' },
    { key: 'bills', path: '/utility-bills', cell: 'input[data-cell^="cost-"]' },
  ].filter(p => only.length === 0 || only.includes(p.key));

  const modalShown = async (ms = 2500) =>
    page.waitForSelector('#app-modal.show', { timeout: ms }).then(() => true).catch(() => false);
  const modalGone = () => page.waitForSelector('#app-modal.show', { state: 'detached', timeout: 3000 }).catch(() => {});
  const disarmUnloadPrompt = () =>
    page.evaluate(() => window.addEventListener('beforeunload', ev => ev.stopImmediatePropagation(), true)).catch(() => {});
  const saveAllEnabled = async () => await page.isEnabled('button:has-text("Save All")');

  // The saved value of the record whose input is `sel`, read through the API.
  const savedValue = async (p, sel) => {
    const id = await page.getAttribute(sel, p.cell ? 'data-cell' : 'id');
    if (p.cell) {
      const [, utilityId, month] = id.split('-');
      return page.evaluate(async ([u, m]) => {
        const year = new Date().getFullYear();
        const bills = await fetch(`/api/utility-bills/year/${year}`).then(r => r.json());
        return String(bills.find(b => String(b.utilityId) === u && String(b.month) === m)?.cost ?? '');
      }, [utilityId, month]);
    }
    const recordId = id.split('-').pop();
    return page.evaluate(async ([s, f, i]) => {
      const all = await fetch(`/api/${s}/all`).then(r => r.json());
      return String(all.find(x => String(x.id) === i)?.[f] ?? '');
    }, [p.seg, p.field, recordId]);
  };

  const openFirst = async (p) => {
    await page.goto(base + p.path);
    if (p.cell) {
      await page.waitForSelector(p.cell);
      return p.cell;
    }
    await page.waitForSelector('.accordion-item');
    await page.click('.accordion-item:first-child .accordion-button');
    const sel = `.accordion-collapse.show input[id^="${p.field}-"]`;
    await page.waitForSelector(sel);
    return sel;
  };

  for (const p of pages) {
    const k = p.key;

    try {
      const sel = await openFirst(p);
      const original = await page.inputValue(sel);
      const originalSaved = await savedValue(p, sel);
      const changed = p.cell ? `${Number(original || 0) + 1}` : `${original} x`;

      // Ctrl+S from inside the field saves.
      await page.fill(sel, changed);
      log(`${k}: edit enables Save All`, await saveAllEnabled());
      await page.focus(sel);
      await page.keyboard.press('Control+s');
      await page.waitForTimeout(1200);
      const saved = await savedValue(p, sel);
      log(`${k}: Ctrl+S saves from inside a field`, p.cell ? Number(saved) === Number(changed) : saved === changed, `saved=${saved}`);
      log(`${k}: clean after Ctrl+S`, !(await saveAllEnabled()));

      // Ctrl+S with a dialog open must not save.
      const dirty = p.cell ? `${Number(changed) + 1}` : `${changed} y`;
      await page.fill(sel, dirty);
      await page.click(nav);
      log(`${k}: dirty nav shows prompt`, await modalShown());
      await page.keyboard.press('Control+s');
      await page.waitForTimeout(1200);
      const afterDialog = await savedValue(p, sel);
      log(`${k}: Ctrl+S ignored with a dialog open`, p.cell ? Number(afterDialog) === Number(changed) : afterDialog === changed, `saved=${afterDialog}`);
      await page.click('#app-modal-cancel-button');
      await modalGone();

      // Put the original value back.
      await page.fill(sel, original);
      await page.focus(sel);
      await page.keyboard.press('Control+s');
      await page.waitForTimeout(1200);
      const restored = await savedValue(p, sel);
      log(`${k}: original value restored`, restored === originalSaved, `saved=${restored} expected=${originalSaved}`);
    } catch (err) {
      log(`${k}: scenarios`, false, String(err).split('\n')[0]);
      await disarmUnloadPrompt();
    }
    flush();
  }

  out.push('DONE');
  await flush();
  return out.join('\n');
}
