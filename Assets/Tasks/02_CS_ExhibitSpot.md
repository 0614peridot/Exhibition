# 02. CS_ExhibitSpot

## 목적
작품, 큐레이터 해설, 비교 보기, 미니맵 표시까지 한 전시 지점에 필요한 데이터를 한 컴포넌트로 묶는다.

## 담당 클래스
- `CS_ExhibitSpot : MonoBehaviour`

## 선행 조건
- 씬에 작품 패널 오브젝트 이름과 대표 작품/보조 작품 구분이 정리되어 있어야 한다.

## 구현 범위
- 작품 기본 메타데이터 보관
- 대표 작품 여부, 구역 번호, 완료 추적용 ID 보관
- 큐레이터 해설 텍스트, 비교 패널 텍스트, 미니맵 표시용 위치 기준점 보관
- 작품/큐레이터/출구 등 spot 타입 구분

## 구현 순서
1. `CS_ExhibitSpot`를 만들고 작품 한 점 기준 데이터 묶음을 직렬화 필드로 정의한다.
2. 최소 필드는 `spotId`, `sectionIndex`, `spotType`, `title`, `artist`, `year`, `summaryText`로 시작한다.
3. 상세 패널용 텍스트와 큐레이터 자막용 텍스트를 분리한다.
4. 비교 보기용으로 `comparisonTitle`, `compositionNote`, `emotionNote`, `themeKeywords`를 추가한다.
5. 미니맵 dot 기준 위치용 Transform을 선택적으로 참조하게 한다.
6. 대표 작품, 보조 작품, 큐레이터 포커스, 출구를 구분할 enum을 둔다.

## Inspector 연결
- 작품 패널마다 `CS_ExhibitSpot`를 붙인다.
- 로비/1관/2관/3관/4관/출구 순서에 맞는 `sectionIndex`를 입력한다.
- 대표 작품만 `isPrimarySpot` 같은 플래그를 켠다.
- 미니맵 기준점이 필요하면 별도 자식 Transform을 연결한다.

## 다른 Task와 연결
- `CS_InteractionController`는 정면 대상의 `CS_ExhibitSpot`을 읽는다.
- `CS_ExhibitFlowController`는 각 spot의 완료 상태를 ID 기준으로 관리한다.
- `CS_MiniMapController`는 spot 목록과 dot 위치를 이 데이터에서 가져온다.

## 완료 기준
- 대표 작품과 보조 작품, 출구 등 필요한 대상에 공통 형식으로 데이터를 넣을 수 있다.
- 이후 컨트롤러가 이 컴포넌트 하나만 읽어도 UI와 진행 상태를 갱신할 수 있다.

## 미구현 유지
- ScriptableObject 분리, 로컬라이징, 외부 JSON 로딩은 프로토타입 범위 밖으로 둔다.
