const API = 'https://api.modrinth.com/v2';
const state = { kind: 'mod', offset: 0, query: '', page: 'home', currentProject: null, data: null };
const $ = id => document.getElementById(id);
const esc = value => String(value ?? '').replace(/[&<>"']/g, ch => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[ch]));
const host = (action, data = {}) => {
  if (window.chrome?.webview) window.chrome.webview.postMessage({ action, ...data });
};
const types = {
  mods: ['mod', 'Mody'],
  resourcepacks: ['resourcepack', 'Resource Packi'],
  modpacks: ['modpack', 'Modpacki'],
  shaders: ['shader', 'Shadery']
};
function selectedVersion() {
  return state.data?.gameVersion || state.data?.versions?.[0] || '1.21.11';
}
function selectedLoader() {
  return $('loader')?.value || 'fabric';
}
function sendInstall(project) {
  if (!project) return;
  if (project.project_type === 'modpack') {
    toast('Import modpacków do profili nie jest jeszcze gotowy.', true);
    return;
  }
  host('installProject', {
    id: project.project_id,
    projectType: project.project_type || state.kind,
    title: project.title,
    description: project.description || '',
    downloads: Number(project.downloads || 0),
    version: selectedVersion(),
    loader: selectedLoader()
  });
  toast('Wysłano projekt do instalacji…');
}
function card(p, kind = 'mod') {
  const project = { ...p, project_type: p.project_type || kind };
  const button = project.project_type === 'modpack'
    ? '<button class="install muted-button" disabled title="Import modpacków jest jeszcze niedostępny">Import wkrótce</button>'
    : '<button class="install" data-install="' + esc(p.project_id) + '" data-kind="' + esc(project.project_type) + '">Pobierz</button>';
  return `<article class="mod-card">
    <img class="mod-icon" src="${esc(p.icon_url || '')}" alt="" loading="lazy" onerror="this.style.visibility='hidden'">
    <h3 title="${esc(p.title)}">${esc(p.title)}</h3>
    <p>${esc(p.description || 'Brak opisu projektu.')}</p>
    <div class="stats"><span>⬇ ${Number(p.downloads || 0).toLocaleString('pl-PL')}</span><span>★ ${Number(p.follows || 0).toLocaleString('pl-PL')}</span></div>
    <div class="card-actions"><button class="details-button" data-details="${esc(p.project_id)}" data-kind="${esc(project.project_type)}">Szczegóły</button>${button}</div>
  </article>`;
}
function resourceCard(p) {
  return `<article class="resource-card" data-details="${esc(p.project_id)}" data-kind="resourcepack">
    <img src="${esc(p.icon_url || '')}" alt="" loading="lazy" onerror="this.style.display='none'">
    <b>${esc(p.title)}</b><span>⬇ ${Number(p.downloads || 0).toLocaleString('pl-PL')}</span>
  </article>`;
}
async function searchProjects(kind, append = false, home = false) {
  const grid = home ? (kind === 'resourcepack' ? $('resources') : $('featured')) : $('catalogResults');
  if (!grid) return;
  if (!append) grid.innerHTML = '<div class="placeholder">Pobieranie projektów z Modrinth…</div>';
  const facets = [[`project_type:${kind}`]];
  const loader = $('loader')?.value;
  if (loader && kind === 'mod') facets.push([`categories:${loader}`]);
  const sort = $('sort')?.value || 'downloads';
  const params = new URLSearchParams({
    query: state.query,
    facets: JSON.stringify(facets),
    index: sort,
    limit: '12',
    offset: String(state.offset)
  });
  try {
    const response = await fetch(API + '/search?' + params.toString());
    if (!response.ok) throw new Error('HTTP ' + response.status);
    const data = await response.json();
    const hits = data.hits || [];
    const markup = home && kind === 'resourcepack'
      ? hits.map(resourceCard).join('')
      : hits.map(p => card(p, kind)).join('');
    grid.innerHTML = (append ? grid.innerHTML : '') + (markup || '');
    if (!hits.length && !append) grid.innerHTML = '<div class="empty">Nie znaleziono projektów.</div>';
    if ($('more')) $('more').hidden = home || hits.length < 12;
  } catch (error) {
    grid.innerHTML = '<div class="empty">Nie udało się połączyć z katalogiem Modrinth. Sprawdź internet i spróbuj ponownie.</div>';
    if ($('more')) $('more').hidden = true;
  }
}
async function showProject(id, kind) {
  try {
    const response = await fetch(API + '/project/' + encodeURIComponent(id));
    if (!response.ok) throw new Error('Projekt nie odpowiada.');
    const project = await response.json();
    project.project_id = project.project_id || project.id || id;
    state.currentProject = project;
    $('modalIcon').src = project.icon_url || '';
    $('modalTitle').textContent = project.title || 'Projekt';
    $('modalDescription').textContent = project.description || 'Brak opisu.';
    $('modalMeta').textContent = 'Pobrań: ' + Number(project.downloads || 0).toLocaleString('pl-PL') +
      ' · Obserwujących: ' + Number(project.followers || 0).toLocaleString('pl-PL');
    $('modalLink').href = 'https://modrinth.com/' + (project.project_type || kind || 'mod') + '/' + project.slug;
    $('modalInstall').hidden = project.project_type === 'modpack';
    $('modal').hidden = false;
  } catch (error) {
    toast('Nie udało się pobrać szczegółów projektu.', true);
  }
}
function navigate(page) {
  state.page = page;
  document.querySelectorAll('.nav').forEach(button => button.classList.toggle('active', button.dataset.page === page));
  $('homePage').hidden = page !== 'home';
  const isCatalog = Object.prototype.hasOwnProperty.call(types, page);
  $('catalogPage').hidden = !isCatalog;
  $('simplePage').hidden = page === 'home' || isCatalog;
  if (page === 'home') return;
  if (isCatalog) {
    state.kind = types[page][0];
    state.offset = 0;
    state.query = $('search').value.trim();
    $('catalogHeading').textContent = types[page][1];
    $('loader').hidden = state.kind !== 'mod';
    $('sort').value = 'downloads';
    searchProjects(state.kind);
    return;
  }
  renderSimplePage(page);
  if (page === 'accounts' || page === 'installers' || page === 'settings') host('getState');
}
function fillSelect(id, items, selected, emptyLabel) {
  const select = $(id);
  if (!select) return;
  const list = (items || []).filter(Boolean);
  select.innerHTML = list.length
    ? list.map(value => '<option value="' + esc(value) + '">' + esc(value) + '</option>').join('')
    : '<option value="">' + esc(emptyLabel || 'Brak danych') + '</option>';
  if (selected && list.includes(selected)) select.value = selected;
}
function renderSimplePage(page) {
  const content = $('simpleContent');
  const pages = {
    installers: ['Instalatory Minecraft', 'Wybierz wersję i rodzaj instalacji. Profile są przygotowywane w folderach gry.'],
    accounts: ['Konta i profile', 'Przełączaj konta i trzymaj mody w oddzielnych profilach.'],
    settings: ['Ustawienia', 'Skonfiguruj pamięć RAM i podstawową wersję gry.'],
    installed: ['Zainstalowane dodatki', 'Lista dodatków jest przechowywana osobno dla każdego profilu gry.'],
    horizon: ['Minecraft Horizon', 'Horizon ma własny launcher i oddzielny system dodatków.'],
    about: ['O programie', 'REXORX MAXX to niezależny launcher Minecraft Java. Katalog projektów korzysta z publicznego Modrinth API.']
  };
  const meta = pages[page] || pages.about;
  $('simpleHeading').textContent = meta[0];
  $('simpleText').textContent = meta[1];

  if (page === 'installers') {
    content.innerHTML = `<div class="settings-grid">
      <section class="panel form-panel"><h3>⇩ &nbsp;Wybierz instalację</h3>
        <label for="installerVersion">Wersja Minecraft</label><select id="installerVersion"><option>Ładowanie wersji…</option></select>
        <label for="loaderSelect">Rodzaj instalatora</label><select id="loaderSelect">
          <option>Vanilla</option><option>Fabric</option><option>Forge</option><option>NeoForge</option><option>Quilt</option><option>OptiFine</option>
        </select>
        <button class="primary-action" id="doInstall">Zainstaluj</button>
        <small>OptiFine otwiera oficjalny instalator Java. Wersje loaderów zależą od zgodności z wybraną wersją Minecraft.</small>
      </section>
      <section class="panel form-panel"><h3>✧ &nbsp;Dostępne instalatory</h3>
        <div class="feature-row"><b>Vanilla</b><span>Czysty Minecraft</span></div>
        <div class="feature-row"><b>Fabric / Quilt</b><span>Lekkie loadery modów</span></div>
        <div class="feature-row"><b>Forge / NeoForge</b><span>Loadery modów</span></div>
        <div class="feature-row"><b>OptiFine</b><span>Oddzielny instalator</span></div>
      </section>
    </div>`;
    fillSelect('installerVersion', state.data?.installerVersions || [], state.data?.installerVersions?.[0], 'Nie załadowano wersji');
  } else if (page === 'accounts') {
    content.innerHTML = `<div class="settings-grid">
      <section class="panel form-panel"><h3>♙ &nbsp;Konto Minecraft</h3>
        <label for="accountSelect">Aktywne konto</label><select id="accountSelect"></select>
        <div class="button-row"><button class="primary-action" id="chooseAccount">Ustaw konto</button></div>
        <div class="button-row"><button class="secondary-action" id="addMicrosoft">Dodaj konto Microsoft</button><button class="secondary-action" id="addLocal">Dodaj lokalne</button></div>
        <small>Konto Microsoft wymaga zalogowania do konta posiadającego Minecraft Java.</small>
      </section>
      <section class="panel form-panel"><h3>▣ &nbsp;Profile gry</h3>
        <label for="instanceSelect">Wybrany profil</label><select id="instanceSelect"></select>
        <button class="primary-action" id="chooseInstance">Przełącz profil</button>
        <label for="profileSelect">Zainstalowana wersja w profilu</label><select id="profileSelect"></select>
        <button class="secondary-action" id="chooseProfile">Ustaw wersję do uruchomienia</button>
        <label for="newProfileName">Utwórz nowy profil</label><input id="newProfileName" placeholder="Np. Survival z modami">
        <button class="secondary-action" id="createInstance">Utwórz profil</button>
      </section>
    </div>`;
    fillSelect('accountSelect', state.data?.accounts || [], state.data?.activeAccount, 'Brak kont');
    fillSelect('instanceSelect', state.data?.instances || [], state.data?.activeInstance, 'Profil domyślny');
    fillSelect('profileSelect', state.data?.profiles || [], state.data?.activeProfile, 'Brak zainstalowanych wersji');
  } else if (page === 'settings') {
    content.innerHTML = `<div class="settings-grid">
      <section class="panel form-panel"><h3>⚙ &nbsp;Wydajność</h3>
        <label for="ramSelect">Pamięć RAM dla Minecraft (GB)</label><select id="ramSelect">${[2,3,4,5,6,8,10,12,16].map(n => '<option value="' + n + '">' + n + ' GB</option>').join('')}</select>
        <button class="primary-action" id="saveRam">Zapisz ustawienie RAM</button>
        <small>Ustawienie zostanie zapisane w konfiguracji launchera.</small>
      </section>
      <section class="panel form-panel"><h3>📁 &nbsp;Profile i pliki</h3>
        <p>Każdy profil ma oddzielne foldery na mody, paczki zasobów i shadery.</p>
        <button class="secondary-action" data-page="accounts">Zarządzaj profilami</button>
      </section>
    </div>`;
    if ($('ramSelect') && state.data?.ram) $('ramSelect').value = String(state.data.ram);
  } else if (page === 'horizon') {
    content.innerHTML = `<section class="panel form-panel horizon-panel"><h3>✦ &nbsp;HORIZON · MINECRAFT W RUST</h3>
      <p>Horizon jest osobnym klientem Minecraft. Uruchamia własny launcher; nie korzysta ze zwykłych modów Fabric, Forge, NeoForge ani OptiFine.</p>
      <div class="button-row"><button class="primary-action" id="launchHorizon">Uruchom Horizon</button><button class="secondary-action" id="downloadHorizon">Oficjalna strona pobierania</button></div>
    </section>`;
  } else if (page === 'installed') {
    content.innerHTML = `<section class="panel form-panel"><h3>▤ &nbsp;Zarządzanie dodatkami</h3>
      <p>Dodatki są zapisywane w wybranym profilu Minecraft: mods, resourcepacks i shaderpacks.</p>
      <button class="primary-action" id="refreshInstalled">Odśwież listę dodatków</button>
      <small id="installedNotice">Usuwanie plików jest dostępne w panelu zarządzania dodatkami.</small>
    </section>`;
  } else {
    content.innerHTML = `<section class="panel form-panel"><h3>REXORX MAXX</h3><p>Własny launcher do Minecraft Java. Katalog modów, paczek zasobów i shaderów korzysta z Modrinth API; REXORX MAXX nie używa hostingu Modrinth.</p></section>`;
  }
}
function applyState(data) {
  state.data = data;
  if ($('profileName')) $('profileName').textContent = data.activeInstance || 'Profil domyślny';
  if ($('profileVersion')) $('profileVersion').textContent = data.activeProfile || data.gameVersion || data.versions?.[0] || 'Wybierz wersję';
  if ($('activeAccountNote')) $('activeAccountNote').textContent = data.activeAccount ? 'Konto: ' + data.activeAccount : 'Nie wybrano konta.';
  if (state.page === 'accounts' || state.page === 'installers' || state.page === 'settings') renderSimplePage(state.page);
}
function toast(message, error = false) {
  const element = $('statusToast');
  element.textContent = message;
  element.classList.toggle('error', error);
  element.hidden = false;
  clearTimeout(toast.timer);
  toast.timer = setTimeout(() => { element.hidden = true; }, 5000);
}
window.rexorxReceive = message => {
  if (message?.type === 'state') applyState(message);
  if (message?.type === 'status') toast(message.message || 'Gotowe.', !!message.isError);
};
document.addEventListener('click', event => {
  const nav = event.target.closest('.nav, .see-more, [data-page]');
  if (nav?.dataset.page) { navigate(nav.dataset.page); return; }
  const install = event.target.closest('[data-install]');
  if (install) {
    const projectId = install.dataset.install;
    const projectType = install.dataset.kind || state.kind;
    const cardElement = install.closest('.mod-card');
    sendInstall({
      project_id: projectId,
      project_type: projectType,
      title: cardElement?.querySelector('h3')?.textContent || projectId,
      description: cardElement?.querySelector('p')?.textContent || '',
      downloads: 0
    });
    return;
  }
  const details = event.target.closest('[data-details]');
  if (details) { showProject(details.dataset.details, details.dataset.kind || state.kind); return; }
  if (event.target.closest('#launch')) { host('launch'); toast('Wysłano polecenie uruchomienia Minecrafta…'); return; }
  if (event.target.closest('#closeModal')) { $('modal').hidden = true; return; }
  if (event.target === $('modal')) { $('modal').hidden = true; return; }
  if (event.target.closest('#modalInstall')) { sendInstall(state.currentProject); $('modal').hidden = true; return; }
  if (event.target.closest('#minimizeWindow')) { host('window', { command: 'minimize' }); return; }
  if (event.target.closest('#maximizeWindow')) { host('window', { command: 'maximize' }); return; }
  if (event.target.closest('#closeWindow')) { host('window', { command: 'close' }); return; }
  if (event.target.closest('#doInstall')) {
    host('installLoader', { version: $('installerVersion')?.value || '', loader: $('loaderSelect')?.value || 'Vanilla' });
    return;
  }
  if (event.target.closest('#addMicrosoft')) { host('addMicrosoftAccount'); return; }
  if (event.target.closest('#addLocal')) { host('addLocalAccount'); return; }
  if (event.target.closest('#chooseAccount')) { host('selectAccount', { name: $('accountSelect')?.value || '' }); return; }
  if (event.target.closest('#chooseInstance')) { host('selectInstance', { name: $('instanceSelect')?.value || '' }); return; }
  if (event.target.closest('#chooseProfile')) { host('selectProfile', { name: $('profileSelect')?.value || '' }); return; }
  if (event.target.closest('#createInstance')) { host('createInstance', { name: $('newProfileName')?.value || '' }); return; }
  if (event.target.closest('#saveRam')) { host('setRam', { ram: Number($('ramSelect')?.value || 4) }); return; }
  if (event.target.closest('#launchHorizon')) { host('launchHorizon'); return; }
  if (event.target.closest('#downloadHorizon')) { host('downloadHorizon'); return; }
  if (event.target.closest('#refreshInstalled')) { host('refreshInstalled'); return; }
  if (event.target.closest('#more')) {
    state.offset += 12;
    searchProjects(state.kind, true, false);
  }
});
$('search').addEventListener('keydown', event => {
  if (event.key === 'Enter') {
    state.query = event.target.value.trim();
    state.offset = 0;
    if (state.page === 'home') navigate('mods');
    else if (types[state.page]) searchProjects(state.kind);
    else navigate('mods');
  }
});
$('loader').addEventListener('change', () => { state.offset = 0; searchProjects(state.kind); });
$('sort').addEventListener('change', () => { state.offset = 0; searchProjects(state.kind); });
$('modalLink').addEventListener('click', event => {
  event.preventDefault();
  host('openExternal', { url: event.currentTarget.href });
});
$('windowbar').addEventListener('pointerdown', event => {
  if (!event.target.closest('.window-controls, button')) host('dragWindow');
});
searchProjects('mod', false, true);
searchProjects('resourcepack', false, true);
host('getState');
