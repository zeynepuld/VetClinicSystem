// Ana sayfaya ozel kucuk betikler

// 1. Ekip Uyelerimiz: sol/sag oklar seridi bir kart genisligi kadar kaydirir.
//    Kartin bir kenara oturmasini CSS (scroll-snap) saglar. Seridin basinda sol ok, sonunda sag ok pasif olur.
(function () {
    var serit = document.getElementById("ekipSerit");
    if (!serit) return; // hic hekim yoksa serit yok

    var oklar = document.querySelectorAll(".ekip-ok");

    oklar.forEach(function (ok) {
        ok.addEventListener("click", function () {
            var kart = serit.querySelector(".ekip-kart");
            var bosluk = parseFloat(getComputedStyle(serit).columnGap) || 0;
            var yon = parseInt(ok.dataset.yon, 10); // -1 sola, 1 saga
            serit.scrollBy({ left: yon * (kart.offsetWidth + bosluk), behavior: "smooth" });
        });
    });

    function oklariGuncelle() {
        var son = serit.scrollWidth - serit.clientWidth - 2; // 2px pay: yuvarlama farklari
        // butun kartlar ekrana sigiyorsa (kaydirilacak bir sey yoksa) oklar gizlenir
        oklar.forEach(function (ok) { ok.hidden = son <= 0; });
        document.querySelector(".ekip-ok-sol").disabled = serit.scrollLeft <= 2;
        document.querySelector(".ekip-ok-sag").disabled = serit.scrollLeft >= son;
    }

    serit.addEventListener("scroll", oklariGuncelle, { passive: true });
    window.addEventListener("resize", oklariGuncelle);
    oklariGuncelle();
})();

// 2. Ust menu: sayfa kaydirildikca ekranda olan bolumun baglantisi (Hizmetler, Ekibimiz, Iletisim) vurgulanir.
//    Hicbir bolume gelinmediyse "Ana Sayfa" vurgulu kalir. (Giris yapmis kullanicinin menusunde bu baglantilar yok.)
(function () {
    var baglantilar = document.querySelectorAll(".menu-grubu .nav-link");
    var bolumler = ["hizmetler", "ekibimiz", "iletisim"]
        .map(function (id) { return document.getElementById(id); })
        .filter(Boolean);
    if (!bolumler.length) return;

    function guncelle() {
        var aktif = ""; // "" = Ana Sayfa
        bolumler.forEach(function (bolum) {
            // bolumun basi sabit menunun altina geldiyse o bolumdeyiz
            if (bolum.getBoundingClientRect().top <= 140) aktif = bolum.id;
        });
        // sayfanin en altindaysak son bolum (Iletisim) kisa oldugu icin yukari kadar cikamaz
        if (window.innerHeight + window.scrollY >= document.documentElement.scrollHeight - 2) {
            aktif = bolumler[bolumler.length - 1].id;
        }

        baglantilar.forEach(function (link) {
            var hedef = new URL(link.href).hash.slice(1); // "/#hizmetler" -> "hizmetler", "/" -> ""
            var anaSayfaLinki = new URL(link.href).pathname === "/" && hedef === "";
            if (hedef || anaSayfaLinki) {
                link.classList.toggle("active", hedef === aktif);
            }
        });
    }

    window.addEventListener("scroll", guncelle, { passive: true });
    guncelle();
})();
