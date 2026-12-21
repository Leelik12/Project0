param([Parameter(Mandatory=$true)][string]$Out)
# Original four package designs, authored as raster print. UV islands: 2x2.
Add-Type -AssemblyName System.Drawing
$b=[Drawing.Bitmap]::new(1024,1024,[Drawing.Imaging.PixelFormat]::Format24bppRgb)
$g=[Drawing.Graphics]::FromImage($b);$g.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$r=[Random]::new(91)
function Col($h){[Drawing.ColorTranslator]::FromHtml($h)}
function B($h,$x,$y,$w,$z){$p=[Drawing.SolidBrush]::new((Col $h));$g.FillRectangle($p,$x,$y,$w,$z);$p.Dispose()}
function O($h,$x,$y,$w,$z){$p=[Drawing.SolidBrush]::new((Col $h));$g.FillEllipse($p,$x,$y,$w,$z);$p.Dispose()}
function Ln($h,$wide,$ax,$ay,$bx,$by){$p=[Drawing.Pen]::new((Col $h),[float]$wide);$g.DrawLine($p,[float]$ax,[float]$ay,[float]$bx,[float]$by);$p.Dispose()}
function Tx($s,$h,$n,$x,$y,$family='Franklin Gothic Demi Cond'){
 $p=[Drawing.SolidBrush]::new((Col $h));$ft=[Drawing.Font]::new($family,$n,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel);
 $g.DrawString($s,$ft,$p,[float]$x,[float]$y);$ft.Dispose();$p.Dispose()
}
$tiles=@(
 @('BEANS','NIGHT SHIFT','BRICKYARD CANNERY','TOMATO  /  SMOKED PAPRIKA','NET WT 320 G','#E1C798','#762D2D','#2B3532'),
 @('SARDINES','COLD WATER','EAST DOCK  /  TIN NO. 7','HAND PACKED IN OIL','NET WT 110 G','#CFD3C0','#235263','#343830'),
 @('DILLS','PICKLE WORKS','BRINE HOUSE  /  KETTLE 09','DILL  /  MUSTARD SEED','DRAINED WT 185 G','#DDC69B','#465B34','#533928'),
 @('BROTH','NIGHT KITCHEN','COUNTER 07  /  DRY GOODS','HOT GINGER  /  MISO','YIELD  2 BOWLS','#D2AE80','#A65025','#373D34')
)
for($i=0;$i -lt 4;$i++){
 $tile=$tiles[$i];$bg=$tile[5];$ink=$tile[6];$dark=$tile[7];$state=$g.Save();$g.TranslateTransform(512*($i%2),512*[Math]::Floor($i/2))
 $g.SetClip([Drawing.Rectangle]::new(0,0,512,512));B $bg 0 0 512 512;B $ink 17 20 478 12;B $ink 17 38 478 3;B $dark 22 427 468 55
 Tx $tile[2] $dark 22 35 46 'Consolas'
 # Illustrated medallion. Individual food illustrations stay identifiable at arm's length.
 O $ink 187 86 138 138;O $bg 194 93 124 124;O $ink 198 97 116 116
 if ($i -eq 0){
  foreach($rr in @(@(228,148,-38),@(262,173,22),@(275,130,-8))){$st=$g.Save();$g.TranslateTransform($rr[0],$rr[1]);$g.RotateTransform($rr[2]);O $bg -22 -12 44 24;O $ink -8 -9 24 11;$g.Restore($st)}
 }elseif($i -eq 1){O $bg 216 143 64 28;Ln $bg 7 217 154 204 143;Ln $bg 7 217 158 204 171;O $ink 265 149 5 5;for($j=0;$j -lt 4;$j++){Ln $ink 2 (237+$j*5) 149 (231+$j*5) 158}}
 elseif($i -eq 2){foreach($rr in @(@(235,152,22),@(271,153,-11))){$st=$g.Save();$g.TranslateTransform($rr[0],$rr[1]);$g.RotateTransform($rr[2]);O $bg -9 -32 18 64;for($j=0;$j -lt 4;$j++){O $ink (-5+($j%2)*6) (-17+$j*10) 3 5};$g.Restore($st)}}
 else{Ln $bg 8 217 158 285 158;for($j=0;$j -lt 3;$j++){Ln $bg 5 (232+$j*13) 144 (238+$j*13) 126};O $bg 223 160 55 25;Ln $bg 4 269 153 291 136}
 for($j=0;$j -lt 3;$j++){Ln $ink 2 (39+$j*6) (139+$j*10) 172 (139+$j*10);Ln $ink 2 343 (139+$j*10) (472-$j*6) (139+$j*10)}
 Tx $tile[1] $dark 28 38 223 'Bahnschrift SemiCondensed';Tx $tile[0] $ink $(if($i -eq 1){83}else{103}) 28 254;Tx $tile[3] $dark 22 36 378 'Consolas'
 Tx $tile[4] $bg 20 36 439 'Consolas';$x=335
 for($j=0;$j -lt 34;$j++){ $w=$r.Next(1,4); B $bg $x 437 $w 34;$x+=$w+$r.Next(1,4)}
 for($j=0;$j -lt 260;$j++){ $x=$r.Next(0,512);$y=$r.Next(8,503);if($x -lt 23 -or $x -gt 484 -or $y -lt 33 -or $y -gt 465){B $bg $x $y ($r.Next(2,7)) 2}}
 $g.Restore($state)
}
$g.Dispose();$b.Save($Out,[Drawing.Imaging.ImageFormat]::Png);$b.Dispose()