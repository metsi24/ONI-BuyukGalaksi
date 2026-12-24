# Büyük Galaksi

Oxygen Not Included: **Spaced Out!** için galaksiyi (altıgen yıldız haritasını) büyütmeyi ve daha çok gezegen eklemeyi amaçlayan bir mod.

> **Durum:** Geliştirme aşamasında, henüz yayınlanmış bir sürümü yok. Büyütülen sınırlar yerleşim benzetimiyle denendi, oyun içinde henüz denenmedi.

## Neyi temel alıyor

Bu mod, **Mike Brown**'ın [**Cluster Generation Settings Manager (CGSM)**](https://github.com/mikeb26/ONIMods/tree/main/CGSM) modunun 1.1.0 sürümünü (commit [`3803f08`](https://github.com/mikeb26/ONIMods/commit/3803f08)) temel alır. Galaksi üretiminin altyapısı ona aittir; kendisine teşekkürler.

- Asıl mod: [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=2945098028) · [Kaynak kodu](https://github.com/mikeb26/ONIMods)
- Bu proje asıl modun yazarıyla bağlantılı değildir. Buradaki hataları lütfen ona değil, bu depoya bildirin.

*English: this mod is a fork of Mike Brown's Cluster Generation Settings Manager (CGSM), used under the MIT license.*

## CGSM'ye göre farklar

| | CGSM | Büyük Galaksi |
|---|---|---|
| Harita yarıçapı | 14–20 (varsayılan 17) | 14–30 (varsayılan 22) |
| Ek gezegen sayısı | en çok 9, sabit | 6–18, ayarlanabilir (varsayılan 14) |
| Uzay kaynakları | her türden bir tane | harita büyüdükçe çoğalır (kapatılabilir) |
| Yıldız haritasında uzaklaşma | oyunun sınırı | harita boyutuna göre artar |

Ek gezegenlere, DLC'leri açıksa oyunun küçük Ceres, Prehistorik ve Su asteroitleri de girer. Ayarlar yalnızca yeni kolonilerde etkilidir. Daha çok gezegen, daha yavaş dünya üretimi ve daha çok bellek demektir.

## Gereksinimler

- Oxygen Not Included, 766861 veya üstü sürüm
- Spaced Out! DLC'si

CGSM veya Cluster Generation Manager (CGM) ile birlikte kullanmayın; üçü de galaksi üretimini değiştirir.

## Derleme

.NET SDK gerekir. Oyun farklı bir yerde kuruluysa `GameDir` değerini verin:

```powershell
dotnet build -c Release -p:GameDir="D:\Steam\steamapps\common\OxygenNotIncluded"
```

Derleme, modu oyunun `mods\Dev\BuyukGalaksi` klasörüne kopyalar.

## Lisans

[MIT](LICENSE). Asıl kodun telif hakkı Mike Brown'a aittir. Kullanılan kütüphane: [PLib](https://github.com/peterhaneve/ONIMods) (Peter Han).

Bu proje Klei Entertainment ile bağlantılı değildir.
