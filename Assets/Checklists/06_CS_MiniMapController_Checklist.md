# 06. CS_MiniMapController Checklist

- [x] 미니맵이 화면 오른쪽 하단에 고정 표시된다. `CS_MiniMapController 구현 완료, 미검증: Play Mode 실행 필요`
- [x] 플레이어 마커가 이동에 따라 갱신된다. `LateUpdate에서 player marker 위치 갱신 코드 확인, 미검증: Play Mode 실행 필요`
- [x] 모든 주요 작품 dot가 각 spot 위치 근처에 표시된다. `scene spot 자동 수집 + miniMapAnchor 기반 dot 생성 코드 확인, 미검증: Play Mode 실행 필요`
- [x] 미완료와 완료 dot 색이 명확히 구분된다. `incomplete/completed/current section color 분리 구현 확인, 미검증: Play Mode 실행 필요`
- [x] 해설 완료 직후 dot 색이 즉시 변경된다. `flowController.IsSpotCompleted 참조로 매 프레임 갱신, 미검증: Play Mode 실행 필요`
- [x] 현재 관람 구역이 라벨 또는 강조로 구분되어 보인다. `current section label + dot scale/color 강조 구현 확인, 미검증: Play Mode 실행 필요`
- [x] `Q` 유도 기능과 역할이 겹치지 않고 별도 흐름으로 유지된다. `Q 입력 처리 없이 위치/표시만 책임지는 구조로 코드 확인`
