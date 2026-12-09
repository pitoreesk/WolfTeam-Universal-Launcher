# WolfTeam Universal Launcher (2012 / 2013 / 2016 TR)

Visual Studio veya harici SDK kurulumu gerektirmeden Windows'un yerleşik `.NET Framework 4.x` (`csc.exe`) derleyicisiyle saniyeler içinde derlenen; **Eylül 2012 TR**, **2013 TR** ve **2016 TR** özel sunucularını tek arayüzde birleştiren açık kaynaklı C# WinForms başlatıcı.

> **English Summary:** Lightweight, zero-external-dependency C# WinForms universal launcher for **September 2012 TR**, **2013 TR**, and **2016 TR** WolfTeam private servers. Compiles in under one second via Windows's built-in `.NET Framework 4.x` (`csc.exe`) compiler (`build.bat`). Includes multi-server JSON profiles, Broker/Game TCP latency probing, NyxLauncher `fetch.dll` patch version inspection, live player/room telemetry (`/api/durum` & `/api/canli/ozet`), two-step CSRF in-app account registration (`/register`), RFC 7233 `206 Partial Content` local Avital `update.u` HTTP bypass, and safe Loopback-only (`InterfaceIndex 1`) broker redirection for hardcoded 2012 TR clients.

---

## Öne Çıkan Özellikler

- **Üç İstemci Dönemi Tek Başlatıcıda:**
  - **2016 TR Modu:** Canlı oyuncu ve aktif oda telemetrisi (`/api/durum` / `/api/canli/ozet`), NyxLauncher `fetch.dll` sunucu yama sürümü sorgulama, web kayıt portalı entegrasyonu ve `Wolfteam.bin` / `wtloader.exe` / `NyxLauncher.exe` başlatma seçenekleri.
  - **2013 TR Modu:** Uygulama içi CSRF korumalı hesap kaydı (`GET` + `POST /register`), `/healthz` ön kontrolü ve isteğe bağlı Avital `update.u` yerel HTTP bypass.
  - **Eylül 2012 TR Modu:** Fiziksel ağ kartına (Ethernet/Wi-Fi) dokunmadan yalnızca Windows Loopback arayüzü (`InterfaceIndex 1`, `-SkipAsSource $true`) üzerinde `212.68.41.11:30706` -> `<SunucuIP>:<Port>` tam çift yönlü TCP Broker yönlendirmesi ve RFC 7233 `Range` (`206 Partial Content`) destekli Avital `update.u` mini HTTP sunucusu.
- **Çoklu Sunucu Profili Yönetimi (`launcher_profiles.json`):** Birden fazla 2012, 2013 ve 2016 sunucusunu kaydedip tek tıkla geçiş yapabilme (şifreler güvenlik için diske kaydedilmez).
- **Canlı Bağlantı ve Gecikme Testi:** Oyun başlatılmadan önce Broker (`40706`), Game (`40707`) TCP erişilebilirliğini, `ms` cinsinden gecikmeyi ve HTTP yama servisini doğrular.
- **İsteğe Bağlı Yönetici Yükseltmesi (`asInvoker`):** Standart 2016/2013 kullanımlarında UAC penceresi zorlamaz; yalnızca Port 80 Avital veya 2012 Loopback yönlendirmesi gerektiğinde üst bardaki **Admin Başlat** düğmesiyle tek tıkla yönetici moduna geçer.

---

## Hızlı Derleme (IDE Gerektirmez)

Herhangi bir Windows 10 / 11 veya Windows Server makinesinde ek kurulum yapmadan doğrudan `build.bat` dosyasını çalıştırın:

```bat
build.bat
```

Derleyici, kök dizinde yaklaşık `64 KB` boyutunda bağımsız `WolfTeamUniversalLauncher.exe` dosyasını üretir. Visual Studio / MSBuild kullanmak isterseniz [`WolfTeamUniversalLauncher.csproj`](WolfTeamUniversalLauncher.csproj) proje dosyasını da açabilirsiniz.

---

## Depo Yapısı

```text
.
├── src/
│   ├── Program.cs                              # Uygulama giriş noktası ve derleme üst verileri
│   ├── Models/
│   │   └── ServerProfile.cs                    # Çoklu sunucu ve sürüm (2012/2013/2016) JSON modeli
│   ├── Services/
│   │   ├── AvitalBypassService.cs              # 127.0.0.1:80 HTTP/1.1 + 206 Partial Content sunucusu
│   │   ├── BrokerLoopbackRelayService.cs       # 2012 TR güvenli Loopback TCP broker yönlendiricisi
│   │   └── ServerProbeAndPatchService.cs       # TCP ping, /healthz, fetch.dll, telemetri ve /register istemcisi
│   └── UI/
│       ├── MainForm.cs                         # Koyu temalı ana başlatıcı arayüzü
│       └── RegisterDialog.cs                   # CSRF destekli uygulama içi kayıt penceresi
├── docs/
│   └── KULLANIM.md                             # Sürüm bazlı ayarlar ve sorun giderme rehberi
├── app.manifest                                # Win32 uygulama manifesti
├── build.bat                                   # Sıfır bağımlılıklı tek tık csc.exe derleme betiği
├── launcher_profiles.example.json              # Örnek çoklu sunucu profil şablonu
├── WolfTeamUniversalLauncher.csproj            # Visual Studio / MSBuild proje dosyası
└── LICENSE.md                                  # MIT Lisansı
```

---

## İstemci Sürümlerine Göre Kullanım Özeti

| Özellik / Ayar | Eylül 2012 TR | 2013 TR | 2016 TR |
|---|---|---|---|
| **Önerilen Başlatma** | `Wolfteam.bin` | `Wolfteam.bin` | `Wolfteam.bin` veya `wtloader.exe` |
| **Avital HTTP 206 Bypass** | **Açık** (Admin gerekir) | **Açık** / İsteğe bağlı | Kapalı |
| **2012 Loopback Relay** | **Açık** (Admin gerekir) | Kapalı | Kapalı |
| **Hesap Kaydı** | Uygulama içi (`/register`) | Uygulama içi (`/register`) | Web Portalı (`WebPortalUrl`) |
| **Canlı Oyuncu Sayacı** | Sunucu açık/kapalı + Ping | Sunucu açık/kapalı + Ping | `/api/durum` & `/api/canli/ozet` |

Ayrıntılı yapılandırma ve sorun giderme adımları için **[`docs/KULLANIM.md`](docs/KULLANIM.md)** dosyasına bakın.

---

## Uyumlu Sunucu Yığınları ve Teknik Belgeler

- **WolfTeam 2013 / Eylül 2012 TR Sunucusu:** [`pitoreesk/WolfTeam2013-Server`](https://github.com/pitoreesk/WolfTeam2013-Server)
- **WolfTeam 2016 TR Sunucusu:** [`pitoreesk/WolfTeam2016-Server`](https://github.com/pitoreesk/WolfTeam2016-Server)
- **Ağ Protokolü ve Kriptografi Belgeleri:** [`pitoreesk/WolfTeam-Protocol-Docs`](https://github.com/pitoreesk/WolfTeam-Protocol-Docs)

---

## Lisans

Bu proje **MIT Lisansı** ile lisanslanmıştır. Ayrıntılar için [`LICENSE.md`](LICENSE.md) dosyasına bakın.
