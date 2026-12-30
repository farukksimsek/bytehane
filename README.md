# BYTEHANE – PC Store & Tech Simulator

Küçük bir bilgisayar dükkânını şehrin en büyük teknoloji mağazasına dönüştürdüğün, Türkçe 3D simülasyon oyunu. Bilgisayar tamir et, sıfırdan PC topla, gaming setup tasarla, ürün sat ve mağazanı büyüt.

[![Windows için indir](docs/indir.svg)](https://github.com/farukksimsek/bytehane/releases/latest/download/Bytehane-Windows.zip)

1. Zip dosyasını indir ve **tamamını** bir klasöre çıkar.
2. `Bytehane` klasöründeki `Bytehane.exe` dosyasını aç.

Oyun imzalı olmadığı için Windows "bilinmeyen yayıncı" uyarısı gösterebilir. İnternet gerekmez, kayıtlar kendi bilgisayarında durur. 64 bit Windows 10 veya 11 gerekir.

![Mağaza](docs/magaza.jpg)

| | |
|---|---|
| ![Bilgisayar tamiri](docs/tamir.jpg) | ![PC toplama](docs/montaj.jpg) |
| ![Benchmark](docs/benchmark.jpg) | ![Gaming setup](docs/setup.jpg) |
| ![Ürün kataloğu](docs/katalog.jpg) | ![Büyüyen mağaza](docs/buyuk.jpg) |

## Oyunda neler var

- **Mağaza:** 156 ürün, raf ve stok yönetimi, fiyat belirleme, tedarikçiler, kasa ve altı müşteri tipi.
- **Bilgisayar tamiri:** 12 farklı arıza. Vidaları sök, tozu temizle, parçayı değiştir, termal macun sür, son testi yap.
- **PC toplama:** soket, RAM, kasa ve güç uyumluluğu; parçaları elle takma, kablolama ve benchmark.
- **Gaming setup:** müşterinin bütçesine ve zevkine göre masa tasarımı.
- **Gelişim:** 9 mağaza genişletmesi, ekipmanlar, yetenekler, çalışanlar, etkinlikler ve dekorasyon.

Oyundaki bütün marka ve oyun adları hayalîdir.

---

# Geliştiriciler için

Unity **6000.7.1f1 LTS** (x64), URP, Input System, UI Toolkit. Ücretli eklenti kullanılmaz.

## Kurulum ve çalıştırma

1. Unity Hub'da oturum aç ve ücretsiz **Personal** lisansı etkinleştir.
2. Hub > *Add project from disk* ile bu klasörü ekle ve **6000.7.1f1** ile aç.
3. Veriler, prefablar, ikonlar ve beş sahne hazır gelir. Kod tablosunu değiştirirsen **Bytehane** menüsünden yeniden üretebilirsin.
4. `Assets/Scenes/MainMenu/MainMenu.unity` sahnesini aç ve Play'e bas.
5. Windows sürümü için **Bytehane > 3. Windows Build Al**. Çıktı: `Build/Bytehane/Bytehane.exe`.

## Kontroller

| Tuş | İş |
|---|---|
| WASD / ok tuşları | Yürüme |
| Fare sol tuş | Seçme, etkileşim, parça sürükleme |
| Fare sağ tuş | İş tezgâhında kamerayı çevirme |
| Tekerlek | Yumuşak yakınlaşma ve uzaklaşma |
| E | En yakın nesneyle etkileşim |
| TAB / J | Yönetim / işler |
| R / X | Döndür / kaldır (dekorasyon ve setup) |
| ESC | Geri, duraklatma |

## Klasörler

- `Assets/Scripts`: oyun kodu, her sistem kendi klasöründe (Core, Store, Customers, Repairs, PCBuilding, SetupDesign, Progression, Employees, UI, Save ...)
- `Assets/ScriptableObjects`: ürünler, PC parçaları, müşteriler, arızalar, genişletmeler, etkinlikler. Inspector'dan değiştirilebilir.
- `Assets/Prefabs`, `Assets/Art`: modeller. Bir ürünün modelini değiştirmek için `prefab` alanına kendi prefabını koy.
- `Assets/Editor`: içerik ve sahne üreticileri, build aracı. **Uyarı:** "İçeriği Üret" veri dosyalarını `Catalog.cs` tablosuna göre yeniden yazar (GameConfig korunur).
- `Assets/Tests`: kural testleri (Window > General > Test Runner).
- `Tools`: kapak, doku ve ses üreten Python betikleri.

## Kayıtlar

`%USERPROFILE%\AppData\LocalLow\Bytehane\Bytehane\saves`. Üç yuva vardır; her kaydın bir yedeği tutulur ve bozuk dosyada yedeğe dönülür.

Kayıtlar her bilgisayarda o Windows hesabının kendi klasöründe durur; internete veya oyun klasörüne yazılmaz. Klasör oyundan **Ayarlar > Kayıtlar > Klasörü aç** ile açılır.

## Oyunu başka bilgisayara taşıma

`Build/Bytehane` klasörünün tamamını kopyala; yalnız `Bytehane.exe` yetmez. `..._ButDontShipItWithYourGame` klasörü gerekmez.

Yazı tipi (Inter, SIL Open Font License) oyunun içine gömülüdür, bilgisayarda kurulu yazı tiplerine ihtiyaç duyulmaz. Metinlere yeni bir özel karakter eklersen **Bytehane > Yazı Tipini Göm** ile yeniden üret.

## Otomatik oyun testi

Build alındıktan sonra aşağıdaki komut oyunu sanal fare ve klavyeyle baştan sona oynar. Sonuç ve ekran görüntüleri verilen klasöre yazılır, kendi kayıtlarına dokunmaz.

```powershell
.\Build\Bytehane\Bytehane.exe -bytehane-test .\TestSonucu -screen-width 1920 -screen-height 1080 -screen-fullscreen 0
```

Tek bölüm için sonuna `-bytehane-part` ekle: `gez, satis, tamir1, tamir2, tamir3, topla, setup, dekor, personel, yazi, kayit` (virgülle birden fazla).
