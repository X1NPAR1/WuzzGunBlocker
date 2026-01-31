# WuzzGunBlocker - Dependencies / Requirements

## Target Framework
- **.NET Framework 4.8** (RocketMod 4.9.x birçok build'de net48'e çıktı. Proje net48 olarak ayarlı.)

## Harmony (0Harmony.dll)
- Bu projede **NuGet kullanılmıyor**.
- Senin elindeki **0Harmony.dll** (Harmony) dosyasını **manuel Reference olarak ekleyeceksin**.
- Kod tarafında namespace **HarmonyLib** kullanılır.

## Gerekli DLL Referansları (Unturned + RocketMod)

Bu projeyi derlemek için aşağıdaki DLL’leri Visual Studio'da **Add Reference...** ile ekleyin (yol projeye gömülü değil):

- `Assembly-CSharp.dll`  
  Unturned server Managed klasöründe bulunur. SDG.Unturned sınıfları buradadır.
- `UnityEngine.dll`  
  Unturned server Managed klasöründe bulunur.
- `Steamworks.NET.dll`  
  Unturned server Managed klasöründe bulunur.
- `Rocket.API.dll`
- `Rocket.Core.dll`
- `Rocket.Unturned.dll`

> Not: Bazı kurulumlarda `Rocket.Unturned.dll` veya `Rocket.Core.dll` isimleri farklı olabilir. Rocket versiyonunuza göre güncelleyin.

### Tipik konumlar (örnek)
```
Unturned/Unturned_Data/Managed/
  Assembly-CSharp.dll
  UnityEngine.dll
  Steamworks.NET.dll

Rocket/
  Rocket.API.dll
  Rocket.Core.dll
  Rocket.Unturned.dll
```

## Build Adımları (Visual Studio 2022)

1) `WuzzGunBlocker.sln` aç
2) Aşağıdaki DLL referanslarını ekle:
   - Unturned Managed: `Assembly-CSharp.dll`, `UnityEngine.CoreModule.dll` (veya UnityEngine.dll), `Steamworks.NET.dll`
   - Rocket: `Rocket.API.dll`, `Rocket.Core.dll`, `Rocket.Unturned.dll`
   - Harmony: `0Harmony.dll`
4) `WuzzGunBlocker` projesini **Release** modda build et
5) Çıktı:
```
WuzzGunBlocker/WuzzGunBlocker/bin/Release/WuzzGunBlocker.dll
```

## Sunucuya Kopyalama

```
/Rocket/Plugins/WuzzGunBlocker/
  WuzzGunBlocker.dll
```

Sunucuyu başlatınca config otomatik oluşur.

## “Copy Local” Notu
- Unturned/Rocket DLL’leri sunucuda zaten mevcut olduğundan **Copy Local = False** tutabilirsin.
- `0Harmony.dll` için **Copy Local = True** öneririm (plugin klasörüne kopyalansın).