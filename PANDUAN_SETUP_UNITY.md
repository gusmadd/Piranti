# Panduan Setup Unity

Script yang dipakai:

- `Assets/Scripts/PlayerHoldJump.cs` — lompat berulang (W) + menunduk (S) lewat scale Y.
- `Assets/Scripts/ControllerStatusUI.cs` — status koneksi + simulasi input keyboard.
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
3. Tahan **S** → karakter menunduk (scale Y mengecil); lepas untuk berdiri.
4. Lepas **W** saat di udara → karakter tetap jatuh dan berhenti lompat setelah menyentuh lantai.
5. Tekan **C** atau klik tombol UI → status berubah:
   - `Controller: Connected` + indikator hijau → karakter bisa dikontrol.
   - `Controller: Disconnected` + indikator merah → karakter tidak bisa dikontrol (langsung berhenti melompat dan berdiri).
6. Obstacle muncul acak dari `Obstacle 1` / `Obstacle 2`, tepat di atas permukaan ground, bergerak ke kiri.
7. Makin lama interval spawn makin pendek dan kecepatan obstacle/parallax makin tinggi (`level = elapsed / 12 detik`).

## 6. Integrasi Serial Port (tahap berikutnya)

- Di `ControllerStatusUI.cs`, bagian **TITIK INTEGRASI SERIAL PORT**:
  - Parsing byte/string dari Arduino: `'1'` → `SetConnectionState(true)`, `'0'` → `SetConnectionState(false)`.
  - Push button jump: `'1'` → `SetButtonHoldState(true)`, `'0'` → `SetButtonHoldState(false)`.
  - Push button crouch: `'1'` → `SetCrouchState(true)`, `'0'` → `SetCrouchState(false)`.
- Tidak perlu mengubah `PlayerHoldJump.cs`: ia hanya menerima status lewat `SetConnectionState()`, `SetButtonHoldState()`, dan `SetCrouchState()`.
- Event `ConnectionChanged`, `ButtonHoldStateChanged`, dan `CrouchStateChanged` bisa dipakai komponen lain tanpa mengubah logika karakter.
- `ObstacleSpawner.SetRunning(bool)` bisa dipanggil untuk menghentikan/memulai spawn saat koneksi berubah.
