// Butun sayfalarda calisan kucuk betikler (ust menu)

// 1. Tema dugmeleri: tiklanan temayi <html data-bs-theme> uzerine yazar ve localStorage'a kaydeder.
//    Sayfa acilirken kayitli tema, _Layout'taki <head> betigiyle (yanip sonme olmadan) uygulanir.
document.querySelectorAll("[data-tema]").forEach(function (dugme) {
    dugme.addEventListener("click", function () {
        var tema = dugme.dataset.tema; // "light" veya "dark"
        document.documentElement.setAttribute("data-bs-theme", tema);
        localStorage.setItem("tema", tema);
    });
});

// 2. Dil dugmesi: simdilik sadece TR / EN yazisini degistirir (dil ozelligi sonraki asamada)
var dilDugmesi = document.getElementById("dilBtn");
if (dilDugmesi) {
    dilDugmesi.addEventListener("click", function () {
        var yazi = dilDugmesi.querySelector("span");
        yazi.textContent = yazi.textContent === "TR" ? "EN" : "TR";
    });
}

// 3. Dar ekranda hamburger menu acikken bir bolume (#hizmetler gibi) tiklaninca menu kapansin
document.querySelectorAll("#anaMenu a[href*='#']:not([data-bs-toggle])").forEach(function (baglanti) {
    baglanti.addEventListener("click", function () {
        var menu = document.getElementById("anaMenu");
        if (menu.classList.contains("show")) {
            bootstrap.Collapse.getOrCreateInstance(menu).hide();
        }
    });
});
