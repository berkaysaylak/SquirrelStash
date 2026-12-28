# Squirrel Stash: Match 3D

Fırtınada yuvasını kaybeden sincap Fındık yeni bir yuva aramaz, onu kendisi yetiştirir. Oyuncu eşleştirme yaptıkça ve level geçtikçe Fındık'ın ağacı filizden kış sığınağına doğru büyür.

Unity 6 ile geliştirilen, çevrimdışı çalışan, çizgi film tarzında bir match-3 oyunudur. Varsayılan dil Türkçe, ikinci dil İngilizcedir.

## Oynanış

- 7×8 tahtada komşu parçaları kaydırarak en az 3 aynı türü yan yana getir.
- Süre yoktur, sınır hamle sayısıdır.
- 4 ve üzeri eşleşmede tür bir aşama evrimleşir (tohum → fidan → ağaç) ve tahtada bir bomba kalır.
  - Düz sıra: kademeli kozalak bombası. Aşama yükseldikçe ve eşleşme uzadıkça güçlenir.
  - L veya T şekli: satırı ve sütunu süpüren sarmaşık bombası.
- Bombaya dokunmak 1 hamle harcar. İki bombayı birbirine kaydırmak birleşik patlama yapar.
- Yıldız kalan hamle oranına göre verilir: %35 ve üzeri 3, %15 ve üzeri 2, altı 1.

## Leveller

| Level | İçerik |
|---|---|
| 1–4 | Eğitim: kaydırma, evrim, bomba kademeleri, engeller ve boost. Ödül ve hamle sınırı yoktur. |
| 5–30 | Normal oyun. Mevsimler bahardan kışa ilerler. |
| 10, 20, 30 | Karga boss'u |

## Engeller

| Engel | Nasıl temizlenir |
|---|---|
| Kaya (`HardRock`) | Yanında eşleşme ya da bomba, 1–2 vuruş |
| Kütük (`Stump`) | Yanında eşleşme ya da bomba, 3 vuruş |
| Buz (`Ice`) | Parçayı 2 kez eşleştir |
| Sarmaşık bağı (`Bound`) | 2 kez eşleştir, parça kaydırılamaz |
| Çamur (`Mud`) | Üstünde 2 kez eşleşme |

## Boost'lar

Boost kullanmak hamle harcamaz. Oyuncu her birinden 3 tane ve 100 altın palamutla başlar.

| Boost | Etki | Fiyat |
|---|---|---|
| Palamut Çekici | Tek hücre | 60 |
| Sarmaşık Oku | Bir satır | 80 |
| Filiz Roketi | Bir sütun | 80 |
| Yaprak Rüzgârı | Tahtayı karıştırır | 50 |

## Diğer özellikler

Serbest level haritası, mağaza, günlük çark, 7 günlük giriş ödülü, günlük görevler, yıldız sandıkları, ağaç süsleri ve mevsim sonu hikâye sahneleri.

## Çalıştırma

1. Projeyi Unity **6000.3.12f1** ile aç.
2. `Assets/Scenes/SampleScene` sahnesini aç.
3. Game penceresini dikey orana (ör. 16:9 Portrait) al ve Play'e bas.

## Android build

1. `File > Build Profiles > Android` ekranını aç.
2. Telefona doğrudan kurulacak APK için **Build App Bundle** kapalı, Google Play için açık olmalı.
3. **Build** ya da **Build And Run**.

Paket adı `com.berkaysaylak.squirrelstash`, IL2CPP, ARM64 ve ARMv7, en düşük Android API 25.

## Proje yapısı

```
Assets/
  Scripts/Core/        Olaylar, veri modelleri, atomik kayıt, object pool
  Scripts/Gameplay/    Tahta, eşleşme, evrim, hedefler, ekonomi, arayüz, görseller
  Editor/              Level Validator
  StreamingAssets/     Level ve dil dosyaları (JSON)
  Resources/           Toon shader
  Branding/            Uygulama ikonu
```

- Oyun modülleri `EventAggregator` olaylarıyla haberleşir.
- Arayüz uGUI üzerine koddan çizilir.
- Modeller ve sesler koddan üretilir.
- İlerleme cihazda saklanır: önce geçici dosyaya yazılır, doğrulanır, sonra asıl dosya değiştirilir.

## Yeni level eklemek

`Assets/StreamingAssets/Levels/` altına sıradaki numarayla `level_XXX.json` ekle. Kod değiştirmek gerekmez.

```json
{
  "levelId": 31,
  "season": "Winter",
  "levelType": "Normal",
  "tutorial": "",
  "storyKey": "",
  "hintKey": "",
  "moveLimit": 25,
  "refillLuck": 0.0,
  "extraMovesConfig": { "amount": 5, "adEnabled": true, "iapSku": "extra_moves_5", "coinCost": 60 },
  "evolutionRules": { "enabled": true, "persistWithinLevel": true, "spawnPineconeTrigger": true },
  "goals": [
    { "type": "Match", "itemId": "Acorn", "count": 45 },
    { "type": "BlockerBreak", "itemId": "Ice", "count": 6 }
  ],
  "boardItems": [
    { "itemId": "Acorn", "count": 18 },
    { "itemId": "Leaf", "count": 18 },
    { "itemId": "Mushroom", "count": 18 },
    { "itemId": "Ice", "count": 6, "hp": 2 }
  ],
  "treeReward": { "growthType": "Water", "amount": 30 }
}
```

- Hedef tipleri: `Match`, `BlockerBreak`, `DropToGround`, `Boss` (`Crow`).
- İndirilecek objeler: `SeedCapsule`, `WaterDrop`, `SunShard`.
- `refillLuck` (0–1): yukarıdan düşen parçaların bedava eşleşme yapabilme olasılığı.
- Sınırlar: en fazla 5 kaya ve kütük, en fazla 3 indirilecek obje.
- Ekledikten sonra `Squirrel Stash > Level Validator` ile denetle.

## Bilinen eksikler

- Reklam taslaktır: ek hamle düğmesi reklam göstermeden hamle verir.
- Uygulama içi satın alma yoktur.
- Google Play için imza anahtarı (keystore) oluşturulmalıdır.
- Zorluk yalnızca basit bir otomatik oynatıcıyla ayarlandı, gerçek oyuncularla sınanmalıdır.
- iOS ve Web sürümleri denenmedi.
