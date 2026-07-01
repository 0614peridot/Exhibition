# 01. CS_PlayerController Checklist

- [ ] `Player` 오브젝트에 `CS_PlayerController`와 `CharacterController`가 연결되어 있다. `미검증: 코드상 [RequireComponent(typeof(CharacterController))]와 GetComponent 보정은 있으나, 실제 Player 오브젝트 연결 상태는 Scene/Inspector 확인이 필요`
- [ ] `WASD` 입력으로 로비에서 전후좌우 이동이 된다. `미검증: 코드상 Horizontal/Vertical 축 이동 로직은 있으나, 실제 Input Manager 축 설정과 로비 이동 결과는 Play Mode 확인이 필요`
- [ ] 마우스 이동으로 시점 회전이 된다. `미검증: 코드상 Mouse X/Y로 yaw/pitch를 갱신하지만, 실제 카메라 연결과 체감 동작은 Play Mode 확인이 필요`
- [ ] 카메라 pitch 제한이 적용되어 과도하게 뒤집히지 않는다. `미검증: 코드상 Mathf.Clamp(minPitch, maxPitch) 처리는 있으나, Inspector 값과 실제 회전 체감은 Play Mode 확인이 필요`
- [x] 입력 잠금 상태에서 이동과 시점 회전이 모두 멈춘다. `코드 검토로 확인: Update에서 입력을 읽은 뒤 isInputLocked이면 즉시 return하여 UpdateMovement/UpdateLook를 호출하지 않음`
- [x] 입력 잠금 해제 직후 다시 정상 이동한다. `코드 검토로 확인: SetInputLocked(false) 후 다음 Update부터 early return이 사라져 기존 이동/시점 로직이 다시 실행됨`
- [x] 로비 시작 위치 복귀 함수 호출 시 시작 위치와 회전으로 되돌아간다. `코드 검토로 확인: Awake에서 시작 position/rotation을 캐시하고 ResetToLobbyStart()에서 transform.SetPositionAndRotation으로 복귀`
- [x] New Input System API를 사용하지 않았다. `코드 검토로 확인`
