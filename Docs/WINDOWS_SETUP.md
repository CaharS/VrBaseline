# Windows Test Makinesi Kurulumu

Hedef: Mac'te push edilen projeyi Windows'ta çekip Unity Play mode'da SteamVR + Steam Link üzerinden Quest 2'de görmek (Faz 0 kabul testi).

## 1. Bir kerelik kurulum

### Git
- [ ] **Git for Windows** kur (içinde Git LFS de geliyor). Kurulumda satır sonu seçeneği: *"Checkout Windows-style, commit Unix-style"* (varsayılan) kalabilir; repodaki `.gitattributes` zaten kuralları belirliyor.
- [ ] Komut satırında bir kere: `git lfs install`
- [ ] Repoyu klonla: `git clone https://github.com/CaharS/VrBaseline.git`
- [ ] Klonladıktan sonra: `git lfs pull` (LFS dosyaları eksik inmişse)

### Unity
- [ ] **Unity Hub** + Unity **`6000.3.27f2`**. Birebir bu sürüm olmalı; farklı sürüm açılırsa proje yükseltilir ve Mac ile çakışır.
- [ ] Modül: sadece editör ile Play mode için ek modül gerekmez. Windows için `.exe` build almak istenirse **Windows Build Support (IL2CPP)** + Visual Studio'nun *"Desktop development with C++"* bileşeni gerekir (projede Standalone backend'i IL2CPP).
- [ ] İlk açılış uzun sürer (`Library/` sıfırdan oluşur). Sonraki açılışlar hızlıdır.
- [ ] Unity sürümü yükseltme / "upgrade" önerisi çıkarsa **kabul etme**.

### SteamVR ve Steam Link
- [ ] PC'ye **Steam** ve **SteamVR** kur.
- [ ] SteamVR → Settings → OpenXR → **"Set SteamVR as OpenXR Runtime"**. Meta Quest Link (Oculus) uygulaması kuruluysa runtime'ı o kapmış olabilir; Unity SteamVR'ı görmezse ilk bakılacak yer burası.
- [ ] Quest 2'ye Meta mağazasından **Steam Link** uygulamasını kur.
- [ ] Ağ: PC kabloyla modeme/router'a bağlı, Quest 5 GHz veya Wi‑Fi 6 ağda. Aynı ağda olmalılar.
- [ ] Quest 2 ve kontrolcülerin güncel olsun; SteamVR'da kontrolcüler "Oculus Touch" olarak görünür.

## 2. Her test döngüsü

1. Mac'te değişiklik push edildi.
2. Windows'ta: `git pull` (gerekirse `git lfs pull`).
3. Unity'de projeyi aç / odağa al, import'un bitmesini bekle. Konsolda kırmızı hata olmamalı.
4. Quest 2'de Steam Link'i aç, PC'ye bağlan → SteamVR ortamı gözlükte görünmeli.
5. Unity'de `Assets/_Project/Scenes/Core.unity` açıkken **Play**.

## 3. Faz 0 kabul testi

- [ ] Play'e basınca görüntü gözlüğe geçiyor (SteamVR ana ortamından Unity sahnesine).
- [ ] Zemin doğru yükseklikte; kafa hareketi ve dönme doğal, kayma/titreme yok.
- [ ] İki kontrolcü de görünüyor ve elle birlikte hareket ediyor.
- [ ] Monitördeki Game penceresinde de görüntü var.
- [ ] Kare hızı akıcı (SteamVR'ın performans grafiğinde kırmızı yok).

Bir madde tutmazsa: Unity konsolundaki hatayı ve SteamVR'ın gösterdiği uyarıyı (ekran görüntüsü ya da metin) Mac tarafına getir.

## Sık sorunlar

| Belirti | Olası neden |
|---|---|
| Play'e basınca gözlükte bir şey değişmiyor | OpenXR runtime SteamVR değil; SteamVR açık değil; Steam Link bağlı değil |
| Konsolda "OpenXR runtime not found" benzeri hata | SteamVR OpenXR runtime olarak ayarlanmamış |
| Kontrolcüler görünmüyor | Kontrolcüler uyku modunda; SteamVR'da kontrolcüler bağlı görünmüyor |
| Görüntü takılıyor / bloklu | Ağ: PC kablosuz bağlı veya Quest 2.4 GHz'de; Steam Link'te çözünürlük/bitrate düşürülmeli |
| Proje açılınca dosyalar bozuk/pembe | LFS dosyaları inmemiş: `git lfs install` + `git lfs pull` |
