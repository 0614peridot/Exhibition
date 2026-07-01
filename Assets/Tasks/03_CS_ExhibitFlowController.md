# 03. CS_ExhibitFlowController

## 목적
로비부터 4관, 출구까지의 고정 관람 순서와 대표 작품 완료 상태, 다음 목적지 계산을 관리한다.

## 담당 클래스
- `CS_ExhibitFlowController : MonoBehaviour`

## 선행 조건
- `CS_ExhibitSpot`이 대표 작품과 구역 정보를 담고 있어야 한다.
- 씬에 Flow 전용 매니저 오브젝트를 하나 만든다.

## 구현 범위
- 현재 관람 구역 인덱스 관리
- 대표 작품 완료 상태 기록
- 다음 이동 가능 구역 판정
- `Q` 안내용 현재 목표 spot 계산
- 전시 완료 여부 판정
- 재관람 시 상태 초기화

## 구현 순서
1. 씬 매니저 오브젝트에 붙일 `CS_ExhibitFlowController`를 만든다.
2. 구역 순서를 로비 -> 1관 -> 2관 -> 3관 -> 4관 -> 출구로 고정 정의한다.
3. 대표 작품 spot 목록과 출구 spot 참조를 Inspector로 받는다.
4. `MarkSpotCompleted(string spotId)`와 `IsSpotCompleted(string spotId)`를 만든다.
5. 각 구역의 대표 작품 완료 시 다음 구역 해금 상태를 갱신한다.
6. `GetCurrentObjectiveSpot()`로 `Q` 안내와 UI 문구가 공통 사용하도록 한다.
7. 모든 주요 작품 완료 후 출구 도달 시 엔딩 가능 상태를 반환한다.
8. 재시작용 `ResetProgress()`를 만든다.

## Inspector 연결
- 대표 작품 6점 또는 실제 프로토타입 대표 spot 목록 연결
- 출구 spot 연결
- 필요하면 구역별 목표 안내용 Transform 연결

## 다른 Task와 연결
- `CS_InteractionController`가 해설 완료 시 `MarkSpotCompleted`를 호출한다.
- `CS_MiniMapController`가 완료 여부와 현재 구역을 참조한다.
- `CS_ExhibitUIController`가 엔딩 카드 노출 가능 여부를 참조한다.
- 아직 Q 안내 이펙트 클래스가 없더라도 목표 Transform만 계산해 두고 느슨하게 연결한다.

## 완료 기준
- 대표 작품 완료 전에는 다음 진행 상태가 열리지 않는다.
- 모든 주요 작품 완료 후에만 엔딩 조건이 성립한다.
- 재시작 시 완료 상태와 현재 구역이 초기화된다.

## 미구현 유지
- 저장/로드, 분기형 전개, 자유 동선 해금은 넣지 않는다.
