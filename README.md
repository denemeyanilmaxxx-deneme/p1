# p1 — Matriks IQ için Hacim Profili + POC İndikatörü

**p1**, Matriks IQ grafiğine eklenen ücretsiz ve açık kaynaklı bir hacim profili (Volume Profile) indikatörüdür.

Seçilen zaman penceresinde işlem hacminin hangi fiyatlarda yoğunlaştığını yatay bir histogramla çizer. En çok hacim gören fiyatı (POC, Point of Control) bir çizgiyle gösterir. Histogramın her satırının yanına o satırdaki alış / satış payını yüzde olarak yazar.

Hesap, TradingView'in Fixed Range ve Anchored Volume Profile (FRVP / AVP) araçlarının kurallarıyla yapılır. Aynı pencere ve aynı satır sayısı verildiğinde POC, TradingView'dekiyle aynı fiyata düşer.

> ⚠️ **Yatırım tavsiyesi değildir.** p1 bir analiz aracıdır; alım / satım önerisi vermez. Kod «olduğu gibi» sağlanır, kullanımından doğacak sonuçlardan yazar sorumlu değildir (bkz. [LICENSE](LICENSE)).

## Dosyalar

| Dosya | İçerik |
|---|---|
| `p1.cs` | Matriks IQ indikatörü (C#). BIST spot ve VİOP'ta çalışır. |
| `p1_tv.pine` | TradingView ikizi (Pine Script v6). Aynı hesabı TradingView verisiyle yapar; yalnız BIST spot paylarda çalışır. Karşılaştırma ve deneme içindir. |
| `p1_elkitabi.docx` | El kitabı: kurulum, parametreler, hesap motoru, çizim, TradingView karşılaştırması, sık sorulanlar. |
| `LICENSE` | MIT lisansı. |

## Grafikte ne görülür?

| Öğe | Ne söyler |
|---|---|
| Histogram | Her satırın boyu o fiyat aralığındaki toplam hacim; yeşil parça alış, kırmızı parça satış payı |
| Oran yazıları | Satırın «%alış %satış» bölüşümü ya da yalnız baskın tarafın yüzdesi |
| POC çizgisi | En çok hacim gören satırın fiyatı; tek düz çizgi ya da gelişen (bar bar) çizgi |
| POC etiketi | Son barda «p1 POC 311.25» |
| Bilgi etiketi | Dolu / toplam satır, kullanılan alt periyot ve bar sayısı, pencerenin başı ve sonu, varsa uyarılar |

## Matriks IQ'ya kurulum

1. Matriks IQ'nun indikatör editöründe yeni bir indikatör açın, adını **p1** koyun. Ad, koddaki sınıf adıyla aynı olmalıdır; başka ad verilirse kod derlenmez.
2. `p1.cs` dosyasının tamamını yapıştırıp derleyin, sonra grafiğe ekleyin.
3. **Bir kerelik ayar:** p1 otuz çizgi tanımlar: `poc_p1` ve `e2_p1 … e30_p1`. Bu çizgiler oran yazılarını ve etiketleri taşır; Matriks'te bir yazı ancak bir çizginin bir barına asılabildiği için gereklidirler.
   - `e2_p1 … e30_p1` (29 çizgi): indikatör panelinde **«Çizgi Yok»** yapın.
   - `poc_p1`: sürekli gelişen POC kullanmayacaksanız o da «Çizgi Yok»; kullanacaksanız renk ve kalınlık verin.
4. Panelde **Şablon Kaydet / Varsayılan Kaydet** ile saklayın.

### İki pencere kipi

| Kip | Nasıl açılır | Pencere |
|---|---|---|
| Lookback (varsayılan) | `Lookback = true` | Son `BarSayisi` + 1 grafik barı; histogram son barın sağına çizilir |
| Tarih kipi (TradingView Anchored VP gibi) | `Lookback = false` + `BasTar` dolu | `BasTar / BasSaat` → `BitTar / BitSaat`; bitiş boşsa «şimdi». Oran yazıları yalnız bu kipte |

Tarih `13.11.2026` ya da `13/11/2026`, saat `09:30` biçiminde yazılır.

### Önerilen ayarlar

- `SatirSayisi = 24` (TradingView varsayılanı). TradingView ile karşılaştırırken iki tarafta aynı olmalı.
- `CizimTipi = 0` (yeşil + kırmızı iki parça). `1` yalnız baskın taraf, `3` baskınlığın büyüklüğü.
- `UzunlukOran = 20`: histogram her periyotta ekranın yaklaşık beşte biri.
- `PriceStep = 0`: fiyat adımı BİST kurallarından otomatik bulunur.

28 parametrenin tamamı ve ayrıntılar el kitabının C bölümündedir.

## TradingView'e kurulum (p1_tv)

1. Pine Editor → yeni gösterge → `p1_tv.pine` dosyasının tamamını yapıştırın → «Grafiğe ekle».
2. TradingView «Başlangıç (bara tıkla)» ister: pencere başını grafikte bara tıklayarak seçin.
3. Ayarlar **Girdiler** sekmesindedir (POC rengi dahil); Stil sekmesinde görünmezler.

## Geliştirmeye açık

Matriks IQ'da bu işi gören hazır bir araç olmadığı için paylaşıldı. Kodu inceleyin, geliştirin, üzerine strateji kurun. Hata bildirimleri ve öneriler için GitHub'daki **Issues** bölümünü kullanabilirsiniz.

## Hakkında

Kod ve belge Claude (Anthropic) yardımıyla hazırlanmıştır.

Lisans: [MIT](LICENSE) · © 2026 deneme-yanilma
