// Trang thanh toán (Views/Cart/Checkout.cshtml): đổi ghi chú theo phương thức thanh toán.
(function () {
    var cards = document.querySelectorAll('.pay-card');
    var note = document.getElementById('pay-note');
    var total = note.getAttribute('data-total');
    var submit = document.getElementById('pay-submit');
    function refresh() {
        var method = document.querySelector('input[name=paymentMethod]:checked').value;
        cards.forEach(function (c) { c.classList.toggle('active', c.getAttribute('data-method') === method); });
        note.innerHTML = method === 'BANK'
            ? 'Bước tiếp theo, bạn quét mã QR để chuyển khoản <b>' + total + '₫</b>. Đơn chỉ được đặt thành công khi shop nhận được tiền.'
            : 'Bạn sẽ thanh toán <b>' + total + '₫</b> cho nhân viên giao hàng khi nhận hàng.';
        submit.textContent = method === 'BANK' ? 'Tiếp tục quét mã QR' : 'Đặt hàng';
    }
    cards.forEach(function (c) { c.addEventListener('change', refresh); });
    window.addEventListener('pageshow', refresh);   // khi bấm Back, trình duyệt khôi phục lựa chọn cũ
    refresh();
})();
