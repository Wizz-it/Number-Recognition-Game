# Match Number Game Redesign Guide

Tema visual yang dipakai: `Candy Garden / Sweet Land`.

## Hierarchy Scene

Gunakan hierarchy ini agar modular dan rapi:

```text
Canvas
|- Background
|  |- Sky
|  |- Cloud_01
|  |- Cloud_02
|  |- Hill_Back
|  |- Hill_Front
|  |- CandyTree_Left
|  |- CandyTree_Right
|  |- Grass
|  |- Flower_01
|  |- Flower_02
|  |- Fruit_01
|  |- Fruit_02
|  |- Candy_Deco_01
|  |- Star_01
|  \- Star_02
|- Header
|  |- Title
|  \- BackButton
|- GameArea
|  |- LeftPanel
|  |- ConnectionZone
|  \- RightPanel
|- LinesContainer
|- ActiveDragLine
|- FeedbackUI
|  |- FeedbackPopup
|  \- CorrectConfetti
|- ProgressUI
|- FX
|  \- SoftSparkles
\- MatchGameManager
```

## Animator Sederhana

Animator ringan yang dianjurkan:

1. `CloudFloat`
Posisi X bergerak lambat looping. Jika memakai script `CandyGardenBackground`, animator ini opsional.

2. `FlowerSway`
Rotasi Z kecil kiri-kanan, loop lembut.

3. `PopupFeedback`
Scale `0.8 -> 1.05 -> 1.0` dan alpha fade.

4. `CandyBounce`
Posisi Y naik turun kecil untuk buah/permen dekoratif.

5. `ButtonPress`
Scale turun sedikit saat ditekan agar terasa tactile untuk anak.

## Asset Yang Perlu Dibuat / Dicari

Prioritas asset:

1. Background pastel sky, hill, grass layer.
2. 2-3 awan lucu.
3. 2 pohon permen.
4. 4-6 bunga kecil.
5. 4-6 dekorasi candy kecil.
6. Kartu angka rounded colorful.
7. Kartu jumlah buah dengan frame soft cream.
8. Sprite glow bulat kecil untuk titik koneksi.
9. Confetti particle sprite kecil.
10. Font playful yang tetap mudah dibaca, misalnya gaya rounded children font.

## Urutan Implementasi Visual

Supaya tidak overkill, kerjakan berlapis:

1. Rapikan layout scene dan panel kiri-tengah-kanan dulu.
2. Pasang background statis: sky, hills, grass, candy tree.
3. Pasang prefab node angka dan node buah dengan warna pastel konsisten.
4. Aktifkan animasi ambient ringan: cloud, flower, fruit bounce.
5. Tambahkan polish gameplay: line color, wrong line flash, connection glow.
6. Tambahkan feedback: popup benar/salah, confetti, pop effect.
7. Baru terakhir polish audio, font, dan partikel kecil.

## Catatan Implementasi Saat Ini

Script yang sudah mendukung redesign ini:

1. `CandyGardenBackground.cs`
Animasi cloud, flower, candy, fruit, dan sparkle.

2. `MatchPanelRandomizer.cs`
Offset posisi node kecil agar panel tidak terasa kaku.

3. `ConnectionLine.cs`
Mendukung garis benar permanen dan garis salah sementara.

4. `MatchNode.cs`
Sudah punya idle bounce, wrong shake, pop benar, dan glow titik koneksi opsional.

5. `MatchFeedbackUI.cs`
Sudah mendukung popup feedback dan confetti opsional.

## Setup Inspector Singkat

1. Pasang `CandyGardenBackground` pada object `Background`.
2. Pasang `MatchPanelRandomizer` pada `LeftPanel` dan `RightPanel`, lalu referensikan ke `MatchGameManager`.
3. Tambahkan `CanvasGroup` + image glow kecil pada tiap node lalu hubungkan ke field `connectionGlowGroup`.
4. Tambahkan `ParticleSystem` confetti kecil ke `MatchFeedbackUI`.
5. Atur warna garis di `MatchGameConfig`.
