# VrBaseline — Proje Planı

> Durum: Faz 0, 1, 1b, 2, 3 ve 3b gözlükte kabul edildi. Dağıtım (Windows build'i ve `.vrb` çift tıklama) Faz 3'ten Faz 6'ya alındı, istenirse daha önce yapılır. **Şimdi: Faz 3c gerçek eşya kalibrasyonu (5.13) gözlükte kabul edildi; vinçte istenen düzeltmeler (halat, merdiven, zemin) yapıldı, gözlük testini bekliyor. Faz 3d gerçek nesneler (5.15): eklemek, masaya bir şey koymak, yeniden ortalamak ve tramvayda eşleştirme gözlükte kabul edildi; bilek menüsünün yeri, görünürlük ve etkileşim de kabul edildi; basamak ve Room lamp test bekliyor. On beş yeni deneyim (7.4, 7.5, 7.6) yapıldı, gözlük testini bekliyor.** **Faz 4 kurallar (5.5, 5.10, 5.14) yazıldı, gözlük testini bekliyor.** **Sıra (2026-12-26 kararı): Faz 5 sıfırdan inşa, sonra Faz 8 monitör editörü, en son Faz 6 ve 7.** Gözlük testleri ertelendi: her fazın listesi birikir, fazlar onları beklemeden ilerler. **Faz 5, Faz 8 ve kendi modelini yükleme (5.16) yazıldı, gözlük ve Windows testini bekliyor. Sırada Faz 6.**
> Son güncelleme: 2026-12-26

## 1. Amaç

VR oyuncuları için tek kişilik bir **deneyim hub'ı**. Oyuncu hazır deneyimleri oynar, bunları gözlüğün içinde değiştirip kendi deneyimine çevirir, tek bir `.vrb` dosyası olarak saklar ve paylaşır. Paylaşım modeli osu!'ya benzer: dosyayı alan, klasöre atar ya da çift tıklar ve oynar.

**İlk başarı anı (remix döngüsü):** Hub'dan hazır bir deneyimi aç → edit mode'da değiştir → farklı kaydet → kütüphanede gör → `.vrb` dosyasını arkadaşına ver → o da oynasın.

**Değişmez ilkeler:**
- Oynamak, kurmak, kural yazmak, kaydetmek ve dosyaları yönetmek dahil her şey gözlükten çıkmadan yapılır. Dosyayı başkasına göndermek oyunun dışında kalır (Discord vb.).
- Hazır deneyimler oyuncununkilerle aynı formattadır, hepsi açılıp değiştirilebilir. Hazır dosyanın üzerine yazılmaz, her zaman kopya oluşur.
- Asset sayısı sınırlıdır. Çeşitlilik, var olan nesnelerin şeklini, ayarını ve kurallarını değiştirmekten gelir.
- Yeni davranış türleri C# ile geliştirici tarafında yazılır.
- Platform hafif ve sade kalır, fizik sadece gereken yerde kullanılır.

**Kapsam dışı (şimdilik):** çok oyunculu, çevrimiçi deneyim listesi, skor sıralaması, dosya içinde kod. Oyuncunun kendi 3B modeli 2026-12-26'da kapsama alındı (5.16).

## 2. Hedef platformlar ve donanım

| Konu | Karar |
|---|---|
| Birincil test yolu | Windows'ta Unity, SteamVR, Steam Link ve Quest 2 |
| İlk sürüm | Windows + SteamVR |
| Sonraki hedef | Quest 2'de doğrudan çalışan APK, PC sürümünün hemen ardından (Faz 7); ikisi de monitör editöründen (Faz 8) sonra |
| Geliştirme makinesi | Mac (Apple M1). Kod burada yazılır ve GitHub'a push edilir |
| Test makinesi | Windows, RTX 3070 |
| Performans hedefi | GTX 1050 seviyesinde de çalışmalı. Bütçe olarak Quest 2 native baz alınır (72 Hz, kare başına kabaca 100–200 çizim çağrısı) |
| Giriş | **Sadece kontrolcü.** El takibi kapsam dışı |
| Dil | Oyunun menüleri ve editörü İngilizce |

Not: SteamVR'ın önerdiği en düşük kart kabaca GTX 1060/970 seviyesi. 1050'de Steam Link akışı düşük çözünürlükte çalışır, bunun için bir kalite ayarı öngörülecek.

## 3. Teknoloji yığını

| Katman | Seçim | Neden |
|---|---|---|
| Motor | Unity 6.3 LTS (`6000.3.27f2`) | İki makinede birebir aynı sürüm kullanılacak |
| Render | URP | Quest ayarları: single-pass, foveated rendering, MSAA 4x, post-processing yok, önceden hesaplanmış ışık |
| XR katmanı | OpenXR | Windows'ta SteamVR, Android'de Meta Quest desteği. Tek kod, iki platform |
| Etkileşim | XR Interaction Toolkit 3 | Sade, kendi rig'imiz. Hazır örnek varlıklar (Starter Assets) olduğu gibi kullanılmaz |
| Giriş | Input System | |
| Kullanılmayacaklar | Meta Interaction SDK, XR Hands, el takibi | SteamVR tarafını bozar ve ağırlık getirir. Kontrolcü yeterli |

Değerlendirilip elenen alternatifler:
- **Godot 4:** hafif ve git dostu, ama ekosistemi ve Quest araçları zayıf.
- **WebXR:** en hızlı deneme döngüsü, ama SteamVR uygulaması hedefine uymuyor.

## 4. Geliştirme ve test akışı

1. **Mac editörü:** XRI simülatörüyle klavye ve fareyle mantık testi. İsteğe bağlı.
2. **Ana döngü:** Mac'te geliştir, GitHub'a push et, Windows'ta pull et, Unity'de Play mode, SteamVR ve Steam Link ile Quest 2'de dene.
3. **Sonra:** Mac'ten (veya Windows'tan) APK alıp Quest 2'ye yüklemek.

Her makine kendi platformunda kalır, platform değiştirmekten kaynaklanan yeniden içe aktarma yaşanmaz. APK aşamasına kadar Mac'te de Windows/Standalone hedefi kullanılır.

### Bilinen tuzaklar

- Mac'te gözlükle Play mode yok, çünkü Quest Link Mac'te çalışmıyor.
- Windows'ta varsayılan OpenXR çalışma ortamı **SteamVR** olmalı. Meta Quest Link uygulaması bu ayarı kapabilir.
- Steam Link için PC kabloyla modeme bağlı olmalı, Quest 5 GHz veya Wi‑Fi 6'ya bağlanmalı.
- Steam Link gecikmesi fırlatma ve kafa vuruşu hissini etkiler. Erken test edilmeli, kontrolcü hızı yumuşatılmalı.
- Windows'ta ilk açılış uzun sürer çünkü `Library/` sıfırdan oluşur.
- Mac'te **Android Build Support** kurulu değil, APK aşamasında kurulacak. Git LFS 3.8.1 `~/.local/bin` altına kuruldu (PATH: `~/.zshrc`, `~/.zprofile`).
- Dağıtılacak Windows sürümü Mac'te alınamaz: arka uç IL2CPP ve Mac'te Windows build modülü yok. Sürümü Windows makinesinde kullanıcı alır; Claude tek menü komutunu ve kısa adım listesini hazırlar (Faz 6, istenirse daha önce).
- Windows kurulumu ve test döngüsü: `Docs/WINDOWS_SETUP.md`.

### Git kuralları

- Unity'ye uygun `.gitignore`: `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `obj/`, `Build/`, `*.csproj`, `*.sln*` repoya girmez.
- Büyük dosyalar (model, doku, ses) Git LFS'te. GitHub'ın ücretsiz LFS kotası sınırlı olduğu için idareli kullanılır.
- Her `.cs` ve asset dosyası kendi `.meta` dosyasıyla birlikte commit edilir.
- `.gitattributes`: metin dosyaları her iki makinede LF; Unity YAML dosyaları için `unityyamlmerge` birleştirme sürücüsü (tanımlı değilse normal birleştirme); görsel, model, ses, video, font ve arşivler LFS'te.
- Repo: `github.com/CaharS/VrBaseline`, açık kaynak, **MIT lisansı**. `Samples/` (XRI Starter Assets) ve `TextMesh Pro` kendi Unity lisanslarıyla gelir; MIT bizim yazdığımız içeriği kapsar.

## 5. Platform mimarisi

### 5.1 Core ve Hub

