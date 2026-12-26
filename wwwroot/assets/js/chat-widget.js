// Khung chat tư vấn (Views/Shared/_ChatWidget.cshtml).
(function () {
    var btn = document.getElementById('hk-chat-btn');
    var box = document.getElementById('hk-chat-box');
    var msgs = document.getElementById('hk-chat-msgs');
    var form = document.getElementById('hk-chat-form');
    var input = document.getElementById('hk-chat-input');
    var send = document.getElementById('hk-chat-send');
    var history = [];

    function addMsg(role, text) {
        var div = document.createElement('div');
        div.className = 'hk-msg ' + (role === 'user' ? 'user' : 'bot');
        div.textContent = text;
        msgs.appendChild(div);
        msgs.scrollTop = msgs.scrollHeight;
        return div;
    }

    function addText(parent, className, text) {
        var span = document.createElement('span');
        span.className = className;
        span.textContent = text;
        parent.appendChild(span);
    }

    // Mỗi sản phẩm là một thẻ có ảnh; bấm vào thẻ là mở trang sản phẩm
    function addProducts(products) {
        var list = document.createElement('div');
        list.className = 'hk-prods';
        products.forEach(function (p) {
            if (!/^\/product\//.test(p.url)) return;
            var card = document.createElement('a');
            card.className = 'hk-prod';
            card.href = p.url;
            var img = document.createElement('img');
            img.alt = '';
            img.width = 72;
            img.height = 72;
            img.addEventListener('error', function () { img.style.visibility = 'hidden'; });
            img.src = p.image || '';
            card.appendChild(img);
            var info = document.createElement('span');
            info.className = 'hk-prod-info';
            addText(info, 'hk-prod-name', p.title);
            addText(info, 'hk-prod-price', p.price);
            addText(info, 'hk-prod-status', p.status);
            card.appendChild(info);
            list.appendChild(card);
        });
        msgs.appendChild(list);
    }

    function toggle(open) {
        box.classList.toggle('open', open);
        if (open) input.focus();
    }
    btn.addEventListener('click', function () { toggle(!box.classList.contains('open')); });
    document.getElementById('hk-chat-close').addEventListener('click', function () { toggle(false); });

    addMsg('assistant', 'Xin chào! Mình là trợ lý của HAKUDA. Bạn cần tư vấn mô hình, giá hay cách thanh toán nào?');

    form.addEventListener('submit', function (e) {
        e.preventDefault();
        var text = input.value.trim();
        if (!text || send.disabled) return;
        input.value = '';
        addMsg('user', text);
        history.push({ role: 'user', text: text });
        send.disabled = true;
        var wait = addMsg('assistant', 'Đang trả lời...');

        fetch('/api/chat', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ messages: history })
        })
        .then(function (r) {
            if (!r.ok) throw new Error('HTTP ' + r.status);
            return r.json();
        })
        .then(function (d) {
            msgs.removeChild(wait);
            var reply = d.reply || 'Xin lỗi, mình chưa trả lời được.';
            var products = d.products || [];
            var first = addMsg('assistant', reply);
            if (products.length) {
                addProducts(products);
                // Cuộn tới đầu câu trả lời, không cuộn quá xuống cuối danh sách
                msgs.scrollTop = first.offsetTop - msgs.offsetTop - 8;
                reply += ' (Đã hiện sản phẩm: Id ' + products.map(function (p) { return p.id; }).join(', ') + ')';
            }
            history.push({ role: 'assistant', text: reply });
        })
        .catch(function () {
            if (wait.parentNode) msgs.removeChild(wait);
            addMsg('assistant', 'Mất kết nối. Bạn thử lại sau nhé.');
            history.pop();
        })
        .finally(function () { send.disabled = false; input.focus(); });
    });
})();
