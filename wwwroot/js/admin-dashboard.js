/* admin-dashboard.js - biểu đồ cột doanh thu theo quý: năm nay so với năm trước */
(function () {
    var el = document.getElementById('dashData');
    var canvas = document.getElementById('quarterChart');
    if (!el || !canvas || !window.Chart) { return; }
    var d = JSON.parse(el.textContent);
    var css = getComputedStyle(document.documentElement);
    var c = function (n) { return css.getPropertyValue(n).trim(); };
    var reduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    var tr = function (v) { return (v / 1e6).toLocaleString('vi-VN', { maximumFractionDigits: 1 }) + ' tr'; };

    // Quý chưa tới của năm nay: không vẽ
    var nay = d.giaTriNay.map(function (v, i) { return i + 1 > d.quyHienTai ? null : v; });

    Chart.defaults.font.family = c('--font-sans');
    Chart.defaults.color = c('--c-muted');
    new Chart(canvas, {
        type: 'bar',
        data: {
            labels: d.nhan,
            datasets: [
                { label: String(d.namNay), data: nay, backgroundColor: d.nhan.map(function (_, i) { return i + 1 === d.quyHienTai ? 'rgba(45,74,62,.45)' : c('--c-primary'); }), borderRadius: 4, maxBarThickness: 44 },
                { label: String(d.namTruoc), data: d.giaTriTruoc, backgroundColor: c('--c-border-strong'), borderRadius: 4, maxBarThickness: 44 }
            ]
        },
        options: {
            responsive: true, maintainAspectRatio: false, animation: reduce ? false : { duration: 600 },
            plugins: {
                legend: { display: false },
                tooltip: {
                    backgroundColor: c('--c-heading'), padding: 10, cornerRadius: 6,
                    callbacks: { label: function (x) { return ' ' + x.dataset.label + ': ' + (x.raw === null ? 'chưa có' : x.raw.toLocaleString('vi-VN') + ' ₫'); } }
                }
            },
            scales: {
                x: { grid: { display: false }, border: { color: c('--c-border') } },
                y: { beginAtZero: true, grid: { color: c('--c-border') }, border: { display: false },
                     ticks: { callback: function (v) { return tr(v); }, font: { family: c('--font-mono'), size: 11 } } }
            }
        }
    });
})();
