# 04. CS_InteractionController

## 목적
플레이어 정면 대상 감지와 `E`/`Tab`/`Q` 입력 분기를 담당하고, 작품 상세 보기와 큐레이터 해설 시작 요청을 연결한다.

## 담당 클래스
- `CS_InteractionController : MonoBehaviour`

## 선행 조건
- `CS_PlayerController`, `CS_ExhibitSpot`, `CS_ExhibitFlowController`가 기본 동작해야 한다.
- 작품 패널과 큐레이터 포커스 대상에 Collider가 준비되어 있어야 한다.

## 구현 범위
- 정면 Raycast 또는 짧은 전방 감지
- 작품/큐레이터/출구 대상 판별
- 상호작용 가능 안내 문구 표시 요청
- `E` 입력 시 작품 상세 또는 해설 시작 분기
- `Tab` 입력 시 현재 구역 지정 비교 패널 열기 요청
- `Q` 입력 시 다음 목적지 안내 요청

## 구현 순서
1. 플레이어에 붙일 `CS_InteractionController`를 만든다.
2. 카메라 기준 전방 Raycast로 `CS_ExhibitSpot`을 찾는 함수를 만든다.
3. 현재 조준 대상이 바뀌면 UI에 안내 문구를 요청한다.
4. `E` 입력 시 대상 `spotType`에 따라 상세 패널 또는 해설 재생을 분기한다.
5. 해설 완료 시 `CS_ExhibitFlowController.MarkSpotCompleted`를 호출한다.
6. `Tab` 입력 시 현재 구역의 고정 비교 대상을 찾아 비교 표시를 요청한다.
7. `Q` 입력 시 현재 목표 spot이나 목표 위치를 받아 유도 요청을 보낸다.

## Inspector 연결
- `playerCamera` 연결
- 감지 거리, 레이어 마스크, 안내 문구 문자열 연결
- `CS_ExhibitFlowController`, `CS_ExhibitUIController` 참조 연결

## 다른 Task와 연결
- UI가 아직 완성되지 않았으면 `Debug.Log`로 요청 흐름만 먼저 검증한다.
- 비교 패널은 현재 구역의 대표 spot 2개만 고정 사용한다.
- `Q` 유도 이펙트는 별도 클래스 없이 Flow/UI로만 연결해 둔다.

## 완료 기준
- 작품 앞에서 `E` 안내가 보이고 입력 시 올바른 동작으로 분기한다.
- `Tab`은 현재 구역 비교만 연다.
- `Q`는 현재 목표 기준으로 안내 요청을 발생시킨다.

## 미구현 유지
- 자유 비교 조합, 복잡한 큐 시스템, 멀티 선택 로직은 추가하지 않는다.
