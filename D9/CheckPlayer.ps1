param([string]$Folder = 'WinTest')
$ErrorActionPreference = 'Stop'
$dir = (Resolve-Path (Join-Path $PSScriptRoot $Folder)).Path
$dll = Join-Path $dir 'HollowCreek_Data/Managed/Assembly-CSharp.dll'
$assembly = [Reflection.Assembly]::LoadFrom($dll)
$rules = $assembly.CreateInstance('HollowCreek.HollowCreekRules')
function Assert-Rule([bool]$ok, [string]$name) {
    if (!$ok) { throw "Rule failed: $name" }
    Write-Output "Rule verified: $name"
}
Assert-Rule (!$rules.UnlockEntrance('1953') -and $rules.ReadProfile() -and !$rules.UnlockEntrance('1952') -and $rules.UnlockEntrance('1953')) 'profile and code'
$rules.stage = 'Lift'
Assert-Rule ($rules.StartLift() -and $rules.ResolveRescue($false) -and $rules.route -eq 'Prison' -and $rules.OpenPassage('PUSH')) 'prison and wall'
$rules.stage = 'Search'
$board = $assembly.CreateInstance('HollowCreek.SlidingPuzzle',$false,[Reflection.BindingFlags]::Default,$null,@(19531224),$null,$null)
Assert-Rule (!$rules.SolveSliding($board.Tiles) -and !$board.Move(-1)) 'reject unfinished and invalid move'
# Regression fixture for the campaign seed. Indices refer to board cells, not tile labels.
Assert-Rule (($board.Tiles -join '') -eq '738605124') 'campaign starting layout'
$moves = 7,6,3,4,7,8,5,2,1,4,3,0,1,4,7,6,3,4,7,8,5,4,7,8
foreach ($i in $moves) { if (!$board.Move($i)) { throw 'Move rejected' } }
Assert-Rule ($rules.SolveSliding($board.Tiles) -and !$rules.TuneRadio('1224')) "slide $($board.Moves) moves and radio lock"
foreach ($i in 0..2) { $rules.ReadNote($i) }
Assert-Rule (!$rules.TuneRadio('1224')) 'first three notes insufficient'
$rules.ReadNote(3)
Assert-Rule (!$rules.TuneRadio('1111') -and $rules.TuneRadio('1224')) 'radio after note four'
$rules.stage = 'Chase'
Assert-Rule (!$rules.EnterVent() -and $rules.Seal() -and $rules.EnterVent() -and $rules.Escape() -and $rules.stage -eq 'Ending') 'seal vent ending'
