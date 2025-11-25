// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

// Örnek: Bootstrap Tooltip'lerini etkinleştirme (Eğer kullanılacaksa)
// document.addEventListener('DOMContentLoaded', function () {
//     var tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
//     var tooltipList = tooltipTriggerList.map(function (tooltipTriggerEl) {
//         return new bootstrap.Tooltip(tooltipTriggerEl);
//     });
// });

// Örnek: Sayfa yüklendiğinde TempData ile gelen alert'leri bir süre sonra otomatik kapatma
document.addEventListener('DOMContentLoaded', function () {
    const alerts = document.querySelectorAll('.alert-dismissible');
    alerts.forEach(function (alert) {
        // Sadece TempData ile gelen ve success veya info olanları 3-5 saniye sonra kapat
        if (alert.classList.contains('alert-success') || alert.classList.contains('alert-info')) {
            setTimeout(function () {
                // Eğer alert hala DOM'da ise kapat
                if (alert && alert.parentNode) {
                    var bsAlert = bootstrap.Alert.getInstance(alert);
                    if (bsAlert) {
                        bsAlert.close();
                    } else {
                        // Instance yoksa manuel kapat (nadiren olur)
                        alert.classList.remove('show');
                        setTimeout(() => { if (alert.parentNode) alert.parentNode.removeChild(alert); }, 150); // Transition süresi
                    }
                }
            }, 5000); // 5 saniye sonra
        }
    });
});

// Genel bir AJAX hata yakalama (Opsiyonel)
// $(document).ajaxError(function (event, jqxhr, settings, thrownError) {
//     console.error("AJAX Hatası:", thrownError, jqxhr.responseText);
//     // Kullanıcıya genel bir hata mesajı gösterilebilir
//     // alert('Sunucu ile iletişimde bir sorun oluştu. Lütfen daha sonra tekrar deneyin.');
// });