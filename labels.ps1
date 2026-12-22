Add-Type -AssemblyName System.Drawing
$words=@('FRONT','BACK','LEFT','RIGHT','TOP','DIRECTOR')
$colors=@('#39CBC5','#EE9F38','#F16588','#62AAFF','#BA8CF6','#96DA55')
for($i=0;$i -lt 6;$i++){
 $bmp=[Drawing.Bitmap]::new(384,112)
 $g=[Drawing.Graphics]::FromImage($bmp)
 $g.Clear([Drawing.Color]::FromArgb(5,12,20))
 $g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit
 $font=[Drawing.Font]::new("Segoe UI",52,[Drawing.FontStyle]::Bold,[Drawing.GraphicsUnit]::Pixel)
 $fmt=[Drawing.StringFormat]::new()
 $fmt.Alignment='Center';$fmt.LineAlignment='Center'
 $bar=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml($colors[$i]))
 $brush=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(202,218,228))
 $g.FillRectangle($bar,0,0,12,112)
 $g.DrawString($words[$i],$font,$brush,[Drawing.RectangleF]::new(5,0,379,108),$fmt)
 $bmp.Save((Join-Path $pwd "tag$($i+1).png"),[Drawing.Imaging.ImageFormat]::Png)
 $brush.Dispose();$bar.Dispose();$fmt.Dispose();$font.Dispose();$g.Dispose();$bmp.Dispose()
}
