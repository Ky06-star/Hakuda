// Nút Liên hệ ở góc màn hình (Views/Shared/_Layout.cshtml).
$('.addThis_iconContact .item-contact,.addThis_listSharing .addThis_close').on('click', function(e){
	if($('.addThis_listSharing').hasClass('active')){
		$('.addThis_listSharing').removeClass('active');
		$('.addThis_listSharing').fadeOut(150);
	}
	else{
		$('.addThis_listSharing').fadeIn(100);
		$('.addThis_listSharing').addClass('active');
	}
});
