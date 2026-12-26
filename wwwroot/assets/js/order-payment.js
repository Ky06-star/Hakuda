// Trang quét mã QR (Views/Order/Details.cshtml): cứ 5 giây hỏi xem shop đã xác nhận nhận tiền chưa.
(function () {
    var box = document.getElementById('pay-wait');
    if (!box) return;
    function check() {
        if (document.hidden) return;
        fetch(box.getAttribute('data-url'), { cache: 'no-store' })
            .then(function (r) { return r.ok ? r.json() : null; })
            .then(function (s) {
                if (!s || s.waiting) return;
                if (s.paid) location.replace(box.getAttribute('data-done'));
                else location.reload();
            })
            .catch(function () { /* mất mạng tạm thời: lần sau hỏi lại */ });
    }
    setInterval(check, 5000);
    document.addEventListener('visibilitychange', check);
})();

// Nút "Sao chép" mã đơn hàng (nội dung chuyển khoản).
(function () {
    document.querySelectorAll('.ck-copy').forEach(function (button) {
        if (!navigator.clipboard) { button.hidden = true; return; }
        button.addEventListener('click', function () {
            navigator.clipboard.writeText(button.getAttribute('data-copy')).then(function () {
                button.textContent = 'Đã chép';
                setTimeout(function () { button.textContent = 'Sao chép'; }, 2000);
            }).catch(function () { /* trình duyệt không cho phép: khách tự chép tay */ });
        });
    });
})();
