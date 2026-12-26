// Ảnh sản phẩm ở trang sửa sản phẩm (Areas/Admin/Views/Products/Edit.cshtml).
// Mở thư viện file (elFinder); chọn xong sẽ điền đường dẫn vào form rồi gửi đi
function pickAndSubmit(formId) {
    var $box = $('<div></div>');
    $box.dialog({
        title: 'Chọn ảnh', width: 900, height: 520, modal: true,
        close: function () { $(this).dialog('destroy').remove(); },
        open: function () {
            $(this).elfinder({
                url: '/Admin/el-finder-file-system/connector',
                height: 440,
                resizable: false,
                getFileCallback: function (file) {
                    var path = file.url;
                    try { path = new URL(file.url).pathname; } catch (e) { }
                    var f = document.getElementById(formId);
                    f.querySelector('input[name=imagePath]').value = path;
                    $box.dialog('close');
                    f.submit();
                }
            });
        }
    });
}
