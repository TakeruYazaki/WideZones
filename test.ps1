Add-Type -AssemblyName System.Windows.Forms
Add-Type 'using System;using System.Runtime.InteropServices; public class BoundsCheck{[DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);[DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h,int n,[Out] int[] r,int size);}'
if ((Get-Content "$PSScriptRoot\layout.txt" -Raw).Trim() -ne '25,50') { throw 'Tests require the default 25,50 layout.' }
$oldDpi=[BoundsCheck]::SetThreadDpiAwarenessContext([IntPtr](-4))
try {
foreach ($screen in [System.Windows.Forms.Screen]::AllScreens) {
    $area=$screen.WorkingArea
    $wide=$screen.Bounds.Width -ge 2*$screen.Bounds.Height
    $positions=if ($wide) { 0.05,0.30,0.41,0.60,0.80 } else { 0.35 }
    foreach ($position in $positions) {
        $f=New-Object System.Windows.Forms.Form
        try {
            $f.Text='WideZones test'
            $f.StartPosition='Manual'
            $f.SetBounds(($area.Left+[int]($position*$area.Width)),($area.Top+100),[int]($area.Width*0.12),400)
            $f.Show()
            Start-Sleep -Milliseconds 230
            $before=New-Object int[] 4
            [void][BoundsCheck]::DwmGetWindowAttribute($f.Handle,9,$before,16)
            $f.WindowState='Maximized'
            for ($i=0;$i -lt 22;$i++) { [System.Windows.Forms.Application]::DoEvents(); Start-Sleep -Milliseconds 45 }
            $r=New-Object int[] 4
            [void][BoundsCheck]::DwmGetWindowAttribute($f.Handle,9,$r,16)
            "$($screen.DeviceName) $($before[0]) -> $($f.WindowState) $r"
            if (!$wide) {
                if ($f.WindowState -ne 'Maximized') { throw 'Standard monitor failed' }
                continue
            }
            $one=$area.Left+[math]::Floor($area.Width/4)
            $two=$area.Left+[math]::Floor(3*$area.Width/4)
            if ($position -lt 0.25) { $x=$area.Left; $end=$one }
            elseif ($position -gt 0.75) { $x=$two; $end=$area.Right }
            else { $x=[math]::Min([double]$before[0],($area.Right-($two-$one))); $end=$x+($two-$one) }
            if ($f.WindowState -ne 'Normal' -or $r[0] -ne $x -or $r[1] -ne $area.Top -or $r[2] -ne $end -or $r[3] -ne $area.Bottom) { throw 'Wide monitor failed' }
        } finally { $f.Dispose() }
    }
}

} finally { [void][BoundsCheck]::SetThreadDpiAwarenessContext($oldDpi) }
