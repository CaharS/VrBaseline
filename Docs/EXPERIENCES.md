# Deneyim fikirleri ve öncelikleri

> Son güncelleme: 2026-12-25. Hedefler, mimari ve aşamalar için `PLAN.md`. Burada yalnızca "bu parçalarla neler oynanabilir" sorusunun cevabı var.

**Kural:** deneyimler yalnızca Hub'da ve müzede bulunan özelliklerle kurulur; ayarları, etiketleri ve bağlantıları değiştirilir. Yeni kod isteyen fikirler burada durur ama işaretlidir.

## 1. Bugün elimizde ne var

| Deneyim | Grup | Gösterdiği |
|---|---|---|
| Museum | — | Bütün parçalar |
| Plank Walk | Yükseklik | Gerçek adımla yürüme, düşüş |
| Crane Operator | İş | Vinç, gerçek koltuk ve masa |
| Harbour Tram | Gerçek eşya | Gerçek direk, hareketli zemin |
| Little Drone, Tabletop Rally | Araç | Oyuncunun kendisi araç |
| Head Ball | Spor | Fiziksel kafa, top atıcı |
| Physics Room | Fizik | Tutma, ağırlık, yuva |

**Bu listeden çıkan oyunlar:** sıralamanın ilk onu (bölüm 3) yapıldı; tablo ondan önceki durumu gösterir.

**Müzeden çıkmamış parçalar:** 62 şablonun 28'i hiçbir oyunda kullanılmıyordu. Sıralamada bunları oyuna sokan fikirler öne alındı:

- **Eller:** yay, av yayı, sadak, ok, fener, sopa, yastık, elma, kılıf
- **Ortam:** kapı, çekmece, kol, vana, basınç plakası, dal, tutamak, sandalye, ayna, kale
- **Makineler:** meyve sıkacağı, şarj istasyonu, top atıcı
- **Araç:** uçan platform, direksiyon, iki kumanda

## 2. Gruplar

**Durum:**
- **Var:** oyunda duruyor.
- **Hazır:** bugünkü parçalarla kurulabilir.
- **Denenmeli:** parçaları var, ama bu biçimde bir arada hiç çalıştırılmadı.
- **Kural ister:** Faz 4'teki kural sistemini bekler.
- **Kod ister:** yeni bir C# davranışı gerekir.

**Konfor:** Rahat (dünya kıpırdamaz), Orta (tırmanma, yavaş araç), Yoğun (düşüş, hızlı araç).

### 2.1 Nişan ve atış

| Fikir | Ne yapıyorsun | Parçalar | Durum | Konfor |
|---|---|---|---|---|
| **Shooting Range** | 60 saniyede üç mesafedeki hedefleri vuruyorsun | blaster, şarjör, doldurucu, `mechanism`, `mover` | Var | Rahat |
| **Castle Archery** | Surdan yayla kuşatma araçlarının kalkanlarını kırıyorsun, hendeğe varan bir kalp götürüyor | yay, av yayı, sadak, alan, `mover` | Var | Rahat |
| Duck Gallery | Arka arkaya geçen ördekleri deviriyorsun | blaster, `mover`, sayaç | Hazır | Rahat |
| Bottle Alley | Duvar üstündeki şişeleri mermiyle ya da topla düşürüyorsun | `physical`, `reset`, blaster, top | Hazır | Rahat |
| Pop-Up Alley | Hedefler her seferinde başka yerden çıkıyor | hedefler, rastgelelik | Kural ister | Rahat |
| Wave Defence | Üstüne gelen düşmanları durduruyorsun | kovalayan nesne | Kod ister | Orta |

### 2.2 Bulmaca ve kaçış

| Fikir | Ne yapıyorsun | Parçalar | Durum | Konfor |
|---|---|---|---|---|
| **Escape Room** | Kilitli atölyeden çıkıyorsun | çekmece, fener, şarj, vana, anahtar, sigorta, plaka | Var | Rahat |
| Vault | Kolları ve vanaları doğru sırayla çevirip kasayı açıyorsun | `mechanism`, `visibility` ile aşama | Hazır | Rahat |
| Power Grid | Karışık bir panoda sigorta ve pilleri doğru yerlere takıyorsun | yuva etiketleri, pil, lamba | Hazır | Rahat |
| Weigh Station | Sandıkları doğru plakalara dağıtıp kapıları açık tutuyorsun | basınç plakası `minKg`, sandık | Hazır | Rahat |
| Memory Lights | Yanan ışıkların sırasını tekrarlıyorsun | düğme, lamba, rastgele sıra | Kural ister | Rahat |
| Light Beams | Aynalarla ışını hedefe götürüyorsun | yansıyan ışın | Kod ister | Rahat |

