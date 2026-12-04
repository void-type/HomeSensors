// Regression suite: how the client shows error responses. Responses are stubbed with route interception, so nothing is saved
// and no server error is needed.
//  - a domain failure: 400 application/json { items: [{ message, uiHandle }] }
//  - a validation problem: 400 application/problem+json with `errors` (a request that can't be bound)
//  - an unhandled exception: 500 application/problem+json with a title and traceId
//  - a 500 with no usable body (a proxy, or a controller without [ApiController])
// Run with tests/e2e/run.ps1 (see README.md). Executed by `playwright-cli run-code`, so `page` is a Playwright Page.
async (page) => {
  page.on('dialog', d => d.accept());
  page.setDefaultTimeout(8000);

  const base = new URL(page.url()).origin;
  const out = [];
  const flush = () => page.evaluate(o => localStorage.setItem('e2eResults', o), out.join('\n')).catch(() => {});
  const log = (name, ok, detail = '') => {
    out.push(`${ok ? 'PASS' : 'FAIL'} ${name}${detail ? ` -- ${detail}` : ''}`);
    flush();
  };

  const problem = (status, body) => ({ status, contentType: 'application/problem+json', body: JSON.stringify(body) });
  const messages = () => page.evaluate(() => [...document.querySelectorAll('#message-center .alert-danger')].map(e => e.textContent.trim()));
  const disarmUnloadPrompt = () =>
    page.evaluate(() => window.addEventListener('beforeunload', ev => ev.stopImmediatePropagation(), true)).catch(() => {});

  // Load the page with the list request answered by `response`, and return the error messages shown.
  const loadWith = async (response) => {
    await page.route('**/api/categories/all', route => route.fulfill(response));
    try {
      await page.goto(`${base}/categories`);
      await page.waitForSelector('#message-center .alert', { timeout: 5000 }).catch(() => {});
      return await messages();
    } finally {
      await page.unroute('**/api/categories/all');
    }
  };

  // Open the new category form and save it with the save request answered by `response`.
  const saveWith = async (response) => {
    await page.goto(`${base}/categories`);
    await page.waitForSelector('button:has-text("New")');
    await page.waitForLoadState('networkidle');
    await page.click('button:has-text("New")');
    await page.fill('#name-0', 'zz-e2e-stub');
    await page.route('**/api/categories', route => route.request().method() === 'POST' ? route.fulfill(response) : route.fallback());
    try {
      await page.click('button:has-text("Save All")');
      await page.waitForSelector('#message-center .alert', { timeout: 5000 }).catch(() => {});
      await page.waitForTimeout(300);
      return {
        messages: await messages(),
        invalid: await page.evaluate(() => [...document.querySelectorAll('.is-invalid')].map(e => e.id)),
      };
    } finally {
      await page.unroute('**/api/categories');
      await disarmUnloadPrompt();
    }
  };

  try {
    // Unhandled exception
    let shown = await loadWith(problem(500, {
      type: 'https://tools.ietf.org/html/rfc9110#section-15.6.1',
      title: 'An error occurred while processing your request.',
      status: 500,
      traceId: '00-e2e-trace-id-00',
    }));
    log('500 problem details: shows the title', shown.some(m => m.includes('An error occurred while processing your request.')), shown.join(' | '));
    log('500 problem details: shows the trace id', shown.some(m => m.includes('00-e2e-trace-id-00')), shown.join(' | '));

    // Server error without a JSON body
    shown = await loadWith({ status: 500, contentType: 'text/plain', body: '' });
    log('500 without a body: shows a generic message', shown.length === 1 && shown[0].length > 0 && !/json/i.test(shown[0]), shown.join(' | '));

    // Legacy shape still shows its message instead of nothing
    shown = await loadWith({ status: 500, contentType: 'application/json', body: JSON.stringify({ message: 'e2e legacy message' }) });
    log('500 with a message only: shows a message', shown.length === 1 && shown[0].length > 0, shown.join(' | '));

    // Domain failure
    let result = await saveWith({
      status: 400,
      contentType: 'application/json',
      body: JSON.stringify({ items: [{ message: 'Category requires a name.', uiHandle: 'name', code: null }], count: 1 }),
    });
    log('400 domain failure: shows the message', result.messages.some(m => m.includes('Category requires a name.')), result.messages.join(' | '));
    log('400 domain failure: marks the field', result.invalid.includes('name-0'), result.invalid.join(','));

    // The same failure repeated for several rows shows once with a count, and every field is still marked.
    result = await saveWith({
      status: 400,
      contentType: 'application/json',
      body: JSON.stringify({ items: [1, 2, 3].map(i => ({ message: 'Name is required.', uiHandle: `name-${i}`, code: null })), count: 3 }),
    });
    log('400 repeated failure: shows one message with a count', result.messages.length === 1 && result.messages[0].includes('×3'), result.messages.join(' | '));

    // Validation problem for a request that couldn't be bound
    result = await saveWith(problem(400, {
      type: 'https://tools.ietf.org/html/rfc9110#section-15.5.1',
      title: 'One or more validation errors occurred.',
      status: 400,
      errors: { Name: ['The Name field is required.'], '$.order': ['The JSON value could not be converted to System.Int32.'] },
      traceId: '00-e2e-trace-id-00',
    }));
    log('400 validation problem: shows the messages', result.messages.some(m => m.includes('The Name field is required.')) && result.messages.some(m => m.includes('could not be converted')), result.messages.join(' | '));
    log('400 validation problem: marks the matching fields', result.invalid.includes('name-0') && result.invalid.includes('order-0'), result.invalid.join(','));

    // 400 problem without field errors
    result = await saveWith(problem(400, { title: 'Bad Request', status: 400 }));
    log('400 problem without errors: shows the title', result.messages.some(m => m.includes('Bad Request')), result.messages.join(' | '));
    // The upload action answers a request that isn't multipart with its own failure, not an empty 404 from ApiController.
    // The route ignores antiforgery for external uploaders, so the request needs no token.
    const upload = await page.evaluate(async () => {
      const response = await fetch('/api/camera-snapshots/1/upload', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: '{}' });
      const body = await response.json().catch(() => null);
      return { status: response.status, messages: (body?.items ?? []).map(x => x.message) };
    });
    log('upload without multipart: reaches the action', upload.status === 400 && upload.messages.includes('File is required.'), `${upload.status} ${upload.messages.join(' | ')}`);

    // A request that matches no route has no controller to write its error, so VoidCore writes the ProblemDetails.
    const unknown = await page.evaluate(async () => {
      const response = await fetch('/api/e2e-no-such-route');
      const body = await response.json().catch(() => null);
      return { status: response.status, type: response.headers.get('content-type') || '', title: body?.title, traceId: body?.traceId };
    });
    log('unknown api route: 404 problem details', unknown.status === 404 && unknown.type.includes('application/problem+json') && !!unknown.title && !!unknown.traceId, `${unknown.status} ${unknown.type} ${unknown.title}`);
  } catch (err) {
    log('script completed', false, String(err).split('\n')[0]);
    await disarmUnloadPrompt();
  }

  out.push('DONE');
  await flush();
  return out.join('\n');
}
