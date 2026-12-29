/* admin-revenue.js - biểu đồ doanh thu: cột năm đang xem, đường năm trước; chuyển theo quý / theo tháng */
(function () {
    var el = document.getElementById('revData');
    var canvas = document.getElementById('revChart');
    if (!el || !canvas || !window.Chart) { return; }
    var d = JSON.parse(el.textContent);
    var css = getComputedStyle(document.documentElement);
    var c = function (n) { return css.getPropertyValue(n).trim(); };
    var reduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    var tr = function (v) { return (v / 1e6).toLocaleString('vi-VN', { maximumFractionDigits: 1 }) + ' tr'; };
    var nhan = {
        quy: ['Quý 1', 'Quý 2', 'Quý 3', 'Quý 4'],
        thang: ['T1', 'T2', 'T3', 'T4', 'T5', 'T6', 'T7', 'T8', 'T9', 'T10', 'T11', 'T12']
    };

    Chart.defaults.font.family = c('--font-sans');
    Chart.defaults.color = c('--c-muted');

    function datasets(mode) {
        var nay = mode === 'quy' ? d.quy : d.thang;
        var truoc = mode === 'quy' ? d.quyTruoc : d.thangTruoc;
        var mauCot = nay.map(function (_, i) { return mode === 'quy' && i + 1 === d.quyDangChay ? 'rgba(45,74,62,.45)' : c('--c-primary'); });
        var ds = [{ type: 'bar', label: 'Năm ' + d.nam, data: nay, backgroundColor: mauCot, borderRadius: 4, maxBarThickness: mode === 'quy' ? 56 : 28, order: 2 }];
        if (truoc) {
            ds.push({ type: 'line', label: 'Năm ' + d.namTruoc, data: truoc, borderColor: c('--c-secondary'), backgroundColor: c('--c-secondary'),
                      borderWidth: 2, pointRadius: 3, pointHoverRadius: 5, tension: .3, order: 1 });
        }
        return ds;
    }

    var chart = new Chart(canvas, {
        data: { labels: nhan.quy, datasets: datasets('quy') },
        options: {
            responsive: true, maintainAspectRatio: false, animation: reduce ? false : { duration: 500 },
            interaction: { mode: 'index', intersect: false },
            plugins: {
                legend: { display: false },
                tooltip: { backgroundColor: c('--c-heading'), padding: 10, cornerRadius: 6,
                    callbacks: { label: function (x) { return ' ' + x.dataset.label + ': ' + (x.raw === null ? 'chưa có' : x.raw.toLocaleString('vi-VN') + ' ₫'); } } }
            },
            scales: {
                x: { grid: { display: false }, border: { color: c('--c-border') } },
                y: { beginAtZero: true, grid: { color: c('--c-border') }, border: { display: false },
                     ticks: { callback: tr, font: { family: c('--font-mono'), size: 11 } } }
            }
        }
    });

    var seg = document.getElementById('revMode');
    seg.addEventListener('click', function (e) {
        var b = e.target.closest('.seg-btn'); if (!b) { return; }
        seg.querySelectorAll('.seg-btn').forEach(function (x) { x.classList.toggle('active', x === b); x.setAttribute('aria-selected', x === b); });
        var mode = b.getAttribute('data-mode');
        chart.data.labels = nhan[mode];
        chart.data.datasets = datasets(mode);
        chart.update();
    });
})();
