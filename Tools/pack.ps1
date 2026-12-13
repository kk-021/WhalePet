# Concatenate the original PNG payloads. BinaryReader in Source/Art.cs reads this format.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$build = Join-Path $root 'Build'
[void][IO.Directory]::CreateDirectory($build)
$clips = [ordered]@{
    idle=48; walkL=16; walkR=16; turnL=10; turnR=10
    wave=32; hop=22; pat=26; twirl=38; doze=17; sleep=28; held=18; look=35
}
function Read-WhaleFrame {
    param([string]$Group,[string]$Name,[int]$Width,[int]$Height)
    $file = Join-Path $root "Assets\$Group\$Name.png"
    $data = [IO.File]::ReadAllBytes($file)
    if ($data.Length -gt 1000000 -or $data.Length -lt 33 -or
        [BitConverter]::ToUInt32($data,0) -ne 0x474E5089 -or
        [Net.IPAddress]::NetworkToHostOrder([BitConverter]::ToInt32($data,16)) -ne $Width -or
        [Net.IPAddress]::NetworkToHostOrder([BitConverter]::ToInt32($data,20)) -ne $Height -or
        $data[25] -ne 6) { throw "Invalid RGBA PNG in $Group/$Name" }
    return ,$data
}
function Write-WhaleFrame {
    param([IO.BinaryWriter]$Writer,[string]$Name,[byte[]]$Data)
    $key = [Text.Encoding]::ASCII.GetBytes($Name)
    $Writer.Write([byte]$key.Length)
    $Writer.Write($key)
    $Writer.Write([int]$Data.Length)
    $Writer.Write($Data)
}
$count = ($clips.Values | Measure-Object -Sum).Sum
$frames = [IO.BinaryWriter]::new([IO.File]::Create((Join-Path $build 'frames.bin')))
try {
    $frames.Write([Text.Encoding]::ASCII.GetBytes('TIDE'))
    $frames.Write([int]($count + 1))
    foreach ($clip in $clips.Keys) {
        for ($i=0; $i -lt $clips[$clip]; $i++) {
            $key = '{0}_{1:D2}' -f $clip,$i
            Write-WhaleFrame $frames $key (Read-WhaleFrame $clip $key 536 448)
        }
    }
    Write-WhaleFrame $frames 'star' (Read-WhaleFrame 'star' 'star' 160 160)
} finally { $frames.Dispose() }
$sizes = 16,24,32,48,64,256
$icon = [IO.BinaryWriter]::new([IO.File]::Create((Join-Path $build 'whale.ico')))
try {
    $icon.Write([uint16]0)
    $icon.Write([uint16]1)
    $icon.Write([uint16]$sizes.Count)
    $offset = 6 + $sizes.Count * 16
    $pngs = @{}
    foreach ($size in $sizes) {
        $pngs[$size] = Read-WhaleFrame 'icon' "face$size" $size $size
        $icon.Write([byte]($size % 256))
        $icon.Write([byte]($size % 256))
        $icon.Write([uint16]0)
        $icon.Write([uint16]1)
        $icon.Write([uint16]32)
        $icon.Write([int]$pngs[$size].Length)
        $icon.Write([int]$offset)
        $offset += $pngs[$size].Length
    }
    foreach ($size in $sizes) { $icon.Write([byte[]]$pngs[$size]) }
} finally { $icon.Dispose() }
Write-Output "Packed $count frames, a star and 6 icon sizes."
