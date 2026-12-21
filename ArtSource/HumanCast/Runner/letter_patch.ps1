Add-Type -AssemblyName System.Drawing
$path=Join-Path $PSScriptRoot 'Surface\RL07_CourierTag.png'
$raw=[drawing.image]::FromFile($path);$img=[drawing.bitmap]::new($raw);$raw.Dispose();$g=[drawing.graphics]::FromImage($img);$g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit
function DrawLabel($text,$sz,$x,$y,$c){$f=[Drawing.Font]::new('Bahnschrift',$sz,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel);$b=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml($c));$g.DrawString($text,$f,$b,$x,$y);$b.Dispose();$f.Dispose()}
DrawLabel 'RUNNER' 106 23 43 '#e6d9bb';DrawLabel 'R / 07' 104 25 147 '#ce4933';DrawLabel 'NIGHT TRANSIT' 53 24 285 '#ddcfad';DrawLabel 'SECTOR 03   //   EXPRESS' 31 25 378 '#bcb1a0'
$g.Dispose();$img.Save($path,[Drawing.Imaging.ImageFormat]::Png);$img.Dispose()