### 2.3 Yükseklik ve tırmanma

| Fikir | Ne yapıyorsun | Parçalar | Durum | Konfor |
|---|---|---|---|---|
| Plank Walk | 500 m yukarıda ince kalasta yürüyorsun | düşüş, şehir | Var | Yoğun |
| **Rock Tower** | Üç rotadan birinden kulenin tepesine çıkıp zipline'la iniyorsun | tırmanma, yorgunluk, `mover` | Var | Orta |
| **Skydive Rings** | Zeplinden atlayıp kollarınla yönlenerek on halkadan geçiyorsun | `steerFall`, alan, fiziksel kafa | Var¹ | Yoğun |
| Window Cleaner | Gökdelenin dışındaki asansörde camları siliyorsun | `mover` (asansör), sünger, alan, `visibility` | Hazır | Orta |
| Tree House | Dallardan ağaç eve çıkıp yukarıdan ip merdiveni indiriyorsun | dal, merdiven, `visibility` | Hazır | Orta |
| Rope Bridge | Sallanan köprüde karşıya geçiyorsun | esneyen zemin | Kod ister | Yoğun |

¹ Düşerken oyuncunun gövdesi her şeyin içinden geçer, halkayı fiziksel kafa (`physicalHead`) tetikler. Denendi, saniyede 110 m'de bile çalışıyor. İki şartı var: alan bir fizik adımında düşülen yoldan derin olmalı (burada 8 m) ve halkanın kendisi katı olmamalı, yoksa düşüş onun üstünde biter.

### 2.4 Panayır ve parti

| Fikir | Ne yapıyorsun | Parçalar | Durum | Konfor |
|---|---|---|---|---|
| **Fairground** | Teneke, pota ve balon stantlarında bilet topluyorsun | top, `physical`, av yayı, sadak | Var | Rahat |
| Pass the Headset | Herkes 60 saniye oynuyor, skor tahtada kalıyor | süre, skor, bir stant | Hazır | Rahat |
| Dunk Tank | Hedefi vurunca koltuk suya düşüyor | top, alan, `mover` | Hazır | Rahat |
| Ring Toss | Halkaları şişelere geçiriyorsun | tutulabilir halka, alan | Hazır | Rahat |
| Whack-a-Mole | Çıkanlara sopayla vuruyorsun | sopa, `mover`, rastgelelik | Kural ister | Rahat |
| High Striker | Ne kadar sert vurursan ağırlık o kadar yükseliyor | vuruş hızı | Kural ister | Rahat |

### 2.5 İş ve meslek

| Fikir | Ne yapıyorsun | Parçalar | Durum | Konfor |
|---|---|---|---|---|
| Crane Operator | Yükleri yerlerine koyuyorsun | vinç, gerçek masa | Var | Rahat |
| **Juice Bar** | Siparişe göre meyve sıkıp servis yapıyorsun | sıkacak, meyve, şişe, çekmece, dolap | Var | Rahat |
| Parcel Office | Gelen kolileri etiketine göre raflara ayırıyorsun | üretici, alan etiketi, sayaç | Hazır | Rahat |
| Repair Shop | Bozuk cihazların pilini ve parçasını değiştiriyorsun | yuva, pil, şarj istasyonu | Hazır | Rahat |
| Alchemist | İki adımlı karışımlarla istenen iksiri yapıyorsun | zincirleme dönüştürücüler | Hazır | Rahat |
| Control Room | Kol ve vanalarla göstergeleri yeşilde tutuyorsun | kaynak akışı, `mechanism`, lamba | Kural ister | Rahat |

### 2.6 Araç ve pilotluk

| Fikir | Ne yapıyorsun | Parçalar | Durum | Konfor |
|---|---|---|---|---|
| Little Drone | Küçük bir drone olup kapılardan geçiyorsun | drone, kapılar | Var | Yoğun |
| Tabletop Rally | Oyuncak araba olup masada yarışıyorsun | RC araba | Var | Yoğun |
| **Sky Courier** | Uçan platformla beş koliyi rengine uyan çatıya götürüyorsun | uçan platform, yuva, alan | Var | Orta |
| Rescue Search | Kameralı drone'la kaybolanları buluyorsun | kameralı drone, kumanda, zoom | Hazır | Orta |
| Night Parking | Dar garajda platformu çarpmadan park ediyorsun | uçan platform, `bumped`, sayaç | Hazır | Orta |
| Street Race | Rakiplerle yarışıyorsun | rakip sürücü | Kod ister | Yoğun |

