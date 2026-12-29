/* =========================================================
   product-detail.js - Trang Chi tiết sản phẩm
   Nút tăng/giảm số lượng, giới hạn theo tồn kho, tạm tính thành tiền
   ========================================================= */
(function () {
    'use strict';
    var input = document.getElementById('soLuong');
    if (!input) { return; }
    var gia = parseFloat(document.getElementById('donGia').getAttribute('data-gia')) || 0;
    var tamTinh = document.getElementById('tamTinh');
    var msg = document.getElementById('qtyMsg');
    var min = parseInt(input.min, 10) || 1;
    var max = parseInt(input.max, 10) || 9999;
    var fmt = new Intl.NumberFormat('vi-VN');

    function update(v, fromTyping) {
        var n = parseInt(v, 10);
        if (isNaN(n) || n < min) { n = min; }
        var over = n > max;
        if (over) { n = max; }
        if (msg) { msg.hidden = !over; }
        if (!fromTyping || over) { input.value = n; }
        tamTinh.textContent = fmt.format(n * gia) + ' ₫';
    }

    document.querySelectorAll('[data-step]').forEach(function (b) {
        b.addEventListener('click', function () {
            update((parseInt(input.value, 10) || 0) + parseInt(b.getAttribute('data-step'), 10));
        });
    });
    input.addEventListener('input', function () { update(input.value, true); });
    input.addEventListener('change', function () { update(input.value); });
})();
