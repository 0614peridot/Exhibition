# 05. CS_ExhibitUIController

## 목적
작품 상세 패널, 큐레이터 자막, 비교 패널, 엔딩 카드, 재관람 CTA를 한 곳에서 관리하는 전시 UI 컨트롤러를 만든다.

## 담당 클래스
- `CS_ExhibitUIController : MonoBehaviour`

## 선행 조건
- Canvas와 기본 패널 프리팹 또는 씬 UI 오브젝트가 준비되어 있어야 한다.
- `CS_PlayerController`, `CS_InteractionController`, `CS_ExhibitFlowController`와 연결 가능해야 한다.

## 구현 범위
- 상호작용 안내 문구 표시
- 작품 상세 패널 표시/닫기
- 큐레이터 자막 표시
- 비교 패널 표시/닫기
- 엔딩 `Classitism` 카드 표시
- `전시 다시 관람하기` 버튼 처리
- 카드 호버 시 가벼운 2D 기준 기울기 연출

## 구현 순서
1. `CS_ExhibitUIController`를 만들고 Canvas 하위 UI 참조를 직렬화 필드로 정리한다.
2. 안내 문구, 작품 상세, 자막, 비교 패널, 엔딩 카드 표시 함수를 각각 만든다.
3. 패널을 열 때 `CS_PlayerController.SetInputLocked(true)`를 호출하고, 닫을 때 해제한다.
4. 작품 상세는 작품명, 작가, 연도, 핵심 해석만 우선 표시한다.
5. 비교 패널은 구도, 감정, 주제 키워드만 간단히 노출한다.
6. 엔딩 카드 오픈 함수와 `전시 다시 관람하기` 버튼 함수를 만든다.
7. 카드 hover 연출은 `RectTransform` 회전값을 살짝 바꾸는 수준으로 제한한다.

## Inspector 연결
- 텍스트, 패널 루트, 버튼, 카드 `RectTransform` 연결
- `CS_PlayerController`, `CS_ExhibitFlowController` 참조 연결
- 닫기 버튼 이벤트와 재시작 버튼 이벤트 연결

## 다른 Task와 연결
- `CS_InteractionController`가 상세/자막/비교 UI 호출을 담당한다.
- `CS_ExhibitFlowController`가 엔딩 가능 상태를 알려준다.
- 아직 음성이 없으면 자막만으로 먼저 검증한다.

## 완료 기준
- 패널 오픈 중 이동이 잠기고 닫으면 즉시 복귀한다.
- 상세/비교/엔딩 카드가 각각 최소 정보만 보여준다.
- 재관람 CTA가 로비 복귀 흐름과 연결된다.

## 미구현 유지
- 애니메이션 과다, 고급 전환, 복수 해상도 대응 최적화는 프로토타입 이후로 둔다.
