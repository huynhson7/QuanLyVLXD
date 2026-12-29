/* =========================================================
   hero.js - Banner động ở trang chủ
   - Tự chuyển slide khi thanh tiến trình chạy hết (data-interval, mili giây)
   - Dừng khi rê chuột / đặt focus vào banner, có nút tạm dừng
   - Chuyển bằng nút, phím mũi tên, vuốt trên điện thoại
   - Người dùng bật "giảm chuyển động" thì không tự chuyển
   ========================================================= */
(function () {
    'use strict';
    var hero = document.getElementById('hero');
    if (!hero) { return; }

    var slides = hero.querySelectorAll('.hero-slide');
    var tabs = hero.querySelectorAll('.hero-tab');
    var pauseBtn = hero.querySelector('[data-pause]');
    var ms = parseInt(hero.getAttribute('data-interval'), 10) || 6500;
    var reduce = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    var current = 0, userPaused = reduce;

    hero.style.setProperty('--hero-ms', ms + 'ms');

    function go(i) {
        i = (i + slides.length) % slides.length;
        slides.forEach(function (s, k) {
            var on = k === i;
            s.classList.toggle('is-active', on);
            s.setAttribute('aria-hidden', on ? 'false' : 'true');
            // Liên kết trong slide ẩn không nhận Tab
            s.querySelectorAll('a, button').forEach(function (el) { el.tabIndex = on ? 0 : -1; });
        });
        tabs.forEach(function (t, k) {
            // Gỡ rồi gắn lại class để thanh tiến trình chạy lại từ đầu
            t.classList.remove('is-active');
            if (k === i) { void t.offsetWidth; t.classList.add('is-active'); t.setAttribute('aria-current', 'true'); }
            else { t.removeAttribute('aria-current'); }
        });
        current = i;
    }

    // Khi thanh tiến trình của slide hiện tại chạy xong thì sang slide kế
    hero.addEventListener('animationend', function (e) {
        if (e.animationName === 'progress' && !userPaused) { go(current + 1); }
    });

    function setPaused(p) {
        userPaused = p;
        hero.classList.toggle('is-paused', p);
        if (pauseBtn) {
            pauseBtn.innerHTML = p ? '<i class="bi bi-play"></i>' : '<i class="bi bi-pause"></i>';
            pauseBtn.setAttribute('aria-label', p ? 'Tiếp tục tự chuyển' : 'Tạm dừng tự chuyển');
        }
    }
    setPaused(userPaused);

    hero.addEventListener('click', function (e) {
        var t = e.target.closest('[data-go],[data-prev],[data-next],[data-pause]');
        if (!t) { return; }
        if (t.hasAttribute('data-go')) { go(parseInt(t.getAttribute('data-go'), 10)); }
        else if (t.hasAttribute('data-prev')) { go(current - 1); }
        else if (t.hasAttribute('data-next')) { go(current + 1); }
        else { setPaused(!userPaused); }
    });

    // Dừng tạm khi rê chuột hoặc focus bàn phím vào banner
    hero.addEventListener('mouseenter', function () { hero.classList.add('is-paused'); });
    hero.addEventListener('mouseleave', function () { if (!userPaused) { hero.classList.remove('is-paused'); } });
    hero.addEventListener('focusin', function () { hero.classList.add('is-paused'); });
    hero.addEventListener('focusout', function () { if (!userPaused) { hero.classList.remove('is-paused'); } });

    hero.addEventListener('keydown', function (e) {
        if (e.key === 'ArrowLeft') { go(current - 1); }
        if (e.key === 'ArrowRight') { go(current + 1); }
    });

    // Vuốt trên điện thoại
    var x0 = null;
    hero.addEventListener('touchstart', function (e) { x0 = e.touches[0].clientX; }, { passive: true });
    hero.addEventListener('touchend', function (e) {
        if (x0 === null) { return; }
        var dx = e.changedTouches[0].clientX - x0;
        if (Math.abs(dx) > 50) { go(current + (dx < 0 ? 1 : -1)); }
        x0 = null;
    });

    // Tab trình duyệt bị ẩn thì dừng, quay lại thì chạy tiếp
    document.addEventListener('visibilitychange', function () {
        hero.classList.toggle('is-paused', document.hidden || userPaused);
    });

    go(0);
})();
