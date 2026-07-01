# 04. CS_InteractionController Checklist

- [x] 플레이어 정면 감지용 `CS_InteractionController`를 구현하고 Player 씬 오브젝트에 연결했다. `코드/씬 연결 확인`
- [x] 작품 범위에서 `E` 안내 문구가 즉시 표시되도록 근접 판정과 씬 반경 값을 보강했다. `코드/씬 수정 완료, 미검증: Play Mode 실행 필요`
- [ ] 큐레이터 포커스 범위에서 `E` 안내 문구가 즉시 표시된다. `미검증: Play Mode 실행 및 UI 연결 확인 필요`
- [x] `E` 입력 시 작품 상세, 큐레이터 해설, 출구 상호작용으로 분기하는 코드를 구현했다. `코드 확인`
- [x] 상호작용 성공 시 `CS_ExhibitFlowController.MarkSpotCompleted` 호출 경로를 연결했다. `코드 확인`
- [x] `Tab` 입력 시 현재 구역의 고정 비교 대상 2개를 찾아 요청하는 코드를 구현했다. `코드 확인`
- [x] `Q` 입력 시 현재 목표 기반 안내 요청 로그/연결 경로를 구현했다. `코드 확인`
- [x] Old Input(`GetKeyDown`)만 사용한다. `코드 확인`
