# Manual Pengaturan dan Pemainan

Panduan ini menjelaskan cara membuka, memeriksa, mengatur, dan memainkan build endless-round pada project Unity ini.

## 1. Persiapan project

1. Buka folder project `CapstoneProjectMBC` dengan Unity `6000.6.11f1`.
2. Tunggu proses import package selesai. Package AI Navigation sudah tercantum di `Packages/manifest.json`.
3. Buka `File > Build Profiles` (atau `File > Build Settings`, tergantung layout Unity).
4. Pastikan kedua scene berikut aktif:
   - `Assets/Scenes/SampleScene.unity` sebagai scene gameplay.
   - `Assets/GameMap.unity` agar dapat dimuat secara additive oleh game.
5. Untuk mengetes, buka `SampleScene` lalu tekan tombol **Play**. Jangan menjalankan `GameMap` saja.

`GameMapSceneLoader` pada `SampleScene` memuat `GameMap` secara additive. `TilemapNavMeshBuilder2D` membangun NavMesh runtime dari Tilemap, jadi tidak perlu menekan tombol Bake secara manual. Jika builder hilang tetapi Grid, Floor, dan Wall ditemukan, loader mencoba menambahkannya saat runtime; tetap simpan builder pada scene agar tidak bergantung pada perbaikan otomatis ini.

## 2. Periksa Player dan kontrol

Pilih GameObject **Player** di `SampleScene` dan pastikan konfigurasi berikut tersedia:

- Tag: `Player`.
- Komponen: `Rigidbody2D`, `BoxCollider2D`, `PlayerHealth`, `PlayerMovement`, `PlayerAttack`, `PowerUpManager`, dan `EndlessRoundManager`.
- `Rigidbody2D` sebaiknya tetap Dynamic, `Gravity Scale = 0`, dan rotasi Z dibekukan.
- Pastikan ada kamera aktif dengan Tag `MainCamera`. `PlayerAttack` menggunakannya untuk menentukan arah serangan berdasarkan posisi mouse.
- Di `Project Settings > Player > Active Input Handling`, gunakan `Both` atau `Input Manager (Old)`. Project ini memakai input sumbu lama.

Kontrol saat bermain:

| Input | Aksi |
|---|---|
| WASD atau tombol panah | Bergerak |
| Shift kiri/kanan | Berlari |
| Klik kiri | Serangan melee sekaligus membuka jendela parry |
| Arah mouse | Arah serangan dan parry |

Nilai melee awal pada `PlayerAttack` adalah interval `0.5` detik, jangkauan `1.5`, sudut `100` derajat, damage `1`, dan jendela parry `0.2` detik. Nilai ini dapat disesuaikan di Inspector. Jika menambahkan Animator ke Player, buat parameter float bernama `Speed`; Animator tidak wajib untuk gerakan.

## 3. Periksa map dan NavMesh

Buka `Assets/GameMap.unity`:

1. Pada Grid, pastikan terdapat Tilemap bernama `Floor` dan `Wall`.
2. Pada komponen `TilemapNavMeshBuilder2D`, pastikan `Floor Tilemap` dan `Wall Tilemap` terisi. Jika kosong, drag masing-masing Tilemap ke field yang sesuai.
3. Pastikan area NavMesh bernama persis `Walkable` dan `Not Walkable` ada di pengaturan Navigation. Floor dipakai sebagai area jalan; Wall menjadi penghalang.
4. Nilai awal builder adalah Agent Type ID `0`, radius `0.3`, minimum region `0.5`, ketebalan floor `0.05`, dan kedalaman wall modifier `2`.
5. Pastikan floor memiliki tile dan wall ditempatkan pada Tilemap yang benar. Perubahan besar pada struktur map dapat memerlukan penyesuaian spawn point.

Pada `SampleScene`, pastikan GameObject `GameMapLoader` aktif dan nama scene-nya `GameMap`. Saat runtime, builder membuat NavMesh sebelum musuh mulai mengejar Player.

Musuh di prefab menggunakan `EnemyMovement`, `EnemyHealth`, collider, dan `Rigidbody2D`. `EnemyMovement` mewajibkan `NavMeshAgent` dan menambahkan Agent jika belum ada; Agent dikonfigurasi untuk navigasi 2D secara otomatis. Jangan menghapus komponen movement, Agent, atau `Rigidbody2D` dari prefab musuh. Target ditemukan melalui Tag `Player`. Sistem ini menggunakan `TilemapNavMeshBuilder2D`, bukan `NavMeshSurface`; jangan menggandakan atau menambahkan `NavMeshSurface` ke Grid.

