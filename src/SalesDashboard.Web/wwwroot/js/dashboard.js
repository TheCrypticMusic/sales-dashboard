(() => {
  'use strict';

  const form = document.getElementById('filters');
  const fromInput = document.getElementById('from');
  const toInput = document.getElementById('to');
  const resetButton = document.getElementById('reset');
  const status = document.getElementById('status');

  const money = new Intl.NumberFormat('en-GB', { style: 'currency', currency: 'GBP', maximumFractionDigits: 0 });
  const moneyExact = new Intl.NumberFormat('en-GB', { style: 'currency', currency: 'GBP' });
  const moneyShort = new Intl.NumberFormat('en-GB', { style: 'currency', currency: 'GBP', notation: 'compact' });
  const number = new Intl.NumberFormat('en-GB');
  const monthName = new Intl.DateTimeFormat('en-GB', { month: 'short', year: 'numeric' });

  const charts = {};
  let lastSummary = null;
  let currentRequest = null;

  function cssVar(name) {
    return getComputedStyle(document.documentElement).getPropertyValue(name).trim();
  }

  function setStatus(message, isError = false) {
    status.textContent = message;
    status.classList.toggle('error', isError);
    status.hidden = !message;
  }

  async function loadSummary() {
    const params = new URLSearchParams();
    if (fromInput.value) params.set('from', fromInput.value);
    if (toInput.value) params.set('to', toInput.value);

    // Only the newest request counts, so drop any that's still loading
    currentRequest?.abort();
    const request = new AbortController();
    currentRequest = request;

    document.body.classList.add('loading');
    setStatus('');

    try {
      const response = await fetch(`/api/sales/summary?${params}`, { signal: request.signal });
      if (!response.ok) {
        const problem = await response.json().catch(() => null);
        const firstError = problem?.errors ? Object.values(problem.errors)[0][0] : null;
        throw new Error(firstError ?? `Request failed (${response.status})`);
      }

      const summary = await response.json();
      lastSummary = summary;

      // First load: show the range the API picked
      if (!fromInput.value && summary.from) fromInput.value = summary.from;
      if (!toInput.value && summary.to) toInput.value = summary.to;

      render(summary);

      if (summary.saleCount === 0) {
        setStatus('No sales in this date range.');
      }
    } catch (err) {
      if (request.signal.aborted) return;
      setStatus(`Couldn't load sales data: ${err.message}`, true);
    } finally {
      if (request === currentRequest) document.body.classList.remove('loading');
    }
  }

  function render(summary) {
    document.getElementById('kpi-revenue').textContent = money.format(summary.totalRevenue);
    document.getElementById('kpi-sales').textContent = number.format(summary.saleCount);
    document.getElementById('kpi-units').textContent = number.format(summary.unitsSold);
    document.getElementById('kpi-average').textContent = moneyExact.format(summary.averageSaleValue);

    const monthLabels = summary.monthly.map(m => monthName.format(new Date(m.year, m.month - 1, 1)));

    drawChart('monthly-chart', lineConfig(monthLabels, summary.monthly.map(m => m.revenue)));
    drawChart('category-chart', barConfig(summary.byCategory.map(c => c.name), summary.byCategory.map(c => c.revenue)));
    drawChart('region-chart', barConfig(summary.byRegion.map(r => r.name), summary.byRegion.map(r => r.revenue)));

    renderTopProducts(summary.topProducts);
  }

  function renderTopProducts(products) {
    const body = document.getElementById('top-products');
    body.replaceChildren();

    for (const p of products) {
      const row = document.createElement('tr');
      for (const [text, isNumber, extraClass] of [
        [p.name, false],
        [p.category, false, 'col-category'],
        [number.format(p.unitsSold), true],
        [money.format(p.revenue), true],
      ]) {
        const cell = document.createElement('td');
        cell.textContent = text;
        if (isNumber) cell.className = 'num';
        if (extraClass) cell.classList.add(extraClass);
        row.append(cell);
      }
      body.append(row);
    }
  }

  function drawChart(id, config) {
    charts[id]?.destroy();
    charts[id] = new Chart(document.getElementById(id), config);
  }

  function baseOptions() {
    return {
      responsive: true,
      maintainAspectRatio: false,
      animation: false,
      plugins: {
        legend: { display: false },
        tooltip: {
          callbacks: { label: ctx => money.format(ctx.raw) },
        },
      },
    };
  }

  function axisStyle() {
    return {
      grid: { color: cssVar('--grid') },
      border: { color: cssVar('--axis') },
      ticks: { color: cssVar('--text-muted') },
    };
  }

  function lineConfig(labels, values) {
    const options = baseOptions();
    options.interaction = { mode: 'index', intersect: false };
    options.scales = {
      x: {
        ...axisStyle(),
        grid: { display: false },
        ticks: { color: cssVar('--text-muted'), maxRotation: 0, autoSkipPadding: 12 },
      },
      y: {
        ...axisStyle(),
        beginAtZero: true,
        ticks: { color: cssVar('--text-muted'), callback: value => moneyShort.format(value) },
      },
    };

    return {
      type: 'line',
      data: {
        labels,
        datasets: [{
          label: 'Revenue',
          data: values,
          borderColor: cssVar('--accent'),
          backgroundColor: cssVar('--accent'),
          borderWidth: 2,
          pointRadius: 0,
          pointHoverRadius: 5,
          cubicInterpolationMode: 'monotone',
        }],
      },
      options,
    };
  }

  function barConfig(labels, values) {
    const options = baseOptions();
    options.indexAxis = 'y';
    options.scales = {
      x: {
        ...axisStyle(),
        beginAtZero: true,
        ticks: { color: cssVar('--text-muted'), callback: value => moneyShort.format(value) },
      },
      y: { ...axisStyle(), grid: { display: false } },
    };

    return {
      type: 'bar',
      data: {
        labels,
        datasets: [{
          label: 'Revenue',
          data: values,
          backgroundColor: cssVar('--accent'),
          borderRadius: 4,
          maxBarThickness: 28,
        }],
      },
      options,
    };
  }

  form.addEventListener('submit', event => {
    event.preventDefault();
    loadSummary();
  });

  resetButton.addEventListener('click', () => {
    fromInput.value = '';
    toInput.value = '';
    loadSummary();
  });

  // Redraw with the new colours if the OS theme changes
  window.matchMedia('(prefers-color-scheme: dark)').addEventListener('change', () => {
    if (lastSummary) render(lastSummary);
  });

  loadSummary();
})();
