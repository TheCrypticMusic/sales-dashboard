'use strict';

// Runs the real dashboard.js against a fake page, with the test deciding when each response arrives
const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');

const script = fs.readFileSync(
  path.join(__dirname, '../../src/SalesDashboard.Web/wwwroot/js/dashboard.js'), 'utf8');

const ALL_SALES = { from: '2024-01-01', to: '2025-12-31', totalRevenue: 5000 };
const FIRST_QUARTER = { from: '2025-01-01', to: '2025-03-31', totalRevenue: 100 };

// Lets the promises in dashboard.js finish
const settle = () => new Promise(resolve => setImmediate(resolve));

function fakeElement() {
  const classes = new Set();
  const listeners = {};
  return {
    value: '',
    textContent: '',
    hidden: false,
    classList: {
      add: name => classes.add(name),
      remove: name => classes.delete(name),
      toggle: (name, on) => (on ? classes.add(name) : classes.delete(name)),
      contains: name => classes.has(name),
    },
    addEventListener: (type, listener) => { listeners[type] = listener; },
    fire: type => listeners[type]({ preventDefault() {} }),
    append() {},
    replaceChildren() {},
  };
}

function openDashboard() {
  const elements = {};
  const element = id => (elements[id] ??= fakeElement());
  const body = fakeElement();
  const requests = [];

  const fetch = (url, { signal } = {}) => new Promise((resolve, reject) => {
    signal?.addEventListener('abort', () => reject(signal.reason));
    requests.push({
      url,
      fail: message => reject(new TypeError(message)),
      respond: summary => resolve({
        ok: true,
        json: async () => ({
          saleCount: 1, unitsSold: 1, averageSaleValue: 1,
          monthly: [], byCategory: [], byRegion: [], topProducts: [],
          ...summary,
        }),
      }),
    });
  });

  vm.runInNewContext(script, {
    document: { getElementById: element, createElement: fakeElement, documentElement: {}, body },
    window: { matchMedia: () => ({ addEventListener() {} }) },
    getComputedStyle: () => ({ getPropertyValue: () => '' }),
    Chart: class { destroy() {} },
    AbortController,
    URLSearchParams,
    fetch,
  });

  return {
    requests,
    element,
    isLoading: () => body.classList.contains('loading'),
    apply(from, to) {
      element('from').value = from;
      element('to').value = to;
      element('filters').fire('submit');
    },
    reset: () => element('reset').fire('click'),
  };
}

async function openLoadedDashboard() {
  const page = openDashboard();
  page.requests[0].respond(ALL_SALES);
  await settle();
  return page;
}

function assertShows(page, from, to, revenue) {
  assert.deepEqual(
    [page.element('from').value, page.element('to').value, page.element('kpi-revenue').textContent],
    [from, to, revenue]);
}

test('first load fills in the dates the API picked', async () => {
  const page = await openLoadedDashboard();

  assertShows(page, '2024-01-01', '2025-12-31', '£5,000');
  assert.equal(page.isLoading(), false);
});

test('apply sends the chosen dates', async () => {
  const page = await openLoadedDashboard();

  page.apply('2025-01-01', '2025-03-31');
  assert.equal(page.requests[1].url, '/api/sales/summary?from=2025-01-01&to=2025-03-31');

  page.requests[1].respond(FIRST_QUARTER);
  await settle();

  assertShows(page, '2025-01-01', '2025-03-31', '£100');
});

for (const [order, first, second] of [['in order', 1, 2], ['out of order', 2, 1]]) {
  test(`reset while apply is loading shows everything, responses ${order}`, async () => {
    const page = await openLoadedDashboard();
    const summaries = { 1: FIRST_QUARTER, 2: ALL_SALES };

    page.apply('2025-01-01', '2025-03-31');
    page.reset();

    page.requests[first].respond(summaries[first]);
    await settle();
    page.requests[second].respond(summaries[second]);
    await settle();

    assertShows(page, '2024-01-01', '2025-12-31', '£5,000');
    assert.equal(page.element('status').hidden, true);
  });
}

test('keeps showing as loading until the newest request finishes', async () => {
  const page = await openLoadedDashboard();

  page.apply('2025-01-01', '2025-03-31');
  page.reset();

  page.requests[1].respond(FIRST_QUARTER);
  await settle();
  assert.equal(page.isLoading(), true);

  page.requests[2].respond(ALL_SALES);
  await settle();
  assert.equal(page.isLoading(), false);
});

test('a failed request shows an error', async () => {
  const page = await openLoadedDashboard();

  page.apply('2025-01-01', '2025-03-31');
  page.requests[1].fail('Failed to fetch');
  await settle();

  assert.equal(page.element('status').textContent, "Couldn't load sales data: Failed to fetch");
  assert.equal(page.isLoading(), false);
});
