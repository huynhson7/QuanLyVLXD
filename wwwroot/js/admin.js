/* admin.js - dùng chung cho khu quản trị: thanh bên trên điện thoại, thông báo nhỏ, hộp xác nhận */
(function () {
    var body = document.body;
    var sidebar = document.getElementById('adminSidebar');
    function openSidebar() { body.classList.add('sidebar-open'); }
    function closeSidebar() { body.classList.remove('sidebar-open'); }

    var t = document.getElementById('sidebarToggle'); if (t) t.addEventListener('click', openSidebar);
    var c = document.getElementById('sidebarClose'); if (c) c.addEventListener('click', closeSidebar);
    var b = document.getElementById('sidebarBackdrop'); if (b) b.addEventListener('click', closeSidebar);
    document.addEventListener('keydown', function (e) { if (e.key === 'Escape') closeSidebar(); });
    window.addEventListener('resize', function () { if (window.innerWidth >= 992) closeSidebar(); });

    // Thông báo nhỏ góc phải dưới
    var toast = document.getElementById('siteToast'), toastText = document.getElementById('siteToastText'), timer;
    window.showToast = function (msg) {
        if (!toast) return;
        toastText.textContent = msg;
        toast.classList.add('show');
        clearTimeout(timer);
        timer = setTimeout(function () { toast.classList.remove('show'); }, 2800);
    };

    // Hộp xác nhận: confirmBox('Nội dung', function () { ... }, 'Tiêu đề', 'Chữ nút')
    window.confirmBox = function (text, onOk, title, okText) {
        var el = document.getElementById('confirmModal');
        document.getElementById('confirmText').textContent = text;
        document.getElementById('confirmTitle').textContent = title || 'Xác nhận';
        var ok = document.getElementById('confirmOk');
        var fresh = ok.cloneNode(true);
        fresh.textContent = okText || 'Đồng ý';
        ok.parentNode.replaceChild(fresh, ok);
        var modal = bootstrap.Modal.getOrCreateInstance(el);
        fresh.addEventListener('click', function () { modal.hide(); onOk(); });
        modal.show();
    };
})();
