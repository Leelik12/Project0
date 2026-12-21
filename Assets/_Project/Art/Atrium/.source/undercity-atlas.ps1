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
$g.Clear((Col '#121718'))
Fill '#4E4C3D' 9 10 1007 231
Fill '#1E2928' 17 18 988 212
Rail '#D5A665' 8 41 36 42 204;Rail '#D5A665' 3 55 38 975 38;Rail '#736347' 3 55 205 974 205
Fill '#CD9B55' 68 64 103 103
Fill '#26302B' 81 83 77 63
Fill '#26302B' 109 70 21 15
Fill '#CD9B55' 92 103 55 22
Typ 'CELL CO-OP' '#F7E0AF' 86 205 47 'Bahnschrift' $true
Typ '07' '#C3975F' 72 838 67 'Bahnschrift' $true
Typ 'RETURN   /   RECHARGE   /   SWAP' '#BF9F68' 25 218 151 'Consolas'
Fill '#242F2D' 384 272 640 440
Rail '#B09460' 4 410 299 999 299;Rail '#6D694E' 3 410 680 999 680
Typ 'EXCHANGE' '#F4CB84' 81 418 306 'Bahnschrift' $true
Typ 'RETURN EMPTY CELL' '#E0D3A5' 36 425 400 'Consolas'
Typ 'COLLECT CHARGED PACK' '#E0D3A5' 33 425 452 'Consolas'
for($i=0;$i -lt 6;$i++){Fill '#8F7145' (426+$i*39) 529 23 10}
Rail '#D7A660' 17 827 576 960 576;Rail '#D7A660' 17 900 536 961 576;Rail '#D7A660' 17 900 615 961 576
Typ 'COOPERATIVE 07 / SERVICE ONLY' '#9E9B7D' 18 426 644 'Consolas'
Fill '#252E2A' 3 271 369 444
Fill '#978053' 36 285 8 402
Typ 'CELLS' '#F7D196' 70 60 290 'Bahnschrift' $true
Typ 'STANDARD' '#A8B1A2' 32 66 367 'Consolas'
Typ '01' '#85BDB1' 83 60 414 'Consolas'
Typ '/' '#6B7165' 77 177 413 'Consolas'
Typ '03' '#BDA071' 82 227 414 'Consolas'
Typ 'RETURN BELOW' '#C2A36B' 29 62 540 'Consolas'
Typ 'DISTRICT 02 / C07' '#A2A38B' 21 61 636 'Consolas'
Fill '#312922' 4 738 1010 278
Fill '#C19A5A' 24 759 24 237
Typ 'CELL / 24' '#EBCCA0' 77 83 775 'Bahnschrift' $true
Typ 'CO-OP SEALED  |  REFURBISHED' '#D1A36D' 36 89 891 'Consolas'
Rail '#BB9253' 5 650 897 988 897
$r=[System.Random]::new(319)
for($i=0;$i -lt 520;$i++){
 $x=$r.Next(21,1009);$y=$r.Next(15,1005);if($y -gt 220 -or $x -lt 190){Fill '#414339' $x $y ($r.Next(1,5)) ($r.Next(1,3))}
}
$g.Dispose();$bitmap.Save($Out,[Drawing.Imaging.ImageFormat]::Png);$bitmap.Dispose()

