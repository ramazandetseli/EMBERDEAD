# EMBERDEAD

4 kişilik zombi co-op oyunu. İlk harita: Harlow Creek, Batı Virginia.

## Açılış

1. Unity Hub > Add > Add project from disk > bu klasör. Sürüm: 6000.6.1f1.
2. İlk açılışta proje kendini kurar: malzemeler, prefablar ve sahne üretilir. Birkaç dakika sürebilir.
3. `Assets/Scenes/HarlowCreek` sahnesini aç, Play'e bas.
4. Unity'nin ürettiği `.meta` dosyalarını, sahneyi ve prefabları da commit et.

Sonuç `KurulumRaporu.txt` dosyasına yazılır. Baştan kurmak için menüde EMBERDEAD > Projeyi baştan kur. Yeni modeller açılışta kendiliğinden eklenir, sahneye dokunmaz. Baştan kurma komutu sahnede elle yaptığın değişikliklerin üstüne yazar.

## Tuşlar

WASD hareket, fare nişan, sol tık ateş, sağ tık basılı nişan alma, V veya orta tık itme, Shift koşma, sol Alt sessiz yürüme, Ctrl eğilme, R doldur, E kullan ve kaldır, H iyileş, 1 ana silah, 2 tabanca, 4 kesici alet (bıçak her zaman yanında; elindeyken sol tık savurma, sağ tık ağır vuruş), Q sıradaki silah, T tabancaya susturucu tak/çıkar, 3 dinamit, F fener, F basılıyken fare tekerleği fener ışığı, Esc durdur. Menüdeki düğmeyle sağ tık yeniden itme olur. Oyun kolu: LT nişan, LB itme, sol çubuğa basınca koşma.

## Kod

- `Survivor.cs`: hareket, can, düşme, kaldırma. Girdi `Cmd` ile gelir; oyuncu, bot ve ileride ağdaki oyuncu aynı yolu kullanır.
- `BotBrain.cs`: bot arkadaşlar
- `Zombie.cs`: sıradan enfekteler, Koşucu, Zırhlı, Sürüngen, Kor ve üç özel tür (Çığlık, Kömür Ciğer, Kazıcı)
- `Ragdoll.cs`: ölen zombinin fizikle düşmesi
- `Director.cs`: sürü ve gerilim yönetimi
- `Weapon.cs`: silah değerleri, şarjör adımları, ateş
- `Blade.cs`: bıçak, pala, katana, balta savurma ve isabet
- `Score.cs`: tehlikeye göre müzik katmanları, dövüş sonrası sessizlik
- `Bark.cs`: arkadaş replikleri ve altyazı
- `Walls.cs`: duvar yazıları
- `Mood.cs`: renk, karanlık, şimşek ve gök gürültüsü
- `Handling.cs`: harekete göre saçılma, tepme, nişan salınımı
- `Senses.cs`: silah sesi, adım ve görüşün zombilere ulaşması
- `Sfx.cs`: ses havuzu, mesafe, engel, yankı, iç/dış mekân
- `Surface.cs`: basılan ve vurulan yüzeyi bulma, adım sesleri
- `Ambience.cs`: yağmur, rüzgâr, uzak sesler, nefes, kalp atışı
- `Editor/AudioRules.cs`: ses dosyalarının içe aktarma ayarı
- `Rig.cs`: yürüyüş, nişan ve düşme animasyonları
- `PlayerView.cs`: kamera ve birinci şahıs kolları
- `FogFeature.cs`, `Shaders/VolFog.shader`: hacimsel sis
- `Instancer.cs`: ağaç ve çimlerin GPU instancing ile çizimi
- `Fx.cs`: parçacıklar, izler, patlama
- `Editor/Setup.cs`: projeyi kuran betik
- `Pilot.cs`, `Editor/AutoTest.cs`: otomatik test, oyuna girmez

## Kaynaklar

Modellerin `.blend` dosyaları ve üretim betikleri `BlenderKaynak` klasöründe.

- İnsan gövdeleri, kıyafetler, saçlar ve ten dokuları: MakeHuman sistem varlıkları. MakeHuman bunları 2020'den beri CC0 olarak yayınlıyor. Kullandığım 2016 tarihli kopyanın içindeki etiketlerde eski lisans (AGPL3) yazıyor.
- Yazı tipleri: Barlow Condensed ve Caveat Brush (SIL Open Font License 1.1). Başlık ve duvar yazıları resim olarak çizildi: Big Shoulders Stencil, Gochi Hand, Nothing You Could Do (OFL 1.1) ve Permanent Marker (Apache 2.0). Poppins (OFL 1.1) yedek yazı tipi.
- Sesler: gerçek kayıtlar, CC0. Tam liste `SES_KAYNAKLARI.md` dosyasında. Müzik, CC0 orkestra kayıtlarından bu proje için bestelendi.
- Geri kalan modeller ve dokular bu proje için üretildi.
