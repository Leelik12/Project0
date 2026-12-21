param([string]$Out)
Add-Type -AssemblyName System.Drawing
$b=[Drawing.Bitmap]::new(512,512,[Drawing.Imaging.PixelFormat]::Format24bppRgb)
$g=[Drawing.Graphics]::FromImage($b)
$g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit
function C($h){[Drawing.ColorTranslator]::FromHtml($h)}
function B($h,$x,$y,$w,$z){$p=[Drawing.SolidBrush]::new((C $h));$g.FillRectangle($p,$x,$y,$w,$z);$p.Dispose()}
function T($s,$h,$n,$x,$y,$f='Bahnschrift'){
 $bs=[Drawing.SolidBrush]::new((C $h));$ft=[Drawing.Font]::new($f,$n,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
 $g.DrawString($s,$ft,$bs,$x,$y);$ft.Dispose();$bs.Dispose()
}
$g.Clear((C '#282723'))
B '#D8C39C' 4 4 501 207
B '#6E3229' 14 15 484 31
T 'NIGHT KITCHEN / 07' '#F5DCC0' 18 28 20 'Consolas'
T 'SLOW CHILI' '#692C25' 68 23 62
T 'BARREL-AGED PEPPERS' '#695344' 20 30 157 'Consolas'
B '#9C6B3D' 445 167 41 13
B '#CBB994' 5 223 502 205
B '#273335' 13 231 488 36
T 'NIGHT KITCHEN / 07' '#F1E4C9' 18 31 238 'Consolas'
T 'DARK SOY' '#283D3E' 72 26 276
T 'DOUBLE-BREWED SOY' '#53483D' 20 32 377 'Consolas'
B '#272F30' 10 445 492 60
T 'NK / 07    GRIDDLE' '#D6D9CC' 25 33 457 'Consolas'
$r=[Random]::new(811)
for($i=0;$i -lt 135;$i++){ $x=$r.Next(19,498);$y=$r.Next(11,420);if($x -lt 39 -or $x -gt 474){B '#AA9470' $x $y ($r.Next(1,6)) 1}}
$g.Dispose();$b.Save($Out,[Drawing.Imaging.ImageFormat]::Png);$b.Dispose()

