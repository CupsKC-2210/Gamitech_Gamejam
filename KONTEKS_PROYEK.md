# Konteks proyek Gamitech_Gamejam

Gamitech_Gamejam adalah game platformer 2D yang dibangun dengan Unity dan C#. Mekanik utamanya adalah bobot armor. Pemain mulai dengan empat lapis armor yang melindunginya dari benturan, tetapi membuat gerakannya lambat dan lompatannya rendah. Pemain bisa sengaja terkena jebakan atau musuh untuk melepaskan armor agar lebih mudah menjangkau platform tinggi. Setiap lapisan yang dilepas juga mengurangi jumlah benturan yang masih bisa ditahan.

## Alur permainan

1. Pemain memulai dari `MainMenuScene`. Tombol **Play** membuka `InGameScene`, sedangkan **Settings** menyediakan pengaturan volume musik dan efek suara.
2. Di level, pemain bergerak ke kiri dan kanan serta melompati rintangan. Ketika armor berkurang, karakter bergerak lebih cepat dan melompat lebih tinggi. HUD menampilkan sisa armor.
3. Saat lapisan terakhir hilang, pemain masih bisa bergerak dengan profil paling ringan. Benturan berikutnya yang memberikan damage memicu **Game Over**. Jatuh ke area `KillZone` langsung mematikan pemain, berapa pun sisa armornya.
4. Dari layar **Game Over**, pemain dapat mengulang scene yang sedang dimainkan atau kembali ke menu utama.

## Letak implementasi

| Bagian | Lokasi | Peran |
| --- | --- | --- |
| Armor dan kematian | [PlayerArmor.cs](Assets/Script/Player/PlayerArmor.cs) | Menyimpan jumlah armor, menerima damage, memperbarui visual, dan memicu kematian. |
| Gerak dan lompatan | [PlayerMovement.cs](Assets/Script/Player/PlayerMovement.cs) | Menentukan kecepatan, akselerasi, kekuatan lompatan, dan gravitasi untuk setiap jumlah armor. |
| Ancaman | [PatrolEnemy.cs](Assets/Script/Enemy/PatrolEnemy.cs), [HazardObstacle.cs](Assets/Script/Obstacle/HazardObstacle.cs), [KillZone.cs](Assets/Script/World/KillZone.cs) | Mengatur musuh patroli, rintangan berbahaya, dan area jatuh. |
| Antarmuka | [Assets/Script/UI](Assets/Script/UI) | Berisi menu utama, tutorial, indikator armor, pengaturan audio, dan layar Game Over. |
| Kamera | [BoundedCameraFollow2D.cs](Assets/Script/Camera/BoundedCameraFollow2D.cs) | Mengikuti pemain dalam batas area permainan. |

## Menjalankan proyek

Buka folder proyek melalui Unity Hub dengan Unity Editor **6000.3.12f1**. Di jendela Project, buka [MainMenuScene.unity](Assets/Scenes/MainMenuScene.unity), jalankan Play Mode, lalu pilih **Play** di menu game. Untuk langsung memeriksa level yang dituju tombol tersebut, buka [InGameScene.unity](Assets/Scenes/InGameScene.unity).

Daftar scene build juga mengaktifkan `YusufScene`. `AbiScene` tercantum dalam keadaan nonaktif. Urutan dan status scene dapat diperiksa di [EditorBuildSettings.asset](ProjectSettings/EditorBuildSettings.asset).
