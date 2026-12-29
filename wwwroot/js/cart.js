/* =========================================================
   cart.js - Trang Giỏ hàng
   Tăng/giảm số lượng (không vượt tồn kho), xóa dòng có "Hoàn tác",
   tính lại thành tiền. Mọi thay đổi được lưu vào bảng Gio_Hang (Cart/CapNhat, Cart/Xoa, Cart/XoaTatCa).
   ========================================================= */
(function () {
    'use strict';
    var list = document.getElementById('cartList');
    if (!list) { return; }
    var tbody = list.querySelector('tbody');
    var fmt = new Intl.NumberFormat('vi-VN');
    var el = function (id) { return document.getElementById(id); };

    function clamp(v, min, max) { v = parseInt(v, 10); if (isNaN(v) || v < min) { return min; } return v > max ? max : v; }

    function recalc() {
        var rows = tbody.querySelectorAll('.cart-item');
        var sum = 0;
        rows.forEach(function (r, i) {
            var qty = parseInt(r.querySelector('.cart-qty-input').value, 10) || 1;
            var line = parseFloat(r.dataset.price) * qty;
            r.querySelector('.line-total').textContent = fmt.format(line);
            r.querySelector('.stt').textContent = String(i + 1).padStart(2, '0');
            sum += line;
        });
        el('sumSubtotal').textContent = fmt.format(sum) + ' ₫';
        el('sumTotal').textContent = fmt.format(sum) + ' ₫';
        el('cartCount').textContent = rows.length;
        el('sumLines').textContent = rows.length;
        if (window.showCartCount) { window.showCartCount(rows.length, false); }
        el('cartFilled').classList.toggle('d-none', rows.length === 0);
        el('cartEmpty').classList.toggle('d-none', rows.length !== 0);
    }

    // Lưu số lượng mới của một dòng (chờ người dùng ngừng bấm 0,4 giây rồi mới gửi)
    function luuSoLuong(row) {
        clearTimeout(row._hen);
        row._hen = setTimeout(function () {
            var input = row.querySelector('.cart-qty-input');
            window.guiPost('/Cart/CapNhat', { maSP: row.dataset.ma, soLuong: input.value }).then(function (kq) {
                if (!kq.ok) { window.showToast(kq.thongBao || 'Không lưu được số lượng.', false); return; }
                if (String(kq.soLuong) !== input.value) { input.value = kq.soLuong; recalc(); }
            });
        }, 400);
    }

    function flash(row) { row.classList.remove('flash'); void row.offsetWidth; row.classList.add('flash'); }

    tbody.addEventListener('click', function (e) {
        var row = e.target.closest('.cart-item'); if (!row) { return; }
        var input = row.querySelector('.cart-qty-input');
        var max = parseInt(input.max, 10) || 9999;
        if (e.target.closest('.js-minus')) { input.value = clamp(+input.value - 1, 1, max); recalc(); luuSoLuong(row); }
        else if (e.target.closest('.js-plus')) {
            if (+input.value >= max) { flash(row); window.showToast('Chỉ còn ' + fmt.format(max) + ' trong kho.', false); return; }
            input.value = clamp(+input.value + 1, 1, max); recalc(); luuSoLuong(row);
        }
        else if (e.target.closest('.js-remove')) { removeRow(row); }
    });

    // Nhớ số lượng cũ khi khách bấm vào ô số lượng
    tbody.addEventListener('focusin', function (e) {
        if (e.target.classList.contains('cart-qty-input')) { e.target.dataset.cu = e.target.value; }
    });
    // Nhập quá tồn kho: báo lỗi, giữ số lượng cũ, không tính lại tiền
    tbody.addEventListener('change', function (e) {
        var input = e.target;
        if (!input.classList.contains('cart-qty-input')) { return; }
        var max = parseInt(input.max, 10) || 9999;
        if (parseInt(input.value, 10) > max) {
            input.value = input.dataset.cu || 1;
            window.showToast('Trong kho chỉ còn ' + fmt.format(max) + ', vui lòng nhập số lượng nhỏ hơn hoặc bằng.', false);
            return;
        }
        input.value = clamp(input.value, 1, max);
        input.dataset.cu = input.value;
        recalc(); luuSoLuong(input.closest('.cart-item'));
    });

    // Xóa một dòng: hiện thông báo kèm nút "Hoàn tác" trong vài giây
    function removeRow(row) {
        var next = row.nextElementSibling;
        row.remove(); recalc();
        window.guiPost('/Cart/Xoa', { maSP: row.dataset.ma });
        var name = row.querySelector('.row-link').textContent;
        window.showToast('Đã xóa "' + name + '".', false);
        var t = el('siteToastText');
        var undo = document.createElement('button');
        undo.type = 'button'; undo.className = 'toast-undo'; undo.textContent = 'Hoàn tác';
        undo.addEventListener('click', function () {
            tbody.insertBefore(row, next && next.parentNode === tbody ? next : null);
            undo.remove(); recalc(); flash(row);
            window.guiPost('/Cart/CapNhat', { maSP: row.dataset.ma, soLuong: row.querySelector('.cart-qty-input').value });
        });
        t.appendChild(undo);
    }

    el('clearCart').addEventListener('click', function () {
        window.confirmBox('Toàn bộ vật tư trong giỏ sẽ bị xóa. Bạn chắc chắn chứ?', function () {
            window.guiPost('/Cart/XoaTatCa', {}).then(function (kq) {
                if (kq.ok) { tbody.innerHTML = ''; recalc(); } else { window.showToast(kq.thongBao, false); }
            });
        }, 'Xóa giỏ hàng?', 'Xóa tất cả');
    });
    recalc();
})();