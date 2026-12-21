param([string]$Out)
Add-Type -AssemblyName System.Drawing
$b=[Drawing.Bitmap]::new(1024,1024,[Drawing.Imaging.PixelFormat]::Format24bppRgb)
$g=[Drawing.Graphics]::FromImage($b)
$g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$g.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
function C($h){[Drawing.ColorTranslator]::FromHtml($h)}
function B($h,$x,$y,$w,$z){$p=[Drawing.SolidBrush]::new((C $h));$g.FillRectangle($p,$x,$y,$w,$z);$p.Dispose()}
function L($h,$w,$x,$y,$u,$v){$p=[Drawing.Pen]::new((C $h),$w);$g.DrawLine($p,$x,$y,$u,$v);$p.Dispose()}
function T($s,$h,$n,$x,$y,$f='Consolas',$bold=$false){
 $bs=[Drawing.SolidBrush]::new((C $h))
 $ty=if($bold){[Drawing.FontStyle]::Bold}else{[Drawing.FontStyle]::Regular}
 $ft=[Drawing.Font]::new($f,$n,$ty,[Drawing.GraphicsUnit]::Pixel)
 $g.DrawString($s,$ft,$bs,$x,$y);$ft.Dispose();$bs.Dispose()
}
$g.Clear((C '#121718'))
B '#33383B' 8 8 1008 214
B '#181E21' 18 18 988 194
B '#CA784E' 37 38 134 153
L '#FCD7AC' 10 71 112 139 112;L '#FCD7AC' 10 106 76 106 147
T 'IMPLANT REFIT' '#F6DBB6' 80 192 44 'Bahnschrift' $true
T 'WALK IN   //   DEXTERITY & MOTOR SERVICE' '#BAAB8E' 22 207 156
T 'Q7' '#E69A73' 57 893 67 'Bahnschrift' $true
B '#102124' 10 246 634 467
for($x=24;$x -lt 636;$x+=24){L '#1D3D3C' 1 $x 325 $x 672}
for($y=326;$y -lt 674;$y+=20){L '#1D3D3C' 1 17 $y 637 $y}
T 'REFIT OS  //  LOCAL LINK' '#9BD9CE' 28 32 266
T 'MOTOR SIGNAL' '#7FA79E' 16 32 304
$xy=@(@(25,510),@(115,510),@(140,487),@(158,552),@(189,418),@(220,499),@(245,497),@(269,516),@(310,516),@(356,497),@(373,522),@(389,468),@(405,490),@(458,490),@(491,516),@(559,516),@(579,482),@(606,500),@(626,499))
for($i=1;$i -lt $xy.Count;$i++){L '#81BDAB' 4 ($xy[$i-1][0]) ($xy[$i-1][1]) ($xy[$i][0]) ($xy[$i][1])}
T 'CH.02   //   CALIBRATING' '#C09065' 21 33 630
T 'STANDALONE' '#8DA6A1' 17 510 670
B '#34342E' 663 245 353 468
B '#51372C' 682 261 314 102
T 'ISOLATE' '#E5C28A' 47 697 281 'Bahnschrift' $true
T 'LIMB SERVICE' '#C7C7A1' 25 683 392
T 'Q7 PANEL / 03' '#9EA694' 22 683 439
for($i=0;$i -lt 5;$i++){B '#AE8E5C' (687+57*$i) 521 41 13}
L '#A68C65' 4 681 563 986 563
T 'DISCONNECT' '#E7CB99' 24 686 612
T 'BEFORE REFIT' '#E7CB99' 23 687 652
B '#283334' 9 743 1005 268
B '#9C7355' 48 765 18 220
T 'DEXTERITY BUS / 03' '#E4CC9A' 57 110 791 'Bahnschrift' $true
T 'INSPECTED   /   SECONDHAND CLINIC Q7' '#A8B5A7' 31 115 911
$r=[Random]::new(515)
for($i=0;$i -lt 500;$i++){ $x=$r.Next(17,1002);$y=$r.Next(23,997);if(($x -lt 186 -or $x -gt 979) -and $y -lt 221){B '#4F453A' $x $y ($r.Next(1,8)) ($r.Next(1,4))}}
$g.Dispose();$b.Save($Out,[Drawing.Imaging.ImageFormat]::Png);$b.Dispose()

