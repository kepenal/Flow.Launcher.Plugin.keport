# keport

[English](README.md) | **Türkçe**

[portchecker.io](https://portchecker.io) ya da [kendi kurduğun kopyası](https://github.com/dsgnr/portchecker.io) üzerinden portların açık olup olmadığını kontrol eden bir [Flow Launcher](https://www.flowlauncher.com/) eklentisi. Anahtar kelime: `kp`.

## Kullanım

| Yazdığın | Gelen |
|---|---|
| `kp example.com 443` | tek port |
| `kp example.com 80 443` ya da `80,443` | birkaç port |
| `kp example.com 8000-8010` | port aralığı |
| `kp example.com:22` | host:port yazımı |
| `kp example.com` | yaygın portlar |

Yazmayı bırakınca yaklaşık yarım saniye sonra sorgu gider. Enter satırı kopyalar; ilk satır tüm sonucu kopyalar. Tek sorguda en fazla 100 port.

## Ayarlar

Dil (English, Türkçe, Auto), sunucu adresi (varsayılan `https://portchecker.io`) ve port yazılmazsa kontrol edilecek liste.

## Bilmen gerekenler

- Kontroller bilgisayarından değil, sunucudan yapılır.
- portchecker.io özel ağ adreslerini (ör. `192.168.x.x`) reddeder.
- "Kapalı", sunucunun porta bağlanamadığı anlamına gelir; güvenlik duvarı engeli de böyle görünür.

## Kaynaktan derleme

.NET 9 SDK gerekir.

```powershell
dotnet test csharp/Keport.Tests
```

```powershell
dotnet publish csharp/Keport -c Release -o publish
```

Flow Launcher'ı kapat, `publish` içeriğini `%APPDATA%\FlowLauncher\Plugins\keport` klasörüne kopyala ve yeniden aç.
