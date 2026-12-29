/* =========================================================
   admin-crud.js - dùng chung cho các trang danh sách quản trị (_AdminList)
   Dựng bảng, tìm kiếm, lọc theo tab/ô chọn, phân trang, thêm/sửa trong ngăn kéo, xóa có xác nhận.
   Trang có apiUrl: thêm/sửa gửi lên [apiUrl]/Luu, xóa gửi lên [apiUrl]/Xoa (lưu vào SQL Server).
   Trang chưa có apiUrl: chỉ thay đổi dữ liệu trên trình duyệt.
   Ô kiểu "lines": danh sách sản phẩm + số lượng (Chi_Tiet_Du_An, Chi_Tiet_Giao_Hang), gửi lên dạng "SP0001:10;SP0002:5".
   Dòng có _khoa = "1": không hiện nút sửa/xóa. _khoaChiTiet = "1": danh sách sản phẩm chỉ xem.
   ========================================================= */
document.addEventListener('DOMContentLoaded', function () {
    var dataEl = document.getElementById('crudData');
    var bodyEl = document.getElementById('crudBody');
    if (!dataEl || !bodyEl) { return; }

    var cfg = JSON.parse(dataEl.textContent);
    var rows = cfg.rows || [];
    var fields = cfg.fields || [];
    var PAGE_SIZE = 10;
    var LOW_STOCK = 50;

    var headEl = document.getElementById('crudHead');
    var emptyEl = document.getElementById('crudEmpty');
    var countEl = document.getElementById('crudCount');
    var pagerEl = document.getElementById('crudPager');
    var searchEl = document.getElementById('crudSearch');
    var filterEl = document.getElementById('crudFilter');
    var tabsEl = document.getElementById('crudTabs');
    var addBtn = document.getElementById('crudAdd');

    var formEl = document.getElementById('crudForm');
    var fieldsEl = document.getElementById('crudFields');
    var titleEl = document.getElementById('crudModalLabel');
    var modeEl = document.getElementById('crudMode');
    var saveBtn = document.getElementById('crudSave');
    var drawer = new bootstrap.Offcanvas(document.getElementById('crudDrawer'));

    var page = 1, tabValue = '', editingKey = null, newKey = null;
    var tableFields = fields.filter(function (f) { return f.inTable; });
    var hasActions = cfg.canEdit || cfg.canDelete;

    // Lớp chip mã theo tiền tố (SP, DA, TT, GH)
    var codeCss = { SP: 'code-sp', DA: 'code-da', TT: 'code-tt', GH: 'code-gh' }[cfg.keyPrefix] || '';

    function esc(s) {
        return String(s === null || s === undefined ? '' : s)
            .replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;').replace(/'/g, '&#39;');
    }
    function findField(key) { return fields.filter(function (f) { return f.key === key; })[0] || null; }
    function findOption(f, value) { return f.options.filter(function (o) { return o.value === value; })[0] || null; }
    function rowByKey(key) { return rows.filter(function (r) { return r[cfg.keyField] === key; })[0]; }
    function fmtMoney(v) { var n = Number(v); return isNaN(n) ? esc(v) : n.toLocaleString('vi-VN'); }
    function fmtDate(v) {
        if (!v) { return '<span class="crud-muted">—</span>'; }
        var p = String(v).split('-');
        return p.length === 3 ? p[2] + '/' + p[1] + '/' + p[0] : esc(v);
    }
    var dash = '<span class="crud-muted">—</span>';
    var isRight = function (f) { return f.kind === 'money' || f.kind === 'number' || f.kind === 'stock'; };

    // Một ô của bảng theo kiểu (Kind) của cột
    function cell(f, row) {
        var v = row[f.key];
        if (f.key === cfg.keyField) { return '<td><span class="code ' + codeCss + '">' + esc(v) + '</span></td>'; }
        if (f.kind === 'money') { return '<td class="text-end money">' + fmtMoney(v) + '</td>'; }
        if (f.kind === 'number') { return '<td class="text-end num">' + esc(v) + '</td>'; }
        if (f.kind === 'stock') {
            var n = Number(v), cls = n <= 0 ? ' is-out' : (n <= LOW_STOCK ? ' is-low' : '');
            return '<td class="text-end"><span class="stock-num' + cls + '" title="' + (cls ? 'Tồn kho thấp' : '') + '">' + esc(v) + '</span></td>';
        }
        if (f.kind === 'date') { return '<td class="col-date">' + fmtDate(v) + '</td>'; }
        if (f.kind === 'badge') {
            var opt = findOption(f, v);
            return '<td><span class="status ' + esc(opt ? opt.css : '') + '">' + esc(v) + '</span></td>';
        }
        if (f.type === 'select') {
            var o = findOption(f, v);
            return '<td>' + (o && o.label ? esc(o.label) : (v ? esc(v) : dash)) + '</td>';
        }
        if (f.type === 'textarea') { return '<td class="col-text-long" title="' + esc(v) + '">' + (v ? esc(v) : dash) + '</td>'; }
        if (/^ten/.test(f.key)) { return '<td class="col-wrap"><b class="text-heading">' + esc(v) + '</b></td>'; }
        return '<td>' + (v ? esc(v) : dash) + '</td>';
    }

    function buildHead() {
        var html = '';
        tableFields.forEach(function (f) { html += '<th' + (isRight(f) ? ' class="text-end"' : '') + '>' + esc(f.label) + '</th>'; });
        if (hasActions) { html += '<th class="col-actions"><span class="visually-hidden">Thao tác</span></th>'; }
        headEl.innerHTML = html;
    }

    function buildFilter() {
        if (!filterEl) { return; }
        var f = findField(cfg.filterField);
        if (!f) { return; }
        var html = '<option value="">' + esc(cfg.filterLabel) + '</option>';
        f.options.forEach(function (o) { if (o.value) { html += '<option value="' + esc(o.value) + '">' + esc(o.label) + '</option>'; } });
        filterEl.innerHTML = html;
    }

    // Cập nhật số đếm trên từng tab
    function updateTabCounts() {
        if (!tabsEl) { return; }
        tabsEl.querySelectorAll('[data-count]').forEach(function (s) {
            var v = s.getAttribute('data-count');
            s.textContent = v ? rows.filter(function (r) { return r[cfg.filterField] === v; }).length : rows.length;
        });
    }

    function currentFilter() { return tabsEl ? tabValue : (filterEl ? filterEl.value : ''); }

    function getVisible() {
        var kw = (searchEl.value || '').trim().toLowerCase();
        var fv = currentFilter();
        return rows.filter(function (r) {
            if (fv && r[cfg.filterField] !== fv) { return false; }
            if (!kw) { return true; }
            return fields.some(function (f) {
                if (!f.inTable && f.type !== 'textarea') { return false; }
                var text = String(r[f.key] || '');
                if (f.type === 'select') { var o = findOption(f, r[f.key]); if (o) { text += ' ' + o.label; } }
                return text.toLowerCase().indexOf(kw) !== -1;
            });
        });
    }

    function render() {
        var list = getVisible();
        var total = list.length;
        var pages = Math.max(1, Math.ceil(total / PAGE_SIZE));
        if (page > pages) { page = pages; }
        var start = (page - 1) * PAGE_SIZE;
        var slice = list.slice(start, start + PAGE_SIZE);

        var html = '';
        slice.forEach(function (r) {
            var k = r[cfg.keyField];
            html += '<tr data-key="' + esc(k) + '"' + (k === newKey ? ' class="is-new"' : '') + '>';
            tableFields.forEach(function (f) { html += cell(f, r); });
            if (hasActions) {
                html += '<td class="col-actions">';
                var khoa = r._khoa === '1';
                if (cfg.canEdit && !khoa) { html += '<button type="button" class="crud-act act-edit" title="Sửa ' + esc(k) + '" aria-label="Sửa ' + esc(k) + '"><i class="bi bi-pencil"></i></button>'; }
                if (cfg.canDelete && !khoa) { html += '<button type="button" class="crud-act act-del" title="Xóa ' + esc(k) + '" aria-label="Xóa ' + esc(k) + '"><i class="bi bi-trash3"></i></button>'; }
                if (khoa) { html += '<span class="crud-muted" title="Đã chốt, không sửa được"><i class="bi bi-lock"></i></span>'; }
                html += '</td>';
            }
            html += '</tr>';
        });
        bodyEl.innerHTML = html;
        bodyEl.closest('.table-responsive').hidden = total === 0;
        emptyEl.hidden = total !== 0;
        newKey = null;

        countEl.textContent = total === 0 ? '0 ' + cfg.singular
            : (start + 1) + '–' + (start + slice.length) + ' / ' + total + ' ' + cfg.singular;

        var p = '';
        if (pages > 1) {
            for (var i = 1; i <= pages; i++) {
                p += '<li' + (i === page ? ' class="active"' : '') + '><button type="button" data-page="' + i + '"' + (i === page ? ' aria-current="page"' : '') + '>' + i + '</button></li>';
            }
        }
        pagerEl.innerHTML = p;
        updateTabCounts();
    }

    // ---------- Biểu mẫu thêm / sửa ----------
    function nextCode() {
        var max = rows.reduce(function (m, r) { return Math.max(m, parseInt(String(r[cfg.keyField]).replace(/\D/g, ''), 10) || 0); }, 0) + 1;
        var s = String(max);
        while (s.length < cfg.keyPad) { s = '0' + s; }
        return cfg.keyPrefix + s;
    }

    // ---------- Ô danh sách sản phẩm + số lượng (kiểu "lines") ----------
    function parseLines(v) {
        return String(v || '').split(';').filter(function (x) { return x; }).map(function (x) {
            var p = x.split(':'); return { ma: p[0], sl: parseInt(p[1], 10) || 1 };
        });
    }
    // Các sản phẩm được chọn: nếu ô có liên kết (LinkKey) và có gợi ý thì chỉ cho chọn sản phẩm trong gợi ý
    function lineOptions(f, extraMa) {
        var link = f.linkKey ? document.getElementById('cf_' + f.linkKey) : null;
        var goiY = link && cfg.goiY ? cfg.goiY[link.value] : null;
        if (!goiY) { return link ? [] : f.options; }
        return f.options.filter(function (o) { return goiY.hasOwnProperty(o.value) || (extraMa || []).indexOf(o.value) >= 0; });
    }
    function lineRowHtml(f, item, opts) {
        var html = '<div class="line-row"><select class="form-select form-select-sm line-sp" aria-label="Sản phẩm">';
        html += '<option value="">-- Chọn sản phẩm --</option>';
        opts.forEach(function (o) { html += '<option value="' + esc(o.value) + '"' + (item && o.value === item.ma ? ' selected' : '') + '>' + esc(o.label) + '</option>'; });
        html += '</select><input type="number" class="form-control form-control-sm line-sl" min="1" step="1" value="' + (item ? item.sl : 1) + '" aria-label="Số lượng" />';
        html += '<button type="button" class="crud-act line-del" title="Bỏ dòng" aria-label="Bỏ dòng"><i class="bi bi-x-lg"></i></button></div>';
        return html;
    }
    function fillLines(box, f, items) {
        var opts = lineOptions(f, items.map(function (i) { return i.ma; }));
        var list = box.querySelector('.line-list');
        list.innerHTML = items.map(function (i) { return lineRowHtml(f, i, opts); }).join('');
        if (!items.length) { list.innerHTML = lineRowHtml(f, null, opts); }
    }
    function linesHtml(f, row, id) {
        var items = parseLines(row ? row[f.key] : '');
        var readOnly = row && row._khoaChiTiet === '1';
        if (readOnly) {
            var ro = '<ul class="line-view" id="' + id + '" data-value="' + esc(row[f.key] || '') + '">';
            items.forEach(function (i) {
                var o = findOption(f, i.ma);
                ro += '<li><span>' + esc(o ? o.label : i.ma) + '</span><b class="num">' + i.sl + '</b></li>';
            });
            return ro + '</ul><div class="form-text">Không sửa được vật tư ở trạng thái này.</div>';
        }
        return '<div class="lines-ed" id="' + id + '" data-key="' + esc(f.key) + '"><div class="line-list"></div>' +
            '<button type="button" class="btn btn-line btn-sm line-add"><i class="bi bi-plus-lg"></i> Thêm sản phẩm</button></div>';
    }
    // Đọc ô "lines": trả về chuỗi "SP0001:10;SP0002:5" hoặc null nếu dữ liệu sai
    function readLines(box, f) {
        if (box.tagName === 'UL') { return box.getAttribute('data-value'); }
        var seen = {}, out = [], loi = '';
        box.querySelectorAll('.line-row').forEach(function (r) {
            var ma = r.querySelector('.line-sp').value, sl = parseInt(r.querySelector('.line-sl').value, 10);
            if (!ma) { return; }
            if (seen[ma]) { loi = 'Mỗi sản phẩm chỉ chọn một lần.'; }
            if (!(sl >= 1)) { loi = 'Số lượng phải từ 1 trở lên.'; }
            seen[ma] = 1; out.push(ma + ':' + sl);
        });
        if (!loi && f.required && !out.length) { loi = 'Vui lòng chọn ít nhất một sản phẩm.'; }
        if (loi) { window.showToast(loi); return null; }
        return out.join(';');
    }
    fieldsEl.addEventListener('click', function (e) {
        var box = e.target.closest('.lines-ed'); if (!box) { return; }
        var f = findField(box.getAttribute('data-key'));
        if (e.target.closest('.line-add')) {
            box.querySelector('.line-list').insertAdjacentHTML('beforeend', lineRowHtml(f, null, lineOptions(f, [])));
        }
        if (e.target.closest('.line-del')) {
            var r = e.target.closest('.line-row');
            if (box.querySelectorAll('.line-row').length > 1) { r.remove(); } else { r.querySelector('.line-sp').value = ''; }
        }
    });
    // Chọn dự án (ô liên kết) khi thêm mới: tự điền các sản phẩm còn phải giao
    fieldsEl.addEventListener('change', function (e) {
        fields.forEach(function (f) {
            if (f.type !== 'lines' || !f.linkKey || e.target.id !== 'cf_' + f.linkKey) { return; }
            var box = document.getElementById('cf_' + f.key);
            if (!box || box.tagName === 'UL') { return; }
            var goiY = (cfg.goiY || {})[e.target.value] || {};
            fillLines(box, f, Object.keys(goiY).map(function (ma) { return { ma: ma, sl: goiY[ma] }; }));
            if (!Object.keys(goiY).length && e.target.value) { window.showToast('Dự án này đã lên lịch giao đủ hàng.'); }
        });
    });

    // ---------- Ô tải ảnh lên (kiểu "image") ----------
    // Giữ tên file ảnh hiện tại trong ô ẩn; khi chọn file mới thì xem trước và gửi file lên máy chủ lúc bấm Lưu.
    var ANH_TOI_DA = 2 * 1024 * 1024;
    function duongDanAnh(f, ten) {
        if (!ten) { return ''; }
        return (ten.charAt(0) === '/' || ten.indexOf('http') === 0) ? ten : (f.placeholder || '/images/san-pham/') + ten;
    }
    function imageHtml(f, val, id) {
        var src = duongDanAnh(f, val);
        return '<div class="img-up" data-key="' + esc(f.key) + '">' +
            '<div class="img-up__preview">' + (src ? '<img src="' + esc(src) + '" alt="" />' : '<span>Chưa có ảnh</span>') + '</div>' +
            '<div class="img-up__body">' +
            '<input type="hidden" id="' + id + '" value="' + esc(val) + '" />' +
            '<input type="file" class="form-control" id="' + id + '_file" accept=".jpg,.jpeg,.png,.webp" />' +
            '<div class="img-up__note">Ảnh JPG, PNG hoặc WEBP, tối đa 2 MB. Nên dùng ảnh vuông.</div>' +
            '<div class="img-up__name">' + (val ? 'Ảnh hiện tại: ' + esc(val) : '') + '</div>' +
            (val ? '<button type="button" class="btn btn-sm btn-outline-secondary img-up__clear">Bỏ ảnh</button>' : '') +
            '</div></div>';
    }
    fieldsEl.addEventListener('change', function (e) {
        if (!e.target.matches('.img-up input[type=file]')) { return; }
        var box = e.target.closest('.img-up');
        var file = e.target.files[0];
        if (!file) { return; }
        if (!/\.(jpe?g|png|webp)$/i.test(file.name)) { window.showToast('Chỉ nhận ảnh JPG, PNG hoặc WEBP.'); e.target.value = ''; return; }
        if (file.size > ANH_TOI_DA) { window.showToast('Ảnh lớn hơn 2 MB, vui lòng chọn ảnh nhỏ hơn.'); e.target.value = ''; return; }
        box.querySelector('.img-up__preview').innerHTML = '<img src="' + URL.createObjectURL(file) + '" alt="" />';
        box.querySelector('.img-up__name').textContent = 'Ảnh mới: ' + file.name;
    });
    fieldsEl.addEventListener('click', function (e) {
        var b = e.target.closest('.img-up__clear'); if (!b) { return; }
        var box = b.closest('.img-up');
        box.querySelector('input[type=hidden]').value = '';
        box.querySelector('input[type=file]').value = '';
        box.querySelector('.img-up__preview').innerHTML = '<span>Chưa có ảnh</span>';
        box.querySelector('.img-up__name').textContent = '';
        b.remove();
    });

    function buildForm(row) {
        var html = '';
        fields.forEach(function (f) {
            if (!f.inForm && f.key !== cfg.keyField) { return; }
            if (f.onlyOnAdd && row) { return; }
            var id = 'cf_' + f.key;
            var val = row ? (row[f.key] || '') : '';
            var req = f.required ? ' <span class="req">*</span>' : '';
            var input;
            if (f.key === cfg.keyField) {
                input = '<input type="text" class="form-control" id="' + id + '" value="' + esc(row ? val : nextCode()) + '" readonly />';
            } else if (f.type === 'lines') {
                input = linesHtml(f, row, id);
            } else if (f.type === 'select') {
                input = '<select class="form-select" id="' + id + '"' + (f.required ? ' required' : '') + (f.lockOnEdit && row ? ' disabled' : '') + '>';
                if (f.required && !row) { input += '<option value="">-- Chọn --</option>'; }
                f.options.forEach(function (o) { input += '<option value="' + esc(o.value) + '"' + (o.value === val ? ' selected' : '') + '>' + esc(o.label) + '</option>'; });
                input += '</select>';
            } else if (f.type === 'image') {
                input = imageHtml(f, val, id);
            } else if (f.type === 'textarea') {
                input = '<textarea class="form-control" id="' + id + '" rows="3"' + (f.required ? ' required' : '') + '>' + esc(val) + '</textarea>';
            } else {
                var t = f.type === 'number' ? 'number' : (f.type === 'date' ? 'date' : (f.type === 'password' ? 'password' : 'text'));
                input = '<input type="' + t + '" class="form-control" id="' + id + '" value="' + esc(val) + '"' +
                    (f.placeholder ? ' placeholder="' + esc(f.placeholder) + '"' : '') + (f.required ? ' required' : '') +
                    (t === 'number' ? ' min="0"' : '') + (t === 'password' ? ' minlength="6" autocomplete="new-password"' : '') +
                    (f.lockOnEdit && row ? ' readonly' : '') + ' />';
            }
            var msg = f.type === 'select' ? 'Vui lòng chọn ' + f.label.toLowerCase() + '.' : f.type === 'password' ? 'Mật khẩu cần ít nhất 6 ký tự.' : (f.type === 'number' ? 'Nhập số từ 0 trở lên.' : 'Vui lòng nhập ' + f.label.toLowerCase() + '.');
            html += '<div class="col-sm-' + f.col + '"><label class="form-label" for="' + id + '">' + esc(f.label) + req + '</label>' + input +
                '<div class="invalid-feedback">' + esc(msg) + '</div></div>';
        });
        fieldsEl.innerHTML = html;
        fields.forEach(function (f) {
            var box = f.type === 'lines' ? document.getElementById('cf_' + f.key) : null;
            if (box && box.tagName !== 'UL') { fillLines(box, f, parseLines(row ? row[f.key] : '')); }
        });
        formEl.classList.remove('was-validated');
    }

    function openAdd() {
        editingKey = null;
        modeEl.textContent = 'Thêm mới';
        titleEl.textContent = 'Thêm ' + cfg.singular;
        buildForm(null);
        drawer.show();
    }

    function openEdit(key) {
        var row = rowByKey(key);
        if (!row) { return; }
        editingKey = key;
        modeEl.textContent = 'Chỉnh sửa · ' + key;
        titleEl.textContent = 'Sửa ' + cfg.singular;
        buildForm(row);
        drawer.show();
    }

    // Gửi dữ liệu lên máy chủ (kèm mã chống giả mạo yêu cầu), nhận về { ok, thongBao, row }
    function guiLenMayChu(hanhDong, duLieu, xong) {
        var fd = new FormData();
        Object.keys(duLieu).forEach(function (k) { fd.append(k, duLieu[k]); });
        var tokenEl = document.querySelector('input[name="__RequestVerificationToken"]');
        if (tokenEl) { fd.append('__RequestVerificationToken', tokenEl.value); }
        fetch(cfg.apiUrl + '/' + hanhDong, { method: 'POST', body: fd, credentials: 'same-origin' })
            .then(function (r) {
                if (!r.ok) { throw new Error('HTTP ' + r.status); }
                return r.json();
            })
            .then(xong)
            .catch(function () { xong({ ok: false, thongBao: 'Không kết nối được máy chủ. Vui lòng thử lại.' }); });
    }

    function save(e) {
        e.preventDefault();
        if (!formEl.checkValidity()) {
            formEl.classList.add('was-validated');
            var bad = formEl.querySelector(':invalid'); if (bad) { bad.focus(); }
            return;
        }
        var laThem = editingKey === null;

        // Đọc các ô trong biểu mẫu
        var duLieu = {}, hopLe = true;
        fields.forEach(function (f) {
            var el = document.getElementById('cf_' + f.key);
            if (!el) { return; }
            if (f.type === 'lines') {
                var v = readLines(el, f);
                if (v === null) { hopLe = false; } else { duLieu[f.key] = v; }
            } else if (f.type === 'image') {
                duLieu[f.key] = el.value.trim();
                var tep = document.getElementById('cf_' + f.key + '_file');
                if (tep && tep.files[0]) { duLieu.tepAnh = tep.files[0]; }
            } else { duLieu[f.key] = el.value.trim(); }
        });
        if (!hopLe) { return; }
        saveBtn.classList.add('is-loading'); saveBtn.disabled = true;

        function xongLuu(row) {
            if (laThem) { rows.unshift(row); page = 1; }
            else {
                var i = rows.indexOf(rowByKey(editingKey));
                if (i >= 0) { rows[i] = row; }
            }
            newKey = row[cfg.keyField];
            drawer.hide();
            window.showToast(laThem ? 'Đã thêm ' + cfg.singular + ' ' + newKey + '.' : 'Đã cập nhật ' + cfg.singular + ' ' + newKey + '.');
            render();
        }
        function moLaiNut() { saveBtn.classList.remove('is-loading'); saveBtn.disabled = false; }

        if (cfg.apiUrl) {
            duLieu.laThem = laThem;
            guiLenMayChu('Luu', duLieu, function (kq) {
                moLaiNut();
                if (kq.ok) { xongLuu(kq.row); }
                else { window.showToast(kq.thongBao || 'Không lưu được.'); }
            });
            return;
        }

        // Chưa có máy chủ: giả lập lưu trên trình duyệt
        setTimeout(function () {
            var row = laThem ? {} : Object.assign({}, rowByKey(editingKey));
            if (laThem) { fields.forEach(function (f) { if (f.kind === 'number' || f.kind === 'money') { row[f.key] = '0'; } }); }
            fields.forEach(function (f) {
                if (f.type === 'password' || duLieu[f.key] === undefined) { return; }   // mật khẩu do backend băm và lưu
                row[f.key] = duLieu[f.key];
            });
            moLaiNut();
            xongLuu(row);
        }, 500);
    }

    function askDelete(key) {
        var row = rowByKey(key);
        if (!row) { return; }
        var con = Number(row.soSanPham || row.soThuongHieu || 0);
        if (con > 0) {
            window.showToast('Không thể xóa ' + key + ': vẫn còn ' + con + ' mục đang dùng mã này.');
            return;
        }
        window.confirmBox('Mã ' + key + ' sẽ bị xóa khỏi danh sách. Thao tác này không hoàn tác được.', function () {
            function xongXoa() {
                rows = rows.filter(function (r) { return r[cfg.keyField] !== key; });
                window.showToast('Đã xóa ' + cfg.singular + ' ' + key + '.');
                render();
            }
            if (cfg.apiUrl) {
                guiLenMayChu('Xoa', { id: key }, function (kq) {
                    if (kq.ok) { xongXoa(); } else { window.showToast(kq.thongBao || 'Không xóa được.'); }
                });
            } else {
                xongXoa();
            }
        }, 'Xóa ' + cfg.singular + '?', 'Xóa');
    }

    // ---------- Sự kiện ----------
    searchEl.addEventListener('input', function () { page = 1; render(); });
    if (filterEl) { filterEl.addEventListener('change', function () { page = 1; render(); }); }
    if (tabsEl) {
        tabsEl.addEventListener('click', function (e) {
            var b = e.target.closest('.seg-btn'); if (!b) { return; }
            tabsEl.querySelectorAll('.seg-btn').forEach(function (x) { x.classList.toggle('active', x === b); x.setAttribute('aria-selected', x === b); });
            tabValue = b.getAttribute('data-value'); page = 1; render();
        });
    }
    document.getElementById('crudReset').addEventListener('click', function () {
        searchEl.value = '';
        if (filterEl) { filterEl.value = ''; }
        if (tabsEl) { tabsEl.querySelector('.seg-btn').click(); } else { render(); }
    });
    if (addBtn) { addBtn.addEventListener('click', openAdd); }
    formEl.addEventListener('submit', save);

    bodyEl.addEventListener('click', function (e) {
        var btn = e.target.closest('button.crud-act'); if (!btn) { return; }
        var key = btn.closest('tr').getAttribute('data-key');
        if (btn.classList.contains('act-edit')) { openEdit(key); }
        if (btn.classList.contains('act-del')) { askDelete(key); }
    });
    pagerEl.addEventListener('click', function (e) {
        var b = e.target.closest('button[data-page]'); if (!b) { return; }
        page = parseInt(b.getAttribute('data-page'), 10); render();
    });

    buildHead();
    buildFilter();
    render();
});
