// Trình soạn thảo và nút chọn ảnh (Areas/Admin/Views/Shared/_Editors.cshtml).
$(function () {
    $('#Detail').summernote({ height: 350 });
});

// Mở hộp thoại chọn ảnh, gán đường dẫn vào ô #file_input
function openDialog() {
    var $box = $('<div id="elf-dialog"></div>');
    $box.dialog({
        title: 'Files', width: 900, height: 520, modal: true,
        close: function () { $(this).dialog('destroy').remove(); },
        open: function () {
            $(this).elfinder({
                url: '/Admin/el-finder-file-system/connector',
                height: 440,
                getFileCallback: function (file) {
                    var path = file.url;
                    try { path = new URL(file.url).pathname; } catch (e) { }
                    $('#file_input').val(path);
                    $box.dialog('close');
                },
                resizable: false
            }).elfinder('instance');
        }
    });
}
