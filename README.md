# EMBERDEAD

4 kişilik zombi co-op oyunu. İlk harita: Harlow Creek, Batı Virginia.

## Açılış

1. Unity Hub > Add > Add project from disk > bu klasör. Sürüm: 6000.6.1f1.
2. İlk açılışta proje kendini kurar: malzemeler, prefablar ve sahne üretilir. Birkaç dakika sürebilir.
3. `Assets/Scenes/HarlowCreek` sahnesini aç, Play'e bas.
4. Unity'nin ürettiği `.meta` dosyalarını, sahneyi ve prefabları da commit et.

Sonuç `KurulumRaporu.txt` dosyasına yazılır. Baştan kurmak için menüde EMBERDEAD > Projeyi baştan kur. Bu komut sahnede elle yaptığın değişikliklerin üstüne yazar.

## Tuşlar

WASD hareket, fare nişan, sol tık ateş, sağ tık itme, R doldur, E kullan ve kaldır, H iyileş, 1/2 silah, 3 dinamit, F fener, Shift yavaş, Ctrl eğil, Esc durdur. Oyun kolu da çalışır.

## Kod

- `Survivor.cs`: hareket, can, düşme, kaldırma. Girdi `Cmd` ile gelir; oyuncu, bot ve ileride ağdaki oyuncu aynı yolu kullanır.
- `BotBrain.cs`: bot arkadaşlar
- `Zombie.cs`: sıradan enfekteler ve üç özel tür (Çığlık, Kömür Ciğer, Kazıcı)
- `Director.cs`: sürü ve gerilim yönetimi
- `Weapon.cs`: silah değerleri ve isabet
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
- Yazı tipi: Poppins, SIL Open Font License 1.1
- Geri kalan modeller, dokular ve sesler bu proje için üretildi.
