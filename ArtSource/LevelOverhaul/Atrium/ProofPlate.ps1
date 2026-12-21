$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$pr=Join-Path $PSScriptRoot 'Proof'
$keys=@('InterchangeMap','LineAssist','PassOptic','NightDesk','TransferCanopy','ServiceShutter','FeedChangeover','FieldGenerator','D9TwinReturn','D9LineCarrier','ClinicFieldAnalyser','ClinicReturns')
$labels=@('Interchange lightbox','Line-assist intercom','Pass optic','Night desk','Suspended station canopy','Service shutter','Dual-feed changeover','Field generator','Twin-return filter','Service line carrier','Field analyser','Specimen return tray')
$b=[Drawing.Bitmap]::new(1920,1470);$g=[Drawing.Graphics]::FromImage($b);$g.Clear([Drawing.Color]::FromArgb(19,28,32));$g.InterpolationMode='HighQualityBicubic';$g.TextRenderingHint='AntiAliasGridFit'
$head=[Drawing.Font]::new('Bahnschrift',32,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel);$font=[Drawing.Font]::new('Bahnschrift',20,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel);$small=[Drawing.Font]::new('Consolas',13,[Drawing.FontStyle]::Regular,[Drawing.GraphicsUnit]::Pixel)
$accent=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(113,228,203));$ink=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(228,232,224))
$g.DrawString('ATRIUM    /    TRANSFER WARD', $head,$ink,24,16);$g.DrawString('PROJECT ZERO  //  ORIGINAL BLENDER ASSETS   |   STUDIO CONTACT SHEET   |   RELATIVE SCALES NORMALISED', $small,$accent,26,58)
for($i=0;$i -lt $keys.Count;$i++){
$x=($i%4)*480;$y=85+[int][Math]::Floor($i/4)*457
$im=[Drawing.Image]::FromFile((Join-Path $pr ('A7_'+$keys[$i]+'.png')))
$g.DrawImage($im,[Drawing.Rectangle]::new($x,$y,480,412));$im.Dispose()
$g.DrawString(('{0:00}' -f ($i+1)),$small,$accent,($x+12),($y+426));$g.DrawString($labels[$i],$font,$ink,($x+46),($y+417))
}
$b.Save((Join-Path $PSScriptRoot 'A7_TransferWard_Preview.jpg'),[Drawing.Imaging.ImageFormat]::Jpeg)
$g.Dispose();$b.Dispose()