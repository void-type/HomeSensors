// Regression suite: how the client shows error responses, and the shape of the server's 400s. Client checks stub the
// responses with route interception, so nothing is saved and no server error is needed. Server checks send requests that
// are rejected before they save anything.
//  - a 400 application/problem+json with `errors` (field to messages): a domain failure (the key is the failure's
//    uiHandle) or a request that can't be bound (the key is the camelCase JSON property name, empty for the body)
//  - an unhandled exception: 500 application/problem+json with a title and traceId
//  - a 500 with no usable body (a proxy, or a controller without [ApiController])
//  - a POST without a valid antiforgery token: 400 problem details with a title about the security token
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

    // Domain failure: the server sends it as problem details with the failure's UI handle as the key.
    let result = await saveWith(problem(400, {
      type: 'https://tools.ietf.org/html/rfc9110#section-15.5.1',
      title: 'One or more validation errors occurred.',
      status: 400,
      errors: { name: ['Category requires a name.'] },
      traceId: '00-e2e-trace-id-00',
    }));
    log('400 domain failure: shows the message', result.messages.some(m => m.includes('Category requires a name.')), result.messages.join(' | '));
    log('400 domain failure: marks the field', result.invalid.includes('name-0'), result.invalid.join(','));

    // The same failure repeated for several rows shows once with a count, and every field is still marked.
    result = await saveWith(problem(400, {
      title: 'One or more validation errors occurred.',
      status: 400,
      errors: { 'name-1': ['Name is required.'], 'name-2': ['Name is required.'], 'name-3': ['Name is required.'] },
    }));
    log('400 repeated failure: shows one message with a count', result.messages.length === 1 && result.messages[0].includes('×3'), result.messages.join(' | '));

    // Validation problem for a request that couldn't be bound
    result = await saveWith(problem(400, {
      type: 'https://tools.ietf.org/html/rfc9110#section-15.5.1',
      title: 'One or more validation errors occurred.',
      status: 400,
      errors: { name: ['The Name field is required.'], order: ['The JSON value could not be converted to System.Int32.'] },
      traceId: '00-e2e-trace-id-00',
    }));
    log('400 validation problem: shows the messages', result.messages.some(m => m.includes('The Name field is required.')) && result.messages.some(m => m.includes('could not be converted')), result.messages.join(' | '));
    log('400 validation problem: marks the matching fields', result.invalid.includes('name-0') && result.invalid.includes('order-0'), result.invalid.join(','));

    // 400 problem without field errors: only the title is shown and no field is marked.
    const pageErrors = [];
    const onPageError = err => pageErrors.push(String(err.message || err));
    page.on('pageerror', onPageError);
    result = await saveWith(problem(400, { title: 'Bad Request', status: 400 }));
    page.off('pageerror', onPageError);
    log('400 problem without errors: shows the title', result.messages.some(m => m.includes('Bad Request')), result.messages.join(' | '));
    log('400 problem without errors: marks no field and throws nothing', result.messages.length === 1 && result.invalid.length === 0 && pageErrors.length === 0, `invalid=[${result.invalid.join(',')}] errors=[${pageErrors.join(' | ')}]`);

    // The upload action answers a request that isn't multipart with its own failure, not an empty 404 from ApiController.
    // External uploaders authenticate with an API key and skip antiforgery. This request is from the browser, so it sends the token.
    // The failure is a 400 problem details with the failure's UI handle as the key.
    const upload = await page.evaluate(async () => {
      const info = await (await fetch('/api/app/info')).json();
      const response = await fetch('/api/camera-snapshots/1/upload', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', [info.antiforgeryTokenHeaderName]: info.antiforgeryToken },
        body: '{}',
      });
      const body = await response.json().catch(() => null);
      return { status: response.status, type: response.headers.get('content-type') || '', errors: body?.errors ?? null };
    });
    log('upload without multipart: reaches the action', upload.status === 400 && upload.errors?.file?.includes('File is required.'), `${upload.status} ${JSON.stringify(upload.errors)}`);
    log('domain failure: 400 problem details keyed by the UI handle', upload.type.includes('application/problem+json') && Object.keys(upload.errors ?? {}).join() === 'file', `${upload.type} ${JSON.stringify(upload.errors)}`);

    // A POST needs the antiforgery token. Nothing is saved: the request is rejected before the action.
    const noToken = await page.evaluate(async () => {
      const response = await fetch('/api/categories', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: '{}' });
      const body = await response.json().catch(() => null);
      return { status: response.status, type: response.headers.get('content-type') || '', title: body?.title ?? '', errors: body?.errors ?? null };
    });
    log('POST without antiforgery token: 400 problem details about the security token', noToken.status === 400 && noToken.type.includes('application/problem+json') && /security token/i.test(noToken.title) && !noToken.errors, `${noToken.status} ${noToken.type} ${noToken.title}`);

    // A binding error is keyed by the camelCase JSON property name without the `$.` prefix, or by the empty key for the body.
    const binding = await page.evaluate(async () => {
      const info = await (await fetch('/api/app/info')).json();
      const post = async (body) => {
        const response = await fetch('/api/categories', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json', [info.antiforgeryTokenHeaderName]: info.antiforgeryToken },
          body,
        });
        const problemBody = await response.json().catch(() => null);
        return { status: response.status, type: response.headers.get('content-type') || '', keys: Object.keys(problemBody?.errors ?? {}) };
      };
      return { malformed: await post('{'), wrongType: await post('{"id":"abc","name":"zz-e2e-binding"}') };
    });
    log('binding error: invalid JSON has the empty key', binding.malformed.status === 400 && binding.malformed.type.includes('application/problem+json') && binding.malformed.keys.length === 1 && binding.malformed.keys[0] === '', `${binding.malformed.status} ${JSON.stringify(binding.malformed.keys)}`);
    log('binding error: wrong type is keyed by the camelCase name', binding.wrongType.status === 400 && binding.wrongType.keys.includes('id') && !binding.wrongType.keys.some(k => k.startsWith('$')), `${binding.wrongType.status} ${JSON.stringify(binding.wrongType.keys)}`);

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