### 2.7 Spor ve refleks

| Fikir | Ne yapıyorsun | Parçalar | Durum | Konfor |
|---|---|---|---|---|
| Head Ball | Ortaya kafa vuruyorsun | top atıcı, fiziksel kafa | Var | Rahat |
| **Goalkeeper** | Üç turda gelen 20 şutu eldivenlerinle kurtarıyorsun | `launcher`, tutulan eldiven, `mover`, kale | Var | Rahat |
| Free Throws | 60 saniyede kaç basket | top, alan, süre | Hazır | Rahat |
| Bowling Alley | Labutları deviriyorsun, düğmeyle diziliyorlar | top, `physical`, `reset` | Hazır | Rahat |
| Batting Cage | Gelen topa sopayla vuruyorsun | `launcher`, sopa | Denenmeli² | Rahat |
| Boxing Gym | Torbaya ne kadar sert vurduğun ölçülüyor | vuruş hızı | Kural ister | Rahat |

² Elde sallanan sopanın hızlı topa vurunca topun içinden geçip geçmediği bilinmiyor.

### 2.8 Fizik oyun alanı

| Fikir | Ne yapıyorsun | Parçalar | Durum | Konfor |
|---|---|---|---|---|
| Physics Room | Eşyaları kaldırıp fırlatıyorsun | tutma, ağırlık | Var | Rahat |
| **Chain Reaction** | Domino, rampa ve toplarla düzenek kurup bir itişle çalıştırıyorsun | `physical`, `reset`, düğme | Hazır | Rahat |
| Tower Builder | Blokları çizgiye kadar üst üste diziyorsun | tutulabilir, `ignoreHeld` alan | Hazır | Rahat |
| Zero-G Lab | Yerçekimsiz odada eşyalarla oynuyorsun | `objectGravity` kapalı | Hazır | Rahat |
| Marble Run | Boruları yuvalara takıp bilyeyi hedefe ulaştırıyorsun | yuva, top, alan | Hazır | Rahat |
| Demolition | Doğru yere patlayıcı koyup kuleyi yıkıyorsun | patlama | Kural ister | Rahat |

### 2.9 Atmosfer ve gerilim

| Fikir | Ne yapıyorsun | Parçalar | Durum | Konfor |
|---|---|---|---|---|
| **Night Shift** | Karanlık depoda pili biten fenerle altı noktayı geziyorsun | fener, pil, şarj istasyonu, sis, `visibility` | Var³ | Orta |
| Storm Lighthouse | Fırtınada merdivenle çıkıp feneri yeniden yakıyorsun | merdiven, vana, pil, rüzgâr sesi | Hazır³ | Orta |
| Night Sky | Uzanıp gökyüzünü ve yavaşça dönen yıldızları izliyorsun | koltuk, `mover` | Hazır | Rahat |
| Deep Blue | Camın arkasından balıkların geçişini izliyorsun | `mover`, sis, koltuk | Hazır | Rahat |
| Haunted House | Bakmadığında eşyalar yer değiştiriyor | bakışla tetikleme | Kural ister | Yoğun |

³ Fenerin ve lambaların ışığı yalnızca PC kalite seviyesinde görünür; Quest ayarında ek ışıklar kapalı. Night Shift bu yüzden zifiri karanlık değil: Quest'te loş kalır, yol bulunur ama fenerin etkisi görünmez.

### 2.10 Gerçek eşyayla

| Fikir | Ne yapıyorsun | Parçalar | Durum | Konfor |
|---|---|---|---|---|
| Harbour Tram | Tuttuğun direk gerçek direğin | `real-place`, `mover` | Var | Orta |
| **Submarine** | Koltuğunda oturup gerçek masandaki kumandalarla dalıyorsun | koltuk, `real-table`, joystick, araç | Hazır | Orta |
| Space Capsule | Kalkış listesini masandaki düğmelerle tamamlıyorsun | `real-table`, düğme, anahtar, aşama | Hazır | Rahat |
| Train Cabin | Koltukta otururken manzara geçiyor, masanda eşyalar duruyor | gerçek koltuk ve masa, `mover` | Hazır | Orta |
| Watch Your Wall | Gerçek duvarına dokununca oyundaki duvar yanıt veriyor | `real-thing`, lamba, ses | Hazır | Rahat |

