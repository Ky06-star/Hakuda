// Bộ ảnh ở trang chi tiết sản phẩm (Views/Product/Details.cshtml): ảnh lớn và cột ảnh nhỏ.
// Cột ảnh nhỏ hiện 4 ảnh, có mũi tên để xem các ảnh còn lại; bấm ảnh nhỏ thì ảnh lớn đổi theo.
(function () {
    if (!document.querySelector('.gallery-top') || !window.Swiper) { return; }

    var thumbs = new Swiper('.gallery-thumbs', {
        slidesPerView: 4,
        spaceBetween: 10,
        watchSlidesVisibility: true,
        watchSlidesProgress: true,
        watchOverflow: true,
        navigation: { nextEl: '.gallery-thumbs .swiper-button-next', prevEl: '.gallery-thumbs .swiper-button-prev' },
        breakpoints: { 992: { direction: 'vertical', slidesPerView: 4 } }   // màn hình nhỏ: ảnh nhỏ nằm ngang dưới ảnh lớn
    });

    new Swiper('.gallery-top', {
        spaceBetween: 10,
        thumbs: { swiper: thumbs }
    });
})();
