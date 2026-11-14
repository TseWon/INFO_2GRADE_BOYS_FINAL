# 멀티게임 추격전 확장

적용: Assets/Scene/MultiScene1.unity 및 FacilityEscapePrototype.prefab.

- A 전원: 첫 구역 왼쪽 배전반. B 전원: 두 번째 회전 구역 왼쪽 배전반.
- 양쪽 전원 복구 후 기존 A/B 철문 스위치를 동시에 2초 유지.
- 소음 장치 2개: 누구나 각 1회 사용, 5초 동안 추격 감속 및 철문 파괴 진행 정지. 효과가 겹칠 때 두 번째 장치를 낭비하지 않음.
- 3개 설비 장애물과 양쪽 우회로, 유도선 및 역할 안내 표지 추가.
- 살인마는 12초 뒤 출발. 9초 주기로 일반 추격 → 돌진 예고 → 돌진 → 회복.
- 닫힌 철문 앞에서 7초 동안 타격 후 강제 개방. 소리·문 떨림·HUD 경고로 예고.
- 제한 시간 120초. 기존 발판, 담장, 밧줄 및 2인 최종 탈출 유지.
- 새로운 상태는 기존 호스트 스냅샷으로 전달. 프로토콜 버전 6으로 변경하여 구버전과 혼합 접속 방지.

검증:
- Unity 6000.4.8f1 컴파일 성공.
- 캠페인 규칙 53개 + 기존 규칙/GPU 흑백 효과 43개 통과.
- 최종 플레이 검증 110개 통과: 프레임 진행, 실제 타깃 raycast, 역할별 전원, 소음 장치, 양쪽 통로 충돌 검사, 실시간 철문, 담장/밧줄, 두 사람 탈출.
- 실제 살인마 접촉 실패 판정 통과.
- 콘솔 오류 0개.
- 상태 직렬화 및 재시작 초기화 검증 포함.
- LAN 검증 스크립트를 갱신했으나 실제 두 프로세스/두 PC 네트워크 테스트 및 실행 파일 재빌드는 이번 작업에서 수행하지 않음.

검증 재실행:
unity command eval 'return FacilityEscape.Editor.MultiEscapeCampaignChecks.Run();'
MultiScene1을 Play 모드로 실행한 후:
unity command run_script --file AgentScripts/VerifyExpandedChase.cs --entry VerifyExpandedChase.Run

씬 생성 스크립트 ExpandMultiChase는 중복 생성 방지를 위해 이미 확장된 씬에서는 실행을 거부함.