## 4. Atur endless round

Pilih Player lalu buka komponen `EndlessRoundManager`. Scene sudah mempunyai nilai awal berikut; sesuaikan jika posisi tilemap atau prefab berubah:

| Field | Nilai awal |
|---|---|
| Map Scene Name | `GameMap` |
| Regular Rounds Per Cycle | `3` |
| Regular Enemy Prefabs | `enemyMelee`, `enemyRanged` |
| Regular Spawn Points | `(-10, 0.5, 0)`, `(-5, 0.5, 0)`, `(0, 0.5, 0)`, `(5, 0.5, 0)`, `(10, 0.5, 0)` |
| Left Player Position | `(0.5, 0.5, 0)` |
| Boss Prefabs | `enemyBoss`, `enemyBoss 1`, `enemyBoss 2`, `enemyBoss 3` |
| Boss Spawn Points | `(34, 0.5, 0)` |
| Boss Player Position | `(30.5, 0.5, 0)` |
| Health Increase Per Cycle | `1` |
| Damage Increase Per Cycle | `1` |
| Move Speed Increase Per Cycle | `0.25` |

Setiap entry pada `Regular Spawn Points` menghasilkan satu musuh per ronde. Semua posisi adalah koordinat world XY dengan Z `0`; pastikan titik spawn dan posisi Player berada di atas area NavMesh. Manager mencari posisi jalan terdekat dalam jarak `1.5`. Jika tidak ditemukan, periksa pesan error di Console dan pindahkan titik ke atas tile Floor.

Atur `Health Increase Per Cycle`, `Damage Increase Per Cycle`, dan `Move Speed Increase Per Cycle` untuk mengubah kenaikan kesulitan setelah boss dikalahkan. Nilai tersebut berlaku pada musuh biasa maupun boss di siklus selanjutnya.

## 5. Atur power-up

Pada komponen `PowerUpManager` di Player:

- `Allow Enemy Reward Drops` harus mati untuk endless mode. Reward diberikan setelah satu ronde selesai, bukan dari setiap musuh.
- `Move Speed Increase`: tambahan kecepatan gerak.
- `Attack Speed Increase`: tambahan bonus kecepatan melee.
- `Melee Damage Increase`: tambahan damage serangan melee.
- `Health Increase Amount`: tambahan Max HP dan HP saat diperoleh.

Setelah semua musuh biasa dalam ronde dikalahkan, game menampilkan tiga pilihan power-up. Pilih satu, gunakan tombol `LEWATI`, atau buka `BUANG MILIK` untuk membuang satu stack yang sudah dimiliki. Power-up yang tidak dibuang tetap terbawa ke siklus berikutnya.

## 6. Alur bermain

1. Game memulai ronde biasa pertama di map kiri.
2. Kalahkan semua musuh yang muncul di titik spawn.
3. Pilih power-up atau lewati reward. Lakukan hal yang sama setelah ronde kedua dan ketiga.
4. Setelah reward ronde ketiga selesai, Player dipindahkan ke arena kanan dan satu boss dipilih secara acak.
5. Setelah boss kalah, kesulitan meningkat dan siklus baru dimulai di map kiri. Power-up Player tetap tersimpan.
6. Jika HP Player habis, kontrol Player berhenti dan game dihentikan.

## 7. Troubleshooting

- **Game tidak memulai ronde:** pastikan `SampleScene` sedang dijalankan, `GameMap` aktif di Build Settings, dan GameObject `GameMapLoader` aktif. Pada Grid di `GameMap`, pastikan `TilemapNavMeshBuilder2D` terpasang dan field Floor/Wall terisi. Jika Console menampilkan peringatan tentang `NavMeshSurface` yang diduplikasi, hapus komponen Surface duplikat; project ini membangun NavMesh dari Tilemap.
- **Musuh tidak mengejar:** pastikan Player bertag `Player`, musuh memiliki `EnemyMovement`, serta Tilemap Floor berisi tile. Jika ada pesan bahwa musuh tidak menemukan NavMesh, periksa Tilemap references dan posisi spawn.
- **Musuh gagal muncul:** pastikan array prefab tidak kosong, tiap prefab memiliki `EnemyHealth`, dan semua titik spawn berada dekat area walkable.
- **Klik kiri tidak menyerang:** pastikan ada kamera aktif bertag `MainCamera`, musuh punya `Collider2D` dan `EnemyHealth`, serta Player tidak sedang mati atau game sedang dijeda.
- **Reward tidak muncul:** semua musuh biasa di ronde itu harus dikalahkan. Pastikan `PowerUpManager` ada pada Player dan `Allow Enemy Reward Drops` mati.
- **Player tidak bergerak:** periksa `Rigidbody2D`, `PlayerMovement`, dan Active Input Handling. Jika Animator dipakai, parameter `Speed` harus bertipe float.

