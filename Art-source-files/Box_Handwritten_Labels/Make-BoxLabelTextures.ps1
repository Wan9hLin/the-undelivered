<#
Make-BoxLabelTextures.ps1
=========================
Generates extra handwritten-label atlas textures for the sorting-basket notes
(Prop_Note_* meshes in Assets/PostalOfficeART/Models/boxnote.fbx), in the same
style as Assets/PostalOfficeART/Textures/Box_Handwritten_Labels.png.

What was measured from the original (read-only):
  * 2048 x 1024, paper #EADAB5, ink #30251D, brown tape strip from x = 2000.
  * Font: Segoe Print Bold (ships with Windows), ~110 px, slight right slant,
    ~0.75 px extra letter spacing.
  * Four row slots, each 224 px tall, one per note mesh. Each mesh's front
    face maps to u = 0 .. width, with the tape piece over the first ~35 px:
        Prop_Note_deliverable     rows  16..240   width 757 px
        Prop_Note_hold            rows 272..496   width 394 px
        Prop_Note_return          rows 528..752   width 525 px
        Prop_Note_undeliverable   rows 784..1008  width 904 px

Each generated texture keeps that layout and writes the SAME word into all
four slots, shrunk only where it would not fit. So the texture works on any
of the four note meshes without touching UVs; pick the mesh whose width suits
the word (the script prints the scale used per slot).

Usage:
  .\Make-BoxLabelTextures.ps1                       # "Worth Delivering" and "Later" into the Textures folder
  .\Make-BoxLabelTextures.ps1 -Words "priority"     # any other word
  .\Make-BoxLabelTextures.ps1 -SelfTest             # re-draw the original four words and compare with the source

Only writes <OutDir>\<Prefix><Word without spaces>.png (overwrites its own
earlier output). Never modifies the source texture.
#>
param(
    [string]$Source = "D:\p4\depot\etc\projects\2026_semester_3\Im_Possible\I'mPossible\Assets\PostalOfficeART\Textures\Box_Handwritten_Labels.png",
    [string]$OutDir = "D:\p4\depot\etc\projects\2026_semester_3\Im_Possible\I'mPossible\Assets\PostalOfficeART\Textures",
    [string[]]$Words = @("Worth Delivering", "Later"),
    [string]$Prefix = "Box_Handwritten_Labels_",
    [switch]$SelfTest,
    [string]$SelfTestOut = ""
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

if (-not ("BoxLabelGen" -as [type])) {
    Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

public static class BoxLabelGen
{
    // Per-character advance widths (pixels), measured at 16x for precision.
    public static float[] Advances(string text, FontFamily fam, FontStyle style, float px)
    {
        var res = new float[text.Length];
        using (var bmp = new Bitmap(8, 8))
        using (var g = Graphics.FromImage(bmp))
        using (var f = new Font(fam, px * 16f, style, GraphicsUnit.Pixel))
        using (var fmt = (StringFormat)StringFormat.GenericTypographic.Clone())
        {
            fmt.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            for (int i = 0; i < text.Length; i++)
                res[i] = g.MeasureString(text[i].ToString(), f, new PointF(0, 0), fmt).Width / 16f;
        }
        return res;
    }

    // Glyph outlines with the pen at x = 0 and the baseline at y = 0 (y grows down).
    // shear = tan(slant) leaning right; tracking = extra pixels after each character.
    public static GraphicsPath BuildPath(string text, FontFamily fam, FontStyle style, float px, float shear, float tracking)
    {
        float ascent = px * fam.GetCellAscent(style) / fam.GetEmHeight(style);
        var adv = Advances(text, fam, style, px);
        var path = new GraphicsPath(FillMode.Winding);
        float x = 0;
        using (var fmt = (StringFormat)StringFormat.GenericTypographic.Clone())
        {
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] != ' ')
                    path.AddString(text[i].ToString(), fam, (int)style, px, new PointF(x, -ascent), fmt);
                x += adv[i] + tracking;
            }
        }
        if (shear != 0f)
            using (var m = new Matrix(1f, 0f, -shear, 1f, 0f, 0f))
                path.Transform(m);
        return path;
    }

    public static void Fill(Bitmap bmp, GraphicsPath path, float dx, float dy, Color color)
    {
        using (var g = Graphics.FromImage(bmp))
        using (var b = new SolidBrush(color))
        using (var p2 = (GraphicsPath)path.Clone())
        using (var m = new Matrix(1f, 0f, 0f, 1f, dx, dy))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            p2.Transform(m);
            g.FillPath(b, p2);
        }
    }

    static byte[] Pixels(Bitmap bmp, out int stride)
    {
        var data = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var bytes = new byte[data.Stride * bmp.Height];
        Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
        stride = data.Stride;
        bmp.UnlockBits(data);
        return bytes;
    }

    // Box of dark pixels (R+G+B below threshold) in a region: {x0, y0, x1, y1}.
    public static int[] DarkBox(Bitmap bmp, int x0, int y0, int x1, int y1, int threshold)
    {
        int stride; var px = Pixels(bmp, out stride);
        int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                int i = y * stride + x * 4;
                if (px[i] + px[i + 1] + px[i + 2] < threshold)
                {
                    if (x < minX) minX = x; if (x > maxX) maxX = x;
                    if (y < minY) minY = y; if (y > maxY) maxY = y;
                }
            }
        return new[] { minX, minY, maxX, maxY };
    }

    // Intersection-over-union of the dark masks of two same-size bitmaps in a region.
    public static double IoU(Bitmap a, Bitmap b, int x0, int y0, int x1, int y1, int threshold)
    {
        int sa, sb; var pa = Pixels(a, out sa); var pb = Pixels(b, out sb);
        long inter = 0, uni = 0;
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                int ia = y * sa + x * 4, ib = y * sb + x * 4;
                bool da = pa[ia] + pa[ia + 1] + pa[ia + 2] < threshold;
                bool db = pb[ib] + pb[ib + 1] + pb[ib + 2] < threshold;
                if (da && db) inter++;
                if (da || db) uni++;
            }
        return uni == 0 ? 0 : (double)inter / uni;
    }
}
"@
}

