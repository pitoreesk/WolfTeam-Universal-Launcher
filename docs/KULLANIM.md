# WolfTeam Universal Launcher — Kullanım ve Sorun Giderme Rehberi

Bu rehber, başlatıcıyı **2016 TR**, **2013 TR** ve **Eylül 2012 TR** oyun istemcileriyle birlikte doğru şekilde yapılandırmanız için hazırlanmıştır.

---

## 1. Derleme ve İlk Çalıştırma

1. Kök dizindeki `build.bat` dosyasına çift tıklayın veya komut satırından çalıştırın:
   ```bat
   build.bat
   ```
2. Üretilen `WolfTeamUniversalLauncher.exe` dosyasını oyun klasörünüzün içine veya istediğiniz ayrı bir klasöre koyup çalıştırın.
3. İlk açılışta başlatıcı yanında otomatik olarak `launcher_profiles.json` dosyası oluşturulur ve üç hazır profil şablonu (2016 TR, 2013 TR, Eylül 2012 TR) yüklenir.

---

## 2. Sürümlere Göre Yapılandırma

### A) WolfTeam 2016 TR Sunucuları (`pitoreesk/WolfTeam2016-Server`)
1. **İstemci Sürümü:** `2016 TR (Nyx fetch.dll + Telemetri)` seçin.
2. **Oyun Klasörü:** 2016 TR istemcisinin kurulu olduğu klasörü (`Wolfteam.bin` bulunan dizin) seçin.
   - Ayrıca oyun klasörü içindeki `Img\wt_interface\attributes\server\server.txt` (veya istemci sunucu yapılandırması) hedef sunucu IP adresini göstermelidir.
3. **Sunucu IP / Portlar:**
   - `Broker`: `40706`
   - `HTTP Patch`: `8080` (IIS Reverse Proxy arkasındaysa `80`)
   - `Web Portal URL`: Sunucunun web kayıt sitesi (ör. `https://wolfteam.example.com` veya yerel `http://127.0.0.1:8095`).
4. **Kayıt Ol:** **KAYIT OL** düğmesine tıkladığınızda doğrudan sunucunun `wtsite` kayıt sayfası tarayıcıda açılır.

### B) WolfTeam 2013 TR Sunucuları (`pitoreesk/WolfTeam2013-Server`)
1. **İstemci Sürümü:** `2013 TR (Patcher /register + Bin)` seçin.
2. Oyun klasöründeki `Img\wt_interface\attributes\server\server.txt` dosyasına sunucu IP ve Broker portunu (`40706`) yazın.
3. İstemciniz başlangıçta Avital `update.u` kontrolüne takılıyorsa üst sağdaki **Admin Başlat** düğmesiyle başlatıcıyı yönetici moduna alıp **Avital / update.u Yerel HTTP 206 Bypass** kutusunu işaretli bırakın.
4. **Kayıt Ol:** **KAYIT OL** düğmesi uygulama içi kayıt penceresini açar ve sunucunun `http://<IP>:8080/register` uç noktası üzerinden hesabınızı anında oluşturur.

### C) WolfTeam Eylül 2012 TR Sunucuları (`WT_CLIENT_2012=true`)
Eylül 2012 TR istemcisinde Broker adresi `CShell.dll` içinde sabit (`212.68.41.11:30706`) kodlanmıştır:
1. Başlatıcıyı sağ üstteki **Admin Başlat** düğmesiyle Yönetici olarak çalıştırın.
2. **İstemci Sürümü:** `Eylül 2012 TR (Loopback + Avital)` seçin (hem **Avital HTTP 206 Bypass** hem de **2012 Broker Loopback Relay** otomatik işaretlenir).
3. **Sunucu IP / Broker:** Özel sunucunuzun gerçek IP adresini ve portunu (`40706`) girin.
4. Başlatıcı, fiziksel internet adaptörünüze dokunmadan yalnızca Windows Loopback arayüzüne geçici `/32` yönlendirmesi ekler ve başlatıcı kapatıldığında bu adresi otomatik temizler.

---

## 3. Başlatma Yöntemleri

- **`Wolfteam.bin (Doğrudan)`:** Varsayılan ve en kararlı yöntemdir. Şifrenizi UTF-8 onaltılık (`hex`) formata dönüştürerek `Wolfteam.bin <kullanici> <hex_sifre>` argümanlarıyla doğrudan oyun motorunu başlatır.
- **`NyxLauncher (_!!DEBUG!!_)`:** `NyxLauncher.exe _!!DEBUG!!_ <ip> <port> <kullanici> <sifre>` hata ayıklama protokolüyle başlatır.
- **`wtloader.exe (2016 Yükleyici)`:** Oyun klasöründe `wtloader.exe` mevcutsa 2016 özel yükleyicisini tetikler.

---

## 4. Sık Karşılaşılan Sorunlar

- **`Avital Port 80 dinlenemedi` uyarısı:**
  - Bilgisayarınızda IIS, Apache, Nginx veya `World Wide Web Publishing Service (W3SVC)` 80 portunu kullanıyor olabilir. 2016 TR istemcisinde bu özelliğe gerek yoktur (kutuyu kapatabilirsiniz). 2012/2013 TR istemcisinde ise yerel 80 portunu kullanan servisi durdurup başlatıcıyı Yönetici olarak çalıştırın.
- **`2012 Broker Relay: Loopback IP eklenemedi` uyarısı:**
  - Sağ üstteki **Admin Başlat** düğmesine tıklayarak başlatıcıyı Yönetici yetkisiyle yeniden başlatın.
- **`Sunucuya ulaşılamadı` uyarısı:**
  - Sunucuda `wtserver` sürecinin çalıştığından ve TCP `40706` / `40707` portlarının güvenlik duvarında açık olduğundan emin olun.
