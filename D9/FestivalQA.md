# HOLLOW CREEK | 현장 검수

## 실행

HollowCreek.exe와 데이터 폴더, UnityPlayer.dll, MonoBleedingEdge를 함께 유지한다.
처음에는 실행을 한 번만 한다. 창 제목은 Team_Project다. 프로세스가 남아 있으면 중복 실행하지 않고 창이 준비되는 시간을 잰다.
창이 계속 보이지 않으면 해당 프로세스가 종료된 것을 확인한 후 빌드 폴더에서 아래 명령으로 비교한다.

~~~powershell
.\HollowCreek.exe -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -monitor 1 -logFile "$env:TEMP\HollowCreek-window.log"
~~~

기본 로그는 %USERPROFILE%\AppData\LocalLow\DefaultCompany\Team_Project\Player.log에 있다. 다음 실행 전 복사한다.
기본 실행과 창 모드 실행을 구분해 기록한다. 정상 실행과 엔딩 도달은 따로 판정한다.

## 진행자 전용

직접 완주와 사망 후 복구를 먼저 확인한다. 다음 참가자에게 이전 체크포인트가 노출되는지 살핀다.
첫 참가자에게 조작이나 해답을 알려주지 않는다. 중단을 원하면 즉시 종료하고 도움을 준 경우 시점과 이유를 기록한다.
시간은 첫 조작부터 엔딩까지 측정한다. 목표는 7~10분이다. 아래 빈칸은 NOT TESTED로 취급한다.

|번호|빌드|시간|완주|처음 막힌 구간과 행동|도움 시점|조작·퍼즐 설명|괴물·추격 반응|밝기·팔·손전등 불편|재플레이 의향|
|---|---|---|---|---|---|---|---|---|---|
|01||||||||||
|02||||||||||
|03||||||||||
|04||||||||||
|05||||||||||

세부 진행은 Playtest.md에 기록한다. 개발자가 규칙만 다시 검사할 때는 새 PowerShell 프로세스에서 아래 명령을 사용한다. 씬 이동, 충돌, 저장, 렌더링은 검사하지 않는다.

~~~powershell
pwsh -NoProfile -File D9/CheckPlayer.ps1 -Folder ../Builds/HollowQA01
~~~
