'use strict';
const $ = (selector) => document.querySelector(selector);
const sheet = $('#sheet'),
  wait = $('#wait');
const session = location.hash.slice(1) || sessionStorage.getItem('farbound');
sessionStorage.setItem('farbound', session || '');
history.replaceState(null, '', '/');
const pages = {
  overview: 'Overview',
  library: 'Mod library',
  profiles: 'Profiles',
  backups: 'Backups',
  diagnostics: 'Diagnostics',
  guide: 'Field guide',
};
const art = [
  ['Nerine', 'Oriven'],
  ['Cairndel', 'Caldris'],
  ['Mysa', 'Oriven'],
];
const emblems = {
  ModuleManager: 'box',
  ModularFlightIntegrator: 'route',
  Harmony2: 'waves',
  KSPTextureLoader: 'image',
  Kopernicus: 'orbit',
  EnvironmentalVisualEnhancements: 'cloud',
  LunaMultiplayer: 'users',
};
let model,
  p,
  page = 'overview',
  slide = 0,
  chosen = 'full',
  clouds = false,
  filter = 'required',
  busy = false,
  timer,
  poll,
  submit;
let focusBefore, connectMode;
const esc = (v) =>
  String(v ?? '').replace(
    /[&<>"']/g,
    (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[c],
  );
const titleCase = (v) =>
  v === 'core' ? 'Core' : v === 'full' ? 'Full' : v === 'stock' ? 'Stock' : 'Unknown';
const size = (v) =>
  v < 1024
    ? v + ' B'
    : v < 1048576
      ? (v / 1024).toFixed(1) + ' KB'
      : v < 1073741824
        ? (v / 1048576).toFixed(1) + ' MB'
        : (v / 1073741824).toFixed(2) + ' GB';
const date = (v) => new Date(v).toLocaleString(undefined, { dateStyle: 'medium', timeStyle: 'short' });
const active = () => Boolean(p && !model.rootError);
const required = () =>
  (model.addons || []).filter(
    (a) =>
      a.id === 'ModuleManager' ||
      (chosen === 'full' &&
        a.id !== 'LunaMultiplayer' &&
        (a.id !== 'EnvironmentalVisualEnhancements' || clouds)),
  );
const needs = () => required().filter((a) => a.state !== 'ready');
const canDownload = () => active() && needs().every((a) => a.canInstall && a.state === 'missing');
const versionLine = () =>
  model.version ? 'KSP ' + esc(model.version) : p ? 'Check KSP version' : 'For KSP 1.12.5';
const key = (action, label, ico = '', style = '', attrs = '') =>
  `<button type="button" class="${style}" data-action="${action}" ${attrs}>${ico ? icon(ico) : ''}${esc(label)}</button>`;
const square = (action, label, ico, attrs = '') =>
  key(action, '', ico, 'square', `aria-label="${esc(label)}" title="${esc(label)}" ${attrs}`);
const badge = (text, style = '') => `<span class="badge ${style}">${esc(text)}</span>`;
const notice = (text, style = '') =>
  text
    ? `<div class="notice ${style}">${icon(style === 'info' ? 'info' : 'warn')}<span>${esc(text)}</span></div>`
    : '';
const pathRow = () =>
  `<div class="path">${icon('folder', 16)}<span>${esc(p?.root)}</span>${key('reveal', 'Open folder', '', 'link')}</div>`;
const intro = (headline, description, action = '') =>
  `<div class="head"><div><h2>${esc(headline)}</h2><p>${esc(description)}</p></div>${action}</div>`;
const empty = (text) => `<div class="empty">${esc(text)}</div>`;
const noProfile = () =>
  `<section class="panel">${intro('Connect your game', 'Choose a KSP 1.12.5 folder to use this tool.', key('connect', 'Add profile', 'plus', 'primary'))}</section>`;
const item = (title, desc, extra = '', ico = 'box') =>
  `<div class="row"><i class="tile">${icon(ico, 20)}</i><div class="grow"><b>${esc(title)}</b><small>${esc(desc)}</small></div>${extra}</div>`;
async function api(action, args = {}) {
  const r = await fetch('/api', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', 'X-Farbound-Session': session || '' },
    body: JSON.stringify({ action, ...args }),
  });
  if (r.status === 403)
    throw Error('Session expired. Close this window and open Farbound Manager again.');
  const data = await r.json();
  if (!r.ok) throw Error(data.error || 'The operation did not finish.');
  return data;
}
function toast(text) {
  clearTimeout(timer);
  $('#toast').textContent = text;
  $('#toast').hidden = false;
  timer = setTimeout(() => ($('#toast').hidden = true), 4000);
}
function fail(err) {
  const message =
    err.message === 'Failed to fetch'
      ? 'Lost the local session. Reopen Farbound Manager and check the selected folder.'
      : err.message;
  if (sheet.open) {
    $('#message').innerHTML = notice(message);
    $('#message').scrollIntoView({ block: 'nearest' });
  } else modal('Check your installation', notice(message), 'Close');
}
async function task(label, fn) {
  if (busy) return;
  busy = true;
  const alarm = setTimeout(() => {
    $('#wait-title').textContent = label;
    $('progress').removeAttribute('value');
    $('#bytes').textContent = '';
    wait.showModal();
    poll = setInterval(async () => {
      try {
        const s = await api('progress');
        if (!wait.open || !s.task) return;
        $('#wait-title').textContent = s.task;
        if (s.total > 0) {
          $('progress').value = s.done / s.total;
          $('#bytes').textContent = size(s.done) + ' of ' + size(s.total);
        } else {
          $('progress').removeAttribute('value');
          $('#bytes').textContent = '';
        }
      } catch {}
    }, 450);
  }, 220);
  try {
    return await fn();
  } finally {
    busy = false;
    clearInterval(poll);
    clearTimeout(alarm);
    wait.close();
  }
}
async function change(action, args = {}, message = '', to = page) {
  const next = await task('Checking game files', () => api(action, { id: p?.id || '', ...args }));
  if (!next) return;
  if (sheet.open) sheet.close();
  model = next;
  p = (model.profiles || []).find((v) => v.id === model.active);
  if (p) {
    chosen = p.edition;
    clouds = p.clouds;
  }
  if (action === 'install' || action === 'dependencies') filter = 'required';
  if (to !== page) {
    page = to;
    window.scrollTo(0, 0);
  }
  render();
  if (message) toast(message);
}
function modal(title, content, ok = 'Close', fn = null, style = 'primary') {
  submit = fn;
  if (!sheet.open) focusBefore = document.activeElement;
  sheet.innerHTML = `<div class="sheet-head"><h2 id="sheet-title">${esc(title)}</h2>${square('close', 'Close', 'close')}</div>
    <div class="sheet-copy">${content}<div id="message" role="alert"></div></div>
    <footer>${fn ? key('close', 'Cancel', '', 'ghost') : ''}${key(fn ? 'submit' : 'close', ok, '', style)}</footer>`;
  if (!sheet.open) sheet.showModal();
  sheet.scrollTop = 0;
  (sheet.querySelector('input') || sheet.querySelector('footer button')).focus({ preventScroll: true });
}
sheet.addEventListener('close', () => {
  if (!sheet.open) {
    submit = null;
    focusBefore?.focus?.({ preventScroll: true });
  }
});
wait.addEventListener('cancel', (e) => e.preventDefault());
function go(to) {
  if (sheet.open) sheet.close();
  page = to;
  window.scrollTo(0, 0);
  render();
}
function render() {
  const tab = (k) =>
    key(
      'nav',
      pages[k],
      k,
      'nav ' + (k === page ? 'selected' : ''),
      `data-to="${k}" aria-label="${pages[k]}" title="${pages[k]}" ${k === page ? 'aria-current="page"' : ''}`,
    );
  $('#rail').innerHTML =
    `<div class="brand"><img src="mark.svg" width="44" alt=""><div>Farbound<small>Mod manager</small></div></div>
    <nav>${['overview', 'library', 'profiles', 'backups', 'diagnostics'].map(tab).join('')}<hr>${tab('guide')}</nav>
    <div class="bottom">${key('settings', 'Settings', 'settings', 'nav')}${key('quit', 'Exit manager', 'power', 'nav', 'aria-label="Exit manager" title="Exit manager"')}<div class="build">Manager v${esc(model.manager)}</div></div>`;
  $('#top').innerHTML =
    `<h1>${pages[page]}</h1><div class="tools">${p ? `<button class="profile-button" data-action="switch">${icon('profiles', 17)}<span>${esc(p.name)}</span>${icon('down', 15)}</button>` : key('connect', 'Add profile', 'plus', 'profile-button')}
    ${square('refresh', 'Refresh installation', 'refresh')}${square('settings', 'Settings', 'settings')}</div>`;
  const warning =
    model.rootError ||
    model.runningError ||
    (model.running ? 'KSP is running. Close it before changing files or starting another session.' : '');
  $('#view').innerHTML =
    notice(warning) + { overview, library, profiles, backups, diagnostics, guide }[page]();
  if (page === 'library') list();
}
function heroAction() {
  if (!p) return key('connect', 'Connect KSP', 'folder', 'primary');
  if (!active()) return key('profiles', 'Choose profile', 'profiles', 'primary');
  if (model.running) return key('refresh', 'Check again', 'refresh', 'primary');
  if (model.ready) return key('launch', 'Launch KSP', 'play', 'primary');
  if (model.saveGuard) return key('connect', 'Create clean copy', 'plus', 'primary');
  if (!canDownload()) return key('library', 'Review mods', 'library', 'primary');
  const pack = model.pack;
  if (pack.verified && pack.variant === chosen && pack.weather === clouds)
    return key('dependencies', 'Get dependencies', 'download', 'primary');
  return key(
    'install',
    pack.installed
      ? pack.verified
        ? 'Apply changes'
        : pack.version && pack.version !== model.release
          ? 'Update Farbound'
          : 'Repair Farbound'
      : 'Install ' + titleCase(chosen),
    'download',
    'primary',
  );
}
function hero() {
  const [world, star] = art[slide];
  return `<section id="hero" class="hero ${world.toLowerCase()}">
    <div class="eyebrow"><span class="pulse"></span>Preview <span class="line"></span> v${esc(model.release)}</div>
    <h2>Farbound</h2>
    <p>${chosen === 'full' ? 'Build colonies, supply orbital shipyards and explore two new star systems.' : 'Build colonies, automate supply routes and launch ships from orbit in the original system.'}</p>
    <div class="actions">${heroAction()}${key('news', 'What’s new', '', 'glass')}</div>
    <div class="atlas"><div class="atlas-label">${icon('orbit', 18)}<strong>${world}</strong><span>${star} system</span></div>
    ${square('prev', 'Previous world', 'left')}${square('next', 'Next world', 'right')}</div>
  </section>`;
}
function edition(id, desc) {
  const checked = chosen === id;
  return `<button data-action="choose" data-id="${id}" class="choice ${checked ? 'picked' : ''}" aria-pressed="${checked}">
    <i class="thumb ${id === 'full' ? 'cairndel' : 'mysa'}"></i><div class="grow"><b>${titleCase(id)} edition</b><small>${esc(desc)}</small></div>
    <span class="radio">${checked ? icon('check', 14) : ''}</span></button>`;
}
function depIcon(a) {
  return `<i class="tile ${esc(a.id)}">${icon(emblems[a.id] || 'box', 19)}</i>`;
}
function depBadge(a) {
  return !active()
    ? badge('Required')
    : a.state === 'ready'
      ? `<span class="ok">${icon('checkcircle', 15)}Detected</span>`
      : badge(a.state === 'conflict' ? 'Check files' : a.canInstall ? 'Missing' : 'Manual', 'warn');
}
function overview() {
  const req = required(),
    missing = needs(),
    found = req.length - missing.length,
    pack = model.pack;
  const blocked = model.saveGuard || '';
  return (
    hero() +
    notice(blocked) +
    `<div class="grid">
    <section class="panel">
      <div class="title"><h2>Edition</h2>${badge(versionLine())}</div>
      ${edition('full', 'Core + 2 stars, 11 planets and moons')}
      ${edition('core', '43 parts and the original planetary system')}
      <button class="switcher" data-action="clouds" role="switch" aria-checked="${clouds}" ${chosen === 'core' ? 'disabled' : ''}>
        ${icon('cloud', 24)}<div class="grow"><b>Cloud layers</b><small>${chosen === 'core' ? 'Available in Full with EVE Redux' : clouds ? 'EVE Redux added to requirements' : 'Optional · Requires EVE Redux'}</small></div><span class="switch"></span>
      </button>
    </section>
    <section class="panel">
      <div class="title"><h2>Dependencies</h2>${key('library', 'Manage all', '', 'link')}</div>
      ${req.map((a) => `<div class="dep">${depIcon(a)}<div class="grow"><b>${esc(a.name)}</b><span class="ver">${esc(a.state === 'ready' ? a.detected || '' : a.version)}</span></div>${depBadge(a)}</div>`).join('')}
      ${req.length === 1 ? `<p class="help">Core keeps the stock solar system. Only ModuleManager is required. You can use a separate Full profile to try the new worlds.</p>` : ''}
      ${active() ? `<div class="footnote">${icon(found === req.length ? 'checkcircle' : 'download', 16)} ${found} of ${req.length} detected${missing.length && canDownload() ? ' · ' + size(missing.reduce((a, b) => a + b.downloadBytes, 0)) + ' to download' : ''}</div>` : ''}
    </section></div>
    ${active() ? `<div class="strip">${item(pack.installed ? 'Farbound ' + titleCase(pack.variant) + ' · ' + (pack.version || 'Unknown version') : 'Farbound is ready to set up', pack.installed ? (pack.verified ? 'Bundled files match. ' : 'File check needed. ') + (model.ready ? 'Run diagnostics to check the game.' : 'Check the selected edition and dependencies.') : 'The manager will ask before changing game files.', key('diagnostics', 'Diagnostics', 'diagnostics'), 'shield')}</div>` : ''}`
  );
}
function library() {
  const pack = model.pack,
    todo = needs();
  const options = [
    ['required', 'Required'],
    ['optional', 'Optional'],
    ['files', 'GameData'],
  ];
  return `<section class="panel">
  ${intro('Farbound ' + titleCase(chosen), active() ? (pack.installed ? 'Installed · ' + titleCase(pack.variant) + ' ' + (pack.version || '') + (pack.weather ? ' · Clouds' : '') : 'No Farbound installation in this folder.') : 'Connect a profile to inspect your installation.', heroAction())}
  ${notice(model.saveGuard)}
  ${active() && pack.installed ? `<div class="buttons">${key('install', 'Reinstall selected', 'refresh')}${key('disable', 'Disable Farbound', 'power', 'danger-link')}${key('backups', 'Rollbacks', 'backups', 'ghost')}</div>` : ''}
  ${active() ? pathRow() : ''}</section>
  <section class="panel">
    <div class="row-tools"><div class="tabs">${options.map(([v, t]) => key('filter', t, '', v === filter ? 'current' : '', `data-id="${v}"`)).join('')}</div>
      <label class="search">${icon('search', 17)}<input id="find" placeholder="Search mods" aria-label="Search mods" type="search"></label></div>
    ${!active() && filter === 'files' ? empty('Choose a profile to see the contents of GameData.') : ''}
    <div id="list"></div>
    ${filter === 'required' && active() && todo.length && canDownload() && !model.saveGuard ? `<div class="buttons">${key('dependencies', 'Install missing dependencies', 'download', 'primary')}</div>` : ''}
    <p class="help">${filter === 'files' ? 'This is a read-only list of game folders and loose plugins. Manage third-party mods in the tool you used to install them.' : 'Detected means the expected plugin file was found. Use Diagnostics to check what loaded in KSP. Release links open the project on GitHub.'}</p>
    </section>`;
}
function list(query = '') {
  const el = $('#list');
  if (!el) return;
  const test = (name) => name.toLowerCase().includes(query.trim().toLowerCase());
  if (filter === 'files') {
    el.innerHTML =
      (model.report.mods || [])
        .filter((m) => test(m.name))
        .map((m) =>
          item(
            m.name,
            [m.path, m.version, m.dlls + ' DLL' + (m.dlls === 1 ? '' : 's')].filter(Boolean).join(' · '),
            badge(m.stock ? 'Stock' : 'Local'),
            'folder',
          ),
        )
        .join('') || (active() ? empty('No matching files.') : '');
  } else {
    const req = required();
    el.innerHTML =
      (model.addons || [])
        .filter((a) => req.includes(a) === (filter === 'required') && test(a.name))
        .map(
          (a) => `<div class="row addon">
      ${depIcon(a)}<div class="grow"><b>${esc(a.name)}</b> <span class="ver">${esc(a.detected || a.version)}</span>
      <small>${esc(active() ? a.note : filter === 'optional' ? 'Optional for this edition' : a.note)}</small></div>
      ${filter === 'optional' && a.state === 'missing' ? badge('Optional') : depBadge(a)}
      <a class="square" target="_blank" rel="noopener noreferrer" href="${esc(a.url)}" aria-label="${esc(a.name)} release" title="Open upstream release">${icon('external', 16)}</a></div>`,
        )
        .join('') || empty('No matching mods.');
  }
}
function profiles() {
  return `<section class="panel">
    ${intro('Game installations', 'Each profile has its own game folder, mods, saves and flight checklist.', key('connect', 'Add profile', 'plus', 'primary'))}
    ${
      (model.profiles || [])
        .map(
          (a) => `<div class="row profile-row">${icon('profiles', 24)}
    <div class="grow"><b>${esc(a.name)}</b> ${badge(titleCase(a.edition))}<small>${esc(a.root)}</small></div>
    ${a.id === model.active ? badge('Active', 'good') : key('select', 'Select', '', '', `data-id="${esc(a.id)}"`)}
    ${square('rename', 'Rename profile', 'edit', `data-id="${esc(a.id)}"`)}${square('forget', 'Forget profile', 'close', `data-id="${esc(a.id)}"`)}</div>`,
        )
        .join('') || empty('No installations connected yet.')
    }
    </section>
    <section class="panel">${intro('Keep your saves separate', 'Start with a clean copy to try new worlds. Use a fresh sandbox for each edition and keep your main installation untouched.')}
    ${active() ? key('connect', 'Make a clean copy', 'folder') : ''}</section>`;
}
function backups() {
  if (!active()) return noProfile();
  const b = model.pack,
    disabled = !b.installed && b.backup;
  return `<section class="panel">
    ${intro('Save snapshots', 'Back up the entire saves folder. Restoring also preserves the current files.', key('backup', 'Back up saves', 'backups', 'primary', model.report.saves && !model.report.savesIncomplete ? '' : 'disabled'))}
    ${notice(model.snapshotError)}${disabled ? notice('Farbound is disabled. Restore or reinstall it before restoring saves.', 'info') : ''}
    ${(model.snapshots || []).map((s) => item(date(s.created), titleCase(s.variant) + ' · ' + s.saves + ' save files · ' + size(s.size), key('restoreSaves', 'Restore', '', '', `data-id="${esc(s.id)}" ${disabled ? 'disabled' : ''}`), 'backups')).join('') || empty('No snapshots yet. Play a new sandbox, save your game, then refresh.')}
    <p class="help">Snapshots stay inside FarboundManager\\Snapshots on the same drive. Keep a separate copy of important saves elsewhere.</p>
    </section><section class="panel">
    ${intro('Farbound rollback', 'Revert the mod folder. Third-party plugins and saves stay in place.')}
    ${b.backup ? item(titleCase(b.backupVariant) + ' ' + (b.backupVersion || '') + (b.backupWeather ? ' with clouds' : ''), b.backupVerified ? 'Latest backup verified · ' + b.backupCount + ' stored' : 'Backup could not be verified', key('restore', 'Roll back', 'backups', '', b.backupVerified ? '' : 'disabled'), 'box') : empty('The previous version appears here after a change or removal.')}
    ${pathRow()}</section>`;
}
function diagnostics() {
  if (!active()) return noProfile();
  const r = model.report,
    e = r.evidence,
    pack = model.pack;
  const result = model.stale
    ? 'Previous run'
    : {
        none: 'No run yet',
        passed: e.reload ? 'Flight and reload passed' : 'Flight passed · reload pending',
        failed: 'Check log',
        incomplete: 'Incomplete',
      }[e.state] || 'No run yet';
  const steps = [
    ['Content catalog', e.catalog],
    ['Space Center', e.center],
    ['Editor', e.editor],
    ['Flight', e.flight],
    ['Reload', e.reload],
  ];
  const warnings = [...(r.warnings || []), ...(e.issues || [])];
  return `<section class="panel">
    ${intro('Installation check', versionLine() + ' · ' + titleCase(chosen) + ' edition', key('refresh', 'Scan again', 'refresh'))}
    ${item('Farbound files', pack.installed ? (pack.verified ? 'All bundled files match.' : 'Select the matching edition and repair the mod.') : 'Install Farbound from Overview.', badge(pack.verified ? 'Verified' : 'Check', pack.verified ? 'good' : 'warn'), 'shield')}
    ${item('Required plugins', required().length - needs().length + ' of ' + required().length + ' detected', key('library', 'Review', '', 'link'), 'library')}
    ${item('Save files', r.saves + ' scanned · ' + r.farboundSaves + ' containing Farbound data', key('backups', 'Backups', '', 'link'), 'file')}
    ${notice(model.saveGuard)}
    ${(pack.changed || [])
      .slice(0, 8)
      .map((v) => notice(v))
      .join('')}
    ${warnings
      .slice(0, 10)
      .map((v) => notice(v))
      .join('')}
  </section>
  <section class="panel">${intro('Flight verification', 'Launch with diagnostics enabled. Use a new sandbox. Launch a powered craft with a Farbound part from the VAB, quicksave and reload. Exit KSP and scan again.', key('smoke', 'Run diagnostics', 'play', 'primary', model.ready && !model.running ? '' : 'disabled'))}
  ${!model.ready ? notice('Install the selected edition and its requirements to enable this check.', 'info') : ''}
  <div class="status-line">${badge(result, model.stale ? '' : e.state === 'passed' && e.reload ? 'good' : e.state === 'passed' ? 'warn' : e.state === 'failed' ? 'warn' : '')}<span>${esc(e.summary)}</span></div>
  ${model.stale ? notice('The last log is from a previous setup. Run a new test before relying on these results.') : ''}
  <div class="steps">${steps.map(([label, yes]) => `<span class="${yes ? 'ok' : ''}">${icon(yes ? 'checkcircle' : 'orbit', 16)}${label}</span>`).join('')}</div>
  <p class="help">${e.parts} parts · ${e.resources} resources · ${e.experiments} experiments · ${e.bodies} bodies checked · ${e.flights} flight observations</p>
  <div class="buttons">${key('export', 'Export summary', 'download')}${key('reveal', 'Open game folder', 'folder', 'ghost')}</div>
  <p class="help">The summary omits paths, save names, mod filenames and raw log lines.</p>
  </section>`;
}
function exportSummary() {
  const e = model.report.evidence;
  const data = [
    'Farbound Manager ' + model.manager,
    'Bundled release ' + model.release,
    'Edition ' + titleCase(chosen),
    'Cloud layers ' + (clouds ? 'on' : 'off'),
    'Package verified ' + model.pack.verified,
    'Detected KSP ' + (model.version || 'unknown'),
    'Required plugins',
    ...required().map((a) => a.name + ' ' + a.state + ' ' + (a.detected || '')),
    'Save scan incomplete ' + model.report.savesIncomplete,
    'Installation warning count ' + (model.report.warnings || []).length,
    'Stale result ' + model.stale,
    'Diagnostic observations',
    ...[
      'state',
      'version',
      'game',
      'catalog',
      'parts',
      'bodies',
      'experiments',
      'resources',
      'center',
      'editor',
      'flight',
      'flights',
      'reload',
      'crossings',
      'otherErrors',
    ].map((k) => k + ' ' + e[k]),
    ...(e.issues || []),
  ];
  const anchor = document.createElement('a');
  anchor.download = 'Farbound-check.txt';
  anchor.href = URL.createObjectURL(new Blob([data.join('\r\n')], { type: 'text/plain' }));
  anchor.click();
  setTimeout(() => URL.revokeObjectURL(anchor.href), 5000);
}
const missions = [
  [
    'Check the installation',
    'Open a new sandbox. Press Ctrl + Shift + B, then choose Home → Check installation. Confirm all 43 main parts. Full also adds a relay and 13 celestial bodies.',
  ],
  [
    'Establish a site',
    'Land a crewed Hearth on the Mun. Choose Colonies → Establish site and reserve enough kits for a shipyard.',
  ],
  [
    'Prove a mining run',
    'Start empty. Travel at least 2.5 km, mine 100 Ore, return to the colony and unload. Enable the circuit and check its fuel and storage.',
  ],
  [
    'Supply an orbital yard',
    'Use a Courier to prove a freight route from the surface. Check that the yard receives the supplies before scheduling another run.',
  ],
  [
    'Build a probe in orbit',
    'File a small uncrewed design in the VAB. Fabricate it at the orbital yard. Check clearance and release it.',
  ],
  [
    'Bring home science',
    'Fly your new probe to a survey site. Save and reload, return the results and confirm the reward was recorded once.',
  ],
  [
    'Plan a crossing',
    'Try Drives → Binary navigation → Flyby. Follow the Tirin encounter and compare its closest approach with a slower transfer.',
  ],
];
function guide() {
  const progress = p?.milestones || 0;
  const complete = missions.filter((_, i) => progress & (1 << i)).length;
  return `<section class="panel">
    ${intro('From the Mun to orbit', 'A suggested flight plan. Check off each step yourself as you play. ' + (p ? 'Progress is saved for ' + p.name + '.' : 'Connect a profile to save progress.'), badge(complete + ' / ' + missions.length, 'good'))}
    <progress value="${complete}" max="${missions.length}"></progress>
    ${missions.map(([name, hint], i) => `<button data-action="milestone" data-id="${i}" class="mission" aria-pressed="${Boolean(progress & (1 << i))}" ${p ? '' : 'disabled'}><i>${progress & (1 << i) ? icon('check', 16) : '0' + (i + 1)}</i><div class="grow"><b>${name}</b><small>${hint}</small></div></button>`).join('')}
    </section>`;
}
function news() {
  modal(
    'Farbound ' + model.release,
    `<div class="landscape cairndel"></div>
  ${item('Settlement planning', 'Move modules, manage power and place a launch control in the colony planner.', '', 'profiles')}
  ${item('Industrial routes', 'Record a mining run and repeat it when fuel and storage allow.', '', 'route')}
  ${item('Binary navigation', 'Practice a transfer between Mysa and Tirin with the Cadence drive.', '', 'orbit')}
  <p class="help">This is a preview for a fresh KSP 1.12.5 sandbox. Live compatibility still needs testing.</p>`,
    'Open field guide',
    () => go('guide'),
  );
}
function settings() {
  modal(
    'Manager settings',
    `<div class="row"><div class="grow"><b>Active profile</b><small>${esc(p?.name || 'No game connected')}</small></div>${key('profiles', 'Manage profiles', 'profiles')}</div>
    ${active() ? pathRow() : ''}
    ${item('Farbound Manager ' + model.manager, 'Includes Farbound ' + model.release + ' Core and Full for Windows x64.', '', 'box')}
    ${item('Private local session', 'Profiles and checklist progress stay under %APPDATA%\\Farbound Manager. Downloads require confirmation.', '', 'shield')}
    <div class="buttons">${key('quit', 'Exit manager', 'power', 'danger-link')}</div>
    <p class="help">Exit here to close the local session immediately. Closing the window alone lets it expire after about three minutes.</p>`,
  );
}
async function connect() {
  const paths = (await task('Looking for Steam installations', () => api('discover'))) || [];
  const src = (active() ? p.root : '') || paths[0] || '';
  const pathField = (id, title, v, placeholder) =>
    `<label for="${id}">${title}</label><div class="input-row"><input id="${id}" spellcheck="false" value="${esc(v)}" placeholder="${esc(placeholder)}" ${id === 'root' ? 'list="discovered"' : ''}>${key('browse', 'Browse', 'folder', '', `data-id="${id}"`)}</div>`;
  modal(
    'Connect KSP 1.12.5',
    `<div class="tabs modes">${key('clone-mode', 'Make a clean copy', 'shield', 'current')}${key('link-mode', 'Use existing folder', 'folder')}</div>
  <p id="mode-copy">Copy the stock game to a new folder. Original saves, settings and third-party GameData folders stay behind.</p>
  ${pathField('root', 'Game folder containing KSP_x64.exe', src, 'D:\\Games\\Kerbal Space Program')}
  <datalist id="discovered">${paths.map((v) => `<option value="${esc(v)}"></option>`).join('')}</datalist>
  <small>${paths.length ? paths.length + ' Steam installation(s) found. Select a path or browse.' : 'No Steam installation detected. Select the game folder manually.'}</small>
  <div id="destination">${pathField('parent', 'Parent folder for the new copy', '', 'D:\\Games')}</div>
  <label id="name-label" for="name">New folder and profile name</label><input id="name" maxlength="48" value="Farbound ${titleCase(chosen)}">
  <label for="edition">Preferred edition</label><select id="edition"><option value="full">Full · Includes two star systems</option><option value="core">Core · Original system</option></select>`,
    'Create copy',
    async () => {
      const value = (k) => $('#' + k).value.trim();
      const args = {
        name: value('name'),
        root: value('root'),
        edition: value('edition'),
        clouds: clouds && value('edition') === 'full',
      };
      if (!args.root || !args.name) throw Error('Enter a game folder and profile name.');
      if (connectMode === 'clone') {
        args.parent = value('parent');
        if (!args.parent) throw Error('Select an existing parent folder for the new copy.');
      }
      await change(connectMode, args, 'Profile connected', 'overview');
    },
  );
  connectMode = 'clone';
  $('#edition').value = chosen;
}
function mode(duplicate) {
  connectMode = duplicate ? 'clone' : 'connect';
  $('[data-action="clone-mode"]').classList.toggle('current', duplicate);
  $('[data-action="link-mode"]').classList.toggle('current', !duplicate);
  $('#destination').hidden = !duplicate;
  $('#name-label').textContent = duplicate ? 'New folder and profile name' : 'Profile name';
  $('#mode-copy').textContent = duplicate
    ? 'Copy the stock game to a new folder. Original saves, settings and third-party GameData folders stay behind.'
    : 'Use a dedicated test folder. If Farbound is already installed, its edition takes priority. Connecting alone changes no game files.';
  $('#sheet [data-action="submit"]').textContent = duplicate ? 'Create copy' : 'Connect folder';
}
function switchProfile() {
  modal(
    'Select profile',
    `<div class="profile-list">${model.profiles.map((a) => `<button data-action="select" data-id="${esc(a.id)}">${icon('profiles')}<div class="grow"><b>${esc(a.name)}</b><small>${esc(a.root)}</small></div>${a.id === model.active ? icon('check') : ''}</button>`).join('')}</div>
  <div class="buttons">${key('connect', 'Add profile', 'plus')}${key('profiles', 'Manage profiles', '', 'link')}</div>`,
  );
}
async function configure(edition, weather) {
  if (p)
    await change(
      'configure',
      { edition, clouds: weather },
      'Selection saved. Game files are unchanged.',
    );
  else {
    chosen = edition;
    clouds = weather;
    render();
  }
}
async function apply(action) {
  const adding = action === 'install' || action === 'dependencies',
    useAddons = adding && needs().length > 0;
  const wording = {
    install: [
      'Install Farbound ' + titleCase(chosen),
      model.pack.installed
        ? 'Farbound ' +
          model.release +
          ' will replace the Farbound folder. Existing Farbound files move to a local backup.'
        : 'Add Farbound ' + model.release + ' to GameData in this profile.',
      'Install',
      'Farbound installed',
    ],
    dependencies: [
      'Install dependencies',
      'Add missing plugins to GameData. Existing third-party files stay in place.',
      'Install plugins',
      'Dependencies installed',
    ],
    restore: [
      'Roll back Farbound',
      'Replace the current Farbound folder with the last verified backup. Check required plugins again before launching.',
      'Roll back',
      'Farbound restored',
    ],
    disable: [
      'Disable Farbound',
      'Move Farbound out of GameData and keep a rollback copy. Do not load saves that rely on its parts or worlds while disabled.',
      'Disable',
      'Farbound disabled',
    ],
  };
  if (adding && model.saveGuard) throw Error(model.saveGuard);
  if (useAddons && !canDownload())
    throw Error('Resolve the plugin warnings in Mod library and refresh before continuing.');
  const [title, detail, confirm, success] = wording[action];
  const consent = useAddons
    ? `<h3>Downloads from GitHub · ${size(needs().reduce((sum, a) => sum + a.downloadBytes, 0))}</h3>
    ${needs()
      .map(
        (a) =>
          `<div class="dep">${depIcon(a)}<div class="grow"><b>${esc(a.name)}</b> <span class="ver">${esc(a.version)}</span></div><a href="${esc(a.url)}" target="_blank" rel="noopener noreferrer">Release ${icon('external', 13)}</a></div>`,
      )
      .join('')}
    <p>Confirm to download these third-party plugins over HTTPS. Each archive is checked against its pinned SHA-256 before installation.</p>`
    : '';
  const note =
    action !== 'dependencies' && model.report.saves ? 'A save snapshot will be created first.' : '';
  modal(
    title,
    `<p>${detail} ${note}</p>${pathRow()}${action === 'install' && clouds ? notice('Activate optional cloud layers in Full.', 'info') : ''}${consent}${confirmVersion()}`,
    useAddons ? 'Download & install' : confirm,
    () =>
      change(
        action,
        { ...choice(), download: useAddons, plugins: useAddons ? needs().map((a) => a.id) : [] },
        success,
      ),
    action === 'disable' ? 'danger' : 'primary',
  );
}
const choice = () => ({ edition: chosen, clouds, acknowledge: true });
const confirmVersion = () =>
  model.version
    ? ''
    : notice(
        'The game version could not be identified. Proceed only if you have confirmed this is KSP 1.12.5.',
      );
async function launch(smoke) {
  const run = async () => {
    await task('Starting KSP', () => api('launch', { id: p.id, ...choice(), smoke }));
    sheet.close();
    toast(smoke ? 'Diagnostic flight started. Rescan after leaving KSP.' : 'KSP is starting');
    setTimeout(() => {
      if (!sheet.open && !busy) change('state').catch(fail);
    }, 1600);
  };
  if (smoke || !model.version)
    modal(
      smoke ? 'Run flight verification' : 'Launch KSP',
      `<p>${smoke ? 'Start KSP with the Farbound diagnostic flag. Use a fresh sandbox. Visit the Space Center and VAB, launch, save, then reload. Return here and scan after closing KSP.' : 'Start the selected game installation.'}</p>${pathRow()}${confirmVersion()}`,
      'Launch KSP',
      run,
    );
  else await run();
}
async function handle(b) {
  const { action, id, to } = b.dataset;
  const target = (model?.profiles || []).find((a) => a.id === id);
  switch (action) {
    case 'nav':
      return go(to);
    case 'profiles':
    case 'backups':
    case 'diagnostics':
      return go(action);
    case 'library':
      filter = 'required';
      return go('library');
    case 'filter':
      filter = id;
      render();
      return;
    case 'close':
      return sheet.close();
    case 'submit':
      return submit?.();
    case 'settings':
      return settings();
    case 'switch':
      return switchProfile();
    case 'select':
      return change('select', { id }, 'Profile selected', 'overview');
    case 'refresh':
      return change('state', {}, 'Installation rescanned');
    case 'connect':
      return connect();
    case 'clone-mode':
    case 'link-mode':
      return mode(action === 'clone-mode');
    case 'browse': {
      const path = await task('Choose a folder in Windows', () =>
        api('pick', { parent: id === 'parent' ? 'parent' : '' }),
      );
      if (path) $('#' + id).value = path;
      return;
    }
    case 'reveal':
      return task('Opening folder', () => api('reveal', { id: p.id }));
    case 'rename':
      return modal(
        'Rename profile',
        `<label for="rename">Profile name</label><input id="rename" maxlength="48" value="${esc(target.name)}"><small>The game folder name stays the same.</small>`,
        'Save name',
        () => change('rename', { id, name: $('#rename').value.trim() }, 'Profile renamed'),
      );
    case 'forget':
      return modal(
        'Forget ' + target.name + '?',
        `<p>This removes the profile and its checklist from Farbound Manager. Game files, saves and backups stay on disk.</p>`,
        'Forget profile',
        () => change('forget', { id }, 'Profile forgotten'),
        'danger',
      );
    case 'news':
      return news();
    case 'prev':
    case 'next':
      slide = (slide + (action === 'prev' ? -1 : 1) + art.length) % art.length;
      $('#hero').outerHTML = hero();
      $('#hero [data-action="' + action + '"]').focus({ preventScroll: true });
      return;
    case 'choose':
      if (id !== chosen) return configure(id, false);
      return;
    case 'clouds':
      return configure(chosen, !clouds);
    case 'install':
    case 'disable':
    case 'restore':
    case 'dependencies':
      return apply(action);
    case 'backup':
      return change('backup', {}, 'Save snapshot created');
    case 'restoreSaves': {
      const snap = model.snapshots.find((v) => v.id === id);
      return modal(
        'Restore saves?',
        `<p>Replace all saves in ${esc(p.name)} with the ${esc(date(snap.created))} snapshot. The manager will verify the snapshot and preserve the current folder for undo.</p>${pathRow()}`,
        'Restore saves',
        () => change('restoreSaves', { snapshot: id, acknowledge: true }, 'Saves restored'),
      );
    }
    case 'launch':
    case 'smoke':
      return launch(action === 'smoke');
    case 'export':
      return exportSummary();
    case 'milestone':
      return change('guide', { milestones: p.milestones ^ (1 << Number(id)) });
    case 'quit':
      await task('Closing manager', () => api('quit'));
      clearInterval(heartbeat);
      sheet.close();
      document.body.innerHTML = '<div class="intro">Manager closed. You can close this window.</div>';
      window.close();
      return;
  }
}
document.addEventListener('click', (e) => {
  const btn = e.target.closest('button[data-action]');
  if (btn && !busy) handle(btn).catch(fail);
});
document.addEventListener('input', (e) => {
  if (e.target.id === 'find') list(e.target.value);
});
document.addEventListener('keydown', (e) => {
  if (e.key === 'Enter' && sheet.open && !busy && e.target.tagName === 'INPUT')
    $('#sheet footer button:last-child')?.click();
});
const heartbeat = setInterval(() => api('progress').catch(() => {}), 22000);
change('state').catch(fail);
