# Mac'te gözlüksüz test

Play'e basıldığında çalışan bir XR çalışma ortamı (SteamVR) yoksa XRI'nin **XR Device Simulator**'ı kendiliğinden açılır. Gözlük ve kontrolcüler klavye ve fareyle taklit edilir. Windows'ta SteamVR açıksa simülatör devreye girmez.

- Kapatmak/açmak: Unity menüsü **VrBaseline > Simulator When No Headset** (her makinede ayrı saklanır).
- Simülatörde baş yüksekliği 1,6 m'ye sabitlenir (gerçek gözlükte boy takipten gelir).
- Test sahnesi: `Assets/_Project/Scenes/Sandbox/PlayerSandbox.unity`.
- Game penceresine bir kez tıklayıp odağı oraya ver.

## Tuşlar

| Ne | Tuş |
|---|---|
| Etrafa bakmak | Sağ fare tuşu basılıyken fareyi oynat |
| Sol kontrolcüyü seç / bırak | `T` |
| Sağ kontrolcüyü seç / bırak | `Y` |
| Seçili kontrolcünün çubuğunu kullanmak | `1` ile çubuk moduna geç, sonra `W A S D` |
| Grip (tutma) | `G` |
| Trigger | Sol fare tuşu |
| Primary / Secondary tuşu (A-B, X-Y) | `B` / `N` |
| Sol kontrolcüde `N` 1 sn basılı = başlangıca dön | `T`, sonra `N` |
| Menü tuşu | `M` |
| Tüm seçimi bırak | `Esc` |
| Simülatörü sıfırla | `V` |

Simülatör ekranın köşesinde kendi tuş panelini de gösterir.

## Örnek akış

1. **Yürüme:** `T` (sol kontrolcü), `1` (çubuk modu), `W` ile ileri yürü. Yön baktığın yöne göre.
2. **Dönüş:** `Y` (sağ kontrolcü), `1`, `A` / `D` ile adım adım dön.
3. **Teleport:** sağ kontrolcü seçili ve çubuk modundayken `W` basılı tut, ışın çıkar. Işın kontrolcünün baktığı yöne gider; çubuk modundan çıkmadan fareyle kontrolcüyü çevirebilirsin. `W`'yi bırakınca ışınlanırsın.
4. **Düşme:** yüksek platformdan veya zeminin kenarından yürüyerek düş. Zeminden düşünce karartmayla başlangıca dönersin.
5. **Tutma:** masaya yürü, sağ kontrolcüyü (`Y`) fareyle bir küpe yaklaştır, `G` ile tut, bırakmak için `G`'yi bırak. Grip nesneye yaklaşmadan önce basılıysa tutmaz.
6. **Somut el:** el boşken `G` basılı tut, kutu yığınına it. Kontrolcü parçaları basınca turuncu yanar.
7. **Ayarlar:** Play sırasında Hierarchy'de `Experience Settings` nesnesini seç, Inspector'dan değiştir. Hemen uygulanır.
8. **VR ayar paneli:** `T`, sonra `B` (sol X) sol bilekteki paneli açar/kapatır. `Y` ile sağ kontrolcüyü seç, fareyle ışını panele çevir, sol fare tuşu (trigger) ile tıkla. Gözlükte panel, sol bilek yüze çevrilince kendiliğinden de açılır.

Simülatör his testinin yerini tutmaz: hız, konfor, tutma hissi ve gecikme yine Windows'ta gözlükle denenir.
