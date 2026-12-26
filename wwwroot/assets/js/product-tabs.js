// Trang chi tiết sản phẩm (Views/Product/Details.cshtml).
// Chuyển giữa hai thẻ "Mô tả sản phẩm" và "Đánh giá".
(function () {
    var box = document.querySelector('.product-tab');
    if (!box) { return; }
    var links = box.querySelectorAll('.tab-link');

    function open(link) {
        links.forEach(function (item) {
            var on = item === link;
            var content = box.querySelector(item.getAttribute('data-tab'));
            item.classList.toggle('active', on);
            item.setAttribute('aria-selected', on);
            // index.js của giao diện tự gắn thêm lớp "current" cho thẻ đầu tiên, bỏ đi để không lệch khoảng cách
            content.classList.remove('current');
            content.classList.toggle('active', on);
        });
    }

    links.forEach(function (link) {
        link.addEventListener('click', function () { open(link); });
        link.addEventListener('keydown', function (e) {
            if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); open(link); }
        });
    });

    // Sau khi gửi đánh giá, trang quay về #danh-gia thì mở sẵn thẻ Đánh giá.
    if (location.hash === '#danh-gia') { open(box.querySelector('[data-tab="#tab-2"]')); }
})();
