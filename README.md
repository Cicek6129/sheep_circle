# Sheep Circle

Dikey (portrait) oynanan, Android için hazırlanan bir çiftlik hayvanı bulmacası.
Ortada dairesel bir ağıl yolu var; hayvanlar üzerinde sabit hızla dönüyor. Alt giriş
yolunda hayvanlar kuyruk oluşturuyor ve sıradakini **doğru anda** çembere salmak sana kalmış.

## Açmak

Unity **6000.6.x** (`ProjectSettings/ProjectVersion.txt`) gerekiyor.

1. Depoyu klonla.
2. Unity Hub → **Add** → depo klasörünü seç.
3. Android için Unity Hub'da editör sürümüne **Android Build Support** (OpenJDK ve
   Android SDK & NDK Tools ile birlikte) modülünü ekle.
4. `Assets/Scenes/Game.unity` sahnesini aç ve Play'e bas. Game görünümünü
   1080×1920 (9:16) yaparsan mobildeki düzeni görürsün.

## Nasıl oynanır

| Girdi | Etki |
|---|---|
| Ekrana dokun / `Space` | Sıradaki hayvanı çembere salar |
| Android geri tuşu / `Esc` | Oyun içinde seviye seçimini açar, başlık ekranında uygulamadan çıkar |
| Dokun / `R` / `Space` | Başlat, sonraki seviye, yeniden dene |

**Amaç:** her seviyede istenen sayıda hayvanı çembere yerleştirmek. İki hayvan çarpışırsa
seviye baştan başlar. Başka hayvanın çarpışma sınırına çok yakın ama değmeden girmek
**PERFECT** sayılır; seviye sonunda yıldız verir:

- 3 yıldız: bütün hayvanlar PERFECT
- 2 yıldız: en az bir PERFECT
- 1 yıldız: seviye tamamlandı

## Hayvanlar

Hepsi çemberde aynı hızda döner; fark **boyut** ve **yola çıkma hızında**.
**Çoban** özel birimdir: çemberi daha hızlı turlar, önündeki bir hayvanı peşine takıp
yukarıdaki çıkıştan dışarı çıkarır. Çoban çarpışmaz.

## Mobil ve Google Play

- Yalnızca dikey yön; `MobileCameraScaler` her en-boy oranında (9:16, 9:20, tabletler)
  ringin sığmasını sağlar, `SafeAreaFitter` çentik ve gezinme çubuğunu hesaba katar.
- Arayüz 1080×1920 referans çözünürlüğüyle ölçeklenir (genişliğe göre).
- Ağ erişimi, reklam, analitik ve satın alma yok.

### Yayın ayarlarını uygulamak

Unity'de **SheepCircle → Android Yayin Ayarlarini Uygula** menüsü şunları ayarlar:
paket adı, sürüm, yalnızca dikey, IL2CPP + ARM64, App Bundle (AAB) ve simge.
Ayarlar `Assets/Editor/AndroidReleaseSetup.cs` içindeki sabitlerde duruyor.

> **Paket adı kalıcıdır.** `PackageId` ilk Google Play yüklemesinden sonra değiştirilemez;
> yüklemeden önce kendi alan adına göre güncelle.

### AAB üretmek

1. **Player Settings → Publishing Settings** altında bir keystore oluştur ve seç.
   Keystore dosyasını ve parolasını güvenli bir yerde yedekle; her güncelleme aynısıyla
   imzalanmalı. Depoya **koyma**.
2. **SheepCircle → Android AAB Derle** (çıktı: `Builds/SheepCircle.aab`).
3. Play Console'da yeni uygulama aç, AAB'yi önce **Dahili test** kanalına yükle.

Her yeni sürümde `AndroidReleaseSetup.VersionCode` değerini artır.

## Proje yapısı

```
Assets/
  Scripts/
    RingGeometry.cs        Çember, giriş/çıkış noktaları, kuyruk yerleri
    Animal.cs              Tek hayvanın durum makinesi
    AnimalKind.cs          Tür tanımı: görsel, boyut, hız, gelme olasılığı
    EntryLane.cs           Giriş yolu ve kuyruğu
    GameManager.cs         Seviyeler, salma, çarpışma, yıldız hesabı
    HUD.cs                 Skor, seviye seçimi, oyun sonu ekranları
    MobileCameraScaler.cs  Dikey ekrana göre kamera boyutu
    SafeAreaFitter.cs      Çentik / gezinme çubuğu boşlukları
    MobileButton.cs        Dokunma geri bildirimli düğme
  Editor/
    GameSceneBuilder.cs    Sahneyi, prefab'ı ve sprite'ları koddan yeniden üretir
    AndroidReleaseSetup.cs Google Play yayın ayarları ve AAB derleme
  Art/                     Oyun görselleri
```

## Notlar

- Girdi için yeni **Input System** kullanılıyor (`Pointer` + `Keyboard`).
- Türkçe karakterler (`ş ğ ı ç ö ü`) arayüzde düzgün görünüyor. Büyük harfe çevrilen
  metinlerde `ToUpperInvariant()` kullan: Türkçe `İ` yazı tipinde yok.
- Dikey düzeni görmek için **Game** görünümünü 1080×1920 yap. `Assets/Editor/PortraitPreviewCapture.cs`
  bunu otomatik yapıp oyunu oynatan ve ekran görüntüsü alan bir geliştirme aracıdır;
  `Temp/preview_request.txt` dosyası yoksa hiçbir şey yapmaz.