## 3. Kesin olmalı: öncelik sırası

**Neye bakıldı:**
- **İlk dakika:** oyuncu anlatmadan ne yapacağını anlıyor mu
- **Boştaki parça:** müzeden çıkmamış parçaları oyuna sokuyor mu
- **Fark:** var olan deneyimlerden ne kadar ayrılıyor
- **Konfor:** VR'a yeni başlayan biri rahatsız olmadan oynar mı
- **Remix:** değiştirip kendi deneyimini yapmaya uygun mu
- **Kolaylık:** yapım riski ne kadar düşük

●●● güçlü, ●●○ orta, ●○○ zayıf. Sıra toplam puan değildir; ağırlık ilk iki sütundadır ve aynı gruptan ikincisi geriye atılır.

| # | Deneyim | İlk dakika | Boştaki parça | Fark | Konfor | Remix | Kolaylık | Durum |
|---|---|---|---|---|---|---|---|---|
| **1** | **Shooting Range** | ●●● | ●●○ | ●●● | ●●● | ●●● | ●●○ | Var |
| **2** | **Escape Room** | ●●○ | ●●● | ●●● | ●●● | ●●● | ●○○ | Var |
| **3** | **Rock Tower** | ●●● | ●●○ | ●●● | ●●○ | ●●● | ●●○ | Var |
| **4** | **Fairground** | ●●● | ●●● | ●●○ | ●●● | ●●○ | ●●○ | Var |
| **5** | **Juice Bar** | ●●○ | ●●● | ●●● | ●●● | ●●○ | ●●○ | Var |
| **6** | **Sky Courier** | ●●○ | ●●● | ●○○ | ●●○ | ●●○ | ●●○ | Var |
| **7** | **Goalkeeper** | ●●● | ●○○ | ●●○ | ●●● | ●●○ | ●●● | Var |
| **8** | **Skydive Rings** | ●●● | ●○○ | ●●● | ●○○ | ●●○ | ●●○ | Var |
| **9** | **Castle Archery** | ●●● | ●○○ | ●○○ | ●●● | ●●○ | ●●● | Var |
| **10** | **Night Shift** | ●●○ | ●●○ | ●●● | ●●○ | ●●○ | ●●○ | Var |
| 11 | Submarine | ●●○ | ●●○ | ●●○ | ●●○ | ●○○ | ●○○ | Sırada |
| 12 | Chain Reaction | ●●○ | ●○○ | ●●○ | ●●● | ●●● | ●●● | Sırada |

**Neden bu sıra:**

1. **Shooting Range.** VR'ı ilk kez takan kişinin aradığı şey. Blaster, şarjör ve doldurucu hazırdı ama amaçları yoktu.
2. **Escape Room.** Mekanizmaların çoğunu tek hikâyede kullanır. Oyuncu bir kilidi değiştirerek kendi odasını yapabilir.
3. **Rock Tower.** Tırmanma, yorgunluk, ayaklar ve düşüş platformun en özenli kısımları; oyunu yoktu.
4. **Fairground.** Fırlatma VR'ın en temel hareketi, yay ise en sevilen aleti. Kısa turlar gözlüğü elden ele vermeye uygundur.
5. **Juice Bar.** Elle hazırlayıp servis etme türünün tek temsilcisi ve dönüştürücülerin vitrini.
6. **Sky Courier.** Uçan platformun ilk görevi. Araç grubu zaten kalabalık olduğu için ilk 5'in dışında kaldı.
7. **Goalkeeper.** Head Ball'un kardeşi. En ucuz ekleme.
8. **Skydive Rings.** Başka yerde olmayan bir his, ama herkes rahat etmez.
9. **Castle Archery.** Panayırdaki yayın uzun menzilli, baskı altındaki hâli.
10. **Night Shift.** Tek gerilim oyunu. Asıl gücü "bakmadığında oldu" ile gelir, o da Faz 4'te.
11. **Submarine.** Yalnızca masasını ve koltuğunu ölçmüş oyuncuya tam çalışır.
12. **Chain Reaction.** Oyundan çok kurma alanı; edit mode'un reklamı olur.

## 4. Mantık tarifleri

Kural sistemi gelene kadar oyun mantığı bağlantılarla kurulur. On oyun da bunları kullanır; örnekler dosyalarda.

