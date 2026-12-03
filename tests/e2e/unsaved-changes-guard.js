// Regression suite: unsaved-changes guard on the admin list pages (inline editing) and the utility bills grid.
// Run with tests/e2e/run.ps1 (see README.md). Executed by `playwright-cli run-code`, so `page` is a Playwright Page.
// Creates records named zz-e2e-<timestamp> and deletes them again. Existing records are only edited, never saved.
async (page) => {
  page.on('dialog', d => d.accept());
  page.setDefaultTimeout(8000);

  const base = new URL(page.url()).origin;
  const stamp = `zz-e2e-${Date.now()}`;
  const out = [];
  const log = (name, ok, detail = '') => out.push(`${ok ? 'PASS' : 'FAIL'} ${name}${detail ? ` -- ${detail}` : ''}`);
  // The CLI can return before the script finishes, so results are persisted where the runner can poll them.
  const flush = () => page.evaluate(o => localStorage.setItem('e2eResults', o), out.join('\n')).catch(() => {});
  const nav = 'a.nav-link[href="/time-series"]';
  const only = (await page.evaluate(() => localStorage.getItem('e2eOnly')) || '').split(',').filter(Boolean);

  const deleteRecord = (seg, id) => page.evaluate(async ([s, i]) => {
    const info = await fetch('/api/app/info').then(r => r.json());
    const response = await fetch(`/api/${s}/${i}`, {
      method: 'DELETE',
      headers: { [info.antiforgeryTokenHeaderName || 'X-Csrf-Token']: info.antiforgeryToken },
    });
    return response.ok;
  }, [seg, id]);
  const findRecords = (seg, field, text) => page.evaluate(
    async ([s, f, t]) => (await fetch(`/api/${s}/all`).then(r => r.json())).filter(x => String(x[f]).includes(t)).map(x => x.id),
    [seg, field, text],
  );

  // Each page edits the first accordion item, except bills which edits the first cost cell.
  // `create` lists the inputs a new record needs filled in before it can be saved, `select` the option index of the dropdowns.
  const pages = [
    { key: 'category', path: '/categories', seg: 'categories', field: 'name', create: { name: stamp } },
    { key: 'email', path: '/email-recipients', seg: 'email-recipients', field: 'email', create: { email: `${stamp}@example.invalid` } },
    { key: 'utility', path: '/utility-admin', seg: 'utilities', field: 'name', create: { name: stamp, usageUnit: 'u' } },
    { key: 'location', path: '/temperature-locations', seg: 'temperature-locations', field: 'name', create: { name: stamp } },
    { key: 'device', path: '/temperature-devices', seg: 'temperature-devices', field: 'name', create: { name: stamp, mqttTopic: `e2e/${stamp}` }, select: { location: 1 } },
    { key: 'waterleak', path: '/water-leak-devices', seg: 'water-leak-devices', field: 'name', create: { name: stamp, mqttTopic: `e2e/${stamp}` } },
    { key: 'camera', path: '/cameras', seg: 'cameras', field: 'name', create: { name: stamp, path: 'artifacts/e2e/snapshots' } },
    { key: 'bills', path: '/utility-bills', cell: 'input[data-cell^="cost-"]' },
  ].filter(p => only.length === 0 || only.includes(p.key));

  // The time series page adds its own query string, so match on the path only.
  const onTimeSeries = () => page.waitForURL(u => new URL(u).pathname === '/time-series', { timeout: 5000 });
  const modalShown = async (ms = 2500) =>
    page.waitForSelector('#app-modal.show', { timeout: ms }).then(() => true).catch(() => false);
  const modalGone = () => page.waitForSelector('#app-modal.show', { state: 'detached', timeout: 3000 }).catch(() => {});
  const unloadPrevented = () =>
    page.evaluate(() => {
      const ev = new Event('beforeunload', { cancelable: true });
      window.dispatchEvent(ev);
      return ev.defaultPrevented;
    });
  // After a failure the page may be dirty; stop its beforeunload prompt so the next navigation can't hang on a native dialog.
  const disarmUnloadPrompt = () =>
    page.evaluate(() => window.addEventListener('beforeunload', ev => ev.stopImmediatePropagation(), true)).catch(() => {});

  // Open the page and return the selector of the input to edit.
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

  const edit = async (sel, p) => {
    const original = await page.inputValue(sel);
    // Number and text inputs both accept a trailing character appended through fill().
    const changed = p.cell ? `${Number(original || 0) + 1}` : `${original} x`;
    await page.fill(sel, changed);
    return { original, changed };
  };

  for (const p of pages) {
    const k = p.key;

    // Existing record: clean and dirty navigation.
    try {
      let sel = await openFirst(p);
      log(`${k}: clean beforeunload not prevented`, (await unloadPrevented()) === false);
      await page.click(nav);
      await onTimeSeries();
      log(`${k}: clean nav leaves without prompt`, true);

      sel = await openFirst(p);
      const { changed } = await edit(sel, p);
      const url = page.url();
      log(`${k}: dirty beforeunload prevented`, (await unloadPrevented()) === true);
      await page.click(nav);
      log(`${k}: dirty nav shows prompt`, await modalShown());
      log(`${k}: dirty nav stays on page`, page.url() === url);
      await page.click('#app-modal-cancel-button');
      await modalGone();
      log(`${k}: cancel keeps edits`, (await page.inputValue(sel)) === changed);
      await page.click(nav);
      await modalShown();
      await page.click('#app-modal-ok-button');
      await onTimeSeries();
      log(`${k}: confirm leaves`, true);
      log(`${k}: listener removed after leaving`, (await unloadPrevented()) === false);

      // The edits were never saved.
      sel = await openFirst(p);
      log(`${k}: leaving discarded the edit`, (await page.inputValue(sel)) !== changed);
      await page.click(nav);
      await onTimeSeries();
    } catch (err) {
      log(`${k}: existing-record scenarios`, false, String(err).split('\n')[0]);
      await disarmUnloadPrompt();
    }

    if (!p.create) {
      flush();
      continue;
    }

    // New record: create, stay clean after saving, then the guard must still work.
    try {
      await page.goto(base + p.path);
      await page.waitForSelector('button:has-text("New")');
      await page.waitForLoadState('networkidle');
      await page.click('button:has-text("New")');
      for (const [field, value] of Object.entries(p.create)) {
        await page.waitForSelector(`#${field}-0`, { state: 'attached' });
        await page.fill(`#${field}-0`, value);
      }
      for (const [field, index] of Object.entries(p.select || {})) {
        await page.selectOption(`#${field}-0`, { index });
      }
      log(`${k}: new record is dirty`, (await unloadPrevented()) === true);
      await page.click('button:has-text("Save All")');
      await page.waitForFunction(() => !document.querySelector('[id$="-0"]'), null, { timeout: 8000 });
      await page.waitForTimeout(500);
      log(`${k}: clean after create`, (await unloadPrevented()) === false);
      await page.click(nav);
      log(`${k}: clean nav after create has no prompt`, !(await modalShown(500)));
      await onTimeSeries().catch(async (err) => {
        const messages = await page.evaluate(() => [...document.querySelectorAll('#message-center .alert')].map(e => e.textContent.trim()).join(' | '));
        throw new Error(`${String(err).split('\n')[0]} url=${page.url()} messages=${messages}`);
      });
    } catch (err) {
      const messages = await page.evaluate(() => [...document.querySelectorAll('#message-center .alert')].map(e => e.textContent.trim()).join(' | ')).catch(() => '');
      log(`${k}: create flow`, false, `${String(err).split('\n')[0]}${messages ? ` messages=${messages}` : ''}`);
      await disarmUnloadPrompt();
    }

    // Delete the test records through the API.
    try {
      const ids = await findRecords(p.seg, p.field, stamp);
      for (const id of ids) {
        await deleteRecord(p.seg, id);
      }
      log(`${k}: test records cleaned up`, (await findRecords(p.seg, p.field, stamp)).length === 0);
    } catch (err) {
      log(`${k}: cleanup`, false, String(err).split('\n')[0]);
    }
    flush();
  }

  out.push('DONE');
  await flush();
  return out.join('\n');
}
