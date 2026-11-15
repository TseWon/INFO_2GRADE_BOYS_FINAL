# 연구소 소품 1차 검증 — Batch 02

검증일: 2026-11-14

Unity용 소형 연구소 소품 8종을 Meshy Smart Topology로 생성하고 FBX/GLB를 내려받았다. GLB는 Blender 5.2.2에서 실제 크기로 정규화해 개별 GameReady `.blend`로 저장했다.

## 생성 설정

- 형상: Meshy T2 Smart Topology
- 이미지 기반 텍스처: Meshy N1 2K
- 출력: FBX + GLB
- 사용 크레딧: 총 120
- 원점: 바닥 기준

| 에셋 | 최종 Meshy 작업 ID | 면 수 | Blender 크기 (m) | 1차 판정 |
|---|---|---:|---|---|
| SampleVialRack | `01a1d95c-9b72-72a0-b016-123dc009b87d` | 13,431 | 0.35 × 0.178 × 0.039 | 통과. 빈 샘플 랙 형태이며 바이알은 별도 배치 권장 |
| LifeSupportHose | `01a1d95c-14b8-767b-8b4a-bc8681b825a8` | 16,694 | 1.50 × 1.166 × 0.294 | 통과. 연결부와 코일형 호스 실루엣 양호 |
| VisitorLogbook | `01a1d95c-23a1-75c6-990c-dd71e664abcb` | 8,844 | 0.30 × 0.009 × 0.214 | 조건부 통과. 책 형태는 양호하나 표지 글자는 근접 촬영에 부적합 |
| AccessBadgeTray | `01a1d95d-20bd-73f7-b07e-8290338315b1` | 8,875 | 0.35 × 0.299 × 0.192 | 통과. 6슬롯 금속 트레이 형태 |
| DeskPhone | `01a1d95c-3312-73de-80ed-0631a7b3583e` | 12,616 | 0.205 × 0.30 × 0.124 | 통과. 수화기·키패드·케이블 형태 양호 |
| LabStorageCanister | `01a1d95d-33f7-75a8-9c01-22f78d2ac083` | 13,161 | 0.56 × 0.468 × 0.60 | 통과. 금속 보관 용기와 잠금 구조 양호 |
| MicroscopeSlideBox | `01a1d95c-5182-7125-b71c-2c5ead6d5250` | 11,681 | 0.25 × 0.017 × 0.154 | 조건부 통과. 열린 케이스 형태이며 두께가 얇아 테이블 위 배치 권장 |
| CompactDataLogger | `01a1d95c-423d-77c3-aac9-7a22e09f0855` | 8,448 | 0.042 × 0.014 × 0.10 | 통과. LCD와 조작 버튼 표현 양호 |

## 저장 위치

- Unity용 FBX/GLB: `Assets/Meshy/LabPropsBatch02/<AssetName>/`
- Blender 검증본: `Assets/Blender/LabPropsBatch02/<AssetName>/<AssetName>_GameReady.blend`
- 전체 검증 장면: `Assets/Blender/LabPropsBatch02/LabPropsBatch02_Validation.blend`

## 배치 권장

- SoloScene2: 방문자 기록부, 출입증 트레이, 데스크 전화기, 데이터 로거
- SoloScene3: 샘플 랙, 슬라이드 박스, 보관 용기
- SoloScene4: 생명유지 호스, 보관 용기, 데이터 로거

## 참고 이미지 출처

- SampleVialRack: Chemglass vial rack product image
- LifeSupportHose: Yuxin Medical breathing circuit product image
- VisitorLogbook: Log Books Unlimited visitor log book product image
- DeskPhone: Panasonic KX-TS500 product image
- MicroscopeSlideBox: Fisher Scientific slide storage box product image
- CompactDataLogger: Elitech RC-5 product image
- AccessBadgeTray, LabStorageCanister: text-guided Smart Topology generation
