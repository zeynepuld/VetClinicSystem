// Fotograf yukleme alani icin istemci dogrulamasi (jQuery Validation).
// Kurallar ve mesajlar sunucudaki ImageFileAttribute'un yazdigi data-val-* niteliklerinden gelir:
//   data-val-resimturu-uzantilar=".jpg,.jpeg,.png,.webp"   data-val-resimboyutu-maxbayt="2097152"
// _ValidationScriptsPartial'dan SONRA yuklenmelidir.
(function ($) {
    // 1. dosya turu: secilen dosyanin uzantisi listede mi?
    $.validator.addMethod("resimturu", function (value, element, uzantilar) {
        var dosya = element.files && element.files[0];
        if (!dosya) return true; // dosya secilmemis: zorunlu degil
        var ad = dosya.name.toLowerCase();
        return uzantilar.split(",").some(function (u) { return ad.endsWith(u); });
    });

    // 2. dosya boyutu: en fazla maxbayt
    $.validator.addMethod("resimboyutu", function (value, element, maxBayt) {
        var dosya = element.files && element.files[0];
        return !dosya || dosya.size <= parseInt(maxBayt, 10);
    });

    // data-val-* niteliklerini yukaridaki kurallara baglar
    $.validator.unobtrusive.adapters.addSingleVal("resimturu", "uzantilar");
    $.validator.unobtrusive.adapters.addSingleVal("resimboyutu", "maxbayt");
})(jQuery);
