# ──────────────────────────────────────────────────────────────────────────
# Generator jalur tracing per angka (angka_1..9).
# Membangun prefab dari template angka_0 dengan:
#   - sprite gambarAngka di-swap ke angka N
#   - pathCollider (PolygonCollider2D) = "pita" mengikuti stroke tulisan
#   - 4 checkpoint terurut di sepanjang stroke
# Logic tracing TIDAK diubah; hanya DATA prefab. Re-run aman (idempotent).
#
# Koordinat stroke = fraksi kotak ANGKA (gambarAngka 502x640), origin kiri-bawah,
# y ke ATAS. (0,0)=kiri-bawah, (1,1)=kanan-atas. Edit STROKES utk menyetel.
# ──────────────────────────────────────────────────────────────────────────
$ErrorActionPreference = 'Stop'
$inv = [Globalization.CultureInfo]::InvariantCulture
$root = 'D:\Learning Numbers'
$tpl  = Get-Content "$root\Assets\Prefabs\angka_0.prefab" -Raw

# Ukuran kotak (dari prefab): gambarAngka (art) & root rect.
$Wa = 502.1116; $Ha = 640.3322   # art  (utk koordinat path)
$Wr = 581.8129; $Hr = 705.54     # root (utk anchor checkpoint)
$hw = 46.0                        # setengah-lebar pita path (unit lokal)

function Fmt($v) { [string]::Format($inv, '{0:0.######}', $v) }

# Sprite tiap angka: [internalID, guid]
$SPRITE = @{
  '1' = @('-855298285791758126','06a0f57c538b32f478c0c10b0f743c55')
  '2' = @('6937817954938267909','aca49ef3ba519bc4cb5a09e7d4069c8f')
  '3' = @('-6470460504253458178','e1df403d0b33f264abec78de923eb665')
  '4' = @('-4178046375966092550','64d7f79c34ab8fd4399777e2eadb987b')
  '5' = @('4130640169021434097','1b480883e85bc0248975aede71f15178')
  '6' = @('3465286685962602723','881b0877f403f694faa04136f1f538dc')
  '7' = @('7028616704906629411','f3c6e260054f50448877da674103ba30')
  '8' = @('8288426215254106694','e71636f1882c9e549ad5ca781a1bce12')
  '9' = @('4113829005332862926','7398df5819930134d82fa800485fb3aa')
}

# Stroke (pola tulisan) tiap angka — polyline (ax,ay) fraksi, y ke atas.
$STROKES = @{
  '1' = @('0.40,0.74','0.54,0.90','0.54,0.10')
  '2' = @('0.30,0.72','0.50,0.90','0.70,0.74','0.40,0.30','0.30,0.14','0.72,0.14')
  '3' = @('0.30,0.82','0.60,0.86','0.64,0.64','0.46,0.52','0.66,0.36','0.58,0.16','0.30,0.18')
  '4' = @('0.64,0.90','0.22,0.40','0.80,0.40','0.64,0.56','0.64,0.10')
  '5' = @('0.70,0.88','0.34,0.88','0.32,0.56','0.58,0.56','0.70,0.38','0.58,0.18','0.32,0.18')
  '6' = @('0.68,0.84','0.40,0.54','0.32,0.30','0.50,0.14','0.68,0.30','0.54,0.48','0.34,0.40')
  '7' = @('0.26,0.86','0.76,0.86','0.44,0.12')
  '8' = @('0.50,0.88','0.34,0.76','0.48,0.54','0.66,0.34','0.50,0.12','0.34,0.34','0.52,0.54','0.66,0.76','0.50,0.88')
  '9' = @('0.66,0.56','0.50,0.70','0.34,0.56','0.50,0.42','0.66,0.56','0.64,0.22','0.50,0.10')
}

