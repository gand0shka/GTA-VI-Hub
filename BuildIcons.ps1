# GTA VI Hub by gand0shka — https://github.com/gand0shka/GTA-VI-Hub
# GPL-3.0-only with section 7(b) attribution term. See LICENSE and README.md (License and attribution).
Add-Type -AssemblyName System.Drawing
$colors='#FFA6A1','#81DFD1','#FFBB6A'
$sizes=16,20,24,28,32,36,40,44,48,64,96,128,256
foreach($theme in 0..2){
 $brush=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml($colors[$theme]))
 $file=[IO.File]::Create("$PSScriptRoot\VI$theme.ico")
 $out=[IO.BinaryWriter]::new($file)
 $out.Write([uint16]0);$out.Write([uint16]1);$out.Write([uint16]$sizes.Count)
 $offset=6+16*$sizes.Count
 $frames=@()
 foreach($n in $sizes){
  $bmp=[Drawing.Bitmap]::new($n,$n)
  $g=[Drawing.Graphics]::FromImage($bmp)
  $g.Clear([Drawing.Color]::FromArgb(20,23,24))
  $g.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
  $g.ScaleTransform($n/32.0,$n/32.0)
  $g.FillPolygon($brush,[Drawing.PointF[]]@([Drawing.PointF]::new(2,7),[Drawing.PointF]::new(8,7),[Drawing.PointF]::new(10,19),[Drawing.PointF]::new(17,7),[Drawing.PointF]::new(23,7),[Drawing.PointF]::new(12,25),[Drawing.PointF]::new(6,25)))
  $g.FillPolygon($brush,[Drawing.PointF[]]@([Drawing.PointF]::new(25,7),[Drawing.PointF]::new(30,7),[Drawing.PointF]::new(26,25),[Drawing.PointF]::new(20.5,25)))
  $buf=[IO.MemoryStream]::new()
  $bmp.Save($buf,[Drawing.Imaging.ImageFormat]::Png)
  $frames+=,$buf.ToArray()
  $out.Write([byte]($n%256));$out.Write([byte]($n%256));$out.Write([uint16]0);$out.Write([uint16]1);$out.Write([uint16]32)
  $out.Write([int]$buf.Length);$out.Write([int]$offset);$offset+=$buf.Length
  $buf.Dispose();$g.Dispose();$bmp.Dispose()
 }
 foreach($frame in $frames){$out.Write([byte[]]$frame)}
 $out.Dispose();$brush.Dispose()
}
