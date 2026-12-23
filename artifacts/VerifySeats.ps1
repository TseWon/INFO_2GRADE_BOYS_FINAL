$ErrorActionPreference='Stop'
$exe=(Resolve-Path 'Builds/TwoSeatCheck/TwoSeatCheck.exe').Path
$dir=(Resolve-Path 'artifacts').Path+'\lan'+(Get-Date -Format HHmmss)
New-Item -ItemType Directory -Path $dir | Out-Null
$dir | Set-Content artifacts/lastLan.txt
function Start-Seat($seat){
 $p=Start-Process -FilePath $exe -WindowStyle Hidden -ArgumentList ('-batchmode -nographics -nosound -logFile "'+$dir+'\'+$seat+'.log" -escape-lan-probe "'+$dir+'\'+$seat+'.json"') -PassThru
 $p.Id | Set-Content "$dir\$seat.pid"
}
function Send-Seat($seat,$id,$action,$address=''){
 @{id=$id;action=$action;address=$address} | ConvertTo-Json -Compress | Set-Content "$dir\$seat.json.command.json" -Encoding utf8
}
function Read-Seat($seat){
 try {Get-Content "$dir\$seat.json" -Raw | ConvertFrom-Json} catch {}
}
function Wait-Seat($seat,$condition){
 for($i=0;$i -lt 240;$i++){
  $r=Read-Seat $seat
  if($r -and (& $condition $r)){return $r}
  Start-Sleep -Milliseconds 500
 }
 throw "$seat timeout"
}
function Show-Seats {
 foreach($seat in 'host','client'){
 $r=Wait-Seat $seat {param($x) $true}
 "$seat host=$($r.host) connected=$($r.connected) inputs=$($r.aInput)/$($r.bInput) round=$($r.state.round) stage=$($r.state.stage) elapsed=$($r.state.elapsed) seq=$($r.state.sequence) command=$($r.command)" | Tee-Object -FilePath "$dir\result.txt" -Append
 }
}
Start-Seat host
Start-Seat client
$null=Wait-Seat host {param($x) $true}
$null=Wait-Seat client {param($x) $true}
Send-Seat host 1 host
$h=Wait-Seat host {param($x) $x.host}
if($h.status -notmatch '(\d+\.\d+\.\d+\.\d+#\d{6})'){throw 'no invitation'}
Send-Seat client 1 join $Matches[1]
$null=Wait-Seat client {param($x) $x.connected}
$null=Wait-Seat host {param($x) $x.connected}
Show-Seats
Start-Sleep -Seconds 2
Send-Seat host 2 start
Start-Sleep -Seconds 3
Show-Seats
Start-Sleep -Seconds 10
Show-Seats