# ---- style measured from the original atlas ------------------------------
$FontFamilyName = "Segoe Print"
$FontStyle = [System.Drawing.FontStyle]::Bold
$FontPx    = 110.25     # em size in pixels at full size
$Shear     = 0.05       # tan(slant)
$Tracking  = 0.75       # extra px after each character at full size
$Ink       = [System.Drawing.Color]::FromArgb(0x30, 0x25, 0x1D)
$Paper     = [System.Drawing.Color]::FromArgb(0xEA, 0xDA, 0xB5)
$AtlasW = 2048; $AtlasH = 1024
$RowH = 224
$Slots = @(
    @{ Mesh = "Prop_Note_deliverable";   Top = 16;  Width = 757; Word = "deliverable" },
    @{ Mesh = "Prop_Note_hold";          Top = 272; Width = 394; Word = "hold" },
    @{ Mesh = "Prop_Note_return";        Top = 528; Width = 525; Word = "return" },
    @{ Mesh = "Prop_Note_undeliverable"; Top = 784; Width = 904; Word = "undeliverable" }
)
$TapeW      = 35    # tape piece covers the first 35 px of every slot
$InkLeftMin = 93    # where the original handwriting starts
$RightMargin = 70   # smallest right margin in the original
$LeftBias   = 8     # originals sit ~8 px left of centre between tape and edge
$InkBottom  = 160   # row-relative bottom edge of the original letters
$StripFromX = 1990  # columns copied from the source (tape colour strip + its soft edge)

$fam = New-Object System.Drawing.FontFamily($FontFamilyName)
$src = New-Object System.Drawing.Bitmap($Source)
if ($src.Width -ne $AtlasW -or $src.Height -ne $AtlasH) { throw "Unexpected source size $($src.Width)x$($src.Height)" }

# vertical reference: the band (ascender top .. letter bottom) of the original text
$refPath = [BoxLabelGen]::BuildPath("deliverable", $fam, $FontStyle, $FontPx, $Shear, $Tracking)
$refB = $refPath.GetBounds()
$BandCentre = $InkBottom - $refB.Height / 2.0             # row-relative
$BandMid    = ($refB.Top + $refB.Bottom) / 2.0            # relative to the baseline (negative)
$PenX       = $InkLeftMin - $refB.Left                    # the original starts every word at one pen position
$refPath.Dispose()

