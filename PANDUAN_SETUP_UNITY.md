# Panduan Setup Unity

Script yang dipakai:

- `Assets/Scripts/PlayerHoldJump.cs` — lompat berulang (W) + menunduk (S) lewat scale Y (crouch sementara dinonaktifkan, `enableCrouch = false`).
- `Assets/Scripts/ControllerStatusUI.cs` — status koneksi + simulasi input keyboard.
- `Assets/Scripts/ArduinoSerialController.cs` — baca serial Arduino: `POWER:50` (potensio → tinggi lompat), `JUMP:50/0` (jump), `C:1/0` (koneksi), dan kirim `'1'` ke Arduino untuk buzzer.
- `Assets/Scripts/GameManager.cs` — tabrakan obstacle → buzzer + game over, restart dengan **R**, dan UI `Power`, `Jump`, `GAME OVER`.
- `Assets/Scripts/ParallaxGround.cs` — ground bergulir (tile parallax).
- `Assets/Scripts/ObstacleSpawner.cs` — spawn acak 2 prefab obstacle dengan difficulty naik.
- `Assets/Editor/SceneSetup.cs` — setup otomatis scene (menu **Tools > Piranti > Setup Scene**).

Scene `Assets/Scenes/SampleScene.unity` sudah disetup otomatis: `PlayerHoldJump` terpasang di `Player`, `GroundCheck` dibuat di kaki, layer `Ground` ditambahkan, Canvas/UI, `ParallaxGround`, dan `ObstacleSpawner` sudah terhubung.

Projek sudah memakai **Input System (New)**, jadi script menggunakan `UnityEngine.InputSystem`, bukan `Input.GetKey` lama.

## 1. Layer Ground

1. Buka **Edit > Project Settings > Tags and Layers**.
2. Di **Layers**, tambahkan layer baru bernama `Ground` (misalnya User Layer 8).
3. Pilih objek lantai/pijakan di scene, lalu di Inspector set **Layer = Ground**.

## 2. GameObject Player

1. Buat GameObject baru bernama `Player`, lalu tambahkan komponen:
   - `Sprite Renderer` (isi sprite kotak sederhana).
   - `Rigidbody 2D`.
   - `Box Collider 2D`.
2. Pada `Rigidbody 2D`:
   - **Body Type = Dynamic**
   - **Gravity Scale = 1** (atau sesuai selera)
   - **Freeze Rotation = Z** (centang) agar karakter tidak berputar.
   - **Collision Detection = Continuous** (opsional, mencegah tembus lantai).
3. Tambahkan script `PlayerHoldJump` ke `Player`.
   - `Jump Force`: misal `8`
   - `Ground Layer`: pilih layer `Ground`
4. Buat child object pada `Player`, beri nama `GroundCheck`, dan taruh tepat di bawah kaki karakter (di luar collider sedikit).
5. Pilih `Player` lagi, lalu di Inspector `PlayerHoldJump`, masukkan `GroundCheck` ke field **Ground Check Point**.
6. ```
   Player
   ├── Sprite Renderer
   ├── Rigidbody 2D
   ├── Box Collider 2D
   ├── PlayerHoldJump
   └── GroundCheck (Transform, di telapak kaki)
   ```
7. Klik `Player` saat scene terbuka — wireframe kuning di sekitar `GroundCheck` di Scene View menunjukkan area deteksi tanah (ubah `Ground Check Radius` jika perlu).

## 3. Lantai

1. Buat GameObject `Ground` dengan `Box Collider 2D`.
2. Set **Layer = Ground**.
3. Posisikan di bawah `Player`.

## 4. UI Canvas

1. **GameObject > UI > Canvas** (akan otomatis punya `Canvas Scaler` dan `Graphic Raycaster`).
2. Di dalam Canvas, buat **UI > Text (TextMeshPro - Text (UI))**, beri nama `StatusText`.
   - Isi teks awal: `Controller: Connected`.
3. Di dalam Canvas, buat **UI > Image**, beri nama `StatusIndicator`.
   - Set **Source Image** ke sprite lingkaran (bisa pakai sprite UI bawaan atau buat lingkaran sederhana).
   - Ubah warna sesuai status (script yang akan menggantinya).
