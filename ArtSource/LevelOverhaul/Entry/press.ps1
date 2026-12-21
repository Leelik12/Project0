$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$art=[IO.Path]::GetFullPath([IO.Path]::Combine($PSScriptRoot,'..\..\..\Assets\_Project\Art\LevelOverhaul\Entry'))
[void][IO.Directory]::CreateDirectory($art)
$bmp=[Drawing.Bitmap]::new(2048,1024); $g=[Drawing.Graphics]::FromImage($bmp); $g.TextRenderingHint='AntiAliasGridFit'; $g.SmoothingMode='AntiAlias'
function Brush($c){ [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml($c)) }
function Fill($c,$x,$y,$w,$h){$b=Brush $c; $g.FillRectangle($b,[float]$x,[float]$y,[float]$w,[float]$h);$b.Dispose()}
function PrintLabel($t,$x,$y,$px,$font,$c,$bold=$false){$b=Brush $c;$s=if($bold){[Drawing.FontStyle]::Bold}else{[Drawing.FontStyle]::Regular};$f=[Drawing.Font]::new($font,[float]$px,$s,[Drawing.GraphicsUnit]::Pixel);$g.DrawString($t,$f,$b,[float]$x,[float]$y,[Drawing.StringFormat]::GenericTypographic);$f.Dispose();$b.Dispose()}
$names=@('RAVEL / IMAGING','SECURITY','SORT  /  B','LINE ACTIVE','PRESENT ID','KEEP CLEAR')
$sub=@('Dual-energy inspection tunnel','RESTRICTED  |  PERSONNEL INTAKE','Secondary inspection / belt 02','FLUX CALIBRATION  /  NOMINAL','PLACE CREDENTIAL IN FIELD','Automatic bi-parting barrier')
$bar=@('RAVEL INDUSTRIAL SYSTEMS','CITY SECURITY DIVISION','MECHANICAL HANDLING','SYSTEM MONITOR   /   ONLINE','ACCESS CONTROL  /  NODE 7','BARRIER REGULATION')
for($i=0;$i -lt 6;$i++){
 $x=($i % 2)*1024; $y=[int]([math]::Floor($i/2)*1024/3);$chip=if($i -in @(3,4)){'#73F3D8'}elseif($i -in @(0,5)){'#EEAC4E'}else{'#E7ECE3'}
 $bg=if($i -in @(3,4)){'#102C30'}else{'#18232B'};Fill $bg $x $y 1024 342
 Fill $chip ($x+22) ($y+20) 5 296;Fill $chip ($x+45) ($y+78) 935 3
 PrintLabel $bar[$i] ($x+51) ($y+28) 36 'Consolas' $chip $true
 PrintLabel $names[$i] ($x+43) ($y+82) 102 'Bahnschrift' $chip $true
 PrintLabel $sub[$i] ($x+51) ($y+214) 34 'Bahnschrift' '#BBC7C4'
 PrintLabel ('EN-07  //  '+('0{0}' -f ($i+1))+'    CERTIFIED   A42') ($x+52) ($y+281) 24 'Consolas' '#9AA9A7'
 $xx=$x+790; for($j=0;$j -lt 39;$j++){$w=2+(($j*13+$i*3)%5); Fill $chip $xx ($y+277) $w 32;$xx+=$w+2}
 if($i -in @(3,4)){for($j=0;$j -lt 8;$j++){Fill '#509A91' ($x+842+16*$j) ($y+38) 9 (24-($j%3)*3)}}
}
$bmp.Save([IO.Path]::Combine($art,'EN07_Press.png'),[Drawing.Imaging.ImageFormat]::Png);$g.Dispose();$bmp.Dispose()
