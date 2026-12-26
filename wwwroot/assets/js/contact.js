// Trang liên hệ (Views/Contact/Index.cshtml).
// Bài thực hành 12: gửi liên hệ bằng AJAX tới /lien-he/gui
function sendContact(form) {
    var data = new FormData(form);
    fetch('/lien-he/gui', { method: 'POST', body: data })
        .then(function (r) { return r.json(); })
        .then(function (res) {
            if (res.status) { alert('Gửi thành công'); form.reset(); }
            else { alert(res.message || 'Gửi không thành công'); }
        })
        .catch(function () { alert('Gửi không thành công'); });
    return false;
}
