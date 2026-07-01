# 03. CS_ExhibitFlowController Checklist

- [x] 관람 순서가 `로비 -> 1관 -> 2관 -> 3관 -> 4관(Archive) -> Exit` 흐름으로 계산되도록 `CS_ExhibitFlowController`를 구현했다. `코드/씬 연결 확인`
- [x] 작품 완료 전에는 다음 섹션이 열리지 않도록 섹션 잠금 계산을 넣었다. `코드 확인`
- [x] `MarkSpotCompleted(string spotId)`와 `IsSpotCompleted(string spotId)`를 구현했다. `코드 확인`
- [x] `GetCurrentObjectiveSpot()`과 `GetCurrentObjectiveTransform()`으로 현재 목표 spot/위치를 조회할 수 있다. `코드 확인`
- [x] 모든 주요 작품 완료 후 Archive 완료 시 Exit가 열리고, Exit 도달 시 엔딩 가능 상태를 반환한다. `코드 확인`
- [x] `ResetProgress()`로 진행 상태를 초기화할 수 있다. `코드 확인`
- [ ] Unity Play Mode에서 실제 상호작용, Q 안내, Exit 진입까지 end-to-end 검증했다. `현재 터미널 환경에서는 미검증`
