/* =========================================================
   project.js - Dự án của tôi
   Lọc theo loại, tìm kiếm, sửa dự án "Mới tạo" trong ngăn kéo, hủy dự án.
   Lưu vào bảng DUAN qua Project/Sua và Order/Huy (chỉ dự án "Mới tạo").
   ========================================================= */
(function () {
    'use strict';
    var rows = Array.prototype.slice.call(document.querySelectorAll('.g-row.pj'));
    if (!rows.length) { return; }
    var $ = function (id) { return document.getElementById(id); };
    var cur = '', editing = null;

    // Số cột lưới tháng cho nền của trục
    var cols = document.querySelectorAll('.g-axis span').length || 12;
    document.querySelectorAll('.g-track').forEach(function (t) { t.style.setProperty('--cols', cols); });

    // Thanh quá ngắn thì ẩn chữ ngày (vẫn xem được khi rê chuột)
    document.querySelectorAll('.g-bar').forEach(function (b) { if (b.offsetWidth < 90) { b.classList.add('is-short'); } });

    function apply() {
        var q = $('pjSearch').value.trim().toLowerCase(), n = 0;
        rows.forEach(function (r) {
            var ok = (!cur || r.dataset.type === cur) && (!q || r.dataset.search.toLowerCase().indexOf(q) >= 0);
            r.classList.toggle('d-none', !ok); if (ok) { n++; }
        });
        $('pjEmpty').classList.toggle('d-none', n > 0);
        document.querySelector('.g-axis').classList.toggle('d-none', n === 0);
    }
    document.querySelectorAll('.seg-btn').forEach(function (b) {
        b.addEventListener('click', function () {
            document.querySelectorAll('.seg-btn').forEach(function (x) { x.classList.remove('is-on'); });
            b.classList.add('is-on'); cur = b.dataset.type; apply();
        });
    });
    $('pjSearch').addEventListener('input', apply);

    var drawer = bootstrap.Offcanvas.getOrCreateInstance($('pjDrawer'));
    document.addEventListener('click', function (e) {
        var row = e.target.closest('.g-row.pj'); if (!row) { return; }
        if (e.target.closest('.js-edit')) {
            editing = row;
            $('pjMa').textContent = row.dataset.ma;
            $('pjTen').value = row.dataset.ten; $('pjLoai').value = row.dataset.loai; $('pjDiaChi').value = row.dataset.diachi;
            $('pjBatDau').value = row.dataset.bd || ''; $('pjKetThuc').value = row.dataset.kt || '';
            document.querySelectorAll('#pjForm .is-invalid').forEach(function (x) { x.classList.remove('is-invalid'); });
            drawer.show();
        }
        if (e.target.closest('.js-cancel')) {
            window.confirmBox('Dự án ' + row.dataset.ma + ' sẽ chuyển sang trạng thái "Đã hủy" và không thể đặt tiếp.', function () {
                window.guiPost('/Order/Huy', { id: row.dataset.ma }).then(function (kq) {
                    if (!kq.ok) { window.showToast(kq.thongBao, false); return; }
                var st = row.querySelector('.pj-status');
                st.className = 'status status-dahuy pj-status'; st.textContent = 'Đã hủy';
                row.querySelector('.g-bar').className = 'g-bar status-dahuy';
                row.querySelectorAll('.js-edit,.js-cancel').forEach(function (b) { b.remove(); });
                row.classList.add('flash');
                window.showToast('Đã hủy dự án ' + row.dataset.ma + '.', false);
                });
            }, 'Hủy dự án?', 'Hủy dự án');
        }
    });

    $('pjForm').addEventListener('submit', function (e) {
        e.preventDefault();
        var ten = $('pjTen'), dc = $('pjDiaChi'), bd = $('pjBatDau'), kt = $('pjKetThuc'), bad = null;
        [ten, dc].forEach(function (x) { var no = !x.value.trim(); x.classList.toggle('is-invalid', no); if (no) { bad = bad || x; } });
        var sai = bd.value && kt.value && kt.value < bd.value; kt.classList.toggle('is-invalid', !!sai); if (sai) { bad = bad || kt; }
        if (bad) { bad.focus(); return; }
        var btn = $('pjSave'); btn.classList.add('is-loading');
        window.guiPost('/Project/Sua', {
            maDuAn: editing.dataset.ma, tenDuAn: ten.value.trim(), loaiDuAn: $('pjLoai').value,
            diaChiDuAn: dc.value.trim(), ngayBatDau: bd.value, ngayKetThuc: kt.value
        }).then(function (kq) {
            btn.classList.remove('is-loading');
            if (!kq.ok) { window.showToast(kq.thongBao, false); return; }
            editing.dataset.ten = ten.value.trim(); editing.dataset.diachi = dc.value.trim(); editing.dataset.loai = $('pjLoai').value;
            editing.dataset.bd = bd.value; editing.dataset.kt = kt.value;
            editing.querySelector('.pj-ten').textContent = ten.value.trim();
            editing.querySelector('.pj-diachi').textContent = dc.value.trim();
            drawer.hide(); editing.classList.add('flash');
            window.showToast(kq.thongBao, false);
            setTimeout(function () { location.reload(); }, 900);   // vẽ lại thanh thời gian theo ngày mới
        });
    });
})();
