(function () {
  function esc(v) {
    return String(v ?? '').replace(/[&<>"']/g, function (c) {
      return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c];
    });
  }

  function extractRows(data) {
    if (!data) return [];
    if (Array.isArray(data)) return data;
    if (Array.isArray(data.items)) return data.items;
    if (Array.isArray(data.Items)) return data.Items;
    if (Array.isArray(data.data)) return data.data;
    if (data.paged && Array.isArray(data.paged.items)) return data.paged.items;
    if (Array.isArray(data.rows)) return data.rows;
    if (Array.isArray(data.tempInvoices)) return data.tempInvoices;
    if (Array.isArray(data.orgLicenses)) return data.orgLicenses;
    if (Array.isArray(data.assigned)) return data.assigned;
    if (Array.isArray(data.allFuncs)) return data.allFuncs;
    for (var k of Object.keys(data)) {
      if (Array.isArray(data[k])) return data[k];
    }
    if (typeof data === 'object') return [data];
    return [];
  }

  function getProp(obj, key) {
    if (!obj || !key) return undefined;
    if (obj[key] !== undefined) return obj[key];
    var low = key.toLowerCase();
    for (var k of Object.keys(obj)) {
      if (k.toLowerCase() === low) return obj[k];
    }
    return undefined;
  }

  async function apiFetch(url, opts) {
    var res = await fetch(url, Object.assign({ credentials: 'same-origin', headers: { 'Content-Type': 'application/json' } }, opts || {}));
    var text = await res.text();
    var data = null;
    try { data = text ? JSON.parse(text) : null; } catch (e) { data = text; }
    if (!res.ok) {
      throw new Error((data && (data.error || data.msg || data.title)) || ('HTTP ' + res.status));
    }
    return data;
  }

  async function postExport(kind, title, subtitle, fileName, columns, rows) {
    var ep = kind === 'xlsx' ? '/api/v1/export/table.xlsx' : '/api/v1/export/table.pdf';
    var cleanRows = rows.map(function (r) {
      var o = {};
      columns.forEach(function (c) {
        var v = r[c];
        o[c] = (v !== null && typeof v === 'object') ? JSON.stringify(v) : (v ?? '');
      });
      return o;
    });
    var res = await fetch(ep, {
      method: 'POST',
      credentials: 'same-origin',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ title: title, subtitle: subtitle, fileName: fileName, columns: columns, rows: cleanRows })
    });
    if (!res.ok) throw new Error('Lỗi xuất tệp HTTP ' + res.status);
    var blob = await res.blob();
    var a = document.createElement('a');
    a.href = URL.createObjectURL(blob);
    a.download = fileName;
    document.body.appendChild(a);
    a.click();
    document.body.removeChild(a);
    setTimeout(function () { URL.revokeObjectURL(a.href); }, 1000);
  }

  window.MiniWmsScreen = {
    mount: function (cfg) {
      var root = document.getElementById('app') || document.body;
      var activeTabIdx = 0;
      var currentRows = [];
      var currentCols = [];
      var editKey = null;

      root.innerHTML = [
        '<header class="topbar no-print">',
        '  <a class="topbar-brand" href="/">',
        '    <span class="topbar-mark">SW</span>',
        '    <span>SkyCIC WMS Pro — Màn hình 1:1</span>',
        '  </a>',
        '  <div class="topbar-actions">',
        '    <a class="topbar-link" href="' + esc(cfg.spaRoute || '/') + '">Mở trong React SPA</a>',
        '    <a class="topbar-link" href="/all-screens">Tất cả Màn hình 1:1</a>',
        '    <a class="topbar-link" href="/screens/index.html">Danh mục HTML 1:1</a>',
        '  </div>',
        '</header>',
        '<main class="wrap">',
        '  <div class="card">',
        '    <div class="card-head">',
        '      <div>',
        '        <h1>' + esc(cfg.title) + '</h1>',
        '        <div class="muted">' + esc(cfg.subtitle || '') + '</div>',
        '        <div class="prov-wrap">' + (cfg.provenance || []).map(function (p) { return '<span class="prov-pill">' + esc(p) + '</span>'; }).join('') + '</div>',
        '      </div>',
        '      <div class="row no-print">',
        '        <button type="button" class="btn ghost" id="btn-xlsx">Xuất Excel (.xlsx)</button>',
        '        <button type="button" class="btn ghost" id="btn-pdf">In / Tải PDF</button>',
        '        <button type="button" class="btn gray" id="btn-print">In trang</button>',
        '        <button type="button" class="btn" id="btn-create" style="display:none">+ Thêm mới</button>',
        '      </div>',
        '    </div>',
        '    <div class="tabs no-print" id="tab-bar"></div>',
        '    <div class="filter-bar no-print">',
        '      <input type="text" id="q-input" placeholder="Tìm kiếm dữ liệu trên API..." />',
        '      <button type="button" class="btn" id="btn-search">Tìm kiếm</button>',
        '      <button type="button" class="btn gray" id="btn-reload">Làm mới</button>',
        '      <span class="muted mono" id="api-badge"></span>',
        '    </div>',
        '    <div class="flash" id="flash-box"></div>',
        '    <div class="table-wrap"><table><thead id="tbl-head"></thead><tbody id="tbl-body"></tbody></table></div>',
        '  </div>',
        '</main>',
        '<div class="modal-bg" id="crud-modal">',
        '  <div class="modal">',
        '    <div class="modal-head"><span id="modal-title">Cập nhật</span><button type="button" class="btn gray xs" id="modal-close">Đóng</button></div>',
        '    <div class="modal-body"><form id="crud-form"><div class="form-grid" id="modal-fields"></div></form></div>',
        '    <div class="modal-foot"><button type="button" class="btn gray" id="modal-cancel">Hủy</button><button type="submit" form="crud-form" class="btn">Lưu dữ liệu</button></div>',
        '  </div>',
        '</div>'
      ].join('\n');

      var flashEl = document.getElementById('flash-box');
      function flash(ok, text) {
        flashEl.className = 'flash ' + (ok ? 'ok' : 'err');
        flashEl.textContent = text;
        if (ok) setTimeout(function () { flashEl.className = 'flash'; }, 4000);
      }

      function activeTab() { return cfg.tabs[activeTabIdx] || cfg.tabs[0]; }

      function renderTabs() {
        var bar = document.getElementById('tab-bar');
        bar.innerHTML = cfg.tabs.map(function (t, i) {
          return '<button type="button" class="tab-btn ' + (i === activeTabIdx ? 'active' : '') + '" data-idx="' + i + '">' + esc(t.label) + '</button>';
        }).join('');
        Array.from(bar.querySelectorAll('.tab-btn')).forEach(function (b) {
          b.onclick = function () {
            activeTabIdx = Number(b.getAttribute('data-idx'));
            renderTabs();
            loadData();
          };
        });
      }

      function openModal(mode, row) {
        var t = activeTab();
        if (!t.fields || t.fields.length === 0) return;
        editKey = mode === 'edit' && t.keyParam ? getProp(row, t.keyParam) : null;
        document.getElementById('modal-title').textContent = (mode === 'create' ? 'Thêm mới — ' : 'Cập nhật — ') + t.label;
        var box = document.getElementById('modal-fields');
        box.innerHTML = t.fields.map(function (f) {
          var v = row ? getProp(row, f.name) : (f.defaultVal !== undefined ? f.defaultVal : '');
          if (f.type === 'checkbox') {
            var chk = (v === true || v === 'true' || v === 1) ? 'checked' : '';
            return '<div style="display:flex;align-items:center;gap:8px;padding-top:18px"><input type="checkbox" id="f_' + esc(f.name) + '" name="' + esc(f.name) + '" ' + chk + ' /><label for="f_' + esc(f.name) + '" style="margin:0">' + esc(f.label) + '</label></div>';
          }
          var ro = (mode === 'edit' && t.keyParam && f.name.toLowerCase() === t.keyParam.toLowerCase()) ? 'readonly' : '';
          var req = f.required ? 'required' : '';
          return '<div><label>' + esc(f.label) + '</label><input type="' + (f.type === 'number' ? 'number' : 'text') + '" step="any" name="' + esc(f.name) + '" value="' + esc(v ?? '') + '" ' + ro + ' ' + req + ' /></div>';
        }).join('');
        document.getElementById('crud-modal').classList.add('open');
      }

      function closeModal() { document.getElementById('crud-modal').classList.remove('open'); }
      document.getElementById('modal-close').onclick = closeModal;
      document.getElementById('modal-cancel').onclick = closeModal;

      document.getElementById('crud-form').onsubmit = async function (e) {
        e.preventDefault();
        var t = activeTab();
        var payload = {};
        (t.fields || []).forEach(function (f) {
          var inp = document.querySelector('#modal-fields [name="' + f.name + '"]');
          if (!inp) return;
          if (f.type === 'checkbox') payload[f.name] = inp.checked;
          else if (f.type === 'number') { if (inp.value !== '') payload[f.name] = Number(inp.value); }
          else { if (inp.value !== '' || f.required) payload[f.name] = inp.value; }
        });
        try {
          if (editKey !== null && editKey !== undefined && editKey !== '') {
            await apiFetch((t.crudUrl || t.apiUrl) + '/' + encodeURIComponent(editKey), { method: 'PUT', body: JSON.stringify(payload) });
            flash(true, 'Đã cập nhật bản ghi ' + editKey + ' thành công.');
          } else {
            await apiFetch(t.createUrl || t.crudUrl || t.apiUrl, { method: 'POST', body: JSON.stringify(payload) });
            flash(true, 'Đã thêm mới bản ghi thành công.');
          }
          closeModal();
          await loadData();
        } catch (err) { flash(false, err.message); }
      };

      async function loadData() {
        var t = activeTab();
        var q = document.getElementById('q-input').value.trim();
        var baseUrl = t.apiUrl;
        var sep = baseUrl.indexOf('?') >= 0 ? '&' : '?';
        var url = q ? (baseUrl + sep + (t.searchParam || 'q') + '=' + encodeURIComponent(q) + '&Q=' + encodeURIComponent(q) + '&keyword=' + encodeURIComponent(q)) : baseUrl;
        document.getElementById('api-badge').textContent = 'API: ' + baseUrl;
        document.getElementById('btn-create').style.display = (t.canCreate && t.fields && t.fields.length) ? '' : 'none';
        var head = document.getElementById('tbl-head');
        var body = document.getElementById('tbl-body');
        body.innerHTML = '<tr><td class="muted">Đang tải dữ liệu từ API...</td></tr>';
        try {
          var data = await apiFetch(url);
          var rows = extractRows(data);
          currentRows = rows;
          if (rows.length === 0) {
            currentCols = [];
            head.innerHTML = '<tr><th>Kết quả</th></tr>';
            body.innerHTML = '<tr><td class="muted">Không có dữ liệu phù hợp.</td></tr>';
            return;
          }
          currentCols = Object.keys(rows[0]).filter(function (k) {
            var v = rows[0][k];
            return (v === null || typeof v !== 'object') && k !== 'orgId' && k !== 'codeGuid';
          }).slice(0, 10);
          var hasOps = (t.canEdit || t.canDelete) && t.keyParam;
          head.innerHTML = '<tr>' + currentCols.map(function (c) { return '<th>' + esc(c) + '</th>'; }).join('') + (hasOps ? '<th>Thao tác</th>' : '') + '</tr>';
          body.innerHTML = rows.map(function (r, idx) {
            var tds = currentCols.map(function (c) {
              var v = r[c];
              if (typeof v === 'boolean') return '<td><span class="badge ' + (v ? 'ok' : 'no') + '">' + (v ? 'Có' : 'Không') + '</span></td>';
              return '<td>' + esc(v === null || v === undefined || v === '' ? '—' : v) + '</td>';
            }).join('');
            var ops = '';
            if (hasOps) {
              ops = '<td><div class="row">';
              if (t.canEdit && t.fields && t.fields.length) ops += '<button type="button" class="btn ghost xs btn-edit" data-idx="' + idx + '">Sửa</button>';
              if (t.canDelete) ops += '<button type="button" class="btn danger xs btn-del" data-idx="' + idx + '">Xóa</button>';
              ops += '</div></td>';
            }
            return '<tr>' + tds + ops + '</tr>';
          }).join('');
          Array.from(body.querySelectorAll('.btn-edit')).forEach(function (b) {
            b.onclick = function () { openModal('edit', currentRows[Number(b.getAttribute('data-idx'))]); };
          });
          Array.from(body.querySelectorAll('.btn-del')).forEach(function (b) {
            b.onclick = async function () {
              var row = currentRows[Number(b.getAttribute('data-idx'))];
              var k = getProp(row, t.keyParam);
              if (!k) return;
              try {
                await apiFetch((t.crudUrl || t.apiUrl) + '/' + encodeURIComponent(k), { method: 'DELETE' });
                flash(true, 'Đã xóa bản ghi ' + k + '.');
                await loadData();
              } catch (err) { flash(false, err.message); }
            };
          });
        } catch (err) {
          flash(false, err.message);
          head.innerHTML = '<tr><th>Thông báo</th></tr>';
          body.innerHTML = '<tr><td class="muted">' + esc(err.message) + '</td></tr>';
        }
      }

      document.getElementById('btn-search').onclick = loadData;
      document.getElementById('btn-reload').onclick = function () { document.getElementById('q-input').value = ''; loadData(); };
      document.getElementById('q-input').onkeydown = function (e) { if (e.key === 'Enter') loadData(); };
      document.getElementById('btn-create').onclick = function () { openModal('create', null); };
      document.getElementById('btn-print').onclick = function () { window.print(); };
      document.getElementById('btn-xlsx').onclick = function () {
        var t = activeTab();
        if (!currentRows.length) return flash(false, 'Không có dữ liệu để xuất Excel.');
        postExport('xlsx', cfg.title + ' — ' + t.label, (cfg.provenance || []).join(' · '), (cfg.filePrefix || 'screen') + '.xlsx', currentCols, currentRows)
          .catch(function (e) { flash(false, e.message); });
      };
      document.getElementById('btn-pdf').onclick = function () {
        var t = activeTab();
        if (!currentRows.length) return flash(false, 'Không có dữ liệu để xuất PDF.');
        postExport('pdf', cfg.title + ' — ' + t.label, (cfg.provenance || []).join(' · '), (cfg.filePrefix || 'screen') + '.pdf', currentCols, currentRows)
          .catch(function (e) { flash(false, e.message); });
      };

      renderTabs();
      loadData();
    }
  };
})();
