// AI Asistan sohbeti (Views/Assistant/Index.cshtml)
// - sohbet gecmisi sadece bu dosyadaki "gecmis" dizisinde tutulur: sunucuda veya tarayici deposunda saklanmaz,
//   sayfa yenilenince silinir.
// - her gonderimde butun gecmis POST /Assistant/Chat'e gider: { messages: [ { role, text } ] }
//   sunucu Gemini'yi calistirir; Gemini araclari /mcp uzerinden kullanicinin kendi yetkisiyle cagirir.
// - cevap: { reply, toolsUsed } veya hata: { error }
(function () {
    var form = document.getElementById("sohbet-form");
    if (!form) return; // API anahtari yoksa sayfada sohbet formu yoktur

    var mesajlar = document.getElementById("sohbet-mesajlar");
    var bos = document.getElementById("sohbet-bos");
    var girdi = document.getElementById("sohbet-girdi");
    var gonderDugmesi = document.getElementById("sohbet-gonder");
    var yeniSohbetDugmesi = document.getElementById("yeni-sohbet");

    // [ValidateAntiForgeryToken] icin: formdaki gizli alanin degeri "RequestVerificationToken" basligiyla gider
    var antiforgeryToken = form.querySelector("input[name='__RequestVerificationToken']").value;

    var MAKS_MESAJ = 20; // sunucudaki sinirla ayni (AssistantController.MaxMessages)

    var gecmis = [];       // { role: "user" | "model", text: "..." }
    var bekliyor = false;  // cevap beklenirken yeni mesaj gonderilmez
    var yaziyorBalonu = null;

    // yeni balonu ekler ve mesaj alanini en alta kaydirir
    function satirEkle(satir) {
        mesajlar.appendChild(satir);
        mesajlar.scrollTop = mesajlar.scrollHeight;
    }

    // metin textContent ile yazilir (HTML olarak yorumlanmaz); satir sonlari CSS ile korunur
    function balon(sinif, metin) {
        var div = document.createElement("div");
        div.className = "balon " + sinif;
        div.textContent = metin;
        return div;
    }

    function kullaniciBalonuEkle(metin) {
        var satir = document.createElement("div");
        satir.className = "balon-satir balon-satir-kullanici";
        satir.appendChild(balon("balon-kullanici", metin));
        satirEkle(satir);
    }

    // asistan balonu + altinda kullanilan araclarin cipleri (ayni arac birden fazla cagrildiysa bir kez)
    function asistanBalonuEkle(metin, araclar) {
        var satir = document.createElement("div");
        satir.className = "balon-satir balon-satir-asistan";
        satir.appendChild(balon("balon-asistan", metin));

        var benzersiz = Array.from(new Set(araclar || []));
        if (benzersiz.length > 0) {
            var cipler = document.createElement("div");
            cipler.className = "arac-cipleri";
            benzersiz.forEach(function (ad) {
                var cip = document.createElement("span");
                cip.className = "arac-cipi";
                cip.title = "Kullanilan arac";
                var ikon = document.createElement("i");
                ikon.className = "bi bi-tools";
                cip.appendChild(ikon);
                cip.appendChild(document.createTextNode(" " + ad));
                cipler.appendChild(cip);
            });
            satir.appendChild(cipler);
        }
        satirEkle(satir);
    }

    function hataBalonuEkle(metin) {
        var satir = document.createElement("div");
        satir.className = "balon-satir balon-satir-asistan";
        satir.appendChild(balon("balon-hata", metin));
        satirEkle(satir);
    }

    // "Yaziyor..." gostergesi ve dugmelerin kilitlenmesi
    function beklemeAyarla(durum) {
        bekliyor = durum;
        gonderDugmesi.disabled = durum;
        yeniSohbetDugmesi.disabled = durum;

        if (durum) {
            var satir = document.createElement("div");
            satir.className = "balon-satir balon-satir-asistan";
            var div = balon("balon-asistan yaziyor", "Yaziyor");
            div.appendChild(document.createElement("span")); // uc nokta animasyonu (CSS)
            satir.appendChild(div);
            yaziyorBalonu = satir;
            satirEkle(satir);
        } else if (yaziyorBalonu) {
            yaziyorBalonu.remove();
            yaziyorBalonu = null;
        }
    }

    // kullaniciya gosterilecek hata (tarayicinin Ingilizce hata metni yerine)
    function kullaniciHatasi(mesaj) {
        var hata = new Error(mesaj);
        hata.kullaniciMesaji = mesaj;
        return hata;
    }

    function mesajGonder(metin) {
        metin = metin.trim();
        if (!metin || bekliyor) return;

        if (gecmis.length + 1 > MAKS_MESAJ) {
            hataBalonuEkle("Sohbet cok uzadi. \"Yeni sohbet\" ile yeniden baslayin.");
            return;
        }

        bos.hidden = true;
        kullaniciBalonuEkle(metin);
        gecmis.push({ role: "user", text: metin });
        girdi.value = "";
        beklemeAyarla(true);

        fetch(form.dataset.url, {
            method: "POST",
            headers: {
                "Content-Type": "application/json",
                "RequestVerificationToken": antiforgeryToken
            },
            body: JSON.stringify({ messages: gecmis })
        })
            .then(function (cevap) {
                // oturum dusmusse sunucu giris sayfasina yonlendirir: gelen JSON degil HTML olur
                var jsonMu = (cevap.headers.get("Content-Type") || "").indexOf("application/json") !== -1;
                if (!jsonMu) {
                    throw kullaniciHatasi("Oturumunuz sona ermis olabilir. Sayfayi yenileyip tekrar giris yapin.");
                }
                return cevap.json().then(function (veri) {
                    if (!cevap.ok) {
                        throw kullaniciHatasi(veri.error || "Bir hata olustu. Lutfen tekrar deneyin.");
                    }
                    return veri;
                });
            })
            .then(function (veri) {
                beklemeAyarla(false);
                gecmis.push({ role: "model", text: veri.reply });
                asistanBalonuEkle(veri.reply, veri.toolsUsed);
            })
            .catch(function (hata) {
                beklemeAyarla(false);
                // cevapsiz kalan soru gecmisten cikarilir ve tekrar denemek icin kutuya geri yazilir
                gecmis.pop();
                girdi.value = metin;
                hataBalonuEkle(hata.kullaniciMesaji || "Sunucuya ulasilamadi. Baglantinizi kontrol edip tekrar deneyin.");
            })
            .finally(function () {
                girdi.focus();
            });
    }

    // Enter veya Gonder: form gonderilir, sayfa yenilenmez
    form.addEventListener("submit", function (olay) {
        olay.preventDefault();
        mesajGonder(girdi.value);
    });

    // ornek soru dugmeleri: tiklaninca o soru gonderilir
    document.querySelectorAll(".ornek-soru").forEach(function (dugme) {
        dugme.addEventListener("click", function () {
            mesajGonder(dugme.dataset.soru);
        });
    });

    // Yeni sohbet: gecmis ve balonlar silinir, karsilama tekrar gorunur
    yeniSohbetDugmesi.addEventListener("click", function () {
        gecmis = [];
        mesajlar.querySelectorAll(".balon-satir").forEach(function (satir) { satir.remove(); });
        bos.hidden = false;
        girdi.value = "";
        girdi.focus();
    });
})();
