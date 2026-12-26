// Phần đầu trang của mọi trang (Views/Shared/_Layout.cshtml): biến của giao diện mẫu và tải ảnh khi cuộn tới.
var Bizweb = Bizweb || {};
Bizweb.store = 'hakuda-hobby.mysapo.net';
Bizweb.id = 688580;
Bizweb.theme = {"id":1147474,"name":"Sudes Beauty","role":"main"};
Bizweb.template = 'index';
if(!Bizweb.fbEventId)  Bizweb.fbEventId = 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, function (c) {
var r = Math.random() * 16 | 0, v = c == 'x' ? r : (r & 0x3 | 0x8);
			return v.toString(16);
		});

(function () {
	function asyncLoad() {
		var urls = [];
		for (var i = 0; i < urls.length; i++) {
			var s = document.createElement('script');
			s.type = 'text/javascript';
			s.async = true;
			s.src = urls[i];
			var x = document.getElementsByTagName('script')[0];
			x.parentNode.insertBefore(s, x);
		}
	};
	window.attachEvent ? window.attachEvent('onload', asyncLoad) : window.addEventListener('load', asyncLoad, false);
})();

window.BizwebAnalytics = window.BizwebAnalytics || {};
window.BizwebAnalytics.meta = window.BizwebAnalytics.meta || {};
window.BizwebAnalytics.meta.currency = 'VND';
window.BizwebAnalytics.tracking_url = '/s';

var meta = {};


for (var attr in meta) {
window.BizwebAnalytics.meta[attr] = meta[attr];
}

$(document).ready(function ($) {
	awe_lazyloadImage();
});
function awe_lazyloadImage() {
	var ll = new LazyLoad({
		elements_selector: ".lazyload",
		load_delay: 100,
		threshold: 0
	});
} window.awe_lazyloadImage=awe_lazyloadImage;
