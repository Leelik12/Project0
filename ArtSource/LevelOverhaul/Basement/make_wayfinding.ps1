$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$proj=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../'))
$source=Join-Path $proj 'Assets/_Project/Art/CyberStreet'
$out=Join-Path $proj 'Assets/_Project/Art/LevelOverhaul/Basement'
$tall=[Drawing.Font]::new('Bahnschrift',94,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
$sub=[Drawing.Font]::new('Bahnschrift',24,[Drawing.FontStyle]::Regular,[Drawing.GraphicsUnit]::Pixel)
$micro=[Drawing.Font]::new('Consolas',20,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
$data=@{
  Sub01=@('BASEMENT -01','NETWORK / RECONDITIONING','SHIFT 04','A2 / 1501')
  Exchange=@('CELL SWAP','CIRCUITS / TOOLS / PARTS','LOCALLY REFURBISHED','24 H / TRADE')
  P7=@('NODE P-7','SERVICE DUCT / BADGE ACCESS','DO NOT BREAK SEAL','M3 / 1703')
}
$random=[Random]::new(920)
function Paint($g,$b,$x,$y,$w,$h,$sx,$sy,$msg,$font,[Drawing.Color]$inkColor,$noise) {
  $row=[Drawing.SolidBrush]::new($b.GetPixel($sx,$sy))
  $ink=[Drawing.SolidBrush]::new($inkColor)
  $g.CompositingMode=[Drawing.Drawing2D.CompositingMode]::SourceCopy
  $g.FillRectangle($row,$x,$y,$w,$h)
  $g.CompositingMode=[Drawing.Drawing2D.CompositingMode]::SourceOver
  $g.DrawString($msg,$font,$ink,[Drawing.RectangleF]::new($x,$y-1,$w,$h+4))
  $wear=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(34,$row.Color))
  if($noise) { for($i=0;$i -lt 320;$i++){
    $g.FillRectangle($wear,$random.Next($x,$x+$w-3),$random.Next($y,$y+$h-2),$random.Next(1,5),$random.Next(1,3))
  }}
  $wear.Dispose();$ink.Dispose();$row.Dispose()
}
foreach($n in $data.Keys) { foreach($suffix in @('Base','Emission')){
  $path=Join-Path $source ('CS_Sign_'+$n+'_'+$suffix+'.png')
  $orig=[Drawing.Bitmap]::new($path);$b=[Drawing.Bitmap]::new($orig)
  $g=[Drawing.Graphics]::FromImage($b);$g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit
  $g.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
  $d=$data[$n]
  $ink=switch ($n) {'Sub01' {[Drawing.Color]::FromArgb(125,155,140)};'Exchange' {[Drawing.Color]::FromArgb(165,86,127)};'P7' {[Drawing.Color]::FromArgb(178,125,65)}}
  $section=[Drawing.Color]::FromArgb([int]($ink.R*.81),[int]($ink.G*.81),[int]($ink.B*.81))
  $small=[Drawing.Color]::FromArgb([int]($ink.R*.56),[int]($ink.G*.56),[int]($ink.B*.56))
  Paint $g $b 234 95 691 115 919 142 $d[0] $tall $ink $true
  Paint $g $b 234 210 690 45 909 233 $d[1] $sub $section $true
  Paint $g $b 234 263 690 32 921 279 $d[2] $micro $small $false
  Paint $g $b 241 39 230 27 466 53 $d[3] $micro $small $false
  Paint $g $b 471 39 452 28 924 53 'TOWER GRID / SERVICE OPERATIONS' $micro $small $false
  $b.Save((Join-Path $out ('BS_EN_'+$n+'_'+$suffix+'.png')),[Drawing.Imaging.ImageFormat]::Png)
  $g.Dispose();$b.Dispose();$orig.Dispose()
}}
$steam=[Drawing.Bitmap]::new(128,128)
for($y=0;$y -lt 128;$y++) {for($x=0;$x -lt 128;$x++){
  $dx=($x-63.5)/61;$dy=($y-63.5)/61
  $a=[Math]::Max(0,1.0-[Math]::Sqrt($dx*$dx+$dy*$dy))
  $noise=.75+.14*[Math]::Sin($x*.15+$y*.16)+.10*[Math]::Cos($x*.24-$y*.18)
  $i=[int](208*$a*$a*$noise)
  $steam.SetPixel($x,$y,[Drawing.Color]::FromArgb($i,235,242,248))
}}
$steam.Save((Join-Path $out 'BS_ReturnSteam.png'),[Drawing.Imaging.ImageFormat]::Png)
$steam.Dispose();$tall.Dispose();$sub.Dispose();$micro.Dispose()
