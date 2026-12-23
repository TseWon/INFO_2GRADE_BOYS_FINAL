param([string]$name)
$ErrorActionPreference="Stop"
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.IO.Compression
$dir=(Resolve-Path "Builds/$name").Path
$zip="$pwd\Builds\$name-WiFi.zip"
$z=[IO.Compression.ZipFile]::Open($zip,'Create')
try{
 foreach($f in (Get-ChildItem $dir -Recurse -File)){
 if($f.FullName -match 'DoNotShip|DontShipItWithYourGame'){continue}
 $entry=$name+$f.FullName.Substring($dir.Length).Replace('\','/')
 [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z,$f.FullName,$entry,'NoCompression')
 }
 [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z,"$pwd\artifacts\BoothGuide.txt","$name/README.txt")
}finally{$z.Dispose()}
$r=[IO.Compression.ZipFile]::OpenRead($zip)
try{if(!$r.GetEntry("$name/$name.exe") -or !$r.GetEntry("$name/UnityPlayer.dll")){throw 'invalid archive'}; $r.Entries.Count; (Get-Item $zip).Length}finally{$r.Dispose()}

