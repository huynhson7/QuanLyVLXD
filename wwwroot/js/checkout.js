/* =========================================================
   checkout.js - Trang Đặt hàng (lập dự án)
   Kiểm tra dữ liệu trước khi gửi, tính số ngày thi công, đếm ký tự ghi chú.
   Máy chủ (POST Order/Checkout) tạo DUAN + Chi_Tiet_Du_An rồi xóa các dòng đã đặt khỏi Gio_Hang.
   ========================================================= */
(function () {
    'use strict';
    var form = document.getElementById('checkoutForm');
    if (!form) { return; }
    var $ = function (id) { return document.getElementById(id); };
    var ten = $('TenDuAn'), diaChi = $('DiaChiDuAn'), bd = $('NgayBatDau'), kt = $('NgayKetThuc'), moTa = $('MoTa');

    function soNgay() {
        var out = $('soNgay');
        if (bd.value && kt.value) {
            var d = (new Date(kt.value) - new Date(bd.value)) / 86400000 + 1;
            out.textContent = d > 0 ? d : '!';
            kt.classList.toggle('is-invalid', d <= 0);
        } else { out.textContent = '–'; kt.classList.remove('is-invalid'); }
        if (bd.value) { kt.min = bd.value; }
    }
    bd.addEventListener('change', soNgay); kt.addEventListener('change', soNgay);
    moTa.addEventListener('input', function () { $('demKyTu').textContent = moTa.value.length; });
    [ten, diaChi].forEach(function (el) { el.addEventListener('input', function () { el.classList.remove('is-invalid'); }); });

    form.addEventListener('submit', function (e) {
        var bad = null;
        [ten, diaChi].forEach(function (el) { if (!el.value.trim()) { el.classList.add('is-invalid'); bad = bad || el; } });
        if (bd.value && kt.value && kt.value < bd.value) { kt.classList.add('is-invalid'); bad = bad || kt; }
        if (bad) { e.preventDefault(); bad.focus(); return; }
        $('btnDat').classList.add('is-loading');   // trạng thái đang gửi
        $('btnDat').disabled = true;
    });
})();
