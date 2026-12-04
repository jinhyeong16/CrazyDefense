$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
public static class SpriteBounds {
 public static double[] Feet(Bitmap b) {
  int l=(int)(b.Width*0.35),r=(int)(b.Width*0.65),d=0,fl=r,fr=l;
  for(int y=0;y<b.Height;y++)for(int x=l;x<=r;x++)if(b.GetPixel(x,y).A>128)d=Math.Max(d,y);
  for(int y=Math.Max(0,d-12);y<=d;y++)for(int x=l;x<=r;x++)if(b.GetPixel(x,y).A>128){fl=Math.Min(fl,x);fr=Math.Max(fr,x);}
  return new double[]{(fl+fr)/2.0,d+1};
 }
 public static int[] Find(Bitmap b) {
  int l=b.Width,t=b.Height,r=0,d=0;
  for(int y=0;y<b.Height;y++) for(int x=0;x<b.Width;x++)
   if(b.GetPixel(x,y).A>128){l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);d=Math.Max(d,y);}
  int fl=b.Width,fr=0;
  for(int y=Math.Max(t,d-12);y<=d;y++)for(int x=l;x<=r;x++)
   if(b.GetPixel(x,y).A>80){fl=Math.Min(fl,x);fr=Math.Max(fr,x);}
  return new int[]{l,t,r,d,fl,fr};
 }
}
'@
$root = $PSScriptRoot
$assets = Get-Content (Join-Path $root 'generation-final.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$tierOrder=@{'일반'=0;'희귀'=1;'영웅'=2;'전설'=3;'신화'=4}
$assets=$assets | Sort-Object @{Expression={$tierOrder[$_.tier]}},name
$out = Join-Path $root 'UnityPackage/Assets/CrazyDefenseHeroes256'
New-Item -ItemType Directory -Force $out | Out-Null
$records = @()
foreach ($a in $assets) {
  $src = [System.Drawing.Bitmap]::new($a.path)
  if($src.GetPixel(0,0).A -gt 24 -or $src.GetPixel(($src.Width-1),($src.Height-1)).A -gt 24){throw "Nontransparent source: $($a.name)"}
  $bounds=[SpriteBounds]::Find($src)
  $left,$top,$right,$bottom,$fl,$fr=$bounds
  $anchor=($fl+$fr)/2.0
  $footY=$bottom+1
  if($a.name -eq ([string][char]0x0033+[char]0xB300+'1000')){$feet=[SpriteBounds]::Feet($src);$anchor=$feet[0];$footY=$feet[1]}
  $half=[Math]::Max($anchor-$left,$right-$anchor)
  $scale=[Math]::Min(208.0/($bottom-$top+1),112.0/[Math]::Max(1,$half))
  if($bottom -gt $footY){$scale=[Math]::Min($scale,12.0/($bottom-$footY))}
  $dst=[System.Drawing.Bitmap]::new(256,256,[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $g=[System.Drawing.Graphics]::FromImage($dst)
  $g.Clear([System.Drawing.Color]::Transparent)
  $g.InterpolationMode=[System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
  $g.CompositingMode=[System.Drawing.Drawing2D.CompositingMode]::SourceCopy
  $rect=[System.Drawing.RectangleF]::new([single](128-$anchor*$scale),[single](240-$footY*$scale),[single]($src.Width*$scale),[single]($src.Height*$scale))
  $g.DrawImage($src,$rect)
  $dir=Join-Path $out $a.tier
  New-Item -ItemType Directory -Force $dir | Out-Null
  $file=Join-Path $dir ($a.name+'.png')
  $dst.Save($file,[System.Drawing.Imaging.ImageFormat]::Png)
  $g.Dispose();$src.Dispose();$dst.Dispose()
  $guid=[guid]::NewGuid().ToString('N')
  @"
fileFormatVersion: 2
guid: $guid
TextureImporter:
  serializedVersion: 13
  mipmaps:
    enableMipMap: 0
  isReadable: 0
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  maxTextureSize: 256
  textureCompression: 0
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 9
  spritePivot: {x: 0.5, y: 0.0625}
  spritePixelsToUnits: 256
  alphaUsage: 1
  alphaIsTransparency: 1
  textureType: 8
  textureShape: 1
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    bones: []
    spriteID: $([guid]::NewGuid().ToString('N'))
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
  userData:
  assetBundleName:
  assetBundleVariant:
"@ | Set-Content ($file+'.meta') -Encoding UTF8
  $records += [pscustomobject]@{name=$a.name;tier=$a.tier;file=($a.tier+'/'+$a.name+'.png');width=256;height=256;pivotX=0.5;pivotY=0.0625;pixelsPerUnit=256;source=$a.path}
}
$records | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $root 'UnityPackage/manifest.json') -Encoding UTF8
$sheet=[System.Drawing.Bitmap]::new(1008,([int][Math]::Ceiling($records.Count/7.0)*168))
$sg=[System.Drawing.Graphics]::FromImage($sheet)
$sg.Clear([System.Drawing.ColorTranslator]::FromHtml('#b6c8bf'))
$font=[System.Drawing.Font]::new('Malgun Gothic',10)
$brush=[System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(30,35,33))
$index=0
foreach($r in $records){
  $img=[System.Drawing.Bitmap]::new((Join-Path $out $r.file))
  $cx=($index%7)*144; $cy=[Math]::Floor($index/7)*168
  $sg.DrawImage($img,[int]($cx+8),[int]($cy),112,112)
  $sg.DrawImage($img,[int]($cx+88),[int]($cy+90),48,48)
  $sg.DrawString(($r.tier+' / '+$r.name),$font,$brush,[single]($cx+4),[single]($cy+140))
  $img.Dispose();$index++
}
$sheet.Save((Join-Path $root 'UnityPackage/Preview.png'),[System.Drawing.Imaging.ImageFormat]::Png)
$sg.Dispose();$sheet.Dispose();$font.Dispose();$brush.Dispose()
Copy-Item (Join-Path $root 'generation-final.json') (Join-Path $root 'UnityPackage/prompts.json')
@'
CrazyDefense Heroes 256 / v1
51 original single-frame idle sprites. Transparent RGBA PNG, 256 x 256.
Copy the Assets folder into your Unity project, preserving .meta files.
Single Sprite / Full Rect / Bilinear / Clamp / no mipmaps / no compression.
Pivot: custom (0.5, 0.0625), pixel position (128,16) from bottom left.
Feet baseline: y=240 from top. 16px transparent space below feet.
PPU: 256. Max silhouette height 208px; wide silhouettes fit 224px width.
Same scale policy across cast; deliberately different character proportions retained.
One idle pose per character; no animation or directional views.
AI-generated with built-in image generation; prompts included in prompts.json.
'@ | Set-Content (Join-Path $root 'UnityPackage/README.txt') -Encoding UTF8
Compress-Archive -Path (Join-Path $root 'UnityPackage/*') -DestinationPath (Join-Path $root 'CrazyDefense_Heroes_256_v1.zip') -Force
Write-Output "Packaged $($records.Count) sprites"



