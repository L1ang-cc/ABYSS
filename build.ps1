$ErrorActionPreference='Stop'
$fw=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs='WindowsBase','PresentationCore','PresentationFramework','UIAutomationClient','UIAutomationTypes' | ForEach-Object {"/r:$fw\WPF\$_.dll"}
& "$fw\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ "/win32icon:$PSScriptRoot\ChatGPT.ico" "/out:$PSScriptRoot\Abyss.exe" @refs "/r:$fw\System.Xaml.dll" "/r:$fw\System.Windows.Forms.dll" "/resource:$PSScriptRoot\mark.png,knot" "$PSScriptRoot\Rewind.cs" "$PSScriptRoot\Abyss.cs"
if($LASTEXITCODE){throw 'Build failed'}
