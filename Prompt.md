Buatkan sistem kontrol karakter dan UI indikator status koneksi controller di Unity Engine (C#). Untuk tahap ini, fokus hanya pada sisi Unity saja menggunakan input keyboard sementara sebagai simulasi push button (tanpa kode Arduino/Serial Port dulu).

### 1. Spesifikasi Mekanik Karakter (`PlayerHoldJump.cs`)
- **Komponen Player:** Karakter menggunakan `Rigidbody` (atau `Rigidbody2D`, buatkan versi yang rapi dengan pengecekan tanah `isGrounded` menggunakan Raycast/GroundCheck).
- **Mekanik "Hold-to-Bounce / Continuous Jump":**
  - Gunakan tombol keyboard (misal `Space` atau tombol yang bisa diatur di Inspector) sebagai simulasi push button yang sedang di-hold.
  - Selama tombol ditahan (*hold*), karakter otomatis melompat ke atas setiap kali menyentuh tanah (`isGrounded == true`), lalu turun karena gravitasi, dan langsung melompat lagi begitu mendarat.
  - Jika tombol dilepas saat karakter di udara, karakter tetap turun sampai menyentuh tanah dan berhenti melompat setelah mendarat.
  - Sertakan variabel `public float jumpForce` dan `public LayerMask groundLayer` yang dapat diatur di Inspector.
  - Buat fungsi publik `public void SetButtonHoldState(bool isHeld)` agar nanti mudah dipanggil dari skrip hardware/Serial Port tanpa mengubah logika gerakan.

### 2. Spesifikasi UI Status Koneksi (`ControllerStatusUI.cs`)
- Buat sistem UI Canvas untuk menampilkan status koneksi controller:
  - **Teks Status (`TextMeshProUGUI`):** Menampilkan `"Controller: Connected"` atau `"Controller: Disconnected"`.
  - **Indikator Visual (`Image`):** Ikon/lingkaran status yang berubah warna menjadi **Hijau** saat terhubung, dan **Merah** saat terputus.
  - **Tombol / Shortcut Simulasi Test:** Tambahkan tombol UI atau tombol keyboard (misal tombol `C` di keyboard) untuk men-toggle status *Connected* / *Disconnected* secara manual guna menguji perubahan UI dan memastikan karakter hanya bisa dikontrol saat status `isConnected == true`.

### 3. Struktur Arsitektur Kode
- Pisahkan logika input/status koneksi dengan logika pergerakan karakter agar modular dan siap diintegrasikan dengan komunikasi Serial Port di tahap berikutnya.
- Sertakan komentar kode yang jelas di bagian titik integrasi (tempat menerima sinyal `'1'` atau `'0'` dari luar).

### Output yang Diminta:
1. Kode C# lengkap untuk `ControllerStatusUI.cs` (manajemen status koneksi & simulasi input).
2. Kode C# lengkap untuk `PlayerHoldJump.cs` (mekanik lompat berulang saat tombol ditahan).
3. Panduan langkah demi langkah *setup* GameObject, Ground Check, dan elemen UI Canvas di Unity Editor.