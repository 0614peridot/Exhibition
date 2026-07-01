# 07. CS_UIInteractionGapChecklist

## 목적
`Assets/Design/기획기본구조.md` 기준으로 현재 프로토타입 구현 상태를 점검하고, 아직 비어 있는 UI / 상호작용 / 포커스 / 종료 흐름 작업을 다음 작업 항목으로 남긴다.

## 담당 클래스
- `CS_InteractionController : MonoBehaviour`
- `CS_ExhibitUIController : MonoBehaviour`
- `CS_PlayerController : MonoBehaviour`
- `CS_ExhibitFlowController : MonoBehaviour`
- `CS_ExhibitSpot : MonoBehaviour`

## 비교 기준
- 기준 문서: `Assets/Design/기획기본구조.md`
- 현재 구현 확인 파일:
  - `Assets/ExhibitionGallery/Scripts/CS_InteractionController.cs`
  - `Assets/ExhibitionGallery/Scripts/CS_ExhibitUIController.cs`
  - `Assets/ExhibitionGallery/Scripts/CS_PlayerController.cs`
  - `Assets/ExhibitionGallery/Scripts/CS_ExhibitFlowController.cs`
  - `Assets/ExhibitionGallery/Scripts/CS_ExhibitSpot.cs`
  - `Assets/Scenes/RomanticismGallery.unity`

## 현재 반영됨
- [x] Old Input 기반 이동과 마우스 시야 회전이 동작한다.
- [x] 작품 3개 `spot_a1`, `spot_a2`, `spot_a3`에 한해 근접 `E` 상호작용 범위를 잡는 코드가 있다.
- [x] 트리거 감지 시 상호작용 프롬프트 UI를 띄우는 코드가 있다.
- [x] 작품 상세 팝업을 띄우고, 팝업 중 플레이어 입력을 잠그는 코드가 있다.
- [x] `Escape` 입력으로 현재 모달을 닫는 코드가 있다.
- [x] `Tab` 비교 패널, `Q` 가이드, 엔딩 카드 기본 골격이 있다.

## 이번 작업 반영
- [x] `spot_a1`, `spot_a2`, `spot_a3` 근접 시 `[ E ]` 프롬프트가 전면 판정 실패만으로 사라지지 않도록 보강했다.
- [x] `RomanticismGallery`의 `targetedArtworkInteractionRadius`를 `1 -> 2`로 되돌려 체크리스트 기준 근접 반경과 맞췄다.
- [x] 작품 전면 기준 탐색이 `frame`보다 실제 작품 면(`main`, `canvas`, `art`)을 우선 보도록 조정했다.

## 문서 대비 미충족 항목
### UI
- [ ] 작품 인터랙션 안내가 기획 의도대로 항상 안정적으로 보인다고 확정되지 않았다.
- [ ] 프롬프트 UI 위치와 시각 우선순위가 기획 기준의 "오른쪽 하단 안내 UI"와 완전히 일치하지 않는다.
- [ ] 작품별 기본 제목 라벨 표시와 별도 전시 라벨 연동이 완성되지 않았다.
- [ ] 런타임 폴백 UI 문자열 일부가 임시/깨진 텍스트 상태다.

### E키 상호작용
- [ ] `E` 안내는 있으나 실제 사용자 관점에서 "활성화 가능 상태"가 충분히 명확한지 검증되지 않았다.
- [ ] 현재 `E` 상호작용은 우선 3개 작품에만 제한되어 있어 문서 기준 전체 작품 흐름과 다르다.
- [ ] 큐레이터 포커스 영역 진입 후 `E`로 해설 시작하는 흐름이 씬 데이터 기준으로 비어 있다.

### ESC / 모달 종료
- [ ] `Escape`로 모달은 닫히지만, 닫은 뒤 포커스 복귀와 다음 안내 재노출 흐름 검증이 부족하다.
- [ ] 상세 팝업 종료 후 즉시 다음 작품 탐색 루프로 자연스럽게 복귀하는 UX 검증이 필요하다.

### 포커스 / 하이라이트
- [ ] 문서 기준의 작품 하이라이트 표시가 아직 없다.
- [ ] "작품 범위 진입 시 하이라이트 -> E 가능" 흐름 중 하이라이트 단계가 빠져 있다.
- [ ] 큐레이터 포커스 영역 시각화와 포커스 이탈 복귀 흐름이 구현되지 않았다.

### 데이터 / 씬 세팅
- [ ] 작품 `summaryText`, `detailText`, `curatorCaptionText`가 대부분 비어 있어 기획 수준의 정보 전달이 안 된다.
- [ ] `CuratorFocus` 스팟과 관련 씬 데이터가 사실상 비어 있다.
- [ ] 미니맵 anchor, 라벨, 포커스용 별도 트리거 등 인스펙터 연결 기준이 아직 정리되지 않았다.

### 진행 흐름
- [ ] 문서 기준의 "로비 -> 1관 -> 2관 -> 3관 -> 4관" 체험 흐름을 전시 연출까지 포함해 검증하지 못했다.
- [ ] 주요 작품 완료 후 다음 작품/다음 구역 유도 UX가 충분히 드러나지 않는다.
- [ ] 문서 기준의 재청취, 포커스 이탈, 큐레이터 복귀 흐름이 구현되지 않았다.

## 우선 작업 순서
1. [x] 상호작용 프롬프트가 실제로 보이지 않는 원인을 씬/감지 조건 기준으로 먼저 확정하고, 근접 판정 조건을 보강했다.
2. 작품 범위 진입 시 하이라이트와 `[ E ]` 인디케이션을 같은 상태 머신으로 묶는다.
3. 작품 상세 팝업 종료 후 프롬프트 재노출과 입력 복귀를 안정화한다.
4. `CuratorFocus` 스팟과 해설 텍스트 데이터를 씬에 최소 1세트 연결한다.
5. 라벨, 상세 텍스트, 비교 텍스트를 대상 작품 3개부터 실제 데이터로 채운다.

## Inspector 연결 점검 항목
- `CS_InteractionController`가 실제 플레이어 카메라와 플레이어 Transform을 잡는지 확인
- `CS_ExhibitUIController`가 씬 Canvas 없이도 정상 생성되는지 확인
- 작품 3개 루트의 `CS_ExhibitSpot` 데이터가 제목/작가/연도 외 텍스트도 가지는지 확인
- 작품 메쉬 Collider와 근접 판정 기준점이 플레이어 동선과 맞는지 확인

## 완료 기준
- [ ] 작품 범위 진입 시 하이라이트와 `[ E ]` 인디케이션이 안정적으로 보인다.
- [ ] `E` 입력 시 작품 상세 또는 해설이 열린다.
- [ ] `Escape` 입력 시 모달 종료 후 다시 탐색 상태로 자연스럽게 복귀한다.
- [ ] 작품 3개 기준으로 제목/작가/연도/기본 해설 데이터가 보인다.
- [ ] 큐레이터 포커스 1세트 이상이 실제 씬에서 검증된다.

## 미구현 유지
- 전체 작품 확장
- 자유 조합 비교 시스템
- 고급 애니메이션 연출
- 완성형 전시 네비게이션
