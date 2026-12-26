// Trang danh mục trên màn hình nhỏ: mở/đóng ngăn "Bộ lọc" (mức giá)
(function () {
    var button = document.getElementById('open-filters');
    var sidebar = document.querySelector('.dqdt-sidebar');
    var overlay = document.querySelector('.opacity_sidebar');
    if (!button || !sidebar || !overlay) return;

    function setOpen(open) {
        sidebar.classList.toggle('openf', open);
        overlay.classList.toggle('openf', open);
    }
    button.addEventListener('click', function () { setOpen(true); });
    overlay.addEventListener('click', function () { setOpen(false); });
    document.addEventListener('keydown', function (e) { if (e.key === 'Escape') setOpen(false); });
})();
