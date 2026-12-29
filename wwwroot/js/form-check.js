// Kiểm tra form phía trình duyệt (form có class js-validate) + hiện/ẩn mật khẩu
document.querySelectorAll('.pw-toggle').forEach(function (btn) {
    btn.addEventListener('click', function () {
        var input = btn.parentElement.querySelector('input');
        var hien = input.type === 'password';
        input.type = hien ? 'text' : 'password';
        btn.setAttribute('aria-label', hien ? 'Ẩn mật khẩu' : 'Hiện mật khẩu');
        btn.querySelector('i').className = hien ? 'bi bi-eye-slash' : 'bi bi-eye';
    });
});

// Thanh độ mạnh mật khẩu (đơn giản: độ dài, có số, có chữ hoa/ký tự đặc biệt)
document.querySelectorAll('.pw-meter').forEach(function (meter) {
    var input = meter.parentElement.querySelector('input[type=password], input[name=MatKhau]');
    input.addEventListener('input', function () {
        var v = input.value, diem = 0;
        if (v.length >= 6) diem++;
        if (/[0-9]/.test(v) && v.length >= 8) diem++;
        if (/[A-Z]/.test(v) || /[^A-Za-z0-9]/.test(v)) diem++;
        meter.dataset.level = v ? Math.max(1, diem) : 0;
    });
});

function kiemTra(input) {
    var ok = input.checkValidity();
    if (ok && input.dataset.match) {
        ok = input.value === document.getElementById(input.dataset.match).value;
    }
    var field = input.closest('.field');
    if (field) field.classList.toggle('is-invalid', !ok);
    return ok;
}

document.querySelectorAll('.js-validate').forEach(function (form) {
    var inputs = form.querySelectorAll('input[required], input[pattern], input[type=email], input[data-match], textarea[required]');
    inputs.forEach(function (i) {
        i.addEventListener('blur', function () { if (i.value) kiemTra(i); });
        i.addEventListener('input', function () { if (i.closest('.field.is-invalid')) kiemTra(i); });
    });
    form.addEventListener('submit', function (e) {
        var dau = null;
        inputs.forEach(function (i) { if (!kiemTra(i) && !dau) dau = i; });
        if (dau) { e.preventDefault(); dau.focus(); return; }
        var btn = form.querySelector('button[type=submit]');
        btn.classList.add('is-loading'); btn.disabled = true;
    });
});
