param([string]$Out)
Add-Type -AssemblyName System.Drawing
$n=1024
$bitmap=[Drawing.Bitmap]::new($n,$n,[Drawing.Imaging.PixelFormat]::Format24bppRgb)
$g=[Drawing.Graphics]::FromImage($bitmap)
$g.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit
function Col($hex){[Drawing.ColorTranslator]::FromHtml($hex)}
function Fill($hex,$x,$y,$w,$h){$b=[Drawing.SolidBrush]::new((Col $hex));$g.FillRectangle($b,[single]$x,[single]$y,[single]$w,[single]$h);$b.Dispose()}
function Rail($hex,$w,$x,$y,$u,$v){$p=[Drawing.Pen]::new((Col $hex),[single]$w);$g.DrawLine($p,[single]$x,[single]$y,[single]$u,[single]$v);$p.Dispose()}
function Typ($s,$hex,$size,$x,$y,$family='Bahnschrift',$bold=$false){
 $style=if($bold){[Drawing.FontStyle]::Bold}else{[Drawing.FontStyle]::Regular}
 $f=[Drawing.Font]::new($family,[single]$size,$style,[Drawing.GraphicsUnit]::Pixel)
 $b=[Drawing.SolidBrush]::new((Col $hex));$g.DrawString($s,$f,$b,[single]$x,[single]$y);$f.Dispose();$b.Dispose()
}
$g.Clear((Col '#081316'))
# Display area 0..627 by 0..746
$grad=[Drawing.Drawing2D.LinearGradientBrush]::new([Drawing.Rectangle]::new(0,0,630,749),(Col '#142C32'),(Col '#081014'),87)
$g.FillRectangle($grad,0,0,630,749);$grad.Dispose()
for($x=16;$x -lt 620;$x+=30){Rail '#173037' 1 $x 139 $x 528}
for($y=149;$y -lt 526;$y+=30){Rail '#173037' 1 16 $y 613 $y}
Fill '#447E83' 19 24 6 80
Typ 'TECHNODEATH' '#9CDAD9' 24 39 15 'Consolas'
Typ 'ATRIUM' '#EBFFFF' 60 34 36 'Bahnschrift' $true
Typ 'TERMINAL 02' '#D8CDAA' 19 448 33 'Consolas'
Typ 'PUBLIC CONCOURSE' '#9EAAAC' 14 441 61 'Consolas'
Rail '#3E6970' 2 24 116 605 116
Typ 'FLOOR INDEX / 01' '#BED1D0' 17 21 128 'Consolas'
Typ 'LIVE  |  DIRECTORY' '#699EA3' 15 435 127 'Consolas'
# Floorplan: strokes, rooms, loop and marked hub
foreach($r in @(@(78,232,133,103),@(142,345,152,116),@(306,220,145,98),@(378,337,156,95),@(505,234,52,68))){
 Fill '#12292D' $r[0] $r[1] $r[2] $r[3]; $a=$r[0];$b=$r[1];$c=$a+$r[2];$d=$b+$r[3]
 Rail '#477479' 2 $a $b $c $b;Rail '#477479' 2 $c $b $c $d;Rail '#477479' 2 $c $d $a $d;Rail '#477479' 2 $a $d $a $b
}
Rail '#7CD7D4' 7 110 281 250 281;Rail '#7CD7D4' 7 250 281 250 374
Rail '#7CD7D4' 7 250 374 451 374;Rail '#7CD7D4' 7 451 374 451 263;Rail '#7CD7D4' 7 451 263 533 263
Fill '#D69A63' 338 364 19 19
Typ 'YOU ARE HERE' '#EBC391' 16 291 407 'Consolas'
Typ '01' '#96B6B7' 16 113 300 'Consolas';Typ '02' '#96B6B7' 16 385 238 'Consolas';Typ '03' '#96B6B7' 16 487 398 'Consolas'
Rail '#3E6970' 2 24 541 605 541
Typ '01   GALLERY' '#DDF0ED' 27 33 554 'Bahnschrift' $true
Typ '02   TRANSIT' '#D1A170' 27 33 600 'Bahnschrift' $true
Typ '03   SERVICE' '#9EAEB2' 27 33 646 'Bahnschrift' $true
Typ 'SYSTEMS NOMINAL' '#709A9E' 12 446 705 'Consolas'
# tall directory x 640..1020 y 0..747
Fill '#111E23' 640 0 384 747
Fill '#1B353D' 654 17 354 111
Fill '#8FCDC9' 667 28 5 88
Typ 'A / 01' '#F0F7ED' 60 688 27 'Bahnschrift' $true
Typ 'ATRIUM | PUBLIC' '#ADCAC5' 15 696 93 'Consolas'
Typ 'GALLERY' '#EFF9E9' 45 673 161 'Bahnschrift' $true
Typ 'UPPER LEVEL 01' '#85B4B5' 24 672 217 'Consolas'
Rail '#527A7C' 2 669 269 992 269
Rail '#8CDFD9' 13 703 334 821 334
Rail '#8CDFD9' 13 778 290 821 334
Rail '#8CDFD9' 13 778 378 821 334
Typ 'TRANSIT' '#FCE4C0' 44 676 443 'Bahnschrift' $true
Typ 'LOWER LEVEL 00' '#DEAB78' 24 676 514 'Consolas'
Rail '#8D6148' 2 669 567 992 567
Rail '#E3A773' 11 750 600 750 674
Rail '#E3A773' 11 715 640 750 674
Rail '#E3A773' 11 785 640 750 674
Typ 'NORTH / 02' '#899E9D' 16 675 716 'Consolas'
# narrow pedestal identification x 0..1015 y 763..1019
Fill '#172326' 0 766 1024 258
Fill '#AFC1BA' 25 787 7 218
Typ 'SIGNAL / 00' '#F6FAE7' 98 68 788 'Bahnschrift' $true
Typ 'ATR-IUM      PERMANENT INSTALLATION' '#7AB6B8' 30 77 913 'Consolas'
Rail '#49908E' 7 691 958 963 958
$g.Dispose();$bitmap.Save($Out,[Drawing.Imaging.ImageFormat]::Png);$bitmap.Dispose()