function New-Atlas([string[]]$RowWords, [switch]$OriginalPlacement) {
    $bmp = New-Object System.Drawing.Bitmap($AtlasW, $AtlasH, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.Clear($Paper)
    $strip = New-Object System.Drawing.Rectangle($StripFromX, 0, ($AtlasW - $StripFromX), $AtlasH)
    $g.DrawImage($src, $strip, $strip, [System.Drawing.GraphicsUnit]::Pixel)
    $g.Dispose()
    $report = @()
    for ($i = 0; $i -lt $Slots.Count; $i++) {
        $slot = $Slots[$i]; $word = $RowWords[$i]
        $full = [BoxLabelGen]::BuildPath($word, $fam, $FontStyle, $FontPx, $Shear, $Tracking)
        $fw = $full.GetBounds().Width
        $full.Dispose()
        $avail = $slot.Width - $InkLeftMin - $RightMargin
        $s = [Math]::Min(1.0, $avail / $fw)
        if ($OriginalPlacement) { $s = 1.0 }
        $path = [BoxLabelGen]::BuildPath($word, $fam, $FontStyle, [single]($FontPx * $s), $Shear, [single]($Tracking * $s))
        $b = $path.GetBounds()
        if ($OriginalPlacement) { $inkLeft = $PenX + $b.Left }
        else { $inkLeft = [Math]::Max($InkLeftMin, ($TapeW + $slot.Width - $b.Width) / 2.0 - $LeftBias) }
        $baseline = $slot.Top + $BandCentre - $s * $BandMid
        [BoxLabelGen]::Fill($bmp, $path, [single]($inkLeft - $b.Left), [single]$baseline, $Ink)
        $report += [pscustomobject]@{
            Mesh = $slot.Mesh; Word = $word; Scale = [Math]::Round($s, 3); FontPx = [Math]::Round($FontPx * $s, 1)
            InkX = "{0:F0}..{1:F0}" -f $inkLeft, ($inkLeft + $b.Width); SlotWidth = $slot.Width
            RightMargin = [Math]::Round($slot.Width - ($inkLeft + $b.Width), 0)
            InkY = "{0:F0}..{1:F0}" -f ($baseline + $b.Top - $slot.Top), ($baseline + $b.Bottom - $slot.Top)
        }
        $path.Dispose()
    }
    return @{ Bitmap = $bmp; Report = $report }
}

if ($SelfTest) {
    # Re-draw the original words where the original has them and compare ink masks.
    $r = New-Atlas -RowWords ($Slots | ForEach-Object { $_.Word }) -OriginalPlacement
    "Self test: original words re-drawn with the measured style"
    foreach ($slot in $Slots) {
        $o = [BoxLabelGen]::DarkBox($src, 0, $slot.Top, $StripFromX, $slot.Top + $RowH, 330)
        $n = [BoxLabelGen]::DarkBox($r.Bitmap, 0, $slot.Top, $StripFromX, $slot.Top + $RowH, 330)
        $iou = [BoxLabelGen]::IoU($src, $r.Bitmap, 0, $slot.Top, $StripFromX, $slot.Top + $RowH, 330)
        "  {0,-14} original ink x {1}..{2} y {3}..{4} | re-drawn x {5}..{6} y {7}..{8} | overlap IoU {9:F3}" -f `
            $slot.Word, $o[0], $o[2], $o[1], $o[3], $n[0], $n[2], $n[1], $n[3], $iou
    }
    if ($SelfTestOut) { $r.Bitmap.Save($SelfTestOut, [System.Drawing.Imaging.ImageFormat]::Png); "  saved $SelfTestOut" }
    $r.Bitmap.Dispose()
}
else {
    foreach ($w in $Words) {
        $r = New-Atlas -RowWords @($w, $w, $w, $w)
        $out = Join-Path $OutDir ($Prefix + ($w -replace '[^A-Za-z0-9]', '') + ".png")
        $r.Bitmap.Save($out, [System.Drawing.Imaging.ImageFormat]::Png)
        $r.Bitmap.Dispose()
        "WROTE $out"
        $r.Report | Format-Table Mesh, Scale, FontPx, InkX, SlotWidth, RightMargin, InkY -AutoSize | Out-String -Width 200
    }
}
$src.Dispose()
