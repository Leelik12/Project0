param([string]$Art=(Split-Path $PSScriptRoot -Parent),[switch]$FunctionsOnly)
# Every large legend is drawn with the original D-Sector wire stencil below. No font files shipped.
# 12 physical-format transfer documents, four enamel service plates, one pharmacy package/CRT sheet.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$paths=@{
A='06 02 20 40 46;04 44';B='06 00 30 41 42 33 03;33 44 45 36 06';C='40 10 01 05 16 46';D='06 00 20 42 44 26 06';E='40 00 06 46;03 33';F='06 00 40;03 33';G='40 10 01 05 16 46 43 23';H='00 06;40 46;03 43';I='10 30;20 26;16 36';J='10 40 45 36 16 05';K='00 06;40 03 46';L='00 06 46';M='06 00 23 40 46';N='06 00 46 40';O='10 30 41 45 36 16 05 01 10';P='06 00 30 41 42 33 03';Q='10 30 41 45 36 16 05 01 10;24 46';R='06 00 30 41 42 33 03;23 46';S='40 10 01 02 13 33 44 45 36 06';T='00 40;20 26';U='00 05 16 36 45 40';V='00 04 26 44 40';W='00 06 23 46 40';X='00 46;40 06';Y='00 23 40;23 26';Z='00 40 06 46';
'0'='10 30 41 45 36 16 05 01 10;05 41';'1'='02 20 26;06 46';'2'='00 30 41 42 04 06 46';'3'='00 30 41 42 33 13;33 44 45 36 06';'4'='00 04 44;40 46';'5'='40 00 03 33 44 45 36 06';'6'='40 10 01 05 16 36 45 44 33 03';'7'='00 40 16';'8'='10 30 41 42 33 13 02 01 10;13 04 05 16 36 45 44 33';'9'='46 41 30 10 01 02 13 43';'-'='03 43';'/'='06 40';'+'='03 43;21 25';':'='22 23;25 26'
}
function col($c){[Drawing.ColorTranslator]::FromHtml($c)}
function rect($x,$y,$w,$h,$c){$p=[Drawing.SolidBrush]::new((col $c));$g.FillRectangle($p,[single]$x,[single]$y,[single]$w,[single]$h);$p.Dispose()}
function stroke($x,$y,$xx,$yy,$width,$c){$p=[Drawing.Pen]::new((col $c),[single]$width);$g.DrawLine($p,[single]$x,[single]$y,[single]$xx,[single]$yy);$p.Dispose()}
function glyphs($s,$x,$y,$width,$height,$ink,$weight=.76){
 $sx=[Math]::Min(($height/6)*.83,$width/([Math]::Max(1,$s.Length)*5.82));$sy=$height/6
 $p=[Drawing.Pen]::new((col $ink),[single][Math]::Max(1.7,$sx*$weight));$p.LineJoin=[Drawing.Drawing2D.LineJoin]::Bevel
 foreach($char in $s.ToCharArray()){if($paths.ContainsKey([string]$char)){foreach($path in $paths[[string]$char].Split(';')){$coords=$path.Split(' ');$prev=$null;foreach($coord in $coords){$px=$x+([int][string]$coord[0])*$sx;$py=$y+([int][string]$coord[1])*$sy;if($null -ne $prev){$g.DrawLine($p,[single]$prev[0],[single]$prev[1],[single]$px,[single]$py)};$prev=@($px,$py)}}};$x+=5.82*$sx};$p.Dispose()
}
function micro($s,$x,$y,$n,$ink){$f=[Drawing.Font]::new('Consolas',[single]$n,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel);$p=[Drawing.SolidBrush]::new((col $ink));$g.DrawString($s,$f,$p,[single]$x,[single]$y);$p.Dispose();$f.Dispose()}
function bars($x,$y,$w,$h,$ink,$seed){$r=[Random]::new($seed);$i=0;while($i -lt $w-5){$bw=$r.Next(1,5);rect $($x+$i) $y $bw $h $ink;$i+=$bw+$r.Next(1,4)}}
function wear($x,$y,$w,$h,$seed,$dark=$false){
 $r=[Random]::new($seed);for($i=0;$i -lt 530;$i++){$a=if($i%4 -eq 0){$r.Next(18,70)}else{$r.Next(4,27)};$c=if($dark){[Drawing.Color]::FromArgb($a,154,168,155)}else{[Drawing.Color]::FromArgb($a,31,37,35)};$p=[Drawing.Pen]::new($c,1);$px=$x+$r.Next(2,$w-3);$py=$y+$r.Next(2,$h-3);if($i%7 -eq 0){$py=$y+($r.Next(3,10));if($i%14 -eq 0){$py=$y+$h-($r.Next(3,10))}};$g.DrawLine($p,$px,$py,($px+$r.Next(1,8)),$py);$p.Dispose()}
}
function beginArt($w,$h){$script:b=[Drawing.Bitmap]::new($w,$h,[Drawing.Imaging.PixelFormat]::Format24bppRgb);$script:g=[Drawing.Graphics]::FromImage($b);$g.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias;$g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit}
function endArt($name){$g.Dispose();$b.Save((Join-Path $Art $name),[Drawing.Imaging.ImageFormat]::Png);$b.Dispose()}
if($FunctionsOnly){return}
$cards=@(
 @('TAP IN','CONTACTLESS  /  ENTRY 03','Present pass below','D03','102'),
 @('READER','AXIS WORKS  /  TD-07','Transit validation terminal','B17','214'),
 @('DAY PASS','DISTRICT TRANSIT  /  SINGLE','Valid on Line 03 only','072','398'),
 @('PASS OFFICE','NIGHT TRANSIT AUTHORITY','ISSUE  /  EXCHANGE  /  RETURNS','03','400'),
 @('SHIFT LOG','CONTROL POINT  /  DUTY ROSTER','07   MERCER     08   IRIS','4C','554'),
 @('06:00','OPEN FROM  /  LOCAL TIME','Last entry 23:40','PM','645'),
 @('CALL','DUPLEX INTERCOM  /  P3','Hold to speak','P3','717'),
 @('FILE 7A','TRANSFER RECORD  /  SEALED','Dispatch copy   -   do not fold','7A','809'),
 @('LINE 03','ROUTE DIAGRAM  /  NIGHT NETWORK','GALLERY      MARKET      LIFT','NW','955'),
 @('ZONE B','TEMPORARY RIDER TOKEN','One entry  /  non-transferable','B','107'),
 @('FORMS','APPLICATIONS  /  DESK 03','Take one before queuing','01','211'),
 @('THERMAL','AXIS WORKS  /  TICKET PRESS','Replace roll at red stripe','R9','388')
)
beginArt 1536 1024
for($i=0;$i -lt 12;$i++){
 $v=$cards[$i];$x=($i%3)*512;$y=[Math]::Floor($i/3)*256;$lit=$i -in @(0,3,8)
 $bg=@('#09292E','#CDC4A6','#E3D0A7','#112C34','#CECDB7','#D3AA79','#78938F','#BDA37D','#1D3438','#A1B5A9','#D0B988','#30383D')[$i]
 $ink=if($lit){'#D9F9CA'}elseif($i -eq 11){'#E4D7B5'}else{'#252C2B'};$accent=if($lit){'#58D8C3'}elseif($i -eq 11){'#E2A264'}else{'#755649'}
 rect $x $y 512 256 $bg;rect ($x+18) ($y+17) 7 28 $accent;micro $v[1] ($x+35) ($y+14) 18 $ink
 stroke ($x+20) ($y+52) ($x+492) ($y+52) 2 $accent
 $h=if($i -eq 3){100}else{66};$ty=if($i -eq 3){$y+65}else{$y+77};glyphs $v[0] ($x+29) $ty 447 $h $ink .78
 micro $v[2] ($x+24) ($y+172) 17 $ink;stroke ($x+20) ($y+204) ($x+492) ($y+204) 1 $accent
 if($i -eq 8 -or $i -eq 0){stroke ($x+30) ($y+226) ($x+275) ($y+226) 2 $accent;for($j=0;$j -lt 5;$j++){rect ($x+30+$j*59) ($y+222) 7 9 $ink}}else{bars ($x+25) ($y+217) 176 19 $ink ([int]$v[4])}
 micro ('TX / '+$v[3]) ($x+325) ($y+214) 17 $ink
 wear $x $y 512 256 (910+$i) $lit
}
endArt 'ArrivalPrintForms.png'
beginArt 1024 512
$plates=@(@('PUMP 09','D9  /  RECLAIM LOOP','INLET 01','0.8 - 1.6 BAR'),@('BUS 14','D9  /  POWER DISTRIBUTION','BAY 02','ISOLATE TO SERVICE'),@('FILTERS','D9  /  CARTRIDGE RACK','STOCK 03','RETURN USED CORES'),@('SERVICE','D9  /  REAR WORKS','BAY 04','STAFF ACCESS ONLY'))
for($i=0;$i -lt 4;$i++){$v=$plates[$i];$x=($i%2)*512;$y=[Math]::Floor($i/2)*256;$bg=@('#869990','#B59D70','#8A9B97','#374A4A')[$i];$ink=if($i -eq 3){'#DCD9C4'}else{'#253333'}
 rect $x $y 512 256 $bg;rect ($x+14) ($y+14) 484 46 '#293C3D';micro $v[1] ($x+38) ($y+23) 18 '#D8CFB0'
 rect ($x+24) ($y+75) 5 80 '#AB5F43';glyphs $v[0] ($x+47) ($y+87) 400 62 $ink .86
 stroke ($x+30) ($y+171) ($x+482) ($y+171) 2 $ink;micro $v[3] ($x+32) ($y+182) 20 $ink;micro $v[2] ($x+32) ($y+210) 13 $ink
 bars ($x+376) ($y+204) 93 21 $ink (510+$i)
 foreach($dx in @(16,493)){foreach($dy in @(14,239)){rect ($x+$dx) ($y+$dy) 5 3 '#564F40'}}
 wear $x $y 512 256 (80+$i)
}
endArt 'AtriumRearMaintenancePlates.png'
