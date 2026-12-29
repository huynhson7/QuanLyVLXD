/* =========================================================
   site.js - JavaScript dùng chung cho phía khách hàng
   - Nút "Thêm vào giỏ" (.js-add-cart): ghi vào bảng Gio_Hang (Cart/Them), cập nhật số trên giỏ hàng
   - Mở/đóng menu trên điện thoại, phím "/" để tìm kiếm
   ========================================================= */
(function () {
    'use strict';

    var badge = document.getElementById('cartBadge');
    function showCount(n, bump) {
        if (!badge) { return; }
        badge.textContent = n;
        if (bump) { badge.classList.remove('bump'); void badge.offsetWidth; badge.classList.add('bump'); }
    }
    window.showCartCount = showCount;

    // Gửi yêu cầu POST kèm mã chống giả mạo, nhận về JSON { ok, thongBao, ... }
    window.guiPost = function (url, duLieu) {
        var fd = new FormData();
        Object.keys(duLieu || {}).forEach(function (k) { fd.append(k, duLieu[k]); });
        var t = document.querySelector('#afToken input[name="__RequestVerificationToken"]');
        if (t) { fd.append('__RequestVerificationToken', t.value); }
        return fetch(url, { method: 'POST', body: fd, credentials: 'same-origin' })
            .then(function (r) { if (!r.ok) { throw new Error('HTTP ' + r.status); } return r.json(); })
            .catch(function () { return { ok: false, thongBao: 'Không kết nối được máy chủ. Vui lòng thử lại.' }; });
    };

    // ----- Thông báo nhỏ -----
    var toast = document.getElementById('siteToast');
    var toastText = document.getElementById('siteToastText');
    var toastLink = document.getElementById('siteToastLink');
    var toastTimer;
    window.showToast = function (msg, showCartLink) {
        if (!toast) { return; }
        toastText.textContent = msg;
        if (toastLink) { toastLink.style.display = showCartLink === false ? 'none' : ''; }
        toast.classList.add('show');
        clearTimeout(toastTimer);
        toastTimer = setTimeout(function () { toast.classList.remove('show'); }, 2800);
    };

    // ----- Thêm vào giỏ (ghi vào bảng Gio_Hang) -----
    // Chưa đăng nhập: chuyển sang trang đăng nhập. Tài khoản nội bộ (quản trị, nhân viên) không đặt hàng.
    document.addEventListener('click', function (e) {
        var btn = e.target.closest('.js-add-cart');
        if (!btn || btn.disabled) { return; }
        e.preventDefault();

        var vaiTro = document.body.getAttribute('data-vai-tro');
        if (!vaiTro) {
            window.location.href = '/Account/Login?ReturnUrl=' + encodeURIComponent(location.pathname + location.search);
            return;
        }
        if (vaiTro !== 'khach') { window.showToast('Tài khoản nội bộ không đặt hàng. Hãy đăng nhập bằng tài khoản khách hàng.', false); return; }

        var qty = 1;
        var inputId = btn.getAttribute('data-qty-input');
        if (inputId) {
            var input = document.getElementById(inputId);
            qty = input ? (parseInt(input.value, 10) || 1) : 1;
        }

        btn.disabled = true;
        window.guiPost('/Cart/Them', { maSP: btn.getAttribute('data-ma'), soLuong: qty }).then(function (kq) {
            btn.disabled = false;
            if (!kq.ok) { window.showToast(kq.thongBao || 'Không thêm được vào giỏ.', false); return; }
            showCount(kq.soMatHang, true);
            btn.classList.add('done');
            var icon = btn.querySelector('i');
            var oldIcon = icon ? icon.className : '';
            if (icon) { icon.className = 'bi bi-check2'; }
            setTimeout(function () { btn.classList.remove('done'); if (icon) { icon.className = oldIcon; } }, 1400);
            window.showToast(kq.thongBao);
        });
    });

    // ----- Menu trên điện thoại -----
    var toggle = document.querySelector('.menu-toggle');
    var menu = document.getElementById('mainMenu');
    if (toggle && menu) {
        toggle.addEventListener('click', function () {
            var open = menu.classList.toggle('open');
            toggle.setAttribute('aria-expanded', open ? 'true' : 'false');
            toggle.querySelector('i').className = open ? 'bi bi-x-lg' : 'bi bi-list';
        });
    }

    // ----- Phím "/" để nhảy tới ô tìm kiếm -----
    var search = document.getElementById('siteSearch');
    document.addEventListener('keydown', function (e) {
        if (e.key !== '/' || !search) { return; }
        var tag = (document.activeElement && document.activeElement.tagName) || '';
        if (tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT') { return; }
        e.preventDefault();
        search.focus();
    });
})();

/* Hộp xác nhận dùng chung: confirmBox('Nội dung', function () { ... }, 'Tiêu đề', 'Chữ nút') */
window.confirmBox = function (text, onOk, title, okText) {
    var el = document.getElementById('confirmModal');
    if (!el || !window.bootstrap) { if (window.confirm(text)) { onOk(); } return; }
    document.getElementById('confirmText').textContent = text;
    document.getElementById('confirmTitle').textContent = title || 'Xác nhận';
    var ok = document.getElementById('confirmOk');
    ok.textContent = okText || 'Đồng ý';
    var modal = bootstrap.Modal.getOrCreateInstance(el);
    var fresh = ok.cloneNode(true);           // gỡ sự kiện cũ
    ok.parentNode.replaceChild(fresh, ok);
    fresh.addEventListener('click', function () { modal.hide(); onOk(); });
    modal.show();
};
