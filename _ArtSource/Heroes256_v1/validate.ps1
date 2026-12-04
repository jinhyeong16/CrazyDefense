$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$root=$PSScriptRoot
$dir=Join-Path $root 'UnityPackage/Assets/CrazyDefenseHeroes256'
$expected=Get-ChildItem 'C:/Project/Obsidian_Repo/CrazyDefense/기획/영웅' -Recurse -Filter *.md
$pngs=Get-ChildItem $dir -Recurse -Filter *.png
if($pngs.Count -ne $expected.Count){throw "Count mismatch $($pngs.Count) / $($expected.Count)"}
foreach($e in $expected){if(!(Test-Path (Join-Path $dir ($e.Directory.Name+'/'+$e.BaseName+'.png')))){throw "Missing $($e.BaseName)"}}
$report=@()
foreach($f in $pngs){
 $b=[System.Drawing.Bitmap]::new($f.FullName)
 if($b.Width -ne 256 -or $b.Height -ne 256){throw "Size: $f"}
 if($b.GetPixel(0,0).A -ne 0 -or $b.GetPixel(255,255).A -ne 0){throw "Corner alpha: $f"}
 $edgeMax=0
 for($i=0;$i -lt 256;$i++){$edgeMax=[Math]::Max($edgeMax,$b.GetPixel($i,0).A);$edgeMax=[Math]::Max($edgeMax,$b.GetPixel($i,255).A);$edgeMax=[Math]::Max($edgeMax,$b.GetPixel(0,$i).A);$edgeMax=[Math]::Max($edgeMax,$b.GetPixel(255,$i).A)}
 if($edgeMax -gt 24){throw "Clipped sprite: $f"}
 $meta=Get-Content ($f.FullName+'.meta') -Raw -Encoding UTF8
 if(!$meta.Contains('spritePivot: {x: 0.5, y: 0.0625}') -or !$meta.Contains('spritePixelsToUnits: 256')){throw "Import settings: $f"}
 $report += [pscustomobject]@{name=$f.BaseName;size='256x256';transparentCorners=$true;noClippedEdges=$true;pivot='0.5,0.0625';PPU=256}
 $b.Dispose()
}
$report | ConvertTo-Json | Set-Content (Join-Path $root 'validation.json') -Encoding UTF8
Write-Output "PASS: $($report.Count) names, dimensions, transparent corners, unclipped edges, matching pivots and PPU"

