Add-Type -AssemblyName System.Windows.Forms
Add-Type 'using System;using System.Runtime.InteropServices; public class BoundsCheck{[DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h,int n,[Out] int[] r,int size);}'
foreach($x in 240,2100,4100){
$f=New-Object System.Windows.Forms.Form
$f.Text="WideZones test"
$f.StartPosition='Manual'
$f.SetBounds($x,350,600,400)
$f.Show()
Start-Sleep -Milliseconds 230
$f.WindowState='Maximized'
for($i=0;$i -lt 20;$i++){[System.Windows.Forms.Application]::DoEvents();Start-Sleep -Milliseconds 45}
$r=New-Object int[] 4
[void][BoundsCheck]::DwmGetWindowAttribute($f.Handle,9,$r,16)
"$x -> $($f.WindowState) $r"
$f.Dispose()
}
