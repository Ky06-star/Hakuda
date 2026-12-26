// Biểu đồ ở trang Tổng quan (Areas/Admin/Views/Home/Index.cshtml).
// Hiện số liệu của từng ngày khi rê chuột hoặc chọn bằng phím Tab
(function () {
    var chart = document.getElementById('ov-chart'), tip = document.getElementById('ov-tip');
    if (!chart) return;
    function show(col) {
        tip.textContent = col.getAttribute('data-tip');
        tip.style.display = 'block';
        var x = col.offsetLeft + col.offsetWidth / 2 - tip.offsetWidth / 2;
        tip.style.left = Math.max(0, Math.min(x, chart.clientWidth - tip.offsetWidth)) + 'px';
        var bar = col.querySelector('.bar');
        tip.style.top = Math.max(0, chart.clientHeight - (bar ? bar.offsetHeight : 0) - tip.offsetHeight - 8) + 'px';
    }
    function hide() { tip.style.display = 'none'; }
    chart.querySelectorAll('.ov-col').forEach(function (col) {
        col.addEventListener('mouseenter', function () { show(col); });
        col.addEventListener('focus', function () { show(col); });
        col.addEventListener('blur', hide);
    });
    chart.addEventListener('mouseleave', hide);
})();
