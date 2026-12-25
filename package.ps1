param([string]$Output="$PSScriptRoot\dist",[string]$Wix="wix",[string]$MediaKit="")
$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
$dest=Join-Path $Output 'FengBox'
New-Item -ItemType Directory -Force $dest | Out-Null
dotnet publish FengBox.csproj -c Release --no-restore --no-self-contained -o $dest -p:DebugType=None
if ($LASTEXITCODE){throw 'Publish failed'}
Copy-Item notices $dest -Recurse -Force
Copy-Item README.md $dest -Force
if(Test-Path "$dest\ffmpeg.exe"){throw 'Use a fresh output directory, do not mix editions'}
Compress-Archive -LiteralPath $dest -DestinationPath "$Output\FengBox-Lite.zip" -Force
if(!$MediaKit){return}
foreach($name in "ffmpeg","ffprobe"){
  Copy-Item -LiteralPath "$MediaKit\bin\$name.exe" -Destination $dest
}
Copy-Item -LiteralPath "$MediaKit\LICENSE" -Destination "$dest\notices\FFmpeg-GPLv3.txt"
Copy-Item -LiteralPath "$MediaKit\README.txt" -Destination "$dest\notices\FFmpeg-build.txt"
Compress-Archive -LiteralPath $dest -DestinationPath "$Output\FengBox-Full.zip" -Force
$xml=@"
<Wix xmlns="http://wixtoolset.org/schemas/v4/wxs">
<Package Name="FengBox" Manufacturer="Feng" Version="1.1.0" UpgradeCode="CD32AB3D-CA21-4238-A8AA-DC29517ABD36" Scope="perUser">
<MajorUpgrade DowngradeErrorMessage="Please uninstall the newer version of FengBox first."/>
<MediaTemplate EmbedCab="yes"/>
<StandardDirectory Id="LocalAppDataFolder"><Directory Id="ProgramsDir" Name="Programs"><Directory Id="INSTALLFOLDER" Name="FengBox"><Directory Id="NOTICES" Name="notices"/></Directory></Directory></StandardDirectory>
<StandardDirectory Id="ProgramMenuFolder"/>
<Feature Id="Main" Title="FengBox">
"@
$i=0
foreach($f in (Get-ChildItem $dest -File -Recurse)){
 $i++
 $parent=if($f.Directory.Name -eq 'notices'){'NOTICES'}else{'INSTALLFOLDER'}
 $source=[Security.SecurityElement]::Escape($f.FullName)
 $extra=if($f.Name -eq 'FengBox.exe'){'<Shortcut Id="FengBoxStart" Name="FengBox" Directory="ProgramMenuFolder" WorkingDirectory="INSTALLFOLDER" Advertise="no"/>'}else{''}
 $cleanup=if($f.Name -eq 'FengBox.exe'){'<RemoveFolder Id="CleanApp" Directory="INSTALLFOLDER" On="uninstall"/><RemoveFolder Id="CleanNotes" Directory="NOTICES" On="uninstall"/><RemoveFolder Id="CleanPrograms" Directory="ProgramsDir" On="uninstall"/>'}else{''}
 $xml+='<Component Id="Part'+$i+'" Directory="'+$parent+'" Guid="'+([guid]::NewGuid())+'"><RegistryValue Root="HKCU" Key="Software\Feng\FengBox\Files" Name="Part'+$i+'" Type="integer" Value="1" KeyPath="yes"/><File Source="'+$source+'">'+$extra+'</File>'+$cleanup+'</Component>'
}
$xml+='</Feature></Package></Wix>'
$xml|Set-Content obj\app.wxs -Encoding utf8
& $Wix build obj\app.wxs -arch x64 -o "$Output\FengBox-Full-Setup.msi" -pdbtype none
if($LASTEXITCODE){throw 'MSI build failed'}