- **Core (hep açık kalan sahne):** XR rig, giriş, ekran karartma, deneyim yükleyici, sıfırlama, titreşim, yönlü ses, gözlük içi debug bilgisi (FPS, log).
- **Hub:** oyunun açıldığı küçük oda. Duvarında **kütüphane** vardır: her deneyim kapak resmi, ad, yapımcı ve kaynak etiketiyle (Built-in / Mine / Imported) bir karttır.
- **Kart işlemleri:** Play, Edit, Copy, Rename, Delete, Show File (PC'de klasörü açar). Hazır deneyimlerde Rename ve Delete yoktur.
- **Ses ayarı** kütüphanenin üst kenarındadır, %10'luk adımlarla. Oyuncunundur, `profile.json` içinde saklanır, her deneyimde geçerlidir.
- **Sol duvarda ayna** vardır: oyuncu kendini, elindekini ve belindekini görür (5.12).
- **İlk açılışta** oyun bir kez T-poz ister ve oyuncunun boyunu ölçer (5.12). Skip denebilir.
- Kütüphane açılınca klasör yeniden taranır, sonradan atılan dosya yeniden başlatmadan görünür.
- Deneyimler çalışma anında yüklenir ve kaldırılır. Addressables gibi ek sistemler gerekene kadar kullanılmaz.

### 5.2 Deneyim = veri

Deneyim bir Unity sahnesi değil, çalışırken kaydedilip yüklenebilen bir **veri dosyası (JSON)**:
- nesneler: şekil, konum, dönüş, boyut, malzeme ve renk
- her nesnenin davranışları ve ayarları
- etiketler
- algılayıcı → etki bağlantıları
- deneyim ayarları (bkz. 5.4)

Unity sahnesi sadece platformun iskeleti (Core) için kullanılır.

### 5.3 Davranış kataloğu ve üç katmanlı üretim

| Katman | Kim | Ne yapılır |
|---|---|---|
| Kurmak | VR kullanıcısı | Şekil yerleştirme, taşıma, döndürme, boyutlandırma, renk, kopyalama, silme |
| Özellik vermek | VR kullanıcısı | Nesneye katalogdan davranış eklemek ve ayarlarını değiştirmek: tutulabilir, fizikli, somut, yuva, alan, atıcı... |
| İleri seviye | Geliştirici + Claude | Yeni davranışı C# ile yazmak. Yazılan davranış VR'daki kataloğa kendiliğinden eklenir |

### 5.4 Deneyim ayarları

Her özellik deneyim bazında açılıp kapatılabilir veya kısıtlanabilir.

| Ayar | Seçenekler | Platform varsayılanı |
|---|---|---|
| Hareket | Odada yürüme, teleport, joystick (her biri ayrı açılır/kapanır) | Hepsi açık |
| Dönüş | Adım adım / akıcı / kapalı | Adım adım |
| Duruş | Oturarak / ayakta | Ayakta |
| El modu | Hep içinden geçer / tuşa basılıyken somut / hep somut | **Tuşa basılıyken somut** (normalde içinden geçer) |
| Tutma | Açık / kapalı | Açık |
| Uzaktan tutma | Açık / kapalı | Kapalı |
| Fizik | Açık / kapalı | Açık |
| Tırmanma | Açık / kapalı | Açık |
| Tırmanma yorgunluğu | Açık / kapalı (+ ağırlık, dayanma süresi, dinlenme eşiği) | Kapalı |
| Araçta kenar karartma | Açık / kapalı | Açık |
| Düşüş efektleri (rüzgâr, çizgiler, titreşim, yere çarpınca karartma) | Açık / kapalı | Açık |
| Düşüşe kollarla yön verme (5.12) | Açık / kapalı | Açık |
| Düşünce yeniden başlat (sert inişte ekran kararır, 5 sn sonra "Hold Y to restart") | Açık / kapalı | Kapalı (Kalasta yürümek'te açık) |
| Bel yuvaları | Açık / kapalı | Açık |
| Eko mod (yuvarlanan nesneler yavaşlayıp durur; ayrıca nesne bazında) | Açık / kapalı | Açık |
| Vücut | Oyuncunun seçimi / belirli bir vücut / drone / araba / gimballı drone (5.12) | Oyuncunun seçimi |
| Görüş açısı ("Zoom", 5.14) | 0,4 (geniş açı) – 4 (dürbün) | 1 (göz gibi) |

### 5.5 Kurallar: "bir şey olunca bir şey olsun"

Kural üç parçadır: **ne zaman** (tetikleyici), **eğer** (koşullar, isteğe bağlı), **yap** (bir ya da daha çok eylem). Oyuncu kod yazmaz, hazır parçaları seçer.

**Örnek:** `Top` `Kale`'ye girince, `skor < 5` ise → konfeti patlat, `skor`a 1 ekle. Aynı kuralda alanı potaya taşıyınca basket, etiketi `ok` yapınca okçuluk hedefi olur.

**İki görünüm, tek veri:**
- **Kart:** panelde cümle gibi okunur. Nesneler ışınla gösterilerek seçilir. Koşul ve eylemler burada eklenir.
- **Kablo:** edit mode'da aynı kural nesneler arasında kablo olarak görünür. Bir nesneden diğerine kablo çekmek yeni kural kartı açar, kabloya dokunmak kartını açar. Sahne karışmasın diye sadece seçili nesnenin kabloları tam görünür, diğerleri soluktur. Hiçbir şey seçili değilken hepsi soluktur ama hepsine basılabilir.

**Tetikleyiciler:**

| Tür | Ne algılar | Durum |
|---|---|---|
| Etkileşim | tutma, bırakma, basma, kullanma, yuvaya takma, koltuğa oturma, kol sonuna gelme | Var |
| Alan | girme | Var: girme, çıkma, içerideki sayı, oyuncu |
| Çarpma | etiketli nesne belirli hızın üstünde çarptı | Var |
| Görme | oyuncu nesneye bakıyor / bakmıyor / N saniye baktı; bir nesne (kamera, nöbetçi) oyuncuyu ya da etiketli nesneyi görüyor | Var |
| Durum | kapı açık mı, lamba yanıyor mu, kaynak bitti mi, değişken değişti | Var |
| Zaman | deneyim başladı, N saniye sonra, her N saniyede bir | Var |

**Koşullar:** değişken ya da nesne durumu bir değerle karşılaştırılır. Hepsi / herhangi biri / değil seçilir. İç içe mantık yok; gereken yerde ikinci kural yazılır.

**Değişkenler:** deneyimin kendi sayı ve açık/kapalı değerleri (skor, can, `kapıAçıldı`). Oynamaya her başlayışta ilk değerlerine döner. Bir yazı nesnesinde gösterilebilir.

**Eylemler:** nesneyi göster/gizle, taşı, it, üret, yok et, renk değiştir, sıfırla; mekanizmayı sür (kapıyı aç); ses, ışık, konfeti, patlama; kamera efekti ve filtresi (5.14); oyuncuyu ışınla, kontrol noktası koy, titreşim ver, yazı göster; değişkeni değiştir; bekle; deneyimi bitir. Hedef olarak "tetikleyen nesne" de seçilebilir (alana giren topu yok et).

**Teknik kararlar:**
- Kurallar bugünkü bağlantı altyapısının (port, olay, etiket) üstüne kurulur. Bağlantılar şablon içi kablolama ve sürekli değerler (gaz kolu → araç hızı) için kalır, eski dosyalar açılmaya devam eder.
- Kurallar bağlantılar gibi hem deneyimde hem şablonda durabilir: kilitli kapı, kuralıyla birlikte saklanan bir nesnedir.
- Portlara kartta okunacak İngilizce etiket ve açıklama eklenir.
- Görme sorgusu her karede değil, nesnelere dağıtılmış olarak saniyede yaklaşık 10 kez yapılır: önce mesafe ve açı, geçerse tek ışın.
- Kendi kendini tetikleyen kurallar oyunu kilitlememeli: bir karedeki kural zinciri sınırlıdır, aşan zincir durdurulur ve editörde işaretlenir.
- **"N olunca" bir kez çalışır:** sayı koşula *yeni* uyduğunda. Uymaktan çıkıp yeniden uyarsa yine çalışır.
- **En iyi süre ve skor** ayrı bir şey değildir: bir sayı başka bir sayıyla karşılaştırılır ve ona eşitlenir. Oyun yeniden başlayınca sıfırlanır; kalıcı kayıt yok.
- **Mekanizma hedefi** (`mechanism.target`): iki yana dönen kolda 0 orta, 1 ve -1 uçlardır.

### 5.6 Edit mode

- Sağ B 1 saniye basılı tutulunca edit ile oynama arasında geçilir (sol Y'deki reset ile simetrik).
- **Kaynak veridir, sahne değil.** Düzenleme deneyimin verisini değiştirir. Oynama her seferinde bu veriden kurulur ve oynarken olanlar veriye asla yazılmaz.
- Edit mode'da kurallar durur. Fizik de baştan kapalıdır, nesneler havada kalabilir; istenirse çubuktan açılır ("Physics") ve ağırlığı olan nesneler düşer, itilir.
- **Başlangıç noktası** deneyimin parçasıdır ve edit mode'da değiştirilir ("Start here").
- **Üç gezinme modu, aralarında tek tuşla geçilir:**
  - **Walk:** oyundaki hareketin aynısı.
  - **Fly:** serbest uçuş.
  - **Miniature:** dünya maket gibi küçülür. İki elle boşluğu tutup çekerek kaydırılır ve ölçeklenir. Teknikte dünya değil rig büyür, böylece veri ve fizik ölçeklenmez.
- **Nesne işlemleri:** yakından elle ya da uzaktan ışınla seçme, taşıma, iki elle döndürme ve boyutlandırma, ızgaraya ve açıya yapışma, kopyalama, silme, geri al / yinele.
- **Özellik paneli** ayar sınıflarından kendiliğinden oluşur (bugünkü `SettingsSchema`). Renk, yazı, sayı, boyut (vektör), etiket ve şablon alanları var; nesne seçimi Faz 4'te bağlantılarla gelir. Ad ve yazı için VR klavyesi gerekir.
- **Komut katmanı:** her düzenleme, arayüzden bağımsız bir komuttur ve nesnenin önceki ve sonraki JSON'unu tutar. Geri alma bununla çalışır. VR arayüzü ve ileride monitör editörü aynı komutları kullanır.
- **Bütçe göstergesi:** nesne, fizik gövdesi ve çizim sayısı yeşil / sarı / kırmızı gösterilir. Engellemez, uyarır.

### 5.7 `.vrb` dosyası

Tek dosya, içinde zip:

| İçerik | Ne tutar |
|---|---|
| `manifest.json` | format sürümü, kimlik, ad, yapımcı, açıklama, platform sürümü, kullanılan davranışlar ve sürümleri, `remixOf` (hangi deneyimden türediği ve yapımcısı) |
| `experience.json` | bugünkü deneyim verisi ve kullanılan kişisel şablonlar |
| `cover.jpg` | kapak resmi, kaydederken oyuncunun gözünden alınır |

- **Yer:** PC'de `Belgeler/VrBaseline/Experiences`, Quest'te uygulamanın kendi klasörü. Kaydetmek doğrudan `.vrb` üretir, ayrıca dışa aktarma adımı yok.
- **Hazır deneyimler** repoda düz JSON kalır (git'te okunabilsin diye). Oyuna ikisi de aynı kütüphane üzerinden görünür.
- **Paylaşma:** dosyayı klasöre atmak yeter. Dağıtım adımıyla (Faz 6) PC'de çift tıklama da çalışır: oyun dosyayı klasöre kopyalar. Oyun zaten açıksa ikinci kopya sadece dosyayı klasöre atıp kapanır.
- **Sınır:** dosyada kod olamaz. Bilinmeyen davranış varsa deneyim açılır, davranış verisi korunur ve "needs a newer version" uyarısı çıkar.
- **Yabancı dosya güvenilmezdir:** yalnızca bilinen üç ad okunur, içerik diske açılmaz, açılmış boyut ve nesne sayısı sınırlıdır, adlardaki biçim etiketleri yok sayılır. Bozuk dosya Hub'ı çökertmez, kartında hata gösterir.

### 5.8 Monitör editörü — sadece Windows, Faz 8

VR editörünün klavye ve fareyle kullanılan monitör hâli. Aynı komut katmanını kullanır, VR'da yapılabilen her şey burada da yapılır.

- Önce VR editörü biter. Eski "yönetim paneli" planının işe yarayan kısımları VR menüsüne girer: oyuncuyu başlangıca döndürme, deneyimi sıfırlama, canlı deneyim ayarları, FPS ve fizik göstergesi.
- Monitör editörüyle birlikte gelecekler: oyuncunun gözünden görüntü (SteamVR'ın çizdiği sol göz, ek yük yok) ve serbest kamera (ikinci çizim gerektirir, düşük çözünürlük, kapatılınca sıfır maliyet).
- Quest'te bilgisayarsız çalışırken yoktur.

**Nasıl çalışır (2026-12-26 kararları):**
- **F1** monitörü açar ve kapatır. Kapalıyken ekranda oyuncunun gözünden görüntü vardır ve hiçbir ek maliyet yoktur. Gözlük takılı değilse oyun monitör açık başlar.
- Monitör açıkken ekranda serbest kamera vardır. Oynarken yalnızca izler (düşük çözünürlük), düzenlerken araçlar farenin elindedir. Gözlükteki kişi o sırada yürüyebilir ve kol panelini kullanabilir; B'yi basılı tutunca araçlar gözlüğe döner.
- İkinci bir editör yazılmaz: fare, düzenleme araçları için üçüncü bir "el"dir. Çubuk, raf, özellikler, kurallar ve bağlantılar gözlüktekilerin aynısıdır, yalnızca ekranın soluna dizilir. VR'a eklenen her araç monitöre kendiliğinden gelir.
- Hub'ın duvarı ve dünyadaki öteki paneller fareyle doğrudan tıklanır. Sorular ve yazı yazma, nereden basıldıysa orada açılır; yazı gerçek klavyeyle yazılır.
- **Fare:** sağ tuş baktırır (WASD ve QE ile uçurur), orta tuş kaydırır, Alt + sol tuş çevresinde döndürür, tekerlek yaklaştırır. Tıklamak seçer (Ctrl ile birden çok), sürüklemek yerde taşır; Shift yukarı aşağı, tekerlek 15° döndürür. Tuşların tamamı ekrandaki "Keys" düğmesindedir.
- Unity Editor'deki sahte gözlük, monitör kapalıyken (F1) çalışır; fare ikisine birden hizmet edemez.
- Sahneye eklenmez, `VrBaseline.Admin` kendini kurar; APK'da izi kalmaz.

### 5.9 Base objeler ve varyantlar

Hedef: oyuncu gözlüğün içinde hazır objeleri değiştirerek kendi objelerini üretir. Base "tutulabilir" bir sopa, top, yastık, elma ya da şişe olabilir. İstenen şeye dönüştüren, objenin ayarları ve şeklidir.

**Yapı:**
- **Kodda sınıf hiyerarşisi yok.** Kodda yetenekler (katalog davranışları) vardır. Base obje, bu yeteneklerin hazır bir kombinasyonu ve ayarlarıdır.
- **Base ve varyantlar veri şablonudur (JSON), Unity prefab'ı değil.** Quest'te çalışırken prefab üretilemez, oyuncunun yarattığı varyant da kaydedilebilmeli.
- **Üç seviye, prefab variant gibi:**
  - base, örneğin Tutulabilir
  - varyant, örneğin Top (küre, 0,4 kg, sekmeli, hızlı)
  - sahnedeki örnek, örneğin bu top kırmızı

  Her seviye sadece bir üstünden farkını tutar. Üstteki değişince alttakiler de değişir. Zincir olabilir (tabanca → susturuculu tabanca). Varyant davranış ekleyebilir, üstten gelen bir davranışı kapatabilir ama silemez.
- **Kütüphaneler:**
  - platformun base'leri (salt okunur)
  - oyuncunun kişisel kütüphanesi (her deneyimde kullanılır)
  - deneyimin kendi şablonları

  Paket açılınca eksik bir şey kalmasın diye deneyimde kullanılan kişisel varyantlar pakete kopyalanır.
- **Hiyerarşi:** nesnenin üst nesnesi olabilir. Araç ve parçaları, ya da tabanca ve şarjör yuvası tek bir bileşik nesne olarak taşınır.
- **Fizik malzemesi:** her nesnede sekme ve sürtünme ayarı olur. Topla sopanın farkının bir kısmı buradan gelir.
- **İki tür bağlantı:**
  - **Olay:** bir şey olunca başka bir şeyi tetikler. Oyuncu bunu kural olarak kurar (5.5).
  - **Değer:** sürekli akan bir sayı. Örnek: gaz kolu → araç hızı, pil miktarı → fener parlaklığı.

  Mekanizma, kaynak ve basılabilir nesneler değer üretir. Araç da bu bağlantılarla kurulur; araca özel kablolama olmaz.

**Base listesi:**

| Base | Örnek | Yetenekler |
|---|---|---|
| Statik | zemin, duvar, kalas | Sadece collider |
| Fizikli | dolap, kutu yığını | Rigidbody: itilir, devrilir, tutulmaz |
| Tutulabilir | sopa, top, elma | `Grabbable` (var) |
| Kullanılabilir | fener, silah | Tutulabilir + trigger ile olay. İsteğe bağlı tüketici: kaynak yetmezse çalışmaz |
| Kaynak | pil, şarjör, yakıt | Tutulabilir + miktar |
| İki elle | yay, olta | Tutulabilir + üstünde mekanizma (yay kirişi doğrusal, olta makarası döner). Ayrı bir yetenek değil. "Her nesne iki elle hizalanır" kuralı olduğu gibi kalır |
| Mekanizma | kol, kapı, çekmece, vana, direksiyon | Tek eksende (döner ya da doğrusal) sınırlı tutuş. Sınırları var, bırakınca yerinde kalır ya da yayla ortaya döner. Değer üretir (-1…1 ya da 0…1) |
| Tırmanılabilir | merdiven, dal, araç içi tutmaç | Tutulunca nesne kımıldamaz, oyuncu hareket eder |
| Basılabilir | buton, şalter, basınç plakası | Herhangi bir şeyle basılır (el, top, kutu), etiket filtresi var (`all` varsayılan). Anlık ya da şalter. Olay ve değer (0/1) üretir |
| Yuva | kılıf, pil yuvası | `Socket` (var) |
| Dönüştürücü | şarj istasyonu, makine | A girince B çıkar, aralarında ilişki gerekmez. Girdi nesne ya da kaynak miktarı olabilir; çıktı nesne (şablondan üretilir), kaynak miktarı ya da olay olabilir. Süre ve oran ayarlanır. Şarj istasyonu: girdi yok ya da sonsuz, çıktı yuvadaki pile miktar |
| Algılayıcı / Etki / Üretici | alan / konfeti / atıcı | 5.5 (kısmen var) |
| Koltuk | araç koltuğu | Oyuncuyu bir nesneye bağlar |
| Ayna | boy aynası | Önündeki oyuncuyu gösterir (5.12). Odayı ve başka nesneleri göstermez |
| Araç | uçan platform | Bileşik: gövde + koltuk + mekanizmalar + değer bağlantıları |

**Kaynak ve tüketici:**
- **Kaynak:**
  - tür etiketi (`pil`, `mermi`, `yakıt`)
  - miktar, en az ve en çok değer
  - gösterim: % ya da sayı
  - kendi akışı: saniyede + ya da −. 0 ise akış yok. Geri ve ileri sayım bununla yapılır.

  Kaynak ayrı bir nesne (yuvaya takılan pil) ya da cihazın içinde dahili olabilir. Tutulurken üstünde küçük bir gösterge (çubuk ya da sayı) çıkar.
- **Tüketici:** hangi türü kullandığı ve ne kadar harcadığı (kullanım başına ya da çalışırken saniye başına). Kaynağı kendi yuvasındaki nesneden ya da dahili kaynağından alır. Yetmezse çalışmaz.

**Tırmanma:**
- **İki elle dönme:** iki el de tutunurken eller birbirinin etrafında çevrilince gövde döner, tutulan yer sabit kalır. Eller yatayda en az 10 cm ayrı olmalı ve ilk 3° sayılmaz; böylece merdivende yukarı çekilirken görüntü sallanmaz. Koltukta çalışmaz, çubukla dönmeyi etkilemez.
- Casual bir simülasyon seviyesinde. Bırakınca el hızıyla kendini fırlatmak yok. Yerçekimi açıksa oyuncu düşer ve `FallDetector` devreye girer.
- **Yorgunluk** (`climbFatigue`, açılır/kapanır):
  - Ele düşen yük = oyuncunun ağırlığı (ve taşıdıkları) / tutan el sayısı. Ayaklar zemindeyse yük yok.
  - Yük arttıkça el daha hızlı yorulur. Belli bir yükün altında el dinlenir, iki elle asılınca dinlenebilir.
  - Dayanıklılık biten el bugünkü kayma mekaniğiyle kayar.
  - Yorgunluk titreşim ve kontrolcü rengiyle hissettirilir.
  - Parametreler (oyuncu ağırlığı, tam yükte dayanma süresi, dinlenme eşiği) deneyim ayarıdır. Bilek panelinden canlı değiştirilir.

**Araç (ilk sürüm: uçan platform):**
- Fizik değil, sade bir hareket: hız kollara göre yumuşakça hızlanır ve yavaşlar. Yerçekimi yok, araç bulunduğu yükseklikte kalır.
- Üç eksen: ileri-geri, yukarı-aşağı, dönüş (durduğu yerde de döner).
- **Kumandalar (hepsi mekanizma):**
  - **Direksiyon:** yaylı, ortaya döner.
  - **El gazı:** ortası 0, ileri itince ileri, geri çekince geri. Bırakıldığı yerde kalır.
  - **Yükseklik kolu:** yaylı. Ortadayken yükseklik sabit, yukarıda yükselir, aşağıda alçalır.
  - **El freni:** çekiliyken araç yumuşakça durur, diğer kumandalar yok sayılır.
- **Çarpışma:** duvara gelince o yönde durur ama duvar boyunca kayar, takılmaz. Dönerken duvara giren köşe aracı dışarı iter. Oturanın başı da aracın parçası sayılır. Fizikli nesneleri iter. Hasar yok.
- **Binme ve inme:**
  - Koltuğa yakınken trigger ile oturulur, aynı tuşla inilir. İnince araç olduğu yerde kalır.
  - Otururken joystick ve teleport kapalıdır, baş serbestçe hareket eder.
  - Araç içinde bir tutmaç (tırmanılabilir) var. Onu tutarak oyuncu kendini araç içinde sağa sola çeker, bırakınca oturduğu yer orası olur.
- **Konfor:** hareket ederken kenar karartma, deneyim ayarı olarak.

### 5.10 Patlama

Sadece itme ve efekt. Hiçbir şey parçalanmaz ve kırılmaz.

- Tek sorguyla yarıçaptaki fizikli nesneler bulunur, en yakın 32 tanesine mesafeyle azalan tek seferlik itme uygulanır. Üst sınır ayardır.
- Efekt: havuzdan gelen parçacık, kısa ışık, ses ve mesafeye göre titreşim.
- Oyuncu itilmez (konfor).
- Etkilenen nesnelere "patlamadan etkilendi" olayı gider. Zincirleme patlama ayrı bir sistem değildir, kuralla kurulur: varil patlamadan etkilenince patlar. Bir karede en çok bir patlama işlenir, kalanlar sıraya girer.

### 5.11 Müze

Her zaman ilk sıradaki hazır deneyim. Hem vitrin hem öğretici hem de test alanı.

- Her base'in bir standı vardır: solda base, yanında ondan türetilenler. Levhada adı, ne yaptığı ve **base'den farkı** yazar.
- Her şey denenebilir ve edit mode'da değiştirilebilir. Oyuncu beğendiğini kişisel kütüphanesine kaydeder.
- Müze dosyası `platform.json`'dan bir editör komutuyla üretilir. Şablonu olup müzede olmayan nesne testte hata verir, böylece müze hep günceldir.
- Türevi olmayan base'lere eklenen örnekler: statik (masa), fiziksel (sandık), yuva (kılıf), alan (kale), üretici (top atıcı), koltuk (sandalye). Yazılar için `text` davranışı ve levha base'i eklendi.
- **Kural standı** başlangıçta oyuncunun arkasındaki duvardadır, çünkü kurallar şablona değil deneyime aittir: sayan düğme (üçüncüde konfeti), her basışta başka bir kenar efekti ya da filtre açan düğme, bakınca kızaran top. Bunu da editör komutu yazar.

### 5.12 Karakter (vücut) — Faz 3b

Eskiden oyuncu kendini görmüyordu, beldeki sadak da havada duruyor gibiydi. İki tür vücut olur:

**İnsan vücutları: sadece görünüş.** Yürüme, tutma ve çarpışma değişmez. Hepsi aynı iskelettir, parçaları açılıp kapanır.

| Vücut | Görünen parçalar |
|---|---|
| Full body | Gövde, kollar, bacaklar |
| Legless | Gövde ve kollar; belden aşağısı yok |
| Armless | Gövde ve bacaklar; eller havada |
| Head and arms | Kafa ve kollar; gövde yok |
| Hands only | Yalnız eller; aynada kafa da yok |

**Araç vücutlar: hareket de değişir.** Oyuncu aracın kendisidir, dünyayı onun gözünden ve onun boyundan görür, çubuklarla sürer. İlk sürümde elleri ve tutması yoktur.

| Vücut | Neyin üstüne kurulur |
|---|---|
| Drone | Uçan platformun `vehicle` davranışı ve `vehicle-body`; çubuklar kolların yerini alır |
| RC car | Yerde giden `car` davranışı ve `vehicle-body` |

**Kurallar:**
- **Ölçülen üç nokta:** kafa ve iki kontrolcü. Boyun, göğüs, bel ve ayaklar bunlardan tahmin edilir. Tahmin tek yerde yapılır (`BodyEstimate`); düşme algılama ve bel yuvaları da oradan okur.
- **Kollar** omuzdan ele iki kemikli çözümle uzanır. **Bacaklar** yere basar, oyuncu uzaklaşınca adım atar, çömelince bükülür; koltukta oturur, tırmanırken ellere uyar, düşerken sarkar. Ek paket kullanılmaz.
- **Kafa** oyuncunun kendisine çizilmez, sadece aynada görünür.
- **Ayna:** gerçek ayna sahneyi iki kez çizdirir. Bizimki yalnızca oyuncuyu ikinci kez çizer: vücut, kafa, kontrolcüler, eldeki ve beldeki nesneler. Oda görünmez, arka plan düz renktir.
- **Maliyet:** bütün vücut tek mesh ve tek malzeme, hedef 1–2 çizim. Vücudun çarpışması yoktur.
- **Bel yuvaları** görünen kemere takılır. Gövdesiz vücutlarda yalnızca kemer çizilir.
- **Seçim:** oyuncu vücudunu ve renklerini Hub'daki aynanın karşısında seçer, profilinde saklanır. Deneyim isterse belirli bir vücudu zorunlu kılar (ör. drone görevi). Ayarı olmayan eski dosyalar oyuncunun seçimini kullanır.

**1. adımda verilen kararlar:**
- **Boy ve kol ölçülür:** ilk açılışta "ayakta dur, kollarını yana aç" denir. Duruş kendiliğinden tanınır, 1,2 saniye kıpırdamadan durmak yeter, kontrolcüler titreşir. Göz yüksekliğinden boy, iki bilek arasından kol uzunluğu çıkar. Kolları boyuna göre fazla uzun çıkan biri oturuyor demektir; boyu o zaman kollarından hesaplanır.
- **Elle ayar:** bilek panelinin son sayfası "Body Measures": Automatic, Height, Arm length. Alttaki "Measure me" ölçümü yeniden açar. Bunlar oyuncunundur: bu bilgisayarda saklanır, deneyime ve geri almaya karışmaz.
- **Ölçülmediyse** (Skip ya da Automatic) boy, ayakta en çok durulan göz yüksekliğinden öğrenilir, uzuvlar buna oranlanır. Gözlüğü başın üstüne kaldırmak birkaç saniye içinde unutulur, çömelmek ve yere bakmak boyu değiştirmez. Gözleri 1,35 m'nin altında başlayan biri kısa değil, oturuyor sayılır.
- **Gövde** boynun altında asılıdır. Başı eğmek onu oynatmaz; çömelince hem alçalır hem öne eğilir (en çok 55°). Birkaç saniye alçakta kalıp karşıya bakan oturuyor sayılır ve sırtı yeniden dikleşir. Aşağı bakarak eğilen eğik kalır, yoksa kalça öne gelirdi.
- **Bel yuvaları kemerden ayrılmaz.** Eğilince öne kaymaz, belle birlikte yatar (göğüs eğiminin %40'ı). Otururken uyluğun üstüne kaydırmak denendi, istenmedi.
- **Yön, birlikte dönenden anlaşılır:** baş ve iki el birbirine göre sabit kalıp birlikte dönüyorsa (dönen sandalye, yerinde dönmek) gövde de aynı anda döner. Yalnız baş ya da yalnız eller dönerse dönmez.
- **Kalan fark yavaş kapanır:** gövde başı 15° geriden izler. Önde tutulan eller göğsün yönünü belirler, iki yanda duran eller gövdeyi yerinde tutar. Aşağı bakarken ve el kalçadayken dönmez, yoksa sadak elden kaçar.
- **Dirsek** ölçülmez, tahmin edilir: aşağı ve dışa sarkar, başparmağın ters yanında ve elin doğrultusunda durur. Bilinen on duruşta, bilek düzken gerçek yerinden en çok 12 cm sapar.
- **Kol her zaman kontrolcüde biter.** Oyuncunun kolu uzunsa çizilen kol esner. Yalnız omuzdan 1,1 m'den uzaktaki kontrolcü bırakılmış sayılır ve kol yana sarkar. Bu sınır tahmin edilen boya bağlı değildir: öyleyken, oturan birinin tam uzattığı kol kayboluyordu. Duvara takılan elde kol da duvarın dışında kalır.
- **El parmaksızdır:** eliptik bir gövde ve başparmak (`HandShape`). Kumandanın gövdesinin yerine çizilir, düğmeleri de üstünde durur: çubuk eğilir, tetik döner, düğmeler iner ve basılınca turuncu olur. Düğmeler gerçek yerlerinden en çok 1 mm oynar; yalnız tetik (7 mm) ve yan tuş (2 cm) yüzeye çıkmak için kayar. El hayaletken düğmeler cam gibi, katıyken koyudur; tırmanırken yorulan el kızarır.
- **Neden parmak yok:** lego eli beğenilmedi. Kumandayı kavrayan parmaklı eldiven iyiydi ama tutulan her şeyi avuca oturtma isteği doğurdu; silah, yay ve ok kumandanın ucundan tutulmaya devam ediyor. Elin şekli değişirse rig'deki düğmeler de taşınmalı, bir test bunu denetler.
- **Aynadaki kafa** boyunsuz bir küredir, doğrudan omuzların üstünde durur. Silindir kafa ve boyun denendi, başı eğince saçma duruyordu.
- **Gizlendiği yerler:** düzenleme modunda vücut hiç çizilmez, yapılan işin önüne geçmesin. Bilek paneli açıkken o kol çizilmez, yoksa ön kol düğmeleri kapatır; aynada durur.
- **Ayna** (`mirror`) Hub'da ve müzededir, raftan her deneyime konabilir. Görüntü duvarın arkasında hesaplanır, derinliği camın üstüne indirilir; böylece duvar onu örtmez, önünde duran nesneler örter. Yalnız en yakın ayna, 6 m'ye kadar çizilir.
- **Maliyet:** 1 çizim, 4.963 köşe, kare başına yaklaşık 13 µs (Mac'te), bellek ayırmaz. Aynanın karşısında 19 çizim daha gelir (vücut 1, kalanı kontrolcülerin ve taşınanların parçaları); aynadan uzaklaşınca sıfırdır. Köşeleri kendi shader'ı taşır; böylece kollar, kontrolcünün çizimden hemen önceki son yerini yakalar ve aynadaki görüntü aynı verinin ikinci çizimi olur.

**2. adımda verilen kararlar:**
- **Ayaklar dünyada durur** (`Footwork`), oyuncuyla birlikte kaymaz. Yeri 17 cm'den ya da 40°'den fazla kayan ayak adım atar, sırayla. Adım, vücudun gideceği yere atılır; hızlandıkça kısalır ve sıklaşır. Durduktan biraz sonra ayaklar toplanır. Işınlanma ve kademeli dönüş ayakları olduğu gibi taşır.
- **Zemin** her ayağın altında ayrı aranır: merdivende her ayak kendi basamağına basar, dar kalasta ayaklar ortaya toplanır. Yerdeki oynak nesnelerin üstüne basılmaz.
- **Bacak uzamaz** (`LegPose`). Yetişmeyen ayak, arkadaysa parmak ucuna, öndeyse topuğuna kalkar.
- **Zemin yoksa bacaklar sarkar:** düşerken ve uçarken. Oyundaki koltukta ayaklar koltuğun zeminine iner, yetişmezse sarkar.
- **Gerçek sandalye:** birkaç saniye alçakta kalıp karşıya bakan oturuyor sayılır ve ayakları öne gider. Çömelen birinin ayakları yerinde kalır.
- **Düşme algılama çizilen ayakları kullanmaz.** Adım tahmindir ve geriden gelir; düşmeyi geciktirirdi. Eskisi gibi boynun altına bakar.
- **Seçim** Hub'da aynanın sağındaki "Your body" panelindedir (`BodyPanel`): beş vücut, gömlek, pantolon ve kafa için sekizer renk. `profile.json` içinde saklanır, her deneyimde geçerlidir. Eller koyu kalır, yoksa üstündeki düğmeler seçilmez.
- **Deneyim ayarı** `player.body`: bilek panelinde "Body". Belirli bir vücut, oyuncunun seçiminin yerine geçer, renkler oyuncununkidir.
- **Gövdesiz vücutta kemer** yalnız bel yuvaları açıkken çizilir.
- **Koltuklu sandalye (`chair`) 10 cm alçaldı:** göz yüksekliği zaten alçaktı, vücut mindere gömülüyordu.

**2. adımın gözlük testi (2026-12-23):** vücut ve renk seçimi, el, çömelme, gerçek sandalye ve kalas kabul edildi. Adımlar biraz düzensiz ama yeterli bulundu. Seçimin oyunu kapatınca kalması henüz denenmedi. İstenen ve yapılanlar (ilk üçü gözlükte kabul edildi, düşüşe yön verme denenmedi):
- **Gövde yürünen yöne döner:** yerinde dönüp yürümeye başlayınca gövde geç kalıyordu. Oyuncu baktığı yöne (ya da ondan geriye) yürüyorsa gövde de oraya döner; çubukla hemen, odada adım atarken biraz sonra. Yana adım gövdeyi döndürmez. Tırmanmak, taşınmak ve düşmek yürümek sayılmaz.
- **Tırmanırken ayaklar ellere çapraz bağlıdır** (`ClimbingFeet`): sağ el yukarı uzanınca sol ayak çıkar, el tutununca ayak yerinde durur ve vücut onun üstünde yükselir. Yana uzanan el kendi altındaki ayağı götürür. Geride kalan ayak yarım saniye elini bekler, sonra kendi adım atar; ikisi birlikte hareket etmez.
- **Oyundaki koltukta duruş koltuğundur:** kalça koltuğun ideal yerinde, bacaklar sabit. Oyuncu eğilince ve dönünce yalnız gövde belden hareket eder, en çok 65° döner. Bel yuvaları da koltukta sabit kalır. Kalça ancak sırtın yetmediği kadar uzağa gidilince (ör. odada ayağa kalkınca) yerinden ayrılır.
- **Düşüşe kollarla yön verme** (`FallSteering`, ayar `player.steerFall`) gözlükte kabul edildi, sonra paraşütçü gibi olması istendi. Yapılan (gözlük testi bekliyor):
  - **Avatar yüzüstü yatar:** yarım saniye düştükten sonra yatmaya başlar, dizleri bükük, ayakları yukarıdadır. Oyuncunun bakışı kendiliğinden dönmez, yalnız çizilen vücut yatar.
  - **Yön, kolların havayı nasıl kestiğinden gelir:** geriye toplanan kollar ileri daldırır, öne uzanan kollar geri iter (daha yavaş), bir el ötekinden alçaksa o yana kayılır. İki yana eşit açık ya da sarkan kollar etkisizdir.
  - 4 m/s altında etkisi yoktur, hız arttıkça artar, en çok 12 m/s. Duvarların içine girmez, boyunca kayar. Düşüş hızı değişmez.
  - **Yere sert çarpınca bütün sesler aynı anda kesilir, en son yalnız çarpma sesi duyulur.** Çarpma sesi bir ara kaldırılmıştı, istenmedi. Ses, ekran aydınlanırken geri gelir.

**3. adımda verilen kararlar (gözlükte kabul edildi):**
- **Oyuncu drone'un kendisidir** (`vehicle-body`): boyu dörtte bire iner, gözleri drone'un gözündedir. Elleri, tutması ve fiziksel kafası yoktur; kontrolcüler yalnız bir panele bakarken görünür.
- **FPV gibidir, kamera drone'a sabittir** (`fixedCamera`): oyuncunun başı yalnız etrafa bakar. Odada eğilmek ya da yürümek hiçbir şey yapmaz, bakmak drone'u döndürmez. İlk sürümde drone bakılan yöne uçuyordu ve oyuncu odada kayabiliyordu, istenmedi.
- **Sürüş:** sol çubuk drone'un kendi yönüne göre ileri, geri ve yana uçurur. Sağ çubuk aynı anda hem döndürür hem yükseltir ya da alçaltır. Deneyimin dönüş ayarı drone'da geçmez, dönüş hep akıcıdır (saniyede 120°). En çok 3 m/s; dönerken hızını eski yönünde korur (`drift`), bırakınca yarım saniyede durur.
- **Eğilerek uçar** (`lean`, en çok 20°): görüntü de drone'la birlikte, gözün çevresinde yatar. Mide bulandırırsa bu değer şablondan küçültülür. "Araçta kenar karartma" ayarı burada da geçerlidir, ama yalnız hıza bakar. Dönüş karartmaz: oyuncu aracı kendisi döndürür ve nereye döndüğünü görmek ister. (İlk sürümde bir işaret hatası yüzünden yalnız sağa dönüş karartıyordu.)
- **Gimballı drone** (`camera-drone`, ayar `gimbal`): kamera gövdenin altında asılıdır. Görüntü hep düz kalır ve dönüşü yumuşak izler, yalnız gövde yatar. Çubuklar ve hızlar öteki drone'la aynıdır, yalnız dönüşü ve duruşu biraz yumuşaktır (saniyede 100°, 0,8 saniye). "Body" ayarında ayrı seçenektir; Little Drone'da ikinci pistte bekler.
- **Kamerası ayrı yönetilir:** tetiklerden biri basılıyken sağ çubuk drone'u değil kamerayı çevirir; sol çubuk uçurmaya devam eder. Kamera her yöne döner, dümdüz aşağı ve 45° yukarı bakar. Bırakınca drone'a göre çevrildiği açıda kalır. (Tetiğe kısa basınca öne baktırma denendi ve istenmediği için kaldırıldı.) Tetik çubuktan önce bırakılırsa çubuk ortaya gelene kadar kameranındır, drone birden dönmez.
- **Duvarlar:** çarpan, gözün çevresindeki kutudur (40 × 30 × 40 cm). Eğilmez, hep düz durur. Göz duvara en çok 16 cm yaklaşır.
- **İki giriş yolu:** (a) aracın **uzaktan kumandasını** elde tutup tetiğe basmak; A oyuncuyu kendi vücuduna döndürür. Kumandası olmayan araca yanında tetiğe basarak girilir. (b) Deneyimin "Body" ayarı **Drone**: oyuncu baştan sona drone'dur, A onu çıkarmaz. Yerleştirilmiş bir drone varsa o kullanılır, yoksa oyuncunun olduğu yerde yenisi oluşur. Hub'daki "Your body" panelinde Drone yoktur, çünkü bütün deneyimlerin kurallarını değiştirirdi.
- **Düzenleme modunda** oyuncu kendi boyuna döner; oynayınca drone, oyuncunun durduğu yerden devam eder. Y'yi basılı tutmak kalkış pistine döndürür.
- **Little Drone** parkuru: bir oda ve bahçe, sırayla yanan 11 kapı (masanın altı, pencere, boru, bank...). Sıradaki kapı turuncu, ondan sonraki soluktur. Bütün sıra görünürlük bağlantılarıyla kurulu, kod yoktur. Bir tur yaklaşık 25 saniye. Süre ilk kapıda başlar, son kapıda durur; en iyi süre tabelada kalır (kurallarla).
- **Uzaktan kumanda** (`remote-control`; `drone-remote` ve `car-remote`): başlangıçta kendisine en yakın duran, etiketi uyan araca aittir. Araç nereye giderse gitsin oradan devam edilir.
- **Araç bırakıldığı yerde kalır.** Drone havada, tam o noktada bekler ve pervaneleri döner (`running` çıkışı); yerde bırakılırsa pervaneleri durur. İlk sürümde yere iniyordu, istenmedi. Kumandası olmayan araç başlangıcına döner, çünkü yoksa ona ulaşılamazdı.
- **Oyuncunun vücudu geride kalır** ve aracın kamerasından görünür: başı, elleri ve elinde kumandasıyla. Oyuncu gözlükle adım atınca adım atar, kollarını sallayınca sallar. Grip bırakılsa da kumanda elinden düşmez; dönünce el hâlâ kapalıysa kumanda eldedir, açıksa düşer.
- **Üstündeki her şey onunla kalır:** bel yuvalarındaki eşyalar kemerde, iki elde tutulanlar ellerde. İki elle tutulan kumanda iki ele göre durur. "Body" ayarıyla araç olunca geride vücut kalmadığı için eşyalar düşer.
- **Maliyet:** parkurda en çok 76 çizim. Sürüş kare başına yaklaşık 2 µs (Mac'te), bellek ayırmaz.

**4. adımda verilen kararlar (gözlükte kabul edildi):**
- **Araba gerçek fizikle gider** (`car`): gövdesi dört yayın üstünde durur, yaylar zemini tekerlek kalınlığında arar. Rampadan atlar, gevşek nesneleri iter, devrilebilir. `front-left`, `front-right`, `back-left` ve `back-right` adlı parçalar tekerlekleridir. Kol ve direksiyon da bağlanabilir (`throttle`, `steer`, `brake`).
- **Sürüş:** sağ tetik gaz, sol tetik fren ve geri. Direksiyon iki çubuktan herhangi biridir. Tetikler, arabaya binince bir kez bırakılana kadar ve bir panele bakarken çalışmaz. Arabadan A ile inilir. En çok 1,4 m/s ve saniyede 120°; oyuncu onda bir boyda olduğu için 14 m/s gibi görünür.
- **Ufuk düz kalır:** araba rampada ve takla atarken yatsa da oyuncunun gözü arabanın üstünde düz durur.
- **Bakış arabayla birlikte akıcı döner,** deneyimin dönüş ayarı Snap olsa bile. İlk sürümde Snap arabada da adım adım çeviriyordu; araba hemen hep döndüğü için rahatsız etti. Dönüş ayarı Off ise bakış dönmez, oyuncu kendisi döner. Oyuncunun kendi dönüş çubuğu arabada kapalıdır. Hız kenarları karartır, dönüş karartmaz.
- **Hiçbir yerde kalmaz:** devrilip kalırsa bir saniye sonra en son düzgün durduğu yere, 40 cm'den fazla düşerse hatırladığı son yere döner. Hatırlanan yer bağlantıyla verilir (`remember`); pistte her kapı bunu yapar. Dönüş kısa bir karartmayla olur.
- **Deneyimin "Body" ayarı Car,** drone'unki gibi çalışır. Oynayınca araba, oyuncunun altındaki zemine konur.
- **Tabletop Rally** pisti: 4,6 × 2,8 m'lik masada 18 m'lik bir tur; domino duvarı, kitaptan rampa, mısır gevreği kutusundan tünel, slalom. Tur bitince ilk kapı yeniden yanar, dominolar kalkar. Tabelada tur sayısı, süre ve en iyi tur var (kurallarla).
- **Yerçekimi kapalıysa** tekerlekler zemine kendi ağırlığı kadar tutunur, araba yine sürülür. Nesne fiziği kapalıyken de sürülür.
- **Maliyet:** pistte en çok 67 çizim. Araba her fizik adımında yaklaşık 9 µs (Mac'te), bellek ayırmaz; duran araba uyur ve bir şey harcamaz.
- **Panel yazıları küçülünce kayboluyordu:** Unity bu kadar küçük bir tuvalin matrisini tersine çeviremiyor. `PanelUi` tuvali yüz kat büyük kurar, içeriği yüze böler; bir test bunu oyuncunun yirmide bir boyuna kadar denetler.

### 5.13 Gerçek eşya kalibrasyonu — Faz 3c

Oyuncunun odasındaki koltuk ve masa, oyundaki koltuk ve masayla aynı yerde olur. Örnek: vinç operatörü. Oyuncu gerçek koltuğuna oturur, elini uzatınca kabinin konsolu gerçek masanın olduğu yerdedir.

**Ölçülenler.** Hepsi kontrolcüyle, gözlük takılıyken ölçülür:

| Ne | Nasıl ölçülür | Çıkan bilgi |
|---|---|---|
| Koltuk | Otur, karşıya bak, tetiğe bas | Koltuğun yeri ve yönü, göz yüksekliği; oturma yüksekliği boydan tahmin edilir |
| Masa | Ön kenarın iki köşesine (sıra önemsiz), sonra arka kenara dokun | Yer, yön, yükseklik, en ve derinlik |
| Oyuncu | Ayakta dur, kollarını yana aç | Boy ve kol uzunluğu. **Faz 3b'de yapıldı** (5.12) |

**Kurallar:**
- **Ölçü oyuncunundur, dosyanın değil.** Bu bilgisayardaki profilde saklanır, `.vrb` içine girmez. Aynı deneyim her odada o odanın eşyasına uyar.
- **Deneyim neyin uyacağını söyler.** Koltuk nesnesi gerçek koltuğa bağlanır. Masa ya da konsol "gerçek masa" (`real-table`) diye işaretlenir ve sınırları vardır. Uyması için konsol değil koltuk oynar (2. adımın kararları). Sınırı aşan masa için koltuk sınırda durur, gerçek masanın yeri çizgiyle gösterilir.
- **Oturunca dünya oyuncuya göre yerleşir.** Bugün koltuk kafanın o anki yerine göre hizalanıyor; öne eğilmiş oturan biri yanlış yere oturuyor. Kalibre edilmiş koltukta gerçek koltuğun yeri esas alınır.
- **Araç hareket edince hizalama bozulmaz,** çünkü oyuncu ve oyun alanı kabinle birlikte taşınır. Otururken çubukla yürüme ve dönme kapalıdır (bugün de öyle).
- **Ayaktayken gerçek eşya görünür.** Oturmaya yaklaşınca gerçek koltuk ve masa ince çizgiyle gösterilir; oyuncu gözlüğü çıkarmadan yerini bulur ve çarpmaz.
- **Kayma:** gözlük yeniden ortalanınca ya da oyun alanı değişince ölçü kayar. Oturma ekranı eşyayı çizgiyle gösterir ve "uyuyor mu?" diye sorar. Uymuyorsa masanın iki köşesine yeniden dokunmak yeter.
- **Kalibrasyon yoksa** her şey bugünkü gibi çalışır. Hiçbir deneyim gerçek eşya istemez, yalnızca varsa kullanır.

**Sınır:** kontrolcüler elde kalır. Gerçek direksiyon, kol ya da klavyenin oyunda takibi kapsam dışıdır.

**1. adımda verilen kararlar (gözlükte kabul edildi, 2026-12-24):**
- **Ölçüm Hub'dadır:** aynanın solundaki "Your real seat and table" paneli (`FurniturePanel`, `FurnitureMeasuring`). Koltuk bir, masa üç tetikle ölçülür. Sonuç `profile.json` içinde saklanır (`room`).
- **Dokunan uç** kontrolcünün sapının alt ucudur, ölçerken turuncu bir topla gösterilir. Kontrolcü mühür gibi dik tutulur. Ucun yeri tahminîdir; gözlükte birkaç cm sapma çıkarsa tek bir sayı düzeltilir (`HandToEnd`).
- **Koltuğa hizalama:** oyuncu gerçek koltuğundaysa (ölçülen göz yerine yatayda 35, dikeyde 20 cm'den yakın) sanal koltuk tam onun üstüne gelir, öne eğilmiş olması fark etmez. Başka bir yerdeyse eskisi gibi kafasının yerine göre oturur. Ayaktayken sanal koltuğa oturup sonra gerçekten oturan, yarım saniye sonra kısa bir karartmayla yerine alınır.
- **Koltuk masaya bakar:** ikisinin yönü 15°'den az farklıysa koltuk masanın yönünü alır, çünkü kimse tam karşıya bakamaz.
- **Çizgiler** (`FurnitureOutline`) sanal bir koltuğa oturabilecek kadar yakınken ve oyuncu gerçek koltuğunda değilken görünür; bir de ölçümden ve sorudan sonra. Her şeyin üstünde çizilmez.
- **"Uyuyor mu?"** oyun açıldıktan ve gözlük yeniden ortalandıktan sonraki ilk oturuşta bir kez sorulur, yalnızca oyuncu gerçekten oturuyorsa. Düzeltince eşyanın kaç cm ve derece kaydığı yazar; kaymayı böyle ölçüyoruz.
- **Soru açıkken** tetik koltuktan kaldırmaz ve oturtmaz, arkadaki panellere de basılamaz. Yoksa Hub'da ölçerken tetik kütüphaneden bir deneyim açabilirdi. Bütün sorular için geçerlidir (`PromptPanel`).
- **Ayaktaki uyarı** yalnız bir kez çıkar: oyunu oturarak açanın boyu küçük tahmin edilir, ölçüm yine de takılmaz.
- **Kolçak ölçülmez.** Kullanan bir parça olunca (vinçte kolçağa takılı kollar gibi) eklenir.
- **Gözlükte ölçülen (2026-12-24):** çizgiler gerçek masanın yerinde, ucun tahminî yeri (`HandToEnd`) düzeltme istemedi. Oyunu kapatıp açınca kayma 0 cm, 0°.
- **Köşelerin sırası önemsizdir.** İlk sürümde iki dokunuşla düzeltirken önce sağ köşeye dokunmak odayı 180° çeviriyordu. Artık sağ köşe, oyuncunun sağında kalandır.

**2. adımda verilen kararlar (gözlükte kabul edildi, 2026-12-24):**
- **Konsol değil koltuk oynar,** araba koltuğu ayarlar gibi. Oyuncu gerçek koltuğundayken önündeki masa gerçek masanın yerine gelene kadar koltuk yükselir, alçalır, ileri ya da geri kayar; kalkınca yerine döner. Konsol oynasaydı üstündeki kollar, direkleri ve masanın üstünde duran eşyalar da taşınacak, uçan platformun parça adları değişip eski kayıtlardaki ayarları bozacaktı.
- **`real-table` davranışı** (`TablePlace`) masanın tablasına eklenir. Nesnenin kendi şekli tabladır; dört kenarının hangisinde oturuluyorsa o kenar sayılır. Ayarı yalnız iki sınırdır: yukarı ve aşağı 20 cm, ileri ve geri 30 cm (hazır değerler).
- **Hazır "Table" nesnesinde ve uçan platformun konsolunda açıktır.** Bir masanın önüne koltuk koymak yeter, başka ayar gerekmez.
- **Yana kaydırılmaz:** gerçek masasının ucunda oturanın önünde de direksiyon ortada kalır. Masasına açılı oturan (en çok 45°) burada da aynı açıyla oturur.
- **Sınıra takılırsa** gerçek eşyanın çizgileri otururken de görünür kalır. Soru ya da yazı çıkmaz.
- **Uçan platforma tabla eklendi;** direksiyon ve kollar onun üstüne çıktı (yaklaşık 8 cm yukarı), çünkü gerçek masanın altında kalan kola el uzanamaz. Direksiyon daha yatıktır, yoksa ileriyi kapatıyordu. Masası olmayan da bu yeni yükseklikte kullanır.

**3. adımda verilen kararlar, vinç operatörü (gözlükte kabul edildi, aşağıdaki düzeltmeler test bekliyor):**
- **Üç küçük, genel davranış** eklendi; vincin kendisi yalnız veridir (`crane` şablonu). Aynı parçalarla asansör, döner kapı ya da kargo dronu da kurulabilir:
  - `joystick`: her yöne yatan kol. İki değer verir, tetiği ayrıca bir iş yapar. Elin tuttuğu yer değil, ne kadar gittiği sayılır.
  - `mover`: söylendiği hızla kendi kendine döner ya da kayar; yumuşak başlar, sonuna gelmeden yavaşlar.
  - `winch`: halat ve kanca. Etiketi uyan, ağırlığı olan her nesneyi kaldırır.
- **Kumanda:** sol kol döndürür ve kancayı ileri geri götürür, sağ kol itince indirir, çekince kaldırır (gerçek vinçteki gibi). Kancayı sağ koldaki tetik ya da konsoldaki kırmızı düğme takar ve bırakır. Kanca kendiliğinden takılmaz; yakında bir yük varsa lamba yeşil yanar.
- **Kancanın altında yerde bir halka durur.** Gölge olmadığı için yükün nereye ineceği yukarıdan başka türlü anlaşılmıyordu.
- **Yük gerçek fizikle sallanır,** çarptığını devirir, bir yere takılırsa halat boşalır. Sallanma ayarlıdır (`swing`): hazır vinçte iki üç saniyede durulur.
- **Kabin altını göstermelidir:** konsolun ve tabanın önü camdır, kulede geniş bir tabla yoktur.
- **"Elden bırakılınca say" diyen alanlar** kancadaki yükü de elde sayar; yük yerine konup bırakılınca sayılır.
- **"Crane Operator" deneyimi:** 12 m yüksekte beş yük, her birinin yeri kendi renginde parlar. Hepsi bitince konfeti. Süre ve puan henüz yok, artık kuralla eklenebilir.
- **Maliyet:** en çok 100 çizim. Müzenin bahçesinde de yerde duran bir vinç var.

**Vincin gözlük testi (2026-12-24):** lamba, tetik, halka, dönüş hissi, taşıma ve devirme kabul edildi. İstenen ve yapılanlar:
- **Kanca sekerek iniyordu:** boş kanca da yük de artık halatla tam aynı hızda iner.
- **Takılan yük çıkmıyor, kurtulunca zıplıyordu:** takılıyken kayganlaşır ve yüzey boyunca kayar, kurtulunca halat yalnız bir adımlık gergindir.
- **Merdivenin tek bir yönde denk gelmesi gereksiz ayrıntıydı:** kabinin tabanı artık yuvarlak, altını gösteren bir camdır. Vinç nereye dönük olursa olsun merdivenden çıkılıp inilir.
- **Vincin zeminine ışınlanılır.** Genel kural oldu: kendi kendine dönen ya da kayan (`mover`) her nesnenin düz yüzeyi ışınlanma zeminidir. Kancadaki yük değildir.

### 5.14 Kamera: görüş açısı, efektler ve filtreler

**Görüş açısı (yapıldı, gözlükte kabul edildi).** Deneyim ayarı `player.zoom`: 1 göz gibidir, 0,4'e kadar geniş açı, 4'e kadar dürbün. Dosyada saklanır.
- **Gözlüğün lensi değişmez, çizilen açı değişir.** Bu yüzden dürbünde baş hareketi büyür, geniş açıda küçülür. Mide bulandırabilir; varsayılan 1'dir.
- **Geniş açıda "başımı çevirdim ama yeterince dönmedi" hissi:** görüntü başın yalnız `zoom` katı kadar kayar. Araçta bu düzeltildi (`WideLook`): bakış başın 1/`zoom` katı kadar döner, görüntü başla aynı hızda kayar. Yürürken yapılmaz, çünkü eller dünyada başla birlikte sürüklenirdi. Gözlükte kabul edildi.
- **Kendi merceğimiz** (`Core/Lens/HeadsetLens`): Unity'nin hazır ayarı (`XRDevice.fovZoomFactor`) geniş açıyı desteklemiyor ve iki gözün merkezini kaydırıp şaşılatıyor. Bizimki ek çizim getirmez. URP'nin dışarıya kapalı bir kapısını kullanır; paket güncellenince bir test bunu denetler.
- **Bilek paneli açıkken** 0,7–1,5 arasında kalır, okunsun ve basılabilsin. **Düzenleme modunda** 1'dir, ölçüler gerçek görünsün.
- **Kenarları bükülen gerçek balık gözü** bütün ekranı yeniden çizmek ister, filtrelerle birlikte yapılır.

**Kamera efektleri (Faz 4).** Görüntüyü kenarlardan değiştirir, orta açık kalır:
- **İlk set:** kanlı, kararmış, toksik, radyasyonlu. Sonra: donmuş, ıslak, yanık.
- Her birinin **gücü** vardır (0–1) ve yumuşak değişir. Kurallar sürer: "varile çarpınca kanlı 0,6", "zehirli alanda toksik artsın".
- **Teknik:** karartma halkası gibi gözün önünde tek mesh. Ekranı okumaz, tek çizimdir, Quest'te de ucuzdur.

- **Yapıldı:** ilk set. Radyasyon yavaş dalgalanır, yanıp sönmez. Deneyim ayarı `player.view`, kural eylemi "Edges"; eylem süreli ya da kalıcıdır.

**Filtreler (Faz 4).** Bütün görüntüyü değiştirir, aynı anda biri açıktır:

| Filtre | Not |
|---|---|
| Gece görüşü | Yeşil ve tonları, karanlığı aydınlatır, hafif kumlu |
| Pikselli | Piksel boyu ayarlanır |
| Siyah beyaz | |
| Sabit renk kayması | Kaç derece kayacağı ayarlanır |
| Sürekli renk kayması | Hızı ayarlanır |
| X-ray | Ekran filtresi değil: seçilen etiketteki nesneler duvarların arkasından görünür |
| Balık gözü | Kenarları büker, görüş açısıyla birlikte çalışır |
| Sonraki adaylar | Termal, sepya, ters renk, eski film, su altı dalgası, çizgi film |

- **Üç kullanım yolu:** deneyim ayarı (hep açık), kural eylemi (geçici), takılan ya da bakılan nesne (gece görüş gözlüğü, dürbün).
- **Bütçe:** renk filtreleri, pikselli ve balık gözü ekranı okuyan tek bir ek geçiş ister. "Post-processing yok" kuralı bozulmasın diye geçiş yalnız filtre açıkken çalışır ve hepsi aynı geçişte yapılır. Quest 2'de ölçülür; pahalıysa renk filtreleri orada nesnelerin kendi shader'ına taşınır, ötekiler PC'ye özel kalır.
- **Yapıldı:** tablodaki yedi filtre. Renk filtreleri, pikselli ve balık gözü tek ek geçiştedir (`Core/ViewFilterPass`), geçiş yalnız filtre açıkken eklenir. **Quest 2 maliyeti ölçülmedi:** Mac'te ve PC'de ölçülemez, Faz 7'de APK ile bakılır.
- **Takılan nesneler** (`eyepiece` davranışı): gece görüş gözlüğü, X-ray gözlüğü ve dürbün. Göze yaklaştırınca bakılır; gözlükler yüzde bırakılınca takılı kalır, elle alınınca çıkar.
- **Konfor:** panel ve eller okunur kalır. Hızlı yanıp sönme yoktur (ışığa duyarlı epilepsi).

### 5.15 Gerçek nesneler — Faz 3d

Oyuncunun isteği, kendi sözleriyle: "oyuncunun kendilerine gerçek dünyadaki nesnelerin dijital karşılıklarını koyabilecekleri bir çevreleme yapısı oluşturmak istiyorum. oyuncu sanal olarak nereye giderse gitsin relatif olarak o nesnelerin yeri değişmiyecek olması lazım. sabit nesneler olarak ele alalım. tutunma borusu, direk, başka sandalyeler, duvar, merdiven aklıma gelen buraya konulabilecek şeyler. [...] bunları kaydedip bu yapıların konumlarını kalibre ettiği bir kısım da lazım. yapmak istediğim biraz daha etrafla etkileşime geçilebilecek objeleri fiziksel nesnelerle ilişkilendirebilmek."

**Değerlendirme:** yapılabilir ve altyapının yarısı hazır. Ölçülen koltuk ve masa (5.13) zaten odanın içinde duruyor, profilde saklanıyor, çizgiyle gösteriliyor ve iki dokunuşla düzeliyor. Yenisi, bu iki eşyanın yerine sınırsız bir liste koymak ve onları gerçekten nesne yapmak.

**İki ayrı iş var:**
- **Yanında gelen oda** (istenen budur, önce yapılır): eşyalar oyun alanına bağlıdır. Çubukla yürüyünce, ışınlanınca, dönünce ya da araca binince seninle gelirler. Hangi deneyimde olduğun fark etmez.
- **Eşleştirme** (sonra): deneyimin kendi direği gerçek direğin yerine oturur. Vagon ya da kokpit gibi belli bir yerde durulan deneyimler içindir.

**Kurallar:**
- **Ölçü oyuncunundur,** `.vrb` içine girmez (5.13 ile aynı).
- **Ekleme dokunarak yapılır,** her eşya üç dokunuş (1. adımın kararları).
- **Dünyayı itmezler.** Oyuncu yürürken yanındaki duvar odaları ve eşyaları süpürürdü. Yalnız ele ve üstüne bırakılana karşı serttirler.
- **Gerçek boruyu çekmek oyuncuyu sanal dünyada taşımaz.** Tırmanma tutamağından farkı budur: vücudu zaten gerçekte çeker.

**Sınırlar ve riskler:**
- **Kontrolcü elde kalır** (el takibi kapsam dışı). Yaslanmak, dokunmak, oturmak, basamağa çıkmak rahattır; boruyu kavramak kontrolcüyle zordur. İlk denemede bakılacak ilk şey budur.
- **Gerçek merdiven tehlikelidir.** Gözlükle bir iki basamak denenir; yüksek merdiven önerilmez.
- **Yer hatası** 1–2 cm beklenir; gözlük yeniden ortalanınca hepsi birlikte kayar, iki dokunuş hepsini düzeltir.

**1. adımda verilen kararlar (gözlükte kabul edildi):**
- **Panel** (`RealThingsPanel`) Hub'da koltuk ve masa panelinin yanındadır: ekleme, listeden silme, "Do they match?" ve görünürlük. Ölçüm aynı `FurnitureMeasuring` içindedir, sonuç `profile.json` içinde `room.things` olarak saklanır.
- **Üç dokunuş:**

| Eşya | Dokunulan yerler | Çıkan bilgi |
|---|---|---|
| Boru, direk | İki uca yakın yan yüz, sonra karşı yüz | Yer, yön, uzunluk, kalınlık. 4°'den az eğikse tam dik ya da tam yatay sayılır; yere yakın biten direk yere iner |
| Duvar | İki ucu, sonra istenen yükseklik | Yer, yön, en, yükseklik. Oyuncunun durduğu taraf ön yüzüdür |
| Kutu, basamak, masa, sandalye | Üstün iki ön köşesi, sonra arka kenarı | Yer, yön, en, derinlik, yükseklik |

- **Merdiven** basamak basamak eklenir (`Box or step`).
- **Katı ve hep aynı renktir** (çizgilerle aynı mavi), gerçek olan böyle ayırt edilir. **Uzaktaki duvar yalnız çerçevedir,** gövde 80 cm'ye ya da el 40 cm'ye yaklaşınca dolar: dolu duvar arkasındaki bütün deneyimi ve Hub'ın panellerini kapatıyordu.
- **Görünürlük oyuncunun seçimidir:** her zaman (hazır değer) ya da yalnız yaklaşınca. Edit mode'da hep yalnız yaklaşınca. Her şeyin üstünde çizilmezler.
- **Hepsini düzeltmek** için koltuğun önündeki masa, yoksa bir kutu ya da masa, yoksa duvar, en son sandalye kullanılır; hangisine dokunulacağı tek başına gösterilir. Yalnız direk varsa iki dokunuş yetmez, yeniden ölçülür.
- **Maliyet:** hepsi tek mesh, 1 çizim. Yalnız görünenler değişince yeniden kurulur.

**2. adımda verilen kararlar (masa gözlükte kabul edildi, basamak ve "Room lamp" test bekliyor):**
- **Üstlerine eşya konur** (`RealTops`): elden bırakılan nesne masanın, sandalyenin ya da kutunun üstünde durur. Yürüyünce, dönünce ve ışınlanınca onunla birlikte gelir. Üstünde bir şey olan eşya hep görünür.
- **Dünyadaki başka hiçbir şey onlara çarpmaz** (hazır değer; bilek menüsünden değişir, aşağıda). Yalnız oyuncunun elinden bırakılan nesne çarpar. Bunun için "Real Things" adlı, hiçbir katmanla çarpışmayan yeni bir fizik katmanı var.
- **Basamağa çıkılır:** en çok 45 cm yüksek kutu basamaktır. Gözler yükselince gövde de yükselir, ayaklar üstüne basar; oyuncunun boyu uzamış sayılmaz. Üstüne eğilmek çıkmak sayılmaz. Ölçülünce yavaş çıkma uyarısı verilir, daha yüksek kutuda çıkmama uyarısı.
- **Dokunma ve tutunma sensörü** (`real-thing`): `touched`, `held`, `released` olayları, `touching` ve `holding` değerleri. Hangi tür eşya olduğu seçilir ya da hepsi sayılır. Müzedeki "Room lamp" örneğidir.
- **Deneyim ayarı** (`realThings`): oyuncunun seçimi (hazır değer), gizli, yaklaşınca, her zaman. Gizliyken üstlerinde bir şey de durmaz.
- **Sanal ele karşı sertlik yapılmadı:** gerçek eli zaten gerçek eşya durdurur.
- **Araçta** (drone, araba) dokunma ve basamak sayılmaz, orada beden yoktur.

**3. adımda verilen kararlar, eşleştirme (gözlükte kabul edildi):**
- **Oyundaki nesne değil oyuncu yerleşir** (`RealMatching`): deneyimin direği olduğu yerde kalır, oyuncu kendi direği tam oraya gelecek biçimde konur. Direk oynasaydı vagonun ortasında yürürdü.
- **`real-place` davranışı** (`RealPlace`) "burada gerçek olanı var" der. Ayarları: ne olduğu (direk, duvar, kutu, masa, sandalye) ve oyuncunun en çok kaç metre kaydırılabileceği (1,5 m). Hazır "Pole" nesnesinde açıktır.
- **Ne zaman olur:** deneyim başlarken yakınsa kendiliğinden. Sonradan oyuncu gerçek direğini tutup grip'e basınca oyundaki direk eline gelir. Çubukla yürüyünce ya da dönünce eşleşme biter, tutunca yeniden olur; ayrı bir düğmesi yoktur.
- **Başta oyuncunun yönü değişebilir:** dik direğin çevresinde nerede durulduğu serbesttir, oyuncu başlangıç yerinin olduğu tarafa konur, yoksa duvarın içine düşebilirdi. Tutunca olanda dünya hiç dönmez.
- **Tutarken çubuk ve ışınlanma kapalıdır,** gerçek direk seninle gelemez. Eşleşen oyun direğinden tırmanılmaz, oyuncuyu da engellemez.
- **Eşleşen eşya bir kez görünür:** mavi olanı gizlenir, yerinde deneyimin kendi direği durur.
- **Yatay boru, basamak, masa ve sandalyede** yükseklik farkı en çok 12 cm olabilir; daha fazlaysa eşleşmez ve gerçeği mavi görünür.
- **Hareketli zemin ayakta duranı da taşır** (`PlayerRide`). Önceden yalnız koltuk taşıyordu, asansör ya da dönen platform oyuncunun altından kayıyordu. Kendi kendine hareket eden her `mover` için geçerlidir. Zemine bırakılan gevşek nesneler hâlâ taşınmaz.
- **`mover` gidip gelebilir** (`returns`, `wait`): ucunda bekleyip döner. Tramvay, asansör, gezen platform kural yazmadan kurulur.
- **"Harbour Tram" deneyimi:** 180 m'lik hatta iki durak arasında gidip gelen açık bir tramvay. Üç direk, dört koltuk, acil fren. Gerçek direği tutunca tavandaki lamba yanar. Gerçek direği olmayan da sarı direğe tutunabilir. En çok 99 çizim (Mac ölçümü).

**Gözlük testi (2026-12-26) ve ardından yapılanlar:**
- **Kabul edilenler:** sarı direk gerçek direğin yerinde, tutunca el ile direk ayrılmıyor, mide bulanmıyor, bırakıp yeniden tutmak rahatsız etmiyor. Yer doğruluğu "fikir verecek kadar yakın". Masaya bırakılan nesne kalıyor, iki dokunuş her şeyi düzeltiyor.
- **Kontrolcü eldeyken gerçek eşya kavranamıyor.** Oyunda "tutunmak" bu yüzden dokunup grip'e basmaktır. Hiçbir deneyim oyuncunun gerçek bir şeye ağırlığını vererek tutunmasını istemez.
- **Bilek menüsüne bir satır eklendi** (`RealThingsRow`, dört küçük düğme yan yana), her sayfada ve her deneyimde görünür. Gözlükte kabul edildi; uzun yazılı düğme isteğe göre tek kelimeye indi. Oyuncunun kendi tercihidir, `profile.json` içinde `room.opacity` ve `room.contact` olarak saklanır:
  - **Görünürlük:** "Fainter" her basışta %25 azaltır (en az %25), "Hide" görünmez yapar, "Solid" tam görünür yapar. Ölçerken ve çizgiler sorulurken hep tam görünürler. Hub'daki "always / when near" ayrı bir seçimdir ve durur.
  - **Etkileşim,** tek düğmeyle sırayla: "Holds" (hazır değer: elden bırakılan üstünde kalır), "Blocks" (her şey çarpar), "Off" (hiçbir şey çarpmaz).
- **"Blocks"** (`RealObstacles`): atılan top gerçek duvardan ve direkten seker, düşen şey masada kalır ve masayla birlikte gelir. **Yalnız oyuncu bir yerde dururken** geçerlidir; çubukla yürürken, ışınlanırken ya da araçta giderken duvar odadaki her şeyi süpürürdü. İçinde bir nesne duran eşya, o nesne çıkana kadar sertleşmez, yoksa nesne fırlardı. Oyuncunun elleri ve gövdesi hiçbir zaman çarpmaz.
- **Görünmez ile etkisiz ayrı şeylerdir:** gizlenen masa hâlâ eşya taşıyabilir. Deneyim bunları gizlediyse (`realThings: Hidden`) menüde "not here" yazar ve ikisi de çalışmaz. Dokunma sensörü ve eşleştirme bu düğmeden etkilenmez.

### 5.16 Oyuncunun kendi modelleri

**İstek (2026-12-26):** oyuncu kendi 3B modelini yükleyebilsin; hem klasörden çalışsın hem de paylaşılan level dosyasının içinde taşınsın.

**Kullanıcının kararları:**
- **İki klasör yolu da var.** Ortak `Models` klasörü (Windows'ta `Belgeler/VrBaseline/Models`) her deneyimin rafında "Models" sekmesidir. Ayrıca bir deneyim tek `.vrb` yerine açık bir klasör de olabilir.
- **Yalnızca GLB.** Animasyon oynamaz, model tek bir şekildir.
- **Ağır model reddedilmez,** yalnızca uyarılır.
- **Alan kişi modeli kullanabilir:** remix'lerken raftadır, Keep ile kendi `Models` klasörüne geçer.
- **Çarpışma ayarsızdır:** yerinde duran model birebir şekliyle, hareket eden ya da elle tutulan model sade bir dış kabukla çarpışır.

**Nasıl çalışır:**
- Model `ObjectShape.Model` adlı bir şekildir; hangi dosya olduğunu nesnenin `model` alanı söyler. Boyut, renk, davranış, kural, parça ve raf öteki şekillerdeki gibi çalışır. Properties'teki "Model" satırı var olan bir nesnenin görünüşünü modelle değiştirir.
- Oyun içinde modelin kimliği adı ve içeriğinin özetidir (`chair-3fa9c21b04`), bu yüzden iki kişinin "chair" modeli karışmaz. Dosyada okunur ad kalır: `models/chair.glb` ve `"model": "chair"`.
- Deneyim kullandığı modelin kopyasını taşır. `Models` klasöründeki dosya sonradan değişse de silinse de deneyim bozulmaz.
- **Klasör hâlindeki deneyim:** `Experiences` içinde `experience.json` bulunan her klasör bir deneyimdir (`manifest.json`, `cover.jpg`, `models/`). İçindeki dosyalar dışarıdan değiştirilebilir; Hub'dan yeniden açınca görünür. Hub'daki "Unpack" dosyayı klasöre, "Pack" klasörü dosyaya çevirir; eskisi `Deleted` klasörüne gider.
- **Okuyucu kendi kodumuzdur, paket eklenmedi.** glTFast yabancı dosyada güvenli çalışmak için proje genelinde ayar istiyor, oysa `.vrb` tam olarak yabancı dosyadır. Bizimki her okumayı sınırla denetler ve arka planda çalışır. Dokusuz renkler tek dokuda toplanır, düşük poligonlu bir model tek çizim olur.
- **Okunamayanlar:** Draco ya da meshopt ile sıkıştırılmış dosya nedeni yazılarak açılmaz. WebP ve KTX dokular boş kalır. Metal parlaklığı ve normal haritası çizilmez.
- **Tek sert sınır** yabancı dosyanın bilgisayarı kilitlememesi içindir: model başına 512 MB ve 10 milyon üçgen, deneyim başına 1 GB, doku kenarı 8192.

## 6. Etkileşim ve fizik kuralları

- **Fizik sadece gereken yerde:** ortam sabit çarpışma alanlarından oluşur. Fizik bileşeni (Rigidbody) sadece tutulan, fırlatılan veya devrilen nesnelere eklenir. Hareketsiz nesneler uyur.
- Fizik adımı gözlüğün yenileme hızına eşitlenir, yoksa tutulan nesne titrer.
- **Tutma:** nesne tutulduğu yerden tutulur. Silah gibi nesnelerin kendi tutma noktası ve el pozu olur; nesne boştayken ilk alan el oraya oturur. İki elle tutarken biri bırakınca diğeri olduğu yerde kalır, tutamağa atlamaz.
- **Tutma türü** nesne bazında seçilir:
  - fizikli (çarpar, içinden geçmez)
  - kinematik (ucuz, içinden geçer)
- **Fırlatma:** kontrolcünün son karelerdeki hızı yumuşatılarak nesneye aktarılır. Steam Link titremesine karşı ayarlanır.
- **Ağırlık:** kütle tutuşu etkiler. Ağır nesne elin gerisinden gelir, tek elle zor kalkar. İki elle tutma ancak ağırlık deneyimi tasarlanmışsa anlam kazanır.
- **Yerleştirme:** yuva varsa nesne yuvaya oturur, yoksa havada da bırakılabilir.
- **Eko mod:** bir yere değerek yuvarlanan ya da dönen nesne yavaşça durur ve uyur. Havadaki, itilen, devrilen nesneye karışmaz. Nesnede `physics.eco`, deneyimde `objectEco`; ikisi de varsayılan olarak açıktır.
- **Hızlı nesneler** (top gibi) için sürekli çarpışma algılama kullanılır.
- **Fiziksel vücut parçaları** (el, kafa) ortak bir bileşendir. Gözlük veya kontrolcü takip edilir, çarpma hızı aktarılır.

## 7. Hazır deneyimler

Oyunla gelen ve remix edilebilen deneyimler. İlk üç kabul deneyimi ayrıca editörün ölçüsüdür: Faz 5 sonunda üçü de gözlüğün içinde sıfırdan kurulabilmeli.

| Öncelik | Deneyim | Ne gösterir | Faz |
|---|---|---|---|
| 1 | **Müze** (5.11) | Bütün base'ler ve türevleri | 2, sonra her fazda büyür |
| 2 | Kalasta yürümek, eşyalarla fizik, ortaya kafa vurmak | Oyuncu fiziği, tutma, alan ve etki | 2 |
| 3 | **Shooting Range, Escape Room, Rock Tower, Fairground, Juice Bar** (7.4) | Var olan parçalarla ve bağlantılarla kurulan oyunlar: skor, süre, aşama, kilit | Faz 4'ten önce, 2026-12-25 |
| 4 | **Sky Courier, Goalkeeper, Skydive Rings, Castle Archery, Night Shift** (7.5) | Araçla görev, dalgalar, düşüş, gerilim; yine yalnızca bağlantılarla | Faz 4'ten önce, 2026-12-25 |
| 5 | **Submarine, Chain Reaction, Fruit Dojo, Mine Cart, Beat Studio** (7.6) | Araçla keşif, düzenek kurma, refleks, raylı yolculuk, müzik; yine yalnızca bağlantılarla | Faz 4'ten önce, 2026-12-26 |

Bütün fikirler, gruplar ve öncelik sırası `EXPERIENCES.md` içinde.

### 7.1 Kalasta yürümek

- Çok temel: gökdelenin tepesinde ince bir yol var, yürüyorsun, düşersen aşağı iniyorsun. Asansör, skor veya ek görev yok.
- Odada gerçekten yürüyerek oynanır.
- **Deney:** düşmeyi algılamanın üç yöntemi yazılır, deneyim ayarlarından değiştirilerek karşılaştırılır:
  - a) kafadan aşağı dikey ışın
  - b) kafa ve gövde yönünden ayak konumu tahmini
  - c) ikisinin, kısa bir tolerans süresiyle birlikte kullanımı
- Yükseklik hissi için aşağıda kalabalık bir şehir (sokaklar, bulvar, pencereli binalar), sis, rüzgâr sesi.
- Düşerken yürüme, teleport ve dönüş kapalıdır. Yön kollarla verilir (5.12).
- Yere çarpınca ekran kararır ve bütün sesler kesilir, 5 sn sonra "Hold Y to restart" yazar. En son duyulan ses çarpmadır. Sol Y'yi basılı tutmak her zamanki gibi başlangıç noktasına döndürür.
- Düşüşte mide bulantısını önlemek için karartma seçeneği olur.

### 7.2 Eşyalarla fizik

- Etraftaki eşyaları tutmak, kaldırmak, bir yere koymak, fırlatmak, devirmek.
- Olabildiğince gerçekçi ama hafif.
- Bölüm 6'daki tutma, ağırlık, yuva ve fırlatma kurallarının tamamı burada test edilir.
- Nesne sayısı performans göstergesine bakılarak belirlenir.

### 7.3 Ortaya kafa vurmak

- Sadece o an: orta açılıyor ve bir kale var.
- Atıcı topu her seferinde farklı bir noktaya düşecek şekilde gönderir.
- Kafa, gözlüğü takip eden fiziksel bir gövdedir ve topa hızıyla vurur.
- Kale, "kale alanı + `top` + konfeti" hazır nesnesiyle kurulur. Top kaleye girince belli olur.
- Skor yok. Deneysel ve sade.

### 7.4 Beş yeni deneyim (2026-12-25)

- **Karar:** yalnızca var olan şablonlar, davranışlar ve bağlantılar kullanıldı. Yeni davranış yazılmadı, `platform.json` değişmedi. Deneyime özel varyantlar kendi dosyasının `templates` bölümünde.
- **Kurallara çevrildi (Faz 4):** atış poligonu 57 bağlantıdan 10 kurala, kaçış odası 53 bağlantıdan 14 kural ve 1 bağlantıya indi. Kalan bağlantı basınç plakasından kapıya giden sürekli değerdir.
- Skor, süre, aşama ve kilidin nasıl kurulduğu `EXPERIENCES.md` bölüm 4'te.
- **Shooting Range:** hedefler 8 / 14 / 20 m'de, 10 / 25 / 50 puan; tur 60 sn; madalyalar 200 / 400 / 700. İki patlayan varil 25 puandır ve yanındaki hedefleri devirir, onlar da sayılır.
- **Escape Room:** fenerin ve lambaların ışığı yalnızca PC kalite seviyesinde görünür. Quest ayarında oda loş kalır, ipucu yine okunur.
- **Rock Tower:** kolay rotada yaklaşık 2,45 m'de bir set var. Set aralığı düşüşün sert iniş sınırının (8 m/s) altında kalması için seçildi.
- **Fairground:** üç stant ortak bilete yazar, bir oyuncunun turu 2 dk.
- **Juice Bar:** 12 sipariş sırayla döner (1–3 şişe), vardiya 3 dk.
- **Açık:** beşinin de gözlük testi yapılmadı. Mesafe, zorluk ve yorgunluk sayıları ilk tahmindir.

### 7.5 İkinci beşli (2026-12-25)

- **Karar:** 7.4 ile aynı kural geçerli: yeni davranış yok, `platform.json` değişmedi. Uçan platform görevi (Sky Courier) Faz 6'dan öne alındı.
- **Sky Courier:** beş koli, beş çatı, süre ileri sayar. Aracın çarpışma kutusu katı parçalarının hepsini sarar ve içinde kalan koliyi duvar sayar; bu yüzden kargo parçaları katı değildir. Sokağa düşen koli rafa döner.
- **Goalkeeper:** 5 + 7 + 8 = 20 şut, topun uçuşu yaklaşık 1,2 / 1,0 / 0,85 sn. Madalyalar 7 / 12 / 16 kurtarış. Eller yalnızca kavrarken katıdır; hep katı olunca el eldiveni masadan itiyordu.
- **Skydive Rings:** 820 m'den kolay ve zor iki rota, onar halka, düşüş yaklaşık 13 sn. Madalyalar 5 / 8 / 10 halka.
- **Castle Archery:** 3 dalga, 9 araç, 18 kalkan, 3 kalp; araçlar 50 m'yi saniyede 1–2 m ile gelir.
- **Night Shift:** altı nokta, 45'lik eski pil ve iki dolu yedek (dakikada 60 harcar), beş küçük korku. Quest ayarında ek ışıklar kapalı olduğu için ortam ışığı bilerek yüksek tutuldu.
- **Açık:** beşinin de gözlük testi yapılmadı. Zorluk Mac'te betikle oynatılarak ayarlandı. Skydive Rings ve Sky Courier için konfor ayrıca denenmeli.

### 7.6 Üçüncü beşli (2026-12-26)

- **Karar:** 7.4 ile aynı kural geçerli: yeni davranış yok, `platform.json` değişmedi. Listede iki bölüm kalmıştı (Submarine, Chain Reaction); Fruit Dojo, Mine Cart ve Beat Studio yeni fikir olarak eklendi. Sıradaki beş aday `EXPERIENCES.md` bölüm 3'te.
- **Submarine:** beş sandık, hava yaklaşık 3 dk yeter ve yol üstünde yenilenir. Hava ya da gövde bitince denizaltı istasyona döner, bulunan sandıklar kalır. Kumandalar gerçek masaya bağlı değil: araç hareket ederken gerçek masa yerinde kalır.
- **Chain Reaction:** altı eksik parça ve işaretsiz bir son bölüm. SET UP her şeyi yeniden dizer, yerine konmuş parçalar yerinde kalır.
- **Fruit Dojo:** tur 60 sn, en çok 154 puan, bomba −5. Madalyalar 43 / 77 / 111.
- **Mine Cart:** 120 m yol, gidiş 40 sn, dönüş aynı yoldan; en çok 1480 puan, madalyalar 270 / 550 / 810. Yol iç içe `mover`'lardan oluşur; 16 kat sınırı yolun uzunluğunu da sınırlar.
- **Beat Studio:** sekiz çubuklu ksilofon, beş davul, iki rehberli şarkı, 4 ses × 8 adımlık döngü çarkı. Düğmeler açık başlayamadığı için hazır ritim yok, ilk ritim küçük beyaz noktalarla gösterilir.
- **Kod düzeltmesi:** uzun süre dönen bir zeminde ayakların dönüşü zamanla bozuluyordu (`Footwork.Ride`); düzeltildi ve teste bağlandı.
- **Açık:** beşinin de gözlük testi yapılmadı. Mine Cart ve Submarine'de konfor, Fruit Dojo ve Beat Studio'da kılıç ve tokmağın eldeki açısı ayrıca denenmeli.

## 8. Görseller ve içerik

- Faz 5'e kadar her şey temel Unity şekilleriyle kurulur.
- **Karar (2026-12-26):** dışarıdan model alınmaz. Mobilya, doğa, yiyecek ve silahlar yer tutucu olarak temel şekillerden, uzatılıp birleştirilerek kurulur. Rafta "Things" sekmesinde durur (4 sayfa, 48 eşya); boyutu, rengi, parçaları ve davranışı her nesne gibi değiştirilebilir.
- Eşyalar `Templates/things.json` dosyasındadır, platform şablonlarıyla birlikte yüklenir. Müzeye girmez: müze yalnızca base objeleri ve varyantlarını gösterir.
- Az sayıda ortak renk kullanılır, böylece aynı renkteki parçalar birlikte çizilir.
- Oyuncunun kendi modelini yüklemesi: 5.16.

## 9. Aşamalar

Her faz oyuncunun yapabildiği yeni bir şeyle biter. Numaralar ad olarak kaldı; yapım sırası 5 → 8 → 6 → 7 (2026-12-26 kararı), tablo da bu sırada.

| Faz | Bitince ne yapabiliyorsun | Durum |
|---|---|---|
| **0 — Altyapı** | Proje iki makinede açılıyor, gözlükte çalışıyor | Tamam |
| **1 / 1b — Oyuncu çekirdeği** | Yürüme, tutma, fırlatma, iki el, yuva, kalas ve kafa denemeleri | Tamam |
| **2 — Hub ve dosya** | Oyun Hub'da açılıyor. Müze dahil deneyimleri kütüphaneden seçip oynuyorsun. Klasöre atılan `.vrb` listede çıkıyor | Gözlükte kabul edildi |
| **3 — Remix** | **İlk başarı.** Hazır bir deneyimi gözlükte değiştirip farklı kaydediyor ve kütüphanenden oynuyorsun | Gözlükte kabul edildi. Dağıtım adımı Faz 6'ya alındı |
| **3b — Karakter** | Hub'da vücudunu seçiyorsun, aşağı bakınca kendini görüyorsun, sadak görünen kemerinde asılı. Drone ya da RC araba olup oynayabiliyorsun | Gözlükte kabul edildi |
| **3c — Gerçek eşya** | Koltuğunu ve masanı bir kez ölçüyorsun. Vinç operatörü kabininde otururken konsol gerçek masanın yerinde duruyor | Kabul edildi. Vinçteki düzeltmeler gözlük testini bekliyor |
| **3d — Gerçek nesneler** | Odandaki duvar, direk, boru, basamak ve sandalyeler oyunda da yanında; nereye gidersen git sana göre yerleri değişmiyor. Tramvayda tuttuğun direk gerçek direğin | Gözlükte kabul edildi; basamak ve "Room lamp" test bekliyor |
| **4 — Kurallar** | "Bir şey olunca bir şey olsun"u kartla ve kabloyla kuruyorsun. Patlama var. Atış poligonu ve kaçış odasının mantığı kural kartlarıyla kurulmuş | Yazıldı, gözlük testini bekliyor |
| **5 — Sıfırdan inşa** | Boş alanda, gözlükten çıkmadan yeni bir deneyim kuruyorsun. Temel şekillerden hazır eşyalar var | Yazıldı, gözlük testini bekliyor |
| **8 — Monitör editörü** | VR editöründe yapılan her şey klavye ve fareyle de yapılıyor | Yazıldı, Windows testini bekliyor |
| **8b — Kendi modelin** | Klasöre attığın `.glb` dosyası rafta çıkıyor, tutuluyor, düşüyor, kurallarda kullanılıyor ve paylaştığın `.vrb` ile birlikte gidiyor | Yazıldı, gözlük ve Windows testini bekliyor |
| **6 — PC sürümü 1.0** | `.vrb`'yi arkadaşına veriyorsun, o da kendi PC'sinde çift tıklayıp oynuyor. Yabancı biri yardım almadan kurup oynuyor ve ilk remix'ini yapıyor | |
| **7 — Quest APK** | Aynı oyun ve aynı `.vrb` dosyaları Quest 2'de bilgisayarsız çalışıyor | |
| **Belki sonra** | Çevrimiçi deneyim listesi, skor sıralaması | Kapsam dışı |

### Teslim düzeni

- Faz içi kararlar Claude'a aittir ve buraya yazılır. Sana yalnızca hedefi, kapsamı ya da maliyeti değiştiren konular sorulur.
- Her faz sonunda Claude derler, testleri çalıştırır, Mac'te dener ve commit'ler. Push'u kullanıcı yapar.
- Ardından gözlük için bir test listesi verilir: önce **asıl odak** (en çok merak edilen 1–3 şey), sonra kısa kontrol listesi. Hedef süre 10–15 dakika. Liste dışında gördüğün tuhaflıkları da yaz.
- Gözlükte çıkan sorunlar bir sonraki fazdan önce düzeltilir.

### Faz 2 (kalan) — Hub ve dosya

5. **Core ve Hub:** `Core.unity` build sahnesi olur. Rig, karartma, respawn, `FallDetector` ve yükleyici buraya taşınır. Kütüphane kartları, Play / Copy / Delete, deneyimden Hub'a dönüş, deneyimi baştan başlatma.
6. **`.vrb`:** okuma, yazma, klasör tarama, güvenlik sınırları, bozuk ve yeni sürüm dosya mesajları, kapak resmi. Hazır deneyimler için dizin dosyası (Quest'te `StreamingAssets` klasörü listelenemiyor).
7. **İçerik:** müze üreticisi ve ilk müze. Kalas, eşyalarla fizik ve kafa sahneleri dosyaya çevrilir. Kodda sabit duran geliştirici kısayolları (sağ A atış, sağ B yöntem değiştirme) kaldırılır, sağ B edit mode'a ayrılır. `Launcher` ile `Spawner` aynı işi yapıyor, birleştirilebiliyorsa birleştirilir.

**Dilim 5–6 ve müze: kararlar ve durum (2026-12-22, gözlük testi bekliyor):**
- **Akış:** `ExperienceSession` Hub ile deneyim arasındaki geçişi yönetir. Oynamak her zaman dosyadan kurar, oynarken olanlar dosyayı değiştirmez. Deneyimden çıkış ve baştan başlatma bilek panelinin altındaki "Back to Hub" ve "Restart" düğmelerindedir.
- **Kütüphane:** silinen dosya `Deleted/` klasörüne taşınır, kalıcı silinmez. Rename VR klavyesiyle, Edit düğmesi edit mode ile Faz 3'te gelir.
- **Deneyim verisine eklenenler:** `spawn` (başlangıç yeri, yönü, düşme sınırı), `environment` (gökyüzü, ortam ışığı, güneş, sis) ve nesnelerde `description`. Eski dosyalar varsayılan değerlerle açılır.
- **Hazır deneyimler** `StreamingAssets/Experiences/index.json` dizininde sıralanır; kapakları aynı adlı `.jpg` dosyasıdır. `base-objects` yalnızca `PlayerSandbox` içindir, dizinde yoktur.
- **Müze:** `VrBaseline > Build Museum` komutu `museum.json` dosyasını üretir. `platform.json` değişince yeniden çalıştırılır; eksik şablonu test yakalar.
- **Çizim yükü:** kıpırdayamayan nesneler yüklenince renk ve bölgeye göre birleştirilir (`SceneryMerger`), okunamayacak kadar uzaktaki yazı çizilmez. Araç ve vinç gibi bütün olarak hareket eden nesnelerin parçaları da kendi içinde birleşir (`IWholeBehaviour`): müze girişi 381'den 296'ya, vinç 73'ten 24'e indi (Mac ölçümü). **Müze yine de 100–200 bütçesinin üstünde**, odalara bölünmeli. Edit mode'da nesneler tek tek seçileceği için birleştirme orada kapatılacak.

**Dilim 7'nin kalanı: kararlar ve durum (2026-12-22, gözlük testi bekliyor):**
- **Üç deneyim dosya oldu:** `plank-walk`, `head-ball`, `physics-room`. Ölçüler ve ayarlar 1b sahnelerinden birebir alındı. Eşyalarla fizik odasına yazılar, şarjörlü gerçek silah ve yuva kilidini açan düğme eklendi; kafa sahnesine "Throw now" düğmesi ve "Hide the path" anahtarı.
- **Şehir:** `CityGenerator` yazılmadı. Şehir tek bir nesne olarak dosyada duruyor; editörde tek nesne görünür. (Gözlük testinden sonra büyütüldü, bkz. aşağıda.) `SceneryMerger` artık büyük nesneleri kendi boylarına göre geniş bölgelerde birleştiriyor.
- **Teleport açığı kapandı:** dosyadan kurulan deneyimlerde (müze dahil) ve Hub'da teleport edilecek yüzey yoktu. Artık deneyimdeki duran, katı ve yukarı bakan her yüzeye (en fazla 40° eğim) teleport edilir (`TeleportSurfaces`).
- **Kısayollar kalktı:** sağ A atış ve sağ B yöntem / top yolu değiştirme kodda yok, sağ B edit mode için boş. Düşme yöntemi bilek panelinde.
- **`Launcher` ile `Spawner` ayrı kalıyor:** biri oyuncunun kafasını hedefleyip yolu çizer, diğeri baktığı yöne nesne üretir. Birleşince tek panelde 17 ayar olurdu. `Launcher` hep oyuncunun kafasını hedefler, `player.head` gibi adlara şimdilik gerek kalmadı.
- **Veriye eklenenler:** yarı saydam renk (`#RRGGBBAA`), `physics.absorbs` (file ve kum gibi, çarpan şeyi sektirmeyen yüzey), yuvada `locked` girişi, `Launcher`'da `autoFire` ve `showTrajectory` girişleri.
- **Mac'te ölçülen:** dört deneyim Hub'dan açılıp Hub'a dönülüyor. 499,7 m düşüş 10 sn, 100 m/s ile sokağa iniş. 8 ve 16 m/s şutlar fileye takılıp kalede kalıyor. Fizik odasında hiçbir nesne kendiliğinden kıpırdamıyor. Çizim çağrısı üç deneyimde 79–90, müzede 250 (yaklaşık 60'ı Mac simülatörünün arayüzü).
- **Eski sahneler** `PlankWalk` ve `HeadBall`, dosya sürümleri kabul edilince silindi (2026-12-23, git geçmişinde duruyor). Onlardan kalan ve artık kullanılmayanlar: `Launcher`, `AreaSensor` ve `ConfettiEffect` içindeki Inspector alanları; `Ball.prefab`; `City*`, `Pitch*`, `Goal*` malzemeleri. Faz 3b'nin başında temizlendi (`City.mat` paletten kullanılıyor, kaldı).

**Bitti:** dört deneyim Hub'dan açılıp oynanıyor ve Hub'a dönülüyor. Kaydet → yükle aynı veriyi veriyor. Bozuk dosya Hub'ı düşürmüyor.
**Gözlük testinin asıl odağı:** hiç denenmemiş base objelerin hissi (mekanizma, tırmanma, araç, yuva). Editör bunların üstüne kurulacak.

### Faz 2 gözlük testi ve düzeltmeler (2026-12-22)

Kabul edilenler: 72 FPS, Hub ve yazıların okunurluğu, Restart / Back to Hub, tırmanma, yuvalar, kafa topu, fizik odası, teleport. Bulunan sorunlar ve yapılanlar:

- **Zemin altına düşme:** 0,3 m'den alçak basamaklarda düşüş başlıyor ama iniş kabul edilmiyordu. Artık alçak basamak yerçekimine bırakılır (`_stepHeight`). Ek güvenlik: altta hiçbir zemin kalmadıysa oyuncu yolda geçtiği zemine geri konur.
- **Gövdenin "her şeyden geç" hâli** tek yerde yönetilir (`PlayerRig`): oturma ve düşme üst üste gelince gövde kalıcı olarak hayalet kalabiliyordu.
- **Uçan platform:** çarpmışken dönünce duvarın içine giriyor, sonra duvarı görmüyordu. Artık dışarı itilir. Kumandalara ölü bölge (`deadZone`) geldi, direksiyon ve kollar oturana yaklaştı. Araba tipi sürüş Faz 3b'nin 4. adımında geldi (5.12).
- **Kol, kapı, çekmece, tekerlek** bırakınca elin hızıyla kayar (`glide`, saniye; 0 = hemen durur). Platformun kolları kaymaz.
- **Buton:** `ghostHands` kapatılırsa hayalet el basamaz.
- **Basınç plakası:** oyuncu algılanmıyordu, çünkü fizik sorguları karakter gövdesini %80 boyda görür ve ayaklar plakaya değmez. Topun basmaması doğru (0,4 kg, plaka 5 kg ister); müzede yanına sandık kondu.
- **Bel yuvaları:** rig'in parçası, iki kalçada birer tane. Yalnızca elden bırakılanı alır (`onlyFromHand`) ve 3 kg'dan ağırı almaz (`maxKg`). Bel kafadan tahmin edilir; oyuncu aşağı bakarken yerinde kalır.
- **Şarj istasyonu** doluluk yüzdesini hep gösterir, pil şarjına göre renk değiştirir (`color` davranışı, `text` içinde `#` = bağlantıdan gelen sayı, yuvada `charge` çıkışı).
- **Blaster:** namlu uzadı, öne ikinci el için tutamak geldi, şarjör arkaya kaydı.
- **Yay:** ok kiriş tutulunca görünür (`spawner.load`). **Av yayı ve sadak** eklendi: ok sadaktan alınır, kirişe değince kiriş oku elden devralır, el kirişi tutar (`takesFromHand`). Yeni davranışlar: `socket-launch` (yuvadakini fırlatır), `refill` (yuvayı dolu tutar).
- **Meyve sıkacağı** eldeki meyveyi almaz, bırakınca alır (`ignoreHeld`). Dönüştürücüde `intake`: `Vanish` (anında), `Shrink` (küçülerek), `SinkIn` (olduğu gibi içine girerek).
- **Kalasta yürümek:** şehir 80 parçadan yaklaşık 670 parçaya çıktı; pencereler dokusuz bir shader'dan gelir (`Facade.shader`), bütün şehir tek malzemedir ve bölge bölge birlikte çizilir. `facade` malzemesi diğer deneyimlerde de renklendirilerek kullanılabilir. Düşerken rüzgâr sesi, hız çizgileri, artan titreşim, yere çarpınca kısa karartma (`FallFeedback`).

**İkinci gözlük testi (2026-12-23):** zemin altına düşme, platformla duvardan geçme ve şarjörün yanlışlıkla çıkması görülmedi, müze girişinde FPS düzgün. İstenen ve yapılanlar:

- **Şarjör doldurucu** (`ammo-loader`): yuvasına konan şarjörü mermi mermi doldurur (0,15 sn'de bir), ekranı sayar. Müzede boş bir şarjörle, fizik odasında masada. Yuvaya `amount` çıkışı geldi (içindeki kaynağın miktarı).
- **İki elle tutuş:** tutamaktaki el bırakınca diğer el tutamağa atlıyordu (ölçüm: 23 cm sıçrama, şimdi 0).
- **Düşünce karanlık:** `restartAfterFall` ayarı, `FallEnding`. Sert iniş 8 m/s üstüdür (yaklaşık bir kat). Karanlıkta hareket kapalıdır, sol Y reset'i çalışır. Edit mode'da devreye girmez.
- **Karakter:** oyuncu sadağı denerken kendini göremediğini fark etti; 5.12 ve Faz 3b eklendi.

**Üçüncü gözlük testi (2026-12-23):** iki elle tutuş, şarjör doldurucu ve sadak kabul edildi. İstenen ve yapılanlar:

- **Karanlıkta A yerine Y:** başa dönmek zaten sol Y'yi basılı tutmaktı; ikinci bir tuş kaldırıldı.
- **Takılı oku geri alma:** ok, yayın önünden tutulup kirişten çıkarılır. Yuvada `takeOutAhead`: el nesneyi ancak yuvanın bu kadar önünden alabilir, böylece kiriş tutulabilir kalır. Elle çıkarılan nesneyi yuva, uzaklaşmadan elden geri almaz.
- **Eko mod** (`EcoMotion`): 2,5 m/s ile itilen top eskiden 9 sn sonra hâlâ 1,6 m/s ile gidiyordu, şimdi 3,2 m'de ve 6 sn'de duruyor. Nesne bazındaki tik, Faz 3'ün özellik paneliyle gözlükten değiştirilebilir olacak; deneyim ayarı bilek panelinde.

### Faz 3 — Remix

1. **Komut katmanı:** ekle, sil, değiştir, geri al / yinele; tek nesneyi yeniden kurma; oynama ile edit arasında geçiş. **Tamam**, sonraki adımların içinde gözlükte kullanıldı; kararlar aşağıda.
2. **El araçları:** Walk / Fly / Miniature, seçme, taşıma, döndürme, boyutlandırma, yapışma, kopyalama, silme. **Gözlükte kabul edildi**, kararlar aşağıda.
3. **Paneller**, iki yarıda:
   - **3a:** kaydet / farklı kaydet, yeniden adlandırma, VR klavyesi, nesne rafı ve çoklu seçim (birkaç nesneyi birlikte taşıma, döndürme, büyütüp küçültme, kopyalama ve silme, tek geri alma adımı olarak). **Gözlükte kabul edildi**, kararlar aşağıda.
   - **3b:** özellik paneli ve eksik alan türleri (renk, yazı, boyut, etiket, şablon ve nesne seçimi), katalogdan davranış ekleme, nesne bazında eko mod tiki, bütçe göstergesi. **Gözlükte kabul edildi**, kararlar aşağıda. Yerleştirilmiş bir nesneyi göstererek seçme Faz 4'e kaldı: bugün onu kullanan bir ayar yok, bağlantılarla birlikte gelir.
4. **Hassas yerleştirme** (altıncı gözlük testinde istendi): seçili nesnede eksen okları, oyuncunun seçtiği yapışma adımı ve taşırken görünen ızgara. **Gözlükte kabul edildi**, kararlar aşağıda.
5. **El hareketiyle ayar** (yedinci gözlük testinde istendi): özellik panelindeki sayılar ve listeler tutup kaydırarak ya da bileği çevirerek değişir. **Gözlükte kabul edildi**, kararlar aşağıda.

Eskiden 6. adım olan **dağıtım** Faz 6'ya alındı (2026-12-23): karakter ona bağlı değil, gözlük testleri de Unity'den yapılıyor. Oyunu daha önce birine vermek istersen öne alınır.

**Adım 1 kararları ve durumu (2026-12-22):**
- **Belge:** açık deneyim `ExperienceDocument`'tır. Bütün düzenlemeler (nesne, bağlantı, deneyim ayarı, başlangıç noktası, ortam) buradan geçer ve önceki / sonraki hâliyle bir adım olur. Son 200 adım geri alınabilir. Bir sürükleme ya da çoklu işlem `Group` ile tek adım olur.
- **Tek kaynak belge:** oynama da edit de belgeden kurulur, sahneden veri okunmaz. Restart kaydedilmemiş düzenlemeleri korur, geri alma geçmişi oynayıp dönünce de durur.
- **Edit'te nesneler** sadece görünüş ve collider taşır. Davranış, fizik ve bağlantı yoktur; yalnızca görünüşü belirleyenler (`IEditVisual`: yazı, lamba) kurulur. Katı olmayan şekillere, seçilebilsinler diye tetik collider eklenir. Durağan nesneler birleştirilmez.
- **Geçiş:** edit de oynama da oyuncunun durduğu yerde başlar (Fly'dan ve Model'den gerçek boyda zemine inerek; altında zemin yoksa başlangıç noktasında). Hub'dan açmak, Restart ve sol Y'yi basılı tutmak başlangıç noktasına götürür. Koltuk kaybolursa oyuncu yanında ayağa kalkar (yoksa zeminin altına düşüyordu).
- **Bilek paneli:** oynarken ayar değiştirmek denemedir, dosyaya geçmez. Edit'te geri alınabilir bir adımdır.
- **Yeri** (2026-12-26 isteği): ön kolun iç yüzünde, bilekle dirsek arasında. Bileğin 1,5 cm gerisinde başlar, elin üstüne geçmez; kolu kısa ölçülen oyuncuda dirseği aşmasın diye küçülür. İki kolda da aynıdır.
- **Silinen nesnenin** bağlantıları da silinir, geri alınca birlikte döner. Kopyalanan nesneler arasındaki bağlantılar da kopyalanır.
- **Ölçüm:** müzede (158 nesne) tek değişiklik yaklaşık 1,4 ms, Mac'te.

**Adım 2 kararları ve durumu (2026-12-23):**

| Kumanda | Ne yapar |
|---|---|
| Sağ B, 1 sn basılı | Oynama ↔ edit. Bilek panelinde "Edit", düzenleme çubuğunda "Play" düğmesi de var. Hub'da çalışmaz |
| Sağ A | Sıradaki gezinme modu: Walk → Fly → Model |
| Sol Y, 1 sn basılı | Başlangıç noktasına döner, oynarken de düzenlerken de |
| Tetik | Işınla ya da dokunarak seçer, tekrar basınca bırakır. Seçili nesnenin kenarındaki küpleri (boyut) ve oklarını (tek eksende taşıma) çeker. Panelde bir değeri tutup eli kaydırmak ya da bileği çevirmek onu değiştirir |
| Grip | Taşır, yakından ya da ışınla. Model'de boşluğu tutar: tek el kaydırır, iki el çevirir ve büyütür |
| Taşırken çubuk | Yukarı / aşağı uzaklaştırır, sağ / sol çevirir. O sırada oyuncu yürümez ve dönmez |
| Taşırken öbür elin grip'i | Çevirme ve boyutlandırma birlikte: iki el de tuttuğu noktayı tutmaya devam eder |

- **Düzenleme çubuğu** panelleri taşıyan kumandanın üstünde: Walk / Fly / Model, Snap, Undo / Redo / Copy / Delete, Physics, Start here, seçili nesnenin adı ve ölçüsü, son adım ya da ipucu, Play.
- **Yapışma** baştan açık: 5 cm ve 15°, oyuncu büyüdükçe kabalaşır (Model'de 25 cm); adım 4'ten beri çubuktan seçilebilir. Yükseklik, nesnenin en alt noktasına göre yapışır, nesne zemine oturur. Dokunulmayan eksen ve küçük bilek eğimi korunur; uzaktaki nesnede eşik mesafeyle büyür.
- **Boyutlandırma:** küp tek kenarı çeker, karşı kenar yerinde kalır. Tek parça şekiller tek eksende, çok parçalılar bütün olarak büyür; menzil, buton yolu, tutma noktası gibi ölçüler de birlikte ölçeklenir (`IScaledSettings`). İki elle tutunca nesne ellerde birebir kalır, ışınla tutulan nokta da öyle. Yapışma açıksa çizgili kutu nereye oturacağını gösterir, el bırakınca oraya oturur.
- **Büyük nesneler** (3 m'den uzun: zemin, duvar) yanlışlıkla taşınmasın diye önce seçilmeli. Model'de de gerçek boya bakılır: orada eller hep bir zemine ya da duvara dönüktür ve grip'in maketi tutması gerekir.
- **Panel eli** oyuncunun kendi tercihidir, deneyim ayarı değildir: bilek panelinin altındaki "Panels: left hand" düğmesi bilek panelini ve düzenleme çubuğunu öbür ele, panel ışınını da karşı ele geçirir. Hatırlanır (`PanelPointer`, `PlayerPrefs`; 3c'deki oyuncu profiline taşınacak). Tuşların yeri değişmez.
- **Kopya**, boş olan ilk yana konur. Üst üste binen iki fizik nesnesi oynama başlayınca birbirini fırlatıyordu.
- **Model** oyuncuyu 10 kat büyütür (1,5–100 arası), sis kapanır. Çıkınca oyuncu baktığı yere gerçek boyda iner.
- **Edit'te görünmeyenler** (alan sensörü, üretici, sadece yazı) seçilebilsin diye yarı saydam işaret ya da dokunma alanı alır.
- **Mac'te ölçülen** (müzede, sahte kumandalarla): yukarıdaki her işlem, geri alma, bilek ve çubuk düğmeleri, Hub'da B'nin etkisiz olması. Düzenlerken araçlar kare başına bellek ayırmıyor.

**Dördüncü gözlük testi (2026-12-23), el araçları:** uçma hızı, FPS, çubuğun yeri ve okunurluğu, Play'e dönünce tutma kabul edildi. Uzaktaki nesnenin titremesi sorun değil, yapışma yetiyor. İstenen ve yapılanlar:

- **İki elle boyutlandırma** nesnenin merkezine göre değil, tutulan iki noktaya göre. Eskiden uzaktaki nesne kendi merkezinden, yakındaki yukarı doğru büyüyordu. Mac'te ölçülen: yakından ve 2,2 m'den ışınla, tutulan noktalar 0 mm kayıyor.
- **Paneller** sağ ya da sol elde.

**Beşinci gözlük testi (2026-12-23):** iki elle boyutlandırma ve kutuya oturma, sağ eldeki paneller, Model'de duvarı ya da zemini gösterirken grip'in maketi tutması kabul edildi. İstenen ekler yapıldı, sonraki testte onlar da kabul edildi:

- **Fizik anahtarı** (`EditPhysics`): baştan kapalı. Açılınca oynarken ağırlığı olan nesneler (tutulabilen ve itilebilenler; araçlar ve mekanizmalar hariç) düşer, eldeki nesne yoluna çıkanı iter, taşınan masanın üstündekiler birlikte gelir. Kaynak yine belgedir: nesne durunca yeni yeri, onu düşüren adıma eklenir. Bu yüzden tek geri alma hem taşımayı hem düşmeyi geri alır, ve geri alınan nesne bir şey ona dokunana kadar havada da olsa yerinde durur. Dünyanın dışına düşen nesne bırakıldığı yere döner. Deneyim ayarındaki nesne fiziği ve yerçekimi burada da geçerlidir.
- **Oyuncunun yerçekimi** ayrı bir anahtar istemiyor: Walk'ta var, Fly'da yok.
- **Başlangıç noktası:** "Start here" oyuncunun durduğu yeri ve baktığı yönü başlangıç yapar (yapışma açıksa yön 15°'lik adımlarla; Model'de bakılan yer). Düzenlerken yerde yeşil halka, yön oku ve boy çizgisi görünür. Geri alınabilir bir adımdır. Zemini olmayan yer kabul edilmez.
- **Oynama** kalınan yerden başlar, **tırmanırken** iki elle dönülür (5.9, "Tırmanma").
- **Mac'te ölçülen:** merdivende eller 45° çevrilince gövde 42° dönüyor, son tutan el 0 mm, öbürü en çok 19 mm kayıyor. Fizik açıkken de araçlar kare başına bellek ayırmıyor.

**Adım 3a kararları ve durumu (2026-12-23, gözlükte kabul edildi):**
- **Kaydetme** (`ExperienceSaver`): oyuncunun kendi dosyasının üstüne sormadan yazılır. Hazır ya da içe aktarılan deneyim hiç değişmez, "Save" ad sorup oyuncunun kopyasını oluşturur. "Save as" her zaman ad sorar. Dosya arka planda yazılır.
- **Kapak** her kayıtta oyuncunun gözünden, düz bakışla yeniden çekilir; paneller ve eller görünmez.
- **Kişisel şablonlar:** deneyimde kullanılanlar kaydederken dosyaya girer, dosya başka PC'de de eksiksiz açılır.
- **Kaydedilmemiş değişiklikle** Hub'a dönerken sorulur: Save / Don't save / Cancel. Soru açıkken düzenleme çubuğu ve raf gizlenir, araçlar durur.
- **Soru paneli ve klavye** (`PromptPanel`, `KeyboardView`): başın önünde açılır, duvar yakınsa yaklaşıp küçülür. Harf ve simge sayfası var, Türkçe harfler simge sayfasında.
- **Hub:** kartta "Edit" ve "Rename" düğmeleri; dönünce az önce çıkılan deneyim seçili gelir.
- **Nesne rafı** ("Add"): Shapes (hazır ölçülü blok, duvar, zemin...), Objects, Basics, deneyimin kendi şablonları ("In here") ve kişisel olanlar ("Mine"). Eklenen nesne oyuncunun önünde, yüzü oyuncuya dönük, boş ve kendisini taşıyacak genişlikte bir yere konur; yer yoksa yanına bakılır.
- **Çoklu seçim** ("Multi select"): tetik nesneyi gruba ekler ya da çıkarır, basılı tutup gezdirmek geçilenleri ekler. Kapatmak grubu bırakır. Seçili olmayan bir şeyi grip'le tutmak grubu bozmaz. Grup eksene dik tek kutuyla gösterilir ve bütün olarak büyür.
- **Panel ışını** oyuncunun boyuyla uzar. Yoksa Model'de uzaklaşınca çubuğa basılamıyordu.
- **Mac'te ölçülen** (müzede, 171 nesne): kaydın oyunu durduran kısmı yaklaşık 9 ms (paketleme 3,6 ms, kapak 5,3 ms), dosya 18 KB. Araçlar grup taşırken de kare başına bellek ayırmıyor.

**Altıncı gözlük testi (2026-12-23):** kaydetme, klavye, kaydedilmemiş değişiklik sorusu, Hub'daki Edit ve Rename, uzaklaşınca çubuğa basmak kabul edildi. Raf otururken biraz yukarıda kalıyor, şimdilik uygun bulundu. Izgara ve eksen okları 4. adıma eklendi. İstenen seçimden çıkarma da yapıldı ve sonraki testte kabul edildi:

- **Tek tek çıkarma:** çoklu seçimde, seçili bir nesne gösterilince kutusu kırmızı olur ve tetik onu çıkarır; basılı tutup gezdirmek geçilenleri çıkarır. Bu eskiden de vardı ama tek seçili nesnenin yüzündeki boyutlandırma küpü tetiği kapıyordu. Çoklu seçim açıkken tek nesnede küp yoktur, grupta küp yalnızca tam üstüne nişan alınca çekilir.
- **Tümünü bırakma:** çubuğun başlık satırında "Deselect". Çoklu seçim açık kalır.
- **Arkadaki duvar:** 2,5 m'den uzun nesneler çizerken alınmaz, çizim onların üstünden başlasa da. Üstlerine tek tık seçmeye devam eder.

**Adım 3b kararları ve durumu (2026-12-23, gözlükte kabul edildi):**
- **Özellik paneli** ("Properties"): seçili nesne için Look, Place, Physics ve Behaviours sekmeleri. Üstteki "Part" düğmesiyle tek bir parçaya inilir (tabelanın yazısı gibi), seçilen parça açık mavi kutuyla gösterilir. Birkaç nesne seçiliyken ortak olanlar (Look, Physics) hepsine birden yazılır. Etiket ve saydamlık değişince her nesnenin öteki etiketleri ve kendi rengi kalır.
- **Satırlar** ayar sınıflarından kendiliğinden oluşur. Bir ayar gösterilince altta ne işe yaradığı yazar; her davranışın ve her ayarın açıklaması olduğunu bir test denetler.
- **Sayılar:** - / + basılı tutulunca art arda değişir, sayının üstüne basınca elle yazılır. Arka arkaya basışlar tek geri alma adımıdır.
- **Bütün nesneyi boyamak** ana parçayla aynı görünen parçaları değiştirir, farklı olanlara dokunmaz (masanın tablası değişir, başka renkteki ayakları kalır). Bu kural renk, malzeme, katılık ve yüzey ayarlarında geçerlidir.
- **Şablon ayarları** (üreticinin ne ürettiği gibi) nesne rafından resmiyle seçilir.
- **Davranışlar:** açılıp kapatılır, katalogdan eklenir, sonradan eklenenler çıkarılır. Nesneyi hareket ettirenler (Grabbable, Physical, Vehicle, Mechanism, Climbable) birbirinin yerine geçer: yenisi açılınca eskisi kapanır ve bu çubukta yazar. Birlikte çalıştığı davranış gerekiyorsa o da eklenir (Usable → Grabbable). Parçalar kendi başına serbest hareket edemez.
- Eklenen davranışların **birbirini tetiklemesi** (düğmeye basınca konfeti) Faz 4'ün bağlantılarını bekler. Kendi başına çalışanlar şimdiden çalışır.
- **Eko mod** nesne bazında, Physics sekmesinde.
- **Bütçe göstergesi** çubuğun altında: Parts (1500 / 4000), Moving (40 / 100), To draw (100 / 200); sarı ve kırmızı sınırlar parantezde. Çizim sayısı oynarken birleşen durağan parçaları tek sayar ve uzaktan okunmayan yazıları saymaz. Müzede ölçülen: tahmin 180, 172, 158; gerçek 182, 174, 160. Parts ve Moving sınırları tahmindir, Quest'te ölçülünce düzeltilir. Oynarken üretilen nesneler sayılmaz.
- **Hazır deneyimler** (parça / hareketli / en çok çizim): kafa vurma 31 / 0 / 20, fizik odası 71 / 18 / 52, kalas 678 / 0 / 59. Müze 441 / 28 / yaklaşık 180 ile sarıdaydı; vinç ve yeni nesnelerle bütçeyi aştı.
- **Mac'te ölçülen:** panel açıkken araçlar kare başına bellek ayırmıyor, sayım yarım saniyede bir 0,2 ms.

**Adım 4 kararları ve durumu (2026-12-23, gözlükte kabul edildi):**
- **Eksen okları** (`MoveArrows`, `ObjectMove`): seçili nesnenin kendi 0, 0, 0 noktasından çıkan üç ok (X kırmızı, Y yeşil, Z mavi). Kutunun ortasına kaydırılmaz. Grupta ilk seçilen nesnenin noktasındadır. Tetik oku çeker, nesne yalnızca o eksende gider ve hiç dönmez. Grip eskisi gibi serbest taşır.
- **Oklar dünyanın eksenlerine bakar**, nesneninkine değil: ızgara ve paneldeki X / Y / Z ile aynı yönler. Nesnenin kendi ekseni gerekirse sonra anahtar olarak eklenir.
- **Küplerle karışmaması:** oklar uzaklığa göre hep aynı büyüklükte görünür; ucu bir boyutlandırma küpüne denk gelirse ok küpün dışına uzar. Okun ucu da kalın gövdesi de ışınla ya da elle dokunarak tutulur. Sıfır noktasına yakın ince çeyreği nesneye aittir. Küp okun üstündeyse tam küpe nişan alınca küp, yanından ok tutulur. Çoklu seçim açıkken tek nesnede ok da küp de yoktur.
- **Adım:** çubukta Snap'in iki yanındaki - / + ile 1, 2, 5, 10, 25, 50 cm, 1 ve 2,5 m. Seçilene kadar eskisi gibi görüntü ölçeği belirler (Walk'ta 5 cm, Model'de 25 cm). Gerçek boy ve Model ayrı ayrı hatırlanır. Özellik panelinde konumun - / + düğmeleri de aynı adımı kullanır. Açı adımı 15° olarak kaldı.
- **Izgara** (`EditGrid`): dünyaya sabittir. Taşırken nesnenin tabanında, yukarı aşağı çekerken arka yüzünde görünür ve kenarlara doğru söner. Arka yüz, göze uzak iki yan yüzden geniş görünenidir; çekmenin başında seçilir ve çekerken değişmez. Öteki çizimlerin tersine nesnelerin arkasında gizlenir: her şeyin üstünde görünmesi derinlik algısını zayıflatıyordu (sekizinci gözlük testi). Bu yüzden nesnenin çevresine daha geniş yayılır. Çizgiler gözün ayıramayacağı kadar sıklaşınca yalnızca her ikinci, beşinci, onuncu... çizgi çizilir; yapışma yine seçilen adımdadır.
- **Grip'le taşırken dönmeyi kapatan anahtar** eklenmedi: bu işi oklar görüyor. Gözlük testinde eksikliği hissedilirse eklenir.
- **Mac'te ölçülen:** üç eksende dönme 0, oklar noktadan 0 mm uzakta, 1 cm'den 25 cm'ye adımlar, elle dokunarak çekme, grup ve Model. Araçlar ızgara açıkken de kare başına bellek ayırmıyor.
- **Yedinci gözlük testi (2026-12-23):** küçük nesneyi okla taşımak rahat bulundu. İstenen üç düzeltme yapıldı: çoklu seçimde oku çekerken arkadaki nesnenin seçimden çıkması (artık okun kalın kısmı nesneden önce gelir), ince ok gövdesi ve dikey ızgaranın nesnenin ortasından geçmesi.

**Adım 5 kararları ve durumu (2026-12-23, gözlükte kabul edildi):**
- **Tutma** (`ValueTurn`): değerin üstünde tetik basılı tutulur. Kıpırdatmadan bırakınca eskisi gibi klavye ya da liste açılır; - / + düğmeleri kalır. Tetiğe basarken elin oynaması (2,5 cm ya da 10°'ye kadar) hareket sayılmaz.
- **Hareket** (`HandTurn`): sağa ve yukarı artırır, sola ve aşağı azaltır. Bileği saat yönünde çevirmek artırır, tersi azaltır. Hangisi önce belirginleşirse bırakana kadar o geçerlidir. Işının gösterdiği nokta ölçülür, yani eli kaydırmak ile bileği bükmek aynı işi görür. Bilek çevirirken ışının savrulması kaydırma sayılmaz.
- **Hız:** yavaş el adımın onda biriyle, hızlı el birkaç adım birden değiştirir. El durunca değer de durur; bırakıp yeniden tutarak devam edilir. Sayı büyüdükçe adım da büyür, ama bir tutuşta en çok on katına.
- **Listeler:** şekil, malzeme, kaynak türü ve şablon aynı hareketle sırayla gezilir, uçlarda durur. Şekilde "None" (nesne kaybolur) kaydırarak seçilmez, yalnızca düğmeyle. Açık / kapalı düğmeleri ve çok seçimli etiketler eskisi gibi. Renk sayfasında opaklık da böyle ayarlanır.
- **Geri bildirim:** her değişimde hafif titreşim. Bütün hareket tek geri alma adımıdır.
- **Ağır nesneler:** her değişiklik nesneyi yeniden kurar. 6 ms'den uzun sürüyorsa (54 parçalı uçan platform, Mac'te 30 ms) el hareket ederken yalnızca paneldeki sayı değişir, nesne el durunca güncellenir. Sıradan nesnelerde 1-4 ms sürer ve nesne anında değişir.
- **Sınırlar:** her ayarın kendi alt ve üst sınırı geçerlidir. Snap açıkken konum ızgara çizgilerinde ilerler.
- **Bilek ayar panelindeki** sayılar ve seçenekler de aynı hareketle değişir, oynarken de.
- **Dokuzuncu gözlük testi (2026-12-23):** hız, bilek çevirmenin algılanması, kısa basış ve listelerde gezme olduğu gibi kabul edildi; arkada gizlenen ızgara da. Hız ve tık sayıları `HandTurn`'ün başındadır.

**Sonraki adımlara kalanlar:**
- Yuvalar edit'te çalışmaz: fizik açıkken bir yuvanın içine havada bırakılan nesne düşer. Yuvaya yerleştirirken fizik kapalı olmalı.
- Yuvanın ya da üreticinin oynarken oluşturduğu içerik edit'te görünmez.

**Bitti:** hazır bir deneyim gözlükte değiştirilip farklı kaydediliyor ve kütüphaneden oynanıyor.
**Gözlük testinin asıl odağı:** taşıma ve boyutlandırma isabeti, Miniature modunun konforu, panelin okunurluğu.

### Faz 3b — Karakter

Tasarım 5.12'de. Faz 3'ten sonra gelir, çünkü ilk hedef remix döngüsüdür ve vücut seçimi onun panellerini kullanır. 1. adım bunlara bağlı değil, istenirse öne alınabilir.

1. **Üst vücut (yapıldı, gözlükte kabul edildi):** ortak vücut tahmini, gövde, kemer ve kollar. Düşme algılama ve bel yuvaları bu tahmine geçti. İlk testin ardından T-poz ölçümü, elle ayar ve ayna eklendi. Ayrıntılar 5.12'nin sonunda.
2. **Bacaklar ve seçim (yapıldı, gözlükte kabul edildi):** bacaklar, beş insan vücudu, Hub'da aynanın yanında vücut ve renk seçimi, deneyim ayarı.
3. **Drone (yapıldı, gözlükte kabul edildi):** çubukla sürülen araç vücut, "Little Drone" uçuş parkuru, müzede iki drone ve kumandaları.
4. **RC car (yapıldı, gözlükte kabul edildi):** yerde giden araç fiziği, "Tabletop Rally" masa üstü pisti, müzede bir araba. Oyuncunun küçülmesi ve araca geçişi drone'unkiyle ortaktır (`vehicle-body`).

**Bitti:** Hub'da seçilen vücut bütün deneyimlerde görünüyor, sadak kemerde duruyor, drone ve RC araba birer kısa deneyimde oynanıyor, çizim bütçesi korunuyor.
**Gözlük testinin asıl odağı:** dirsekler gerçek kollara uyuyor mu, aşağı bakınca gövde doğru yerde mi, drone ve RC araba mide bulandırıyor mu.

### Faz 3c — Gerçek eşya kalibrasyonu

Tasarım 5.13'te. Faz 3b'den sonra gelir, çünkü boy ve kol ölçüsünü onunla paylaşır. 1. adım bağımsızdır, istenirse öne alınabilir.

1. **Koltuk ve masa ölçümü (yapıldı, gözlükte kabul edildi):** Hub'da ölçüm ekranı, profilde saklama, eşyayı çizgiyle gösterme, iki noktayla düzeltme. Bütün koltuklar ölçülen koltuğa göre hizalanır. Ayrıntılar 5.13'ün sonunda.
2. **Gerçek masaya uyan masalar (yapıldı, gözlükte kabul edildi):** `real-table` davranışı ve sınırları; hazır masa ve uçan platformun yeni konsolu ilk örnekler. Ayrıntılar 5.13'ün sonunda.
3. **Vinç operatörü (yapıldı, gözlükte kabul edildi):** kabin, iki kol, kanca ve taşınacak yükler. Kabul deneyimi. Ayrıntılar 5.13'ün sonunda.

**Bitti:** vinç kabininde elini konsola koyunca gerçek masaya dokunuyorsun; gözlüğü yeniden ortalayınca iki dokunuşla düzeliyor.
**Gözlük testinin asıl odağı:** sanal kenar gerçek kenara kaç cm yakın, ölçüm oturumlar arasında kayıyor mu, ölçmek kaç saniye sürüyor.

### Faz 3d — Gerçek nesneler

Tasarım 5.15'te. Kullanıcının isteğiyle Faz 4'ten önceye eklendi (2026-12-24). Her adım kendi başına denenir; ilk deneme beğenilmezse gerisi yapılmaz.

1. **İlk deneme (gözlükte kabul edildi):** Hub'da "Your real things" paneli. Boru ya da direk, duvar, kutu ya da basamak, masa ve sandalye kontrolcüyle dokunarak eklenir, sınırsız sayıda. Kaydedilir, bütün deneyimlerde oyuncuyla birlikte gelir. İki dokunuşla hepsi birden düzeltilir.
2. **İşe yarasınlar (masa kabul edildi, basamak ve lamba test bekliyor):** eşyalar oradaki nesnelere altlık olur, basamağa çıkınca vücut da çıkar, tutunca ve dokununca olay verir. Deneyim ayarı: gizli, yaklaşınca, her zaman görünür. Basamak ölçülürken güvenlik uyarısı.
3. **Eşleştirme (gözlükte kabul edildi):** deneyim "buradaki direk gerçek direktir" diyebilir (`real-table` gibi). Küçük bir kabul deneyimi: tutunma direği olan, hareket eden bir vagon.

**Bitti:** odandaki bir direk ve bir duvar bir kez ölçülüyor; uçan platformda, vinçte ve yürürken elini uzatınca oradalar; gözlüğü yeniden ortalayınca iki dokunuşla düzeliyorlar.
**Gözlük testinin asıl odağı:** sanal yüzey gerçeğine kaç cm yakın, sana bağlı gelen eşya sanal dünyanın içinde garip duruyor mu, kontrolcü eldeyken neye tutunulabiliyor.

### Faz 4 — Kurallar

1. **Çalışma tarafı:** kural verisi, koşullar, değişkenler, zamanlayıcı, zincir sınırı; yeni tetikleyiciler (alan çıkışı ve oyuncu, çarpma, görme, durum); yeni eylemler.
2. **Patlama** (5.10) ve yazı nesnesi.
3. **Kural kartları,** ardından **kablolar.** Kart tek başına yeterli olmalı, kablo üstüne gelir.
4. **Kamera efektleri ve filtreler** (5.14): önce kenar efektleri, sonra tek ek geçişle filtreler. Quest maliyeti ölçülür.
5. **Atış poligonu ve kaçış odası** (7.4) bağlantılardan kural kartlarına çevrilir, poligona patlayan hedef eklenir; müzeye kural standı, Little Drone ve Tabletop Rally'ye süre ve tur sayacı.

**Bitti:** ortaya kafa vurma deneyiminin "top kaleye girince konfeti ve skor" kuralı gözlükte sıfırdan kuruluyor; atış poligonu ve kaçış odası kural kartlarıyla oynanıyor; aynı anda patlayan variller kare süresini bütçede tutuyor.
**Durum (2026-12-26):** beş adım da yazıldı. Hazır deneyimlerin kuralları testte baştan sona oynatılıyor (`BuiltInRulesTests`). Hepsi Mac'te Play modunda da denendi: poligon, kaçış odası, süre ve tur tabelaları, müze standı, gözlükler, X-ray.
**Gözlük testinin asıl odağı:** kural kurmak anlaşılır mı, kablolar sahneyi karıştırıyor mu, görme algısı doğru mu.

### Faz 5 — Sıfırdan inşa

Boş deneyim başlangıçları (oda, açık alan, boşluk), gökyüzü ve sis ayarı, şekilleri tek nesnede birleştirme, parça düzenleme, kişisel kütüphaneye kaydetme, değer bağlantılarını panelden kurma, temel şekillerden hazır eşyalar.

**Bitti:** üç kabul deneyimi (7.1–7.3) gözlüğün içinde baştan kuruluyor.
**Durum (2026-12-26):** hepsi yazıldı. Mac'te, benzetilen iki kumandayla kalas, eşya odası ve kafa topu boş başlangıçtan yalnızca gözlük içindeki araçlarla kuruldu ve oynatıldı. Gözlükte denenmedi.
**Gözlük testinin asıl odağı:** basit bir deneyimi ne kadar sürede ve nerede takılarak kurduğun.

**Kararlar:**
- Hub'daki "New" üç başlangıç sunar: oda, açık alan, boşluk. Gökyüzü, ışık ve sis hiçbir şey seçili değilken açılan "World" panelindedir.
- Birleştirilen şekillerin ilki bütün olur, ötekiler parçası. Parçalar "Parts" ile içine girilerek düzenlenir; iç içe en çok 16 kat olabilir.
- Oyuncunun kendi nesneleri bütün deneyimlerin rafında "Mine" sekmesindedir ve kullanıldığı deneyimin dosyasına da yazılır; silinse bile o deneyimler bozulmaz.
- Değer bağlantıları kural panelinin "Links" sekmesindedir ve yeşil kablo olarak görünür.
- Başlangıcın çok altına kurulan zemine düşülebilir: düşme sınırı en alttaki nesneyle birlikte iner.

### Faz 8 — Monitör editörü (Faz 5'ten hemen sonra)

5.8'deki editör. **Bitti:** Faz 3'ün remix döngüsü klavye ve fareyle baştan sona yapılabiliyor.
**Durum (2026-12-26):** yazıldı. Mac'te benzetilen fare ve klavyeyle döngünün tamamı yapıldı: Hub'dan aç, seç, taşı, değer kaydır, kural kablosu çek, adını yazıp kaydet, Hub'a dön, kopyayı oyna. Windows'ta gözlük takılıyken denenmedi.
**Testin asıl odağı:** gözlük takılıyken serbest kameranın monitörde görünmesi ve oyunun kare hızını düşürmemesi. Bu Mac'te denenemez, yalnızca URP'nin kaynağından doğrulandı.

### Faz 8b — Kendi modelin (Faz 6'dan önce)

5.16'daki model yükleme. **Bitti:** klasöre atılan bir model rafta çıkıyor, bir deneyimde kullanılıyor ve modeli hiç görmemiş biri aynı `.vrb` ile onu görüyor.
**Durum (2026-12-26):** yazıldı. Mac'te koddan üretilen beş GLB ile (ev, sandalye, dokulu kasa, ışıklı lamba, 320 bin üçgenlik top) döngünün tamamı monitörden yapıldı: rafa düşme, ekleme, evin kapı boşluğunun açık kalması, sandalyenin düşmesi, kaydetme, klasör boşken açma, klasöre açıp elle değiştirme, Keep, yeniden paketleme. Modeli elle tutmak, Blender gibi gerçek programlardan çıkmış bir dosya ve Windows build'i denenmedi.

### Faz 6 — PC sürümü 1.0

1. **Dağıtım:** `.vrb` çift tıklama kaydı (yönetici izni istemeden, kullanıcı düzeyinde).
   - **Claude hazırlar:** tek menü komutuyla build alan editör aracı, gereken build ayarları ve `Docs/WINDOWS_SETUP.md` içinde kısa adım listesi (IL2CPP için gereken Windows modülleri dahil).
   - **Kullanıcı yapar:** build'i Windows makinesinde alır ve arkadaşına verir.
2. **Cila:** müzede kısa öğretici, performans ve GTX 1050 kalite seviyesi, menü ve ses cilası, vakit kalırsa uçan platform görevi.

1. adım öncekilere bağlı değil, istenirse öne alınabilir.

**Bitti:** gözlükte değiştirilmiş bir deneyimin dosyası ikinci bir PC'de çift tıklamayla açılıp oynanıyor; projeyi bilmeyen biri kurup oynuyor ve yardım almadan ilk remix'ini kaydediyor.

### Faz 7 — Quest APK

Android modülü kurulumu, APK, performans ayarı, dosyayı gözlüğe alma yolu. **Bitti:** PC'de yapılan `.vrb` Quest 2'de 72 Hz'de oynanıyor.

### Riskler

| Risk | Ne yapıyoruz |
|---|---|
| Base objeler gözlükte hiç denenmedi, üstlerine çok şey kurulacak | Faz 2 testinin asıl odağı. Sorun çıkarsa Faz 3'ten önce düzeltilir |
| Çizim sayısı: bugünkü 35 nesnelik deneme dosyası 82 ayrı parça çiziyor (uçan platform tek başına 24). Bütçe 100–200, müze bunu aşabilir | Müzeyle birlikte ölçülür. Aynı gövdenin parçaları tek mesh'te birleştirilir, müze odalara bölünür |
| Kart ve kabloyu birlikte yapmak en pahalı seçenek | Önce kart biter ve tek başına yeter, kablo aynı verinin ikinci görünümüdür |
| Yalnızca Windows build'inde çıkan sorunlar (IL2CPP'nin kullanılmıyor sandığı kodu atması gibi) geç görülür, çünkü dağıtım Faz 6'da | Dağıtım adımı bağımsız tutulur, istenen anda öne alınır. İlk build çıkar çıkmaz dört hazır deneyim ve kaydetme onunla denenir |
| Editörün hissi Mac'te ölçülemiyor | Faz 3'te el araçları panellerden önce yapılır, gerekirse faz ortasında kısa bir ara test istenir |
| Vücut üç noktadan tahmin ediliyor; dirsek ve bacak gerçeğe uymazsa rahatsız eder | Önce üst vücut denenir. Uymayan parça kapatılabilir, "Hands only" hep kalır |
| Ölçülen eşya, gözlük yeniden ortalanınca kayar (5.13) | Oturunca çizgiyle gösterilip sorulur, iki noktayla düzeltilir. Oyunu kapatıp açınca 0 cm, 0° kaydı (gözlükte, 2026-12-24) |
| Oyuncu Quest'i zorlayan deneyimler kurabilir | Bütçe göstergesi Faz 3'ten itibaren görünür |

### Faz 1 çalışma şekli ve kararları

Faz 1 dört dilimde yapılır. Her dilimden sonra push edilir ve Windows'ta gözlükle denenir.

1. Sade rig, deneyim ayarları, karartma ve sıfırlama, hareket ve dönüş
2. El modları, tutma, fırlatma
3. Ağırlık ve iki elle tutma
4. Yuvalar

**Kontroller:**
- Sol çubuk: akıcı yürüme. Sağ çubuk: sağa/sola dönüş, ileri itince teleport hedefi. Deneyim ayarı bir hareket türünü kapatırsa o görev boşta kalır.
- Grip: tutma. Grip basılıyken el somuttur (yumruk), nesneyi iter ve devirir. Nesne tutarken de el somuttur, etrafa çarpar; tuttuğu nesneye çarpmaz. Grip nesneye yaklaşmadan önce basılıysa nesne tutulmaz; tutmak için nesnenin yanında grip yeniden basılır.
- Trigger: tutulan nesneyi kullanma (örneğin silah).
- Sol Y tuşu 1 saniye basılı: oyuncuyu başlangıç noktasına döndürür (karartmalı). Sol menü tuşu Quest/Steam Link'te sistem tarafından alındığı için kullanılmıyor.

**Dilim 1 durumu:**
- Rig: `_Project/Prefabs/Rig/PlayerRig.prefab`. Starter Assets'e bağımlılığı yok. Kontrolcü modeli `Art/Models`'a kopyalandı, input action'lar `Input/PlayerControls` (Starter'ın kopyası, dokunmatik ve Android fare haritaları çıkarıldı).
- Test sahnesi: `_Project/Scenes/Sandbox/PlayerSandbox.unity`. Merdiven, rampa, iki platform, duvar, kutular. Zeminin kenarından düşünce oyuncu -20 m'de başlangıca döner.
- Deneyim ayarları sahnedeki `Experience Settings` nesnesinden okunur. Play sırasında Inspector'dan değiştirilince hemen uygulanır.
- Fizik adımı çalışma anında gözlüğün yenileme hızına eşitlenir.
- Oturarak modu şimdilik sabit 0,5 m yükseklik ekler, kişiye göre kalibrasyon yok.
- "Odada yürüme kapalı" seçeneği henüz yok: başın gerçek hareketini engellemek ayrı bir tasarım konusu.
- Ayarlar şimdilik Unity'nin JSON'uyla yazılıyor, enum'lar sayı olarak. Faz 2'de veri formatı kararıyla birlikte netleşecek.
- Yerçekimi ve uçma oyuncu ayarı: `gravity` (varsayılan açık), `fly` (çubukla baktığın yöne, yukarı/aşağı dahil gider; yerçekimini kapatır). Uzay gibi yerçekimsiz deneyimler için. Nesnelerin yerçekimi fizik ayarlarıyla (dilim 2) gelecek.
- Oyuncu rig'i `Player` fizik katmanında (katman 8). XRI'nin yere basma kontrolü oyuncunun kendi gövdesine çarpıp yerçekimini hiç çalıştırmıyordu; bu katman o kontrolden hariç tutuluyor.
- Mac'te gözlüksüz test: `Docs/MAC_TEST.md`. XRI'nin XR Device Simulator örneği (klasik, 1,3 MB) çalışma ortamı yokken Play'de kendiliğinden açılır. Yeni XR Interaction Simulator 33 MB el kaydı içerdiği için alınmadı.

**İlk Windows testinin sonucu (2026-12-16):** görüntü, boy, yürüme, dönüş ve konfor sorunsuz. Bulunan hatalar ve düzeltmeleri:
- Rampa ve basamaklara teleport olmuyordu: teleport alanı eklenmemişti.
- Yerçekimi yoktu: yukarıdaki katman sorunu.
- Ayarlar Play'de etki etmiyordu: sahnedeki ayar nesnesi sahnedeki rig yerine prefab dosyasına bağlanmıştı. Düzeltildi ve ayar nesnesi artık prefab dosyasına bağlıysa sahnedeki rig'i kendisi buluyor.
- Sol menü tuşuyla reset çalışmadı: bağlantı Oculus profilinde doğru, simülatörde tuş bulunuyor. Windows'ta tekrar denenecek; tetiklenirse konsola "Respawn requested by ..." yazılıyor.

**İkinci Windows testi:** teleport (rampa, basamak), düşme, zeminden düşünce dönme ve canlı ayarlar çalışıyor. Dilim 1 kabul edildi.

**Dilim 2 kararları ve durumu:**
- Reset sol Y tuşuna (1 sn basılı) taşındı: sol menü tuşu Quest/Steam Link'te ekran görüntüsü alıyor.
- Eller kontrolcü modeli olarak kalıyor. Sağ model artık aynalı (önceden ikisi de sol modeldi). Basılan parçalar turuncu yanar ve hareket eder: trigger, grip, çubuk, A/B (X/Y), menü.
- El modu (`handMode`): `Ghost` (hep içinden geçer), `SolidWhileGrip` (varsayılan, grip basılıyken ve nesne tutarken somut), `AlwaysSolid`. Hayalet el yarı saydam çizilir.
- Somut el bir fizik gövdesiyle kontrolcüyü takip eder, duvarda durur; görüntü duvarın dışında kalır. 0,5 m'den fazla ayrılırsa ele ışınlanır. Oyuncunun gövdesine ve tuttuğu nesneye çarpmaz. Bırakılan nesneyle çarpışma, nesne elden ve gövdeden ayrılınca geri açılır (iç içeyken açılsa nesneyi fırlatırdı).
- Tutma XRI Near-Far Interactor ile: grip yakındaki nesneyi tutar, titreşim verir. Uzaktan tutma (`remoteGrab`) yazıldı, varsayılan kapalı. `grab` ayarı tutmayı tümden kapatır.
- Tutulabilir nesne: `Behaviours/Objects/Grabbable` (XRGrabInteractable + Rigidbody). Fiziksel tutuş (tutarken çarpar) veya kinematik tutuş (ucuz, içinden geçer). Tutma noktası verilmezse tutulan yerden tutulur, verilirse o noktadan (silah sapı gibi). Hızlı nesnelerde sürekli çarpışma algılama. Fırlatma Steam Link titremesine karşı 0,25 sn yumuşatılır.
- Deneyim fizik ayarları: `objectPhysics` (nesne fiziği aç/kapa), `objectGravity` (yerçekimsiz deneyimler için).
- Test sahnesine `Props` eklendi: masa, küçük küpler, zıplayan top, kinematik şişe, tutma noktalı silah, devrilecek kutu yığını, 20 kg sandık.
- Mac'te doğrulanan: somut el duvarda duruyor, hayalet el içinden geçiyor, nesne tutuluyor, el ile taşınıyor, bırakınca fiziğe dönüyor, reset bağlantısı simülatörde bulunuyor. Testler 5/5.

**Dilim 2 Windows testi:** kontrolcü modelleri, tuş görselleri, Y ile reset, tutma ve fırlatma, somut/hayalet el, silah sapı, yerçekimsiz nesneler sorunsuz. Tek istek: tutarken el hayalet kalıyordu; artık somut, tuttuğu nesneye çarpmıyor.

**Dilim 3 kararları ve durumu:**
- Fizikli tutuşta nesneyi XRI değil, gücü sınırlı bir el taşır. Hedef pozu (tutma noktası, iki el dönüşü) XRI hesaplar, nesne hedefe kuvvetle çekilir; kuvvet sınırı ağırlığı hissettirir. Kinematik tutuş ağırlıktan etkilenmez.
- Tek elin kaldırma sınırı deneyim ayarı: `oneHandLiftKg` (varsayılan 12 kg). İki el gücü toplar. Yatay çekme kaldırmanın 2 katı güçlüdür, ağır nesne yerde sürüklenebilir. `objectWeight` kapatılırsa her nesne hafif gibi davranır.
- Kayma: el, nesnenin 25 cm'den fazla üstünde 0,15 sn kalırsa nesne elden kayar (ağır nesneyi zorla kaldırmaya çalışınca). Kısa süre şartı, takip sıçramalarında hafif nesnelerin düşmesini önler. Kayan nesne fırlatılmaz.
- Fırlatma hızı kütleye göre sınırlanır: eller 0,2 sn içinde nesneye ancak kuvvetleri kadar hız verebilir.
- Tutulan fizikli nesne oyuncunun hareketiyle (yürüme, dönüş, ışınlanma) doğrudan taşınır, elin kuvvet sınırı sadece kol hareketine uygulanır. Hareket hızlanmasız kalır (konfor). Windows testinde ağır nesneyi iki elle taşırken çubukla yürüyünce ileri-geri salınım vardı; düzeldi (5 m/s ani başla/dur: salınım yok).
- Her nesne iki elle tutulabilir. Nesne iki elin arasındaki çizgiye hizalanır, ilk el tutuş yerini belirler.
- Test sahnesine eklendi: 4 kg kalas (masanın üstünde, iki el), 9 kg kutu.
- Mac'te ölçülen: hafif küp eli birebir izliyor ve tek karelik 40 cm sıçramada elde kalıyor. 20 kg sandık tek elle kalkmıyor, kayıyor; yanlamasına sürükleniyor; iki elle kalkıyor. 9 kg kutu yavaş kalkıyor, hızlı kaldırılınca elden kayıyor. Kalas iki elin eğimine göre dönüyor (14,8°, beklenen 14,0°).

**Dilim 3 sonrası düzeltmeler ve eklemeler:**
- Hareket ederken kontrolcü titremesi: somut el, yürürken fizik gövdesinin bir adım geride kalmasını "duvara takıldı" sanıyordu. Artık sadece gerçekten takılınca devreye giriyor, geçiş yumuşak. Gözlükte düzeldi.
- VR içi ayar paneli: deneyim ayarlarından kendiliğinden oluşur, yeni ayar alanı panelde de çıkar. Sol ön kolun iç yüzünde durur; bileği yüze çevirince ya da sol X ile açılır, sağ ışınla kullanılır.

**Dilim 4 kararları ve durumu:**
- Yuva (`Socket`) XRI'nin yuvasını genişletir. Nesne tutulurken yuvaya yaklaşınca oturacağı yerde yarı saydam önizlemesi çıkar, bırakınca oturur. Dolu yuvaya yaklaşan nesne kırmızı önizleme gösterir.
- Hangi nesnenin oturacağı etiketle belirlenir. Etiketler `ObjectTags` bileşeninde (Core), büyük/küçük harf fark etmez. Yuvanın etiket listesinde `all` varsa her nesneyi alır; boş liste hiçbir şeyi almaz.
- Yuvanın her özelliği ayrı açılır/kapanır: kilit (oturan nesne çıkmaz), çekme direnci (`holdKg`, çıkarmak o kadar kg kaldırmak gibi güç ister; tek elin gücünü aşarsa iki el gerekir), zayıf eli kaydırma. Direnç el gücüyle ölçülür; deneyimde ağırlık kapalı olsa bile geçerlidir. Kinematik tutuşlu nesneler dirençten etkilenmez.
- Bırakıldığı gibi kalsın (`keepPlacedPose`, açılır/kapanır): açıkken nesne yuvaya hizalanmaz, yakalama alanına nasıl bırakıldıysa (konum ve açı) öyle kalır. Önizleme nesnenin kendi yerinde renk verir. Mac'te: 40° eğik, merkezden 9 cm kaymış pil bırakıldığı yerde kaldı (0,1 mm, 0°).
- Nesne yuvadan 5 cm çekilince çıkmış sayılır. Daha önce bırakılırsa ya da el kayarsa yuvaya geri oturur.
- Bel yuvasından yürürken nesne alınınca nesne yürüme yönünde gidip geliyordu: taşıma, yuvaya konduğu andaki oyuncu konumunu hatırlıyor, aradaki bütün yürüyüşü tek adımda ekliyordu. Artık taşıma, nesne elle fiziksel olarak sürülmeye başladığı anda başlıyor; yuvadan alınan nesne masadan alınan gibi davranıyor.
- Vücuda özel yuva yok: yuva rig'in herhangi bir yerine (gövde, kafa, kontrolcü) konursa oyuncuyla birlikte gider, içindeki nesne oyuncunun gövdesine çarpmaz. Test sahnesinde rig'in sağ belinde bir test yuvası var (prefab'da değil).
- Test sahnesine eklendi: yuva sehpası (genel yuva, bırakıldığı gibi tutan yuva, pil yuvası, kilitli anahtar yuvası, içinde sap sıkışmış 18 kg yuva), pil, anahtar, sap.
- Mac'te ölçülen: pil anahtar yuvasında önizleme göstermiyor, pil yuvasında gösteriyor ve tam yerine oturuyor. Pil elle serbestçe çıkıyor. Kilitli yuvadaki anahtarı el alamıyor. 18 kg sapı tek el kımıldatamıyor, el kayıyor, sap yerinde kalıyor; iki el 40 cm çekip çıkarıyor. Beldeki tabanca yürüme ve 90° dönüşte yerinde kalıyor, gövdeyi engellemiyor.

### Faz 1b çalışma şekli ve kararları

İki deney sahnesi elle kuruldu. Faz 2'de veri formatına taşındılar (`plank-walk.json`, `head-ball.json`), sahneler silindi.

**Kalasta yürümek (`PlankWalk.unity`):**
- Gökdelen çatısı y = 0'da. 2 × 1,5 m başlangıç platformu, 2,4 m × 25 cm kalas, ucunda 1 × 0,6 m çıkıntı. Başlangıç noktasından çıkıntının ucuna 3 m var, 3 m'lik odaya sığsın diye. Aşağıda y = -500'de 52 binalık sabit şehir. Yükseklik hissi için çevrede 28 yer tutucu kule daha var (`City/Towers`, sabit tohum): kalastan 23–101 m uzakta, 105–596 m yükseklikte, 7'si oyuncunun çatısından yüksek. Düşerken kule tepeleri farklı seviyelerde yanından geçer. Kalasın 16 m çevresi boş. Kulelerde collider yok. Sis 50–800 m, skybox yerine sis renginde arka plan, prosedürel rüzgâr sesi (`Behaviours/Effects/WindSound`, ses dosyası yok).
- Deneyim ayarları: joystick ve teleport kapalı, yerçekimi açık. Adım adım dönüş açık. Y ile reset kafayı kalasın başına hizalar.
- **Karar:** düşme deneyim ayarlarına uyar. Yerçekimi kapalıysa (ya da joystick ile uçuş açıksa) algılama yapılmaz, oyuncu boşlukta durur. Algılama yöntemi (`fallDetection`) ve düşüşte karartma (`fadeOnFall`, varsayılan kapalı) oyuncu ayarlarına taşındı, bilek panelinde görünür. `FallDetector` şimdilik sahne bileşeni, Core iskeletinde rig'e geçecek.
- Düşme algılama (`Player/FallDetector`, sahne bileşeni): a) `HeadRay`: kafadan aşağı ışın. b) `FootEstimate`: göz → boyun ofsetinden iki ayak noktası. Gövde yönü kafayı ancak 45°'yi aşınca izler. Bir ayak zemindeyse düşülmez. c) `Combined`: a ve b ikisi birden 0,25 sn boyunca zemin bulamazsa düşülür (varsayılan). a ve b anında tetikler.
- Yöntem bilek panelinden değişir (sağ B kısayolu Faz 2'de kaldırıldı). Her düşüş ve iniş konsola yazılır.
- **Karar:** düşüş deneyimin kendisi, yarıda kesilmez. Oyuncu hava direnci olmadan 10 m/s² ile (hız sınırı yok) 500 m yere kadar düşer: yaklaşık 10 sn, inişte 100 m/s, iner ve orada kalır. Başa dönüş yalnızca oyuncunun kendi reset'iyle (sol Y basılı tut) olur. (2026-12-23'te değişti: Kalasta yürümek'te inişte ekran kararır ve sol Y ile başa dönülür.) Düşerken gövde hiçbir şeye çarpmaz ve XRI yerçekimi durdurulur. Kafanın altındaki ilk zemine (çıkılan kenarın 30 cm altından itibaren) inilir, sonra gövde çarpışması ve XRI yerçekimi geri gelir. Karartma açıksa ekran düşüşte kararır, inişte açılır. Sokağa collider eklendi. `Respawner`'ın güvenlik yüksekliği -530 m (zeminin altı). İniş ya da reset sonrası 1 sn algılama yok (takip otursun diye). `Respawner` artık `Respawned` olayı veriyor.
- Mac'te ölçülen: kalas ortasından 35 cm yana çıkınca HeadRay düşürdü. 20 cm'de (kafa boşlukta, bir ayak kalasta) Combined ve FootEstimate düşürmedi. 45 cm'de Combined düşürdü. Yerçekimi kapalıyken kalas dışında havada kaldı. Açılınca 5,5 sn'de 151 m düştü (½·10·t² ile uyumlu), 499 m sonra 99,9 m/s ile sokağa indi, kendiliğinden başa dönmedi. Karartma düşüşte 1, inişte 0 oldu.

**Ortaya kafa vurmak (`HeadBall.unity`):**
- Fiziksel kafa (`Player/PhysicsHead`): gözlüğü takip eden kinematik küre (yarıçap 10 cm, alın gözün 3 cm önünde). `MovePosition` ile sürüldüğü için PhysX topa kafanın gerçek hızını verir. 0,5 m'den fazla sıçrarsa (reset, teleport) ışınlanır. Oyuncunun gövdesine ve ellerine çarpmaz. Elde tutulan nesneye çarpar, sonra ele alınacak.
- Yeni oyuncu ayarı `physicalHead` (varsayılan kapalı). Kafa rig prefab'ında, kapalı bekler.
- Deney ayarları kafa nesnesinde: `hitAssist` (0 = saf fizik; kafa hızının vuruş yönündeki kısmını topa ekler), hız yumuşatma, `logHits` (her vuruşta kafa ve top hızı). Steam Link gecikmesi bunlarla değerlendirilecek.
- Atıcı (`Behaviours/Objects/Launcher`): 3 topluk havuz, 4 sn'de bir otomatik atar. Top kafanın 0,7 m çevresinde rastgele bir noktaya 1,3–1,8 sn'de düşecek balistik hızla çıkar. Sahadan düşen top kaldırılır.
- Top yolu: her atışta beklenen yol sahaya kadar çizgiyle çizilir (`Trajectory.mat`, top başına bir LineRenderer). Top yoldan 40 cm saparsa (vuruş) ya da indiğinde çizgi kaybolur. Atıcının `showTrajectory` ayarıyla açılır/kapanır.
- Kale: "alan + filtre + etki" ilk hâliyle. `Sensors/AreaSensor` (tetik alanı, 1 sn bekleme), `Filters/TagFilter` (`ball` etiketi, `all` her şeyi alır), `Effects/ConfettiEffect` (`Effect` taban sınıfı). Bağlantılar şimdilik Inspector'da, Faz 2'de veriye geçecek. `TagFilter` ile `Socket`'in etiket eşleştirmesi şimdilik ayrı kod, birleştirilecek.
- Top ve kafa `BallBounce` fizik malzemesini kullanır (sekme 0,6, ortalama). Önce `Maximum` birleştirmeli malzeme kullanıldığında top fileden geri sekip kaleden çıkıyordu. File sekmesi 0,05 (en düşük).
- Mac'te ölçülen: kafaya 13 m/s gelen top 7,3 m/s seker, içinden geçmez. Kaleye giren top filede kalır, konfeti bir kez patlar.

**Ortak düzeltme:** ayar Inspector'dan Play'de değişince artık bir sonraki karede uygulanıyor (kafa nesnesini `OnValidate` içinde açmak Unity uyarısı veriyordu).

**Faz 1b kapanışı (2026-12-17 kontrolü):** kod, iki sahne ve Mac ölçümleri tamam; derleme temiz, testler yeşil. Gözlük denemesi (Windows, Steam Link, Quest 2) sorunsuz geçti, Faz 1b kabul edildi. Ayrıntılı ölçüm yazılmadı. Faz 2'de varsayılanlar seçilirken şu noktalara yeniden bakılacak:
- Kalas: üç algılama yöntemi (bilek panelinden değiştirerek) kalas kenarında; hangisi yanlış düşürüyor, hangisi geç kalıyor. Yükseklik hissi, rüzgâr, 10 sn'lik düşüş ve karartma açık/kapalı konforu.
- Kafa: `hitAssist` 0 ile vuruş hissi, Steam Link gecikmesinde top kafadan geçiyor mu, `logHits` değerleri. Top yolu çizgisi faydalı mı.
- Şimdiki varsayılanlar (`fallDetection` = Combined, `hitAssist` = 0, `fadeOnFall` kapalı) Faz 2 verisine bu hâliyle girer, bu noktalarda sorun görülürse değişir.

### Faz 2 çalışma şekli ve kararları

Amaç: deneyim sahne değil dosya olur. Faz 1/1b'deki bileşenler katalog davranışına dönüşür, üç kabul deneyimi (kalas, eşyalarla fizik, kafa) dosyadan yüklenip oynanır. VR içinde düzenleme araçları Faz 3'te; Faz 2 veriyi, yükleyiciyi, Hub'ı ve `.vrb` dosyasını kurar. Dilimler:

1. **Veri modeli:** `ExperienceData` (format sürümü, deneyim ayarları, nesneler, bağlantılar). Nesne: kalıcı kimlik, ad, şablon kimliği (base ya da varyant) ve ondan farkları, üst nesne (hiyerarşi), şekil (küp/küre/silindir/düzlem/kapsül), konum/dönüş/boyut, renk ya da malzeme adı, fizik malzemesi (sekme, sürtünme), etiketler, sabit collider var/yok, davranış listesi. Şablon dosyası da aynı nesne formatındadır ve bir üst şablona bağlanabilir (5.9). Davranış kaydı: tür kimliği, sürüm, ayarlar, kapalı mı. Yükleyici şablon zincirini çözüp nesneleri kurar, kaydedici sahnedeki kurulu hâlden sadece farkları yazar. Yuvarlak tur testleri (kaydet → yükle → aynı veri; şablon değişince örnek de değişiyor) ve eski sürüm dosyası testi.
2. **Davranış kataloğu:** davranışlar bir öznitelikle (`[Behaviour("grabbable", 1)]`) kendini kaydeder; ayarları ayrı `[Serializable]` sınıfta durur, böylece `SettingsSchema` aynı sınıftan VR panelini de üretir. İlk katalog: `Grabbable`, `Socket`, `Launcher`, `AreaSensor`, `ConfettiEffect`, `WindSound`. Bilinmeyen tür yüklenirken nesne kurulur, davranış verisi kaybolmadan saklanır, "platformun daha yeni bir sürümü gerekiyor" uyarısı verilir. Quest'te (IL2CPP) koddan ayıklanmasın diye davranışlar korunur.
3. **Algılayıcı → filtre → etki bağlantıları:** bağlantılar veride nesne kimliği + davranış üzerinden kurulur, Inspector bağlantısı kalkar. `TagFilter` ile `Socket`'in etiket eşleştirmesi tek koda iner. `Effect` tetikleyen nesneyi ve konumu alır. İlk etkiler: konfeti, ses, nesneyi aç/kapa, sıfırlama. Değer bağlantıları da bu dilimde: bir davranışın değer çıkışı başka bir davranışın değer girişine bağlanır (5.9).
4. **Base objeler ve yeni yetenekler:** 5.9'daki yetenekler doğrudan katalog davranışı olarak yazılır: `Usable`, `Resource`/tüketici, `Mechanism`, `Climbable` (yorgunlukla), `Pressable`, `Converter`, `Seat`, araç. Platform base şablonları ve örnek varyantlar (top, sopa, fener + pil, şarj istasyonu, merdiven, buton, uçan platform) dosya olarak gelir. Deneme sahnesi `PlayerSandbox` eşyalarının yanına kurulur. Sıra: mekanizma ve basılabilir → kaynak, kullanılabilir, dönüştürücü → tırmanma → koltuk ve araç.
5. Core sahnesi, `.vrb` ve içerik dilimleri 2026-12-22'de yeniden yazıldı: bkz. "Faz 2 (kalan) — Hub ve dosya".

**Faz 2'ye taşınan açık işler (Faz 1/1b'den):**
- Fiziksel kafa elde tutulan nesneye çarpıyor (henüz karar yok).

**Dilim 1–4 kararları ve durumu (2026-12-19, gözlük testi bekliyor):**
- **JSON:** Newtonsoft (`com.unity.nuget.newtonsoft-json` 3.2.2) manifest'e açıkça eklendi. Enum'lar adıyla, vektörler `[x, y, z]`, renkler `"#RRGGBB"` yazılır. Sayılı eski enum'lar da okunur.
- **Dosya yerleri:** platform şablonları `StreamingAssets/Templates/platform.json`, hazır deneyimler `StreamingAssets/Experiences/<ad>.json`. Kişisel şablonlar `persistentDataPath/Templates/personal.json`, oyuncunun deneyimleri `.vrb` olarak kütüphane klasöründe (5.7).
- **Şablon arama sırası:** deneyimin kendi şablonları → kişisel → platform. Kaydederken kullanılan kişisel şablonlar deneyim dosyasına kopyalanır.
- **Hiyerarşi iç içe:** parçalar `children` altında durur, ayrıca üst nesne kimliği tutulmaz. Bağlantı uçları `parça/altparça:davranış.port` biçiminde yazılır (ör. `wheel:mechanism.value` → `:vehicle.turn`).
- **Miras:** bir şablondan gelen parça ya da davranış silinirse dosyada `enabled: false` olur. Parçaya başka şablon verilirse o parça tam yazılır.
- **Şekil boyutları metre;** boyut parçaları ölçeklemez.
- **Değer → olay bağlantısı** değer 0,5'in üstüne çıkınca bir kez tetiklenir. Olay → değer bağlantısı yok.
- **Deneme:** `PlayerSandbox` açılınca `base-objects` deneyimi dosyadan kurulur (tezgâh, fener ve pil, şarj istasyonu, silah, yay, meyve sıkacağı, düğmeler, kol, kapı ve basınç plakası, merdiven, dallar, uçan platform).
- **Fener ışığı:** lambanın parlaması her kalitede görünür. Çevreyi aydınlatması için URP'de ek ışıklar açık olmalı; "Performance URP Config"te kapalı. Açılıp açılmayacağı dilim 5'te ölçülerek kararlaştırılacak.
- **Olta ipi yok,** olta ayrı bir iş olarak bekliyor.




## 10. Unity sıfır noktası (2026-12-16 temizliği sonrası)

Proje Unity'nin VR şablonundan açıldı, sonra plana göre temizlendi. Temizlik öncesi hâlin yedeği: `~/Documents/GitHub/VrBaseline-yedek-2026-12-16.zip` (`Assets`, `Packages`, `ProjectSettings`).

**Paketler:**
- URP 17.3, Input System 1.20
- OpenXR 1.17.1, XR Management 4.6.1, XR Core Utils 2.6.0
- XR Interaction Toolkit 3.5.1
- Editör araçları: AI Assistant (Unity MCP bağlantısını bu paket sağlıyor, kalmalı), Development feature (IDE + test), Multiplayer Center (zararsız editör penceresi)

**Assets:**
- `Scenes/BasicScene`: zemin, ışık, Starter Assets rig'i. 2026-12-22'den beri build sahnesi değil, yerini `Core.unity` aldı.
- `Samples/XR Interaction Toolkit/3.5.1/Starter Assets`: rig prefab'ı, kontrolcü modelleri, teleport, input action'lar. Referans ve geçici rig olarak kalıyor.
- `Settings` (URP Performance/Quality ayarları), `XR`, `XRI`, `TextMesh Pro`.

**OpenXR:**
- Windows (Standalone): Oculus Touch ve Meta Quest Touch Plus kontrolcü profilleri, Single Pass Instanced.
- Android: Meta Quest desteği, Touch/Touch Plus/Touch Pro profilleri, Single Pass Instanced.

**Kaldırılanlar ve nedenleri:**

| Kaldırılan | Neden |
|---|---|
| XR Hands paketi, Hands Interaction Demo ve HandVisualizer örnekleri | Sadece kontrolcü kullanılacak. El takibi özellikleri Windows'ta ve Android'de açıktı |
| Android XR OpenXR | Android'de Meta Quest desteğiyle aynı anda açıktı, çakışıyordu |
| Meta OpenXR, AR Foundation, Composition Layers | Karma gerçeklik paketleri, gerekmiyor. Composition Layers Windows'ta da boşuna açıktı. Quest desteği OpenXR paketinin içinde zaten var |
| Learn (IET) framework ve tutorial | Şablon eğitim penceresi |
| `VRTemplateAssets` (~61 MB), `SampleScene`, `SampleScene.scenetemplate` | Şablon demo içeriği. Gerekenler (kontrolcü modeli, rig, teleport) Starter Assets'te zaten var |
| XR Simulation ve Composition Layers ayar dosyaları, Android XR ve Learn ProjectSettings kalıntıları | Kaldırılan paketlerden sahipsiz kalan dosyalar |

**Düzeltilen ayar:** Windows OpenXR render modu Multi Pass → Single Pass Instanced. Multi Pass her göz için sahneyi ayrı çizdiği için çizim maliyetini kabaca iki katına çıkarıyordu.

**Faz 0/1'e kalan ayar notları:**
- Fizik adımı 0.02 s (50 Hz). Gözlük yenileme hızına eşitlenecek (Faz 1).
- Quality seviyelerinden Medium/High/Very High'ın URP asset'i boş, varsayılana düşüyor. GTX 1050 kalite ayarıyla birlikte düzenlenecek.
- Mac editörünün aktif platformu macOS Standalone. Windows/macOS aynı Standalone XR ayarlarını kullanıyor.
- OpenXR ayar dosyasında kaldırılan paketlerden kalan 55 sahipsiz özellik kaydı temizlendi (Play'e girerken "missing script" uyarısı veriyorlardı). Etkin özellikler ve render modu değişmedi.
- OpenXR ayarlarında Composition Layers özelliğinin 2 kaydı kaldı (script OpenXR paketinin içinde ama derlenmiyor). Kod derlendikten sonraki ilk Play'de 2 zararsız "missing script" uyarısı verir. Unity API'siyle silinemiyor, dosyayı elle düzenlemek gerekir; şimdilik bırakıldı.
- Şirket adı `CaharS`, uygulama kimliği `com.CaharS.VrBaseline` (Standalone + Android). Kayıt klasörü bu isimlerden türediği için değiştirilmemeli.