4. Di dalam Canvas, buat **UI > Button**, beri nama `ToggleConnectionButton`.
   - Teks tombol: `Toggle Connection`.
5. Buat GameObject `ControllerManager`, lalu tambahkan `ControllerStatusUI`.
6. Di Inspector `ControllerStatusUI`, isi:
   - **Player**: objek `Player`
   - **Status Text**: `StatusText`
   - **Status Indicator**: `StatusIndicator`
   - **Toggle Connection Button**: `ToggleConnectionButton`
    - **Jump Button Key**: `W`
    - **Crouch Button Key**: `S`
    - **Connection Toggle Key**: `C`

   - **Start Connected**: centang (true)
   - Warna hijau/merah bisa disesuaikan.

## 5. Cara Test

1. Tekan **Play**.
2. Tahan **W** → karakter lompat terus setiap kali mendarat.
3. **S** sementara tidak berfungsi (crouch dinonaktifkan lewat `enableCrouch = false`).
4. Lepas **W** saat di udara → karakter tetap jatuh dan berhenti lompat setelah menyentuh lantai.
5. Tekan **C** atau klik tombol UI → status berubah:
   - `Controller: Connected` + indikator hijau → karakter bisa dikontrol.
   - `Controller: Disconnected` + indikator merah → karakter tidak bisa dikontrol (langsung berhenti melompat dan berdiri).
6. Obstacle sementara hanya `Obstacle 2` (`Obstacle 1` tidak dipakai).
7. Makin lama interval spawn makin pendek dan kecepatan obstacle/parallax makin tinggi (`level = elapsed / 12 detik`).
8. Nilai potensio Arduino (`POWER:1`–`POWER:100`) dipetakan ke `jumpForce` 5–14; makin besar nilai, makin tinggi lompatan. UI menampilkan `Power: xx` dan `Jump: TRUE/FALSE`.
9. Menabrak obstacle → buzzer Arduino berbunyi, spawn/parallax/kontrol berhenti, muncul `GAME OVER`. Tekan **R** untuk restart.
10. Sensor ultrasonik: jarak < 20 cm → karakter jongkok (`CROUCH:1`), ≥ 25 cm → normal (`CROUCH:0`). UI menampilkan `Crouch: TRUE/FALSE`. Mekanik crouch bisa dimatikan lewat `enableCrouch = false`.

## 6. Integrasi Serial Port

- `ArduinoSerialController` (GameObject `ArduinoSerialController`) membaca baris dari Arduino dengan format:
  - `POWER:50` (atau `P:50`) → tinggi lompat, nilai 1–100 dipetakan ke `jumpForce` 5–14.
  - `JUMP:50` → tombol ditekan (nilai = daya lompat); `JUMP:0` → tombol dilepas.
   - `J:1` / `J:0` → alternatif status tombol ditekan / dilepas.
   - `CROUCH:1` / `CROUCH:0` → jongkok / normal (dari sensor ultrasonik).
  - `C:1` / `C:0` → controller connected / disconnected (boleh diabaikan kalau tidak ada switch).
  - Beberapa token dalam satu baris juga didukung, misal `POWER:50,JUMP:1,C:1`.
- Setelah baris serial pertama diterima, simulasi keyboard otomatis dimatikan agar tidak menimpa status dari Arduino.
- Setel `Port Name` (mis. `COM3`) dan `Baud Rate` (mis. `9600`) di Inspector `ArduinoSerialController`.
- Saat game over, Unity mengirim karakter `'1'` lewat port yang sama; Arduino menjalankan `tone(pinBuzzer, 400, 300)`.
- Project memakai **Api Compatibility Level = .NET Framework** agar `System.IO.Ports.SerialPort` tersedia. Restart Unity sekali setelah mengubah setelan ini.
- `ControllerStatusUI` meneruskan semua sinyal ke `PlayerHoldJump` lewat `SetJumpHeightFromAnalog()`, `SetButtonHoldState()`, `SetCrouchState()`, dan `SetConnectionState()`.
- Event `ConnectionChanged`, `ButtonHoldStateChanged`, `CrouchStateChanged`, `JumpHeightChanged` bisa dipakai komponen lain tanpa mengubah logika karakter.
- `ObstacleSpawner.SetRunning(bool)` bisa dipanggil untuk menghentikan/memulai spawn saat koneksi berubah.
