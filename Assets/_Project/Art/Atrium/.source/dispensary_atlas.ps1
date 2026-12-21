param([string]$Out)
. (Join-Path $PSScriptRoot 'station-prints.ps1') -FunctionsOnly
Add-Type -AssemblyName System.Drawing
$b=[Drawing.Bitmap]::new(1024,1024,[Drawing.Imaging.PixelFormat]::Format24bppRgb)
$g=[Drawing.Graphics]::FromImage($b)
$g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$g.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
function C($h){[Drawing.ColorTranslator]::FromHtml($h)}
function B($h,$x,$y,$w,$z){$p=[Drawing.SolidBrush]::new((C $h));$g.FillRectangle($p,$x,$y,$w,$z);$p.Dispose()}
function L($h,$w,$x,$y,$u,$v){$p=[Drawing.Pen]::new((C $h),$w);$g.DrawLine($p,$x,$y,$u,$v);$p.Dispose()}
function T($s,$h,$n,$x,$y,$f='Bahnschrift',$bold=$true){
 $bs=[Drawing.SolidBrush]::new((C $h))
 $ty=if($bold){[Drawing.FontStyle]::Bold}else{[Drawing.FontStyle]::Regular}
 $ft=[Drawing.Font]::new($f,$n,$ty,[Drawing.GraphicsUnit]::Pixel)
 $g.DrawString($s,$ft,$bs,$x,$y);$ft.Dispose();$bs.Dispose()
}
$g.Clear((C '#212928'))
# Tamper-evident amber vials; serials and fictional batch names, not real dosing.
B '#DFD9BE' 4 4 494 220;B '#6D9A90' 15 13 473 57
T 'M-7  /  CLINIC SUPPLY' '#F7ECCD' 23 24 28 'Consolas'
glyphs 'SERUM' 31 97 430 44 '#365751' .80
T 'SPECIMEN / LOT 07-31' '#504A3D' 20 24 160 'Consolas'
B '#E2D6BE' 512 4 503 220;B '#984E4A' 530 15 473 57
T 'M-7  /  CLINIC SUPPLY' '#F5DBBA' 23 542 28 'Consolas'
glyphs 'FILTER 03' 546 97 430 44 '#71494A' .80
T 'COLD STORE / M-7' '#675047' 19 545 162 'Consolas'
# Sealed sleeve, peel corner, repeat stacked labels.
B '#C7C6B4' 7 236 494 300
B '#586F72' 19 246 467 49
T 'M-7   MEDICAL SERVICE' '#EBE7CD' 23 29 257 'Consolas'
glyphs 'FILTERS' 30 339 443 80 '#334C4A' .90
T 'SEALED PACK  //  03' '#3B4D48' 24 31 456 'Consolas'
for($i=0;$i -lt 19;$i++){B '#646A65' (27+$i*8) 503 (1+$i%3) 18}
B '#C8C0AB' 514 236 499 300;B '#80705C' 532 253 467 60
T 'CALIBRATION  /  M-7' '#F3E2C3' 26 546 265 'Consolas'
glyphs 'STERILE' 550 351 430 69 '#68594A' .82
T 'PEEL BACK  ->   LOT 073' '#5A5146' 22 543 464 'Consolas'
for($i=0;$i -lt 11;$i++){ L '#A49476' 4 (553+$i*38) 516 (577+$i*38) 516 }
# Scanner face, phosphor-like status strip fed to a separate glass material.
B '#0C1C1D' 10 558 626 387
glyphs 'THERMAL CHECK' 40 581 558 40 '#DBDBBF' .80
T 'AMBIENT  /  SCAN HEAD' '#719A91' 22 38 638 'Consolas'
for($i=0;$i -lt 10;$i++){L '#214143' 1 (45+$i*62) 683 (45+$i*62) 849}
for($i=0;$i -lt 6;$i++){L '#214143' 1 36 (688+$i*31) 612 (688+$i*31)}
L '#77C8BA' 7 54 786 179 786;L '#77C8BA' 7 179 786 213 749
L '#77C8BA' 7 213 749 249 814;L '#77C8BA' 7 249 814 281 716
L '#77C8BA' 7 281 716 333 781;L '#77C8BA' 7 333 781 602 781
T 'READY   /   SELF TEST OK' '#9BD7C0' 26 39 872 'Consolas'
# Textured service packs & dock label use opaque paper atlas.
B '#353E3B' 651 555 363 390
B '#998454' 668 572 330 61
T 'CELL 07  /  BAY' '#302923' 28 680 585 'Consolas'
glyphs 'TEST BAY' 678 683 307 44 '#E1D2A9' .78
T 'READY / RETURN' '#BBAE87' 25 681 810 'Consolas'
L '#96886C' 4 678 887 993 887
B '#BAC6B5' 6 963 1011 54
T 'M-7 DISPENSARY   /   INSPECTED STOCK   -   COLD STORAGE' '#405A53' 22 22 975 'Consolas'
$r=[Random]::new(761)
for($i=0;$i -lt 380;$i++){ $x=$r.Next(14,1010);$y=$r.Next(16,1015); if($x -lt 27 -or $x -gt 1000){B '#98A291' $x $y ($r.Next(1,6)) 1} }
# Use the exact on-screen CRT coordinates to regenerate the emission mask, without rebuilding FBXs.
$glow=[Drawing.Bitmap]::new(512,512,[Drawing.Imaging.PixelFormat]::Format24bppRgb)
for($j=283;$j -lt 470;$j++){for($i=11;$i -lt 316;$i++){
 $px=$b.GetPixel($i*2,$j*2+1);$v=[Math]::Max([int]$px.R,[Math]::Max([int]$px.G,[int]$px.B))
 $e=[int][Math]::Max(0,[Math]::Min(255,1.45*($v-.22*255)))
 $glow.SetPixel($i,$j,[Drawing.Color]::FromArgb($e,$e,$e))
}}
$glow.Save((Join-Path (Split-Path $Out -Parent) 'DispensaryScanGlow.png'),[Drawing.Imaging.ImageFormat]::Png);$glow.Dispose()
$g.Dispose();$b.Save($Out,[Drawing.Imaging.ImageFormat]::Png);$b.Dispose()

