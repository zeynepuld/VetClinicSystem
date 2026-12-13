// jQuery Validation sayilari varsayilan olarak 1250.50 biciminde bekler.
// Sunucu tr-TR kulturunde calistigi icin istemci de Turkce bicimi kullanmali:
// binlik ayraci nokta (1.250), ondalik ayraci virgul (1250,50 veya 1.250,50).
// Bu dosya number ve range kurallarini bu bicime gore yeniden tanimlar.
// _ValidationScriptsPartial icinde iki dogrulama kutuphanesinden SONRA yuklenmelidir.
(function ($) {
    // Turkce bicimdeki metni sayiya cevirir, bicim gecersizse NaN doner
    // gecerli: 120  120,50  1250,50  1.250,50  -5,5
    // gecersiz: 12.50 (nokta sadece 3'lu binlik gruplarinda olabilir)  1,2,3  abc
    function parseTurkishNumber(value) {
        value = String(value).trim();
        if (!/^-?(\d+|\d{1,3}(\.\d{3})+)(,\d+)?$/.test(value)) {
            return NaN;
        }
        return parseFloat(value.replace(/\./g, "").replace(",", "."));
    }

    // "sayi olmalidir" kurali
    $.validator.methods.number = function (value, element) {
        return this.optional(element) || !isNaN(parseTurkishNumber(value));
    };

    // "{min} ile {max} arasinda olmalidir" kurali
    // param[0] ve param[1] sunucudan noktali (invariant) bicimde gelir: "0", "100000"
    $.validator.methods.range = function (value, element, param) {
        var number = parseTurkishNumber(value);
        return this.optional(element) ||
            (!isNaN(number) && number >= parseFloat(param[0]) && number <= parseFloat(param[1]));
    };
})(jQuery);