## Catatan UI

`SampleScene` saat ini tidak memasang `UIManager` atau panel HUD. Tanpa `UIManager`, ronde dimulai otomatis dan pilihan power-up tetap ditampilkan oleh UI runtime. Nomor ronde tidak ditampilkan pada HUD. Saat Player mati, game dihentikan tanpa panel Game Over. Jika memasang `UIManager` sendiri, isi referensi UI-nya dan jangan aktifkan `advanceRoundOnBossDefeated`; perpindahan ronde sudah ditangani `EndlessRoundManager`.

## 8. Membuat build Windows

1. Buka `File > Build Profiles` dan pilih platform Windows.
2. Pada Scene List, pastikan `SampleScene` dan `GameMap` sama-sama aktif. `SampleScene` harus menjadi scene pertama.
3. Pilih folder output di luar folder `Assets`, lalu tekan **Build**.
4. Jalankan file executable hasil build. Untuk memeriksa log saat pengujian, aktifkan **Development Build** sebelum membangun.

## 9. Berbagi project agar konfigurasi sama

Untuk menyamakan hierarchy GameObject, Inspector, tampilan game, dan Build Settings, bagikan versi project yang sama lewat Git:

1. Hentikan Play Mode. Simpan `SampleScene`, `GameMap`, prefab, dan asset yang memang ingin dibagikan.
2. Pastikan pengaturan Version Control menggunakan `Visible Meta Files` dan Asset Serialization menggunakan `Force Text`. Project ini sudah memakai keduanya.
3. Commit dan push seluruh perubahan project yang diperlukan:
   - Folder `Assets/`, termasuk semua file `.meta`.
   - `Packages/manifest.json` dan `Packages/packages-lock.json`.
   - Folder `ProjectSettings/`.
   - File `.gitignore` dan `.gitattributes`.
4. Periksa `git status` sebelum commit. Jangan hilangkan file `.meta`; Unity memakainya untuk menjaga referensi prefab, scene, dan asset tetap tersambung. Jangan commit file konfigurasi pribadi seperti `.vscode/settings.json` kecuali memang ingin dibagikan.
5. Repo memakai Git LFS untuk beberapa tipe file gambar, audio, model, dan file besar. Setiap anggota perlu memasang Git LFS, lalu menarik file LFS setelah clone.

Langkah untuk anggota lain:

1. Pasang Git LFS, lalu clone repository dan tarik file LFS:

   ```text
   git lfs install
   git clone <URL-repository>
   cd CapstoneProjectMBC
   git lfs pull
   git switch <branch-yang-dipakai>
   ```

   Jika ingin sama persis, gunakan commit hash yang sama, bukan branch yang mungkin sudah berubah.
2. Jangan membuat project Unity baru lalu hanya menyalin folder `Assets`. Buka folder root hasil clone yang berisi `Assets`, `Packages`, dan `ProjectSettings` melalui Unity Hub.
3. Pilih Unity `6000.6.11f1`, tunggu proses package restore dan import selesai, lalu buka `Assets/Scenes/SampleScene.unity`.
4. Jangan membuka `GameMap` sebagai scene awal untuk bermain; loader akan memuatnya secara additive.
5. Pastikan tidak ada perubahan lokal yang belum disimpan sebelum mengambil perubahan terbaru dari anggota lain. Hindari mengedit scene atau prefab yang sama secara bersamaan.

File scene dan prefab menyimpan hierarchy serta nilai Inspector; `ProjectSettings/` menyimpan konfigurasi project dan scene build. Folder `Library`, `Temp`, `Obj`, `Logs`, `Build`, dan `UserSettings` tidak perlu dibagikan karena dibuat lokal oleh Unity dan sudah diabaikan Git.

Catatan: susunan panel Editor Unity (misalnya posisi tab Hierarchy, Inspector, dan Game) adalah layout lokal pengguna, bukan hierarchy GameObject. Layout panel tidak dijamin sama lewat Git; jika perlu, anggota dapat menyimpan atau mengimpor layout Editor secara terpisah.
