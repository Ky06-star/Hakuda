// Trang giỏ hàng (Views/Cart/Index.cshtml): đổi số lượng thì tự cập nhật giỏ, không cần bấm thêm nút.
(function () {
    var list = document.querySelector('.ck-items');
    if (!list) return;

    // Trang tải lại sau khi cập nhật: giữ nguyên vị trí đang xem
    var saved = sessionStorage.getItem('ck-scroll');
    if (saved !== null) {
        sessionStorage.removeItem('ck-scroll');
        window.scrollTo(0, Number(saved));
    }

    list.querySelectorAll('.ck-qty').forEach(function (form) {
        var input = form.querySelector('input[name=quantity]');
        var minus = form.querySelector('[data-step="-1"]');
        var plus = form.querySelector('[data-step="1"]');
        var start = input.value;
        var max = Number(input.max) || 999;
        var timer = 0;

        function refresh() {
            minus.disabled = Number(input.value) <= 1;
            plus.disabled = Number(input.value) >= max;
        }

        function send() {
            clearTimeout(timer);
            if (input.value === start) return;
            sessionStorage.setItem('ck-scroll', String(window.scrollY));
            list.classList.add('busy');
            form.submit();
        }

        function change(value, wait) {
            input.value = String(Math.min(max, Math.max(1, Math.floor(value) || 1)));
            refresh();
            clearTimeout(timer);
            timer = setTimeout(send, wait);
        }

        minus.addEventListener('click', function () { change(Number(input.value) - 1, 600); });
        plus.addEventListener('click', function () { change(Number(input.value) + 1, 600); });
        input.addEventListener('change', function () { change(Number(input.value), 0); });
        form.addEventListener('submit', function (e) { e.preventDefault(); change(Number(input.value), 0); });
        refresh();
    });
})();
