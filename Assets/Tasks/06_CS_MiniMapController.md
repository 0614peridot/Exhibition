# 06. CS_MiniMapController

## 목적
오른쪽 하단 2D 미니맵에 플레이어 위치, 현재 구역, 작품 dot, 완료 색상 변화를 표시한다.

## 담당 클래스
- `CS_MiniMapController : MonoBehaviour`

## 선행 조건
- `CS_ExhibitSpot`에 미니맵용 기준 위치가 입력되어 있어야 한다.
- `CS_ExhibitFlowController`가 작품 완료 상태를 반환할 수 있어야 한다.
- 미니맵 UI 루트와 dot 프리팹이 준비되어 있어야 한다.

## 구현 범위
- 플레이어 월드 위치를 미니맵 좌표로 변환
- 작품 dot 생성 및 위치 갱신
- 미완료/완료 색상 구분
- 현재 구역 하이라이트 또는 라벨 표시

## 구현 순서
1. `CS_MiniMapController`를 만들고 미니맵 Rect 영역 기준값을 정한다.
2. 플레이어 Transform과 spot 목록, dot 프리팹을 받는다.
3. spot별 dot를 생성하고, 월드 좌표를 2D 좌표로 단순 변환한다.
4. 현재 플레이어 마커를 프레임마다 갱신한다.
5. `CS_ExhibitFlowController.IsSpotCompleted` 결과에 따라 dot 색을 바꾼다.
6. 현재 구역 표시를 간단한 라벨 또는 색 강조 중 하나로 처리한다.

## Inspector 연결
- 미니맵 루트 `RectTransform`
- 플레이어 마커, dot 프리팹, 미완료/완료 색상
- `CS_ExhibitFlowController`와 플레이어 Transform 연결

## 다른 Task와 연결
- 진행 상태 변경 직후 즉시 색상 갱신이 되도록 Flow 참조를 사용한다.
- `Q` 유도선은 미니맵과 분리하고, 여기서는 상시 위치 정보만 책임진다.

## 완료 기준
- 플레이어 위치와 작품 dot가 미니맵에서 대략 맞는 위치에 보인다.
- 해설 완료 후 dot 색이 즉시 바뀐다.
- 현재 관람 구역을 최소한의 시각 신호로 구분할 수 있다.

## 미구현 유지
- 회전형 미니맵, 줌, 경로 탐색선 자동 생성은 넣지 않는다.