| İstediğin | Nasıl | Örnek |
|---|---|---|
| **Skor** | Skor nesnesinde `resource` (0'dan başlar) ve `converter` (`outputKind` aynı tür). Olay → `converter.start`, `resource.amount` → `text.number`. Farklı puanlar için aynı nesneye ikinci, üçüncü `converter` | `shooting-range`: `score` |
| **Kalan iş** | `resource` iş sayısıyla başlar, her iş `consumer.use` çağırır, bitince `resource.emptied` | `crane-operator`: `jobs` |
| **Geri sayım** | `flowPerSecond: -1` olan `resource`, baştan gizli (`visibility`). Gizliyken akmaz. Düğme → `show` ve `refill` | `shooting-range`: `clock` |
| **Süre tutma** | Aynısı `flowPerSecond: 1` ile; bitince `visibility.hide` durdurur, tabeladaki sayı kalır | `rock-tower`: `clock` |
| **Aşama** | Biten nesne kendini gizler, sıradakini gösterir | `little-drone` kapıları, `juice-bar` siparişleri |
| **"Skor en az N ise"** | Skorla birlikte artan gizli ikinci kaynak ve `consumer` (`perUse: N`): `used` "yetti", `failed` bir alt basamağa sorar | `shooting-range`: `medals` |
| **Kilit** | Anahtar yuvasının `socket.filled` çıkışı kapağın `mover.speed` girişine; eller `mover`'ı açamaz. `filled` → `socket.locked` anahtarı içeride tutar. Elle açılan kapı isteniyorsa sabit kapı gizlenip gerçek `door` gösterilir | `escape-room`: `key-lock` |
| **Vurulunca yatan hedef** | Vuruş hedefin kaynağını boşaltır, kaynak yavaşça dolar, `resource.fraction` → `mechanism.target` | `shooting-range` |
| **Taşıyan tutamak** | `climbable.held` → `mover.speed`; bırakınca geri gider (`scale: 2`, `offset: -1`) | `rock-tower`: zipline |
| **Yeniden dizme** | Her yerde bir `spawner` (`maxAlive: 1`, hız 0): `spawn` eskisini alıp yenisini koyar. Tek bir eşyayı geri getirmek için `reset.play` | `fairground`: tenekeler, yay |
| **Bitmeyen raf** | Yuvada `socket` ve `refill`; eşya alınınca yenisi gelir | `fairground` topları, `juice-bar` meyveleri |
| **Kısa bekleme, açılışta bir kez** | 0'dan dolan `resource`: `empty` beklemeyi başlatır, `filled` işi yapar. Deneyim açılınca da bir kez dolar | `fairground`: `cans-stack` |
| **Belli aralıkla yinelenen olay** | 0'dan dolan `resource`, kendi `filled` çıkışı kendi `empty` girişine bağlı. Her dolduğunda bir kez vurur; gizliyken durur | `goalkeeper`: `beat`, `night-shift` bipleri |
| **Yalnızca sırası gelince çalışsın** | Olay önce `consumer`'dan geçer (kaynak en çok 1). Sırası gelince `refill` açar, `used` işi yapar, yenilmek ya da bitmek `empty` ile kapatır | `night-shift` noktaları, `castle-archery`: `go-wave-…` |
| **Dalgalar** | Dalganın kaynağı araç sayısıyla dolar, giden her araç bir eksiltir, `emptied` sonraki dalganın beklemesini başlatır | `castle-archery`: `wave-1` |
| **Gelen ve başa dönen araç** | 0 ya da 1 olan kaynak → `mover.speed`: 1 iken yavaş ileri, 0 iken tam hızla geri (`scale`, `offset: -1`). Gövde gizliyken döner | `castle-archery` araçları |
| **Oyuncuyu geri götürme** | `reset` davranışında hedef `Player`: başlangıç noktasına götürür | `skydive-rings`: yerdeki düğmeler |
| **Süre bitince puan sayılmasın** | Puan önce `consumer` olan bir nesneden geçer; süre bitince onun kaynağı boşaltılır | `fairground`: `turns` |

**Bağlantıların yapamadıkları (Faz 4):** rastgele seçim, bakışla tetikleme, alandan çıkışı ve içeridekileri sayma, oyuncuyu nesnelerden ayıran alan, kontrol noktası, çarpma hızı, patlama. Kovalayan ya da karar veren karakter kural sisteminin de dışında, yeni kod ister.
