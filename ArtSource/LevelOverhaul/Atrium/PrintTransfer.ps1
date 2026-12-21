# Raster printing plate. All labels, maps and telemetry are original to Project Zero.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$path=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../Assets/_Project/Art/LevelOverhaul/Atrium'))
[IO.Directory]::CreateDirectory($path)|Out-Null
$b=[Drawing.Bitmap]::new(1024,1024); $g=[Drawing.Graphics]::FromImage($b)
$g.SmoothingMode='AntiAlias'; $g.TextRenderingHint='AntiAliasGridFit'
$r=[Random]::new(47003)
function C($s){[Drawing.ColorTranslator]::FromHtml($s)}
function rect($x,$y,$w,$h,$c){$p=[Drawing.SolidBrush]::new((C $c));$g.FillRectangle($p,$x,$y,$w,$h);$p.Dispose()}
function line($x1,$y1,$x2,$y2,$w,$c){$p=[Drawing.Pen]::new((C $c),[single]$w);$g.DrawLine($p,[single]$x1,[single]$y1,[single]$x2,[single]$y2);$p.Dispose()}
function txt($t,$x,$y,$sz,$c,$compact=$false){$fontName=if($compact){'Consolas'}else{'Bahnschrift'};$f=[Drawing.Font]::new($fontName,[single]$sz,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel);$p=[Drawing.SolidBrush]::new((C $c));$g.DrawString($t,$f,$p,[single]$x,[single]$y,[Drawing.StringFormat]::GenericTypographic);$p.Dispose();$f.Dispose()}
$names=@('LINE ASSIST','INTERCHANGE','PASS OPTIC','NIGHT DESK','RETURN FLOW','LINE CARRIER','FIELD ANALYSER','SPECIMEN INTAKE')
$kicker=@('TELECOM   /   SERVICE 31','CIVIC TRANSIT  /  GRID 07','FARE CONTROL   /   R2','PASSENGER SUPPORT','EXHAUST   /   SECTOR D9','D9   /   MAINTENANCE','CLINIC   /   OUTREACH','RX   /   BIOLOGISTICS')
$sub=@('PRESS ONCE  /  HOLD TO SPEAK','UPPER GALLERY  -  LOWER MARKET','SCAN ONE PASS AT A TIME','LAST CONNECTION  01:45','FILTERS  A1  +  A2','REWIND AFTER SERVICE','DERMAL ARRAY     ONLINE','ONE SEALED TUBE PER SLOT')
$acc=@('#F6A34C','#76D5C9','#76D5C9','#EF9755','#E5A94E','#DF8748','#8CCABD','#C18C99')
for($i=0;$i -lt 8;$i++){
$x=($i%2)*512;$y=[Math]::Floor($i/2)*256;$c=$acc[$i]
$bg=if($i -in 0,4,5,7){'#B8AC89'}else{'#1A3035'}
$ink=if($i -in 0,4,5,7){'#202C2C'}else{'#D8E9DB'}
rect $x $y 512 256 $bg
# Original split-chevron transfer identity and printer registration margins
for($j=0;$j -lt 3;$j++){line ($x+18+$j*12) ($y+30) ($x+32+$j*12) ($y+12) 5 $ink}
txt $kicker[$i] ($x+75) ($y+11) 15 $ink $true
txt ('0'+[string]($i+1)) ($x+452) ($y+9) 22 $ink $true
line ($x+18) ($y+42) ($x+492) ($y+42) 2 $ink
txt $names[$i] ($x+17) ($y+48) 45 $ink
if($i -eq 1){ # bespoke two-branch route diagram
 line ($x+30) ($y+150) ($x+125) ($y+150) 6 '#88DBCB';line ($x+125) ($y+150) ($x+155) ($y+120) 6 '#88DBCB';line ($x+155) ($y+120) ($x+328) ($y+120) 6 '#88DBCB';line ($x+328) ($y+120) ($x+364) ($y+150) 6 '#88DBCB';line ($x+364) ($y+150) ($x+479) ($y+150) 6 '#88DBCB'
 line ($x+125) ($y+150) ($x+159) ($y+180) 6 '#EEA851';line ($x+159) ($y+180) ($x+323) ($y+180) 6 '#EEA851';line ($x+323) ($y+180) ($x+364) ($y+150) 6 '#EEA851'
 foreach($node in @(@(78,150),@(168,120),@(230,120),@(297,120),@(173,180),@(255,180),@(409,150))){rect ($x+$node[0]-4) ($y+$node[1]-4) 8 8 $ink}
 txt 'GALLERY' ($x+192) ($y+97) 15 $ink $true;txt 'MARKET' ($x+178) ($y+181) 15 $ink $true
}elseif($i -in 2,3,6){
 for($j=0;$j -lt 9;$j++){line ($x+20) ($y+110+$j*9) ($x+490) ($y+110+$j*9) 1 '#33494D'}
 for($j=0;$j -lt 19;$j++){line ($x+23+$j*25) ($y+108) ($x+23+$j*25) ($y+190) 1 '#33494D'}
 $g.DrawArc([drawing.pens]::Silver,($x+29),($y+111),66,69,15,300)
 for($j=0;$j -lt 88;$j++){$v=[int](14+11*[Math]::Sin($j*.175)+8*[Math]::Sin($j*.45));rect ($x+114+$j*4) ($y+161-$v) 2 $v $c}
 txt 'CH.07 / LINK' ($x+116) ($y+170) 13 $ink $true
}else{
 for($j=0;$j -lt 20;$j++){$w=$r.Next(1,5);rect ($x+20+$j*6) ($y+110) $w 42 $ink}
 txt ('PF.734 / '+[string](672+$i)) ($x+19) ($y+158) 13 $ink $true
 txt 'SERIAL' ($x+175) ($y+112) 11 $ink $true;txt ('7D-'+[string](4058+13*$i)) ($x+174) ($y+129) 24 $ink $true
 for($j=0;$j -lt 11;$j++){line ($x+375+$j*8) ($y+162) ($x+381+$j*8) ($y+147) 3 $ink}
}
line ($x+18) ($y+205) ($x+492) ($y+205) 2 $ink; txt $sub[$i] ($x+17) ($y+215) 17 $ink $true
# Tiny ink loss and picked edges, never printed over large areas
for($j=0;$j -lt 130;$j++){$px=$r.Next(6,507);$py=$r.Next(5,250);$pen=[Drawing.Pen]::new([Drawing.Color]::FromArgb($r.Next(10,48),100,95,85));$g.DrawLine($pen,($x+$px),($y+$py),($x+$px+$r.Next(1,6)),($y+$py));$pen.Dispose()}
}
$b.Save((Join-Path $path 'TransferPrint.png'),[Drawing.Imaging.ImageFormat]::Png);$g.Dispose();$b.Dispose()