# CATATAN: angka 3,4,5,6,9 di-edit MANUAL di Unity → SENGAJA dikeluarkan dari
# generator supaya tidak ketimpa. Kalau mau generate ulang angka itu, tambahkan
# kembali ke daftar di bawah (mis. '...','3',...).
foreach ($d in '1','2','7','8') {
  # Polyline → koordinat lokal (centered di tengah root, y ke atas).
  $L = @($STROKES[$d] | ForEach-Object {
    $p = $_.Split(','); [pscustomobject]@{ x = ([double]$p[0]-0.5)*$Wa; y = ([double]$p[1]-0.5)*$Ha }
  })
  $n = $L.Count

  # Normal tiap segmen.
  $segN = @()
  for ($i=0; $i -lt $n-1; $i++) {
    $dx=$L[$i+1].x-$L[$i].x; $dy=$L[$i+1].y-$L[$i].y
    $len=[math]::Sqrt($dx*$dx+$dy*$dy); if ($len -lt 1e-6) { $len=1e-6 }
    $segN += [pscustomobject]@{ x=-$dy/$len; y=$dx/$len }
  }
  # Normal tiap vertex (rata-rata segmen tetangga).
  $vN=@()
  for ($i=0; $i -lt $n; $i++) {
    if ($i -eq 0) { $nx=$segN[0].x; $ny=$segN[0].y }
    elseif ($i -eq $n-1) { $nx=$segN[$n-2].x; $ny=$segN[$n-2].y }
    else {
      $nx=$segN[$i-1].x+$segN[$i].x; $ny=$segN[$i-1].y+$segN[$i].y
      $mag=[math]::Sqrt($nx*$nx+$ny*$ny); if ($mag -lt 1e-6) { $mag=1e-6 }
      $nx/=$mag; $ny/=$mag
    }
    $vN += [pscustomobject]@{ x=$nx; y=$ny }
  }
  # Pita: sisi kiri maju, sisi kanan mundur → 1 polygon tertutup.
  $poly=@()
  for ($i=0; $i -lt $n; $i++) { $poly += [pscustomobject]@{ x=$L[$i].x+$vN[$i].x*$hw; y=$L[$i].y+$vN[$i].y*$hw } }
  for ($i=$n-1; $i -ge 0; $i--) { $poly += [pscustomobject]@{ x=$L[$i].x-$vN[$i].x*$hw; y=$L[$i].y-$vN[$i].y*$hw } }

  # Blok YAML m_Points.
  $lines = New-Object System.Collections.Generic.List[string]
  $lines.Add('  m_Points:')
  $lines.Add('    m_Paths:')
  for ($i=0; $i -lt $poly.Count; $i++) {
    $pre = if ($i -eq 0) { '    - - ' } else { '      - ' }
    $lines.Add("$pre{x: $(Fmt $poly[$i].x), y: $(Fmt $poly[$i].y)}")
  }
  $pointsBlock = ($lines -join "`n")

  # 4 checkpoint, jarak merata (arc-length) t=0, 1/3, 2/3, 1.
  $cum=@(0.0); $tot=0.0
  for ($i=0; $i -lt $n-1; $i++) {
    $dx=$L[$i+1].x-$L[$i].x; $dy=$L[$i+1].y-$L[$i].y; $tot+=[math]::Sqrt($dx*$dx+$dy*$dy); $cum+=$tot
  }
  $anchors=@()
  foreach ($t in 0.0, (1.0/3.0), (2.0/3.0), 1.0) {
    $s=$t*$tot; $px=$L[$n-1].x; $py=$L[$n-1].y
    if ($s -le 0) { $px=$L[0].x; $py=$L[0].y }
    elseif ($s -lt $tot) {
      for ($i=0; $i -lt $n-1; $i++) {
        if ($cum[$i+1] -ge $s) {
          $f=($s-$cum[$i])/([math]::Max(1e-6,$cum[$i+1]-$cum[$i]))
          $px=$L[$i].x+($L[$i+1].x-$L[$i].x)*$f; $py=$L[$i].y+($L[$i+1].y-$L[$i].y)*$f; break
        }
      }
    }
    # lokal → fraksi root (anchor): rfx = 0.5 + xlokal/Wroot
    $anchors += [pscustomobject]@{ fx = 0.5 + $px/$Wr; fy = 0.5 + $py/$Hr }
  }

  # Susun prefab dari template.
  $c = $tpl
  $c = $c.Replace('fileID: 5088316998373936774, guid: 9299684e7e876c347ac4875a1670fe3b', "fileID: $($SPRITE[$d][0]), guid: $($SPRITE[$d][1])")
  $c = $c.Replace('m_Name: angka_0', "m_Name: angka_$d")
  $c = $c.Replace('m_PreserveAspect: 0', 'm_PreserveAspect: 1')
  $c = $c.Replace('m_AnchoredPosition: {x: 0, y: 252}', 'm_AnchoredPosition: {x: 0, y: 0}')
  # Anchor checkpoint (point_1 top, point_2 left, point_3 bottom, point_4 right) → urutan stroke.
  $c = $c.Replace('{x: 0.5, y: 0.84825206}',   "{x: $(Fmt $anchors[0].fx), y: $(Fmt $anchors[0].fy)}")
  $c = $c.Replace('{x: 0.23200001, y: 0.5}',   "{x: $(Fmt $anchors[1].fx), y: $(Fmt $anchors[1].fy)}")
  $c = $c.Replace('{x: 0.5, y: 0.16941737}',   "{x: $(Fmt $anchors[2].fx), y: $(Fmt $anchors[2].fy)}")
  $c = $c.Replace('{x: 0.7765938, y: 0.5}',    "{x: $(Fmt $anchors[3].fx), y: $(Fmt $anchors[3].fy)}")
  # Ganti blok m_Points collider.
  $rx = New-Object System.Text.RegularExpressions.Regex('(?s)  m_Points:.*?(  m_UseDelaunayMesh:)')
  $c = $rx.Replace($c, ($pointsBlock + "`n" + '$1'), 1)

  # Normalisasi ke LF, tulis UTF-8 tanpa BOM (format aset Unity).
  $c = $c -replace "`r`n", "`n"
  [System.IO.File]::WriteAllText("$root\Assets\Prefabs\angka_$d.prefab", $c, (New-Object System.Text.UTF8Encoding($false)))
  Write-Host "angka_$d : $($poly.Count) titik path, 4 checkpoint"
}
Write-Host "Selesai."
