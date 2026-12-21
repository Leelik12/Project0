$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$d=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../../Assets/_Project/Art/LevelOverhaul/Atrium'))
$orig=[Drawing.Bitmap]::new((Join-Path $d 'TransferPrint.png'))
$b=[Drawing.Bitmap]::new($orig,1024,1024);$orig.Dispose();$g=[Drawing.Graphics]::FromImage($b)
$g.TextRenderingHint='AntiAliasGridFit'
$bg=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#B8AC89'));$ink=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#202C2C'))
$font=[Drawing.Font]::new('Bahnschrift',41,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
$sub=[Drawing.Font]::new('Consolas',15,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
for($j=0;$j -lt 2;$j++){
$x=$j*512;$y=512
$g.FillRectangle($bg,($x+9),($y+47),493,55);$g.FillRectangle($bg,($x+8),($y+211),493,38);$g.FillRectangle($bg,($x+73),($y+7),344,29)
$title=@('FEED CHANGEOVER','FIELD GENERATOR')[$j];$caption=@('TRANSFER ONE FEED / CHECK STATUS','SERVICE PACK  //  AUXILIARY SUPPLY')[$j];$series=@('D9   /   GRID CONTROL','WARD   /   AUXILIARY')[$j]
$g.DrawString($series,$sub,$ink,($x+75),($y+10));$g.DrawString($title,$font,$ink,($x+17),($y+49));$g.DrawString($caption,$sub,$ink,($x+17),($y+215))
}; $b.Save((Join-Path $d 'A7_FacilityPrint.png'),[Drawing.Imaging.ImageFormat]::Png);$g.Dispose();$b.Dispose()