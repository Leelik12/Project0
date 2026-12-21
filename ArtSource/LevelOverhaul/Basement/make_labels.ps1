$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$export=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../Assets/_Project/Art/LevelOverhaul/Basement'))
[IO.Directory]::CreateDirectory($export) | Out-Null
$b=[Drawing.Bitmap]::new(1024,1024)
$g=[Drawing.Graphics]::FromImage($b)
$g.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$f1=[Drawing.Font]::new('Bahnschrift',34,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
$f2=[Drawing.Font]::new('Consolas',13,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
$f3=[Drawing.Font]::new('Bahnschrift',19,[Drawing.FontStyle]::Regular,[Drawing.GraphicsUnit]::Pixel)
$items=@(
'NODE 41|SUBSTRATE / COLD SPINE|N 41.06','ARRAY / 02|FIBER PATCH FIELD|RX 02.19',
'HOT SWAP|PULL ONLY AT IDLE|PF 18.33','CABLE BUS|COPPER + OPTICAL|CR 31.52',
'ISOLATE|INTERLOCK BEFORE TOUCH|D 07.11','CELL TROLLEY|REPAIR TRANSIT / 4 MAX|C 08.24',
'CHARGE DOCK|RECONDITIONING STATION|B 04.27','ION / 48|RETURN TO CELL EXCHANGE|EN 42.07',
'REWORK|SMALL CIRCUIT SERVICE|S 22.50','RETURN LOOP|CLOSE TO ISOLATE|V 12.60',
'SUMP / 06|WET CIRCUIT / NO BYPASS|P 14.19','FREIGHT 09|MAINTENANCE ACCESS|G 02.64',
'04.82|VOLTAGE : STABLE|CAL / A71','17.1 C|COOLANT RETURN|THERM / 03',
'PAID IN CELLS|NO WARRANTED PARTS|M7.05','MANUAL ONLY|POWER CUT IN PROGRESS|F 17.50')
$r=[Random]::new(52)
for($i=0;$i -lt 16;$i++){
$x=($i%2)*512;$y=[Math]::Floor($i/2)*128;$d=$items[$i].Split('|')
$warm=$i -in (4,5,6,7,8,9,10,11,14,15)
$disp=$i -in (12,13)
$bg=if($disp){'#08191e'}elseif($warm){'#403827'}else{'#25353a'}
$ink=if($disp){'#86f3e7'}elseif($warm){'#ebbc78'}else{'#abd7d3'}
$low=if($warm){'#aa8662'}else{'#608791'}
$bgbr=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml($bg));$hi=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml($ink));$lo=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml($low))
$pen=[Drawing.Pen]::new($hi,2);$thin=[Drawing.Pen]::new($lo,1)
$g.FillRectangle($bgbr,$x,$y,512,128)
$g.DrawRectangle($thin,$x+5,$y+5,501,117)
for($a=0;$a -lt 80;$a++){$xx=$x+$r.Next(9,495);$yy=$y+$r.Next(8,117);$ww=$r.Next(1,8);$g.DrawLine($thin,$xx,$yy,$xx+$ww,$yy)}
$g.FillRectangle($lo,$x+13,$y+14,11,10)
$g.DrawString(('K / RELAY   :   '+$d[2]),$f2,$hi,$x+31,$y+11)
$g.DrawLine($thin,$x+13,$y+33,$x+494,$y+33)
$g.DrawString($d[0],$f1,$hi,$x+11,$y+34)
$g.DrawString($d[1],$f3,$lo,$x+14,$y+78)
for($a=0;$a -lt 40;$a++){$xx=$x+337+$a*4;$h=$r.Next(4,14);$g.FillRectangle($lo,$xx,$y+111-$h,$r.Next(1,4),$h)}
for($a=0;$a -lt 4;$a++){$g.FillRectangle($hi,$x+14+$a*16,$y+106,9,3)}
$g.DrawLine($pen,$x+440,$y+40,$x+480,$y+40);$g.DrawLine($pen,$x+480,$y+40,$x+493,$y+54);$g.DrawLine($pen,$x+493,$y+54,$x+493,$y+81)
$pen.Dispose();$thin.Dispose();$hi.Dispose();$lo.Dispose();$bgbr.Dispose()}
$b.Save((Join-Path $export 'BS_ServicePlates.png'),[Drawing.Imaging.ImageFormat]::Png)
$g.Dispose();$b.Dispose();$f1.Dispose();$f2.Dispose();$f3.Dispose()