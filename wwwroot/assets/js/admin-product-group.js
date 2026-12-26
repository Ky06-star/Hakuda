// Form sản phẩm: chọn một ô nhóm hàng thì các ô còn lại chuyển sang "Không thuộc" (Areas/Admin/Views/Products/_ProductGroup.cshtml).
$(function () {
    var $kit = $('#Group_ModelKit'), $selects = $('select.js-group'), none = $kit.data('none');

    function keepOnly(field) {
        if (field !== $kit[0]) $kit.val(none);
        $selects.not(field).val('0');
    }

    $selects.on('change', function () {
        if (this.value > 0) keepOnly(this);
    });

    $kit.on('change', function () {
        var text = $.trim(this.value);
        if (text && text !== none) keepOnly(this);
    }).on('focus', function () {
        // Xoá chữ "Không thuộc" để danh sách gợi ý hiện đủ, rời ô mà không nhập gì thì điền lại
        if (this.value === none) $(this).val('').data('restore', true);
    }).on('blur', function () {
        if (!$.trim(this.value) && $(this).data('restore')) $(this).val(none);
        $(this).data('restore', false);
    });
});
