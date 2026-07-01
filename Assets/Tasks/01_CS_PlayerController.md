# 01. CS_PlayerController

## 목적
로비 시작 기준의 1인칭 이동, 마우스 시점 회전, 입력 잠금/복귀를 담당하는 플레이어 기본 컨트롤러를 만든다.

## 담당 클래스
- `CS_PlayerController : MonoBehaviour`

## 선행 조건
- `Assets/Scenes/RomanticismGallery.unity`에 플레이어 루트 오브젝트를 하나 만든다.
- 메인 카메라를 플레이어 하위에 두거나, 플레이어가 카메라 Transform을 참조하도록 준비한다.

## 구현 범위
- `Input.GetAxis("Horizontal")`, `Input.GetAxis("Vertical")`로 이동 처리
- 마우스 X/Y 입력으로 시점 회전 처리
- 패널 표시 중 이동 입력을 잠그는 bool 상태 제공
- 패널 종료 직후 입력 잠금을 해제하고 자연스럽게 이동 상태로 복귀
- 로비 시작 위치/회전값으로 되돌리는 리셋 함수 제공

## 구현 순서
1. `Assets/Scripts` 또는 현재 팀 스크립트 위치에 `CS_PlayerController`를 만든다.
2. CharacterController 또는 단순 Transform 이동 중 하나를 택한다.
3. 이동 속도, 마우스 감도, 카메라 피치 제한값을 직렬화 필드로 노출한다.
4. `Update`에서 Old Input을 읽고, 입력 잠금 상태면 이동/시점 처리를 건너뛴다.
5. 시작 위치와 시작 회전을 저장해 재관람 시 재사용할 수 있게 한다.
6. 외부에서 호출할 `SetInputLocked(bool)`와 `ResetToLobbyStart()`를 만든다.

## Inspector 연결
- `cameraRoot` 또는 `playerCamera` 참조 연결
- 이동 속도, 회전 감도, 피치 최소/최대값 설정
- 로비 시작 위치가 현재 씬 배치와 맞는지 확인

## 다른 Task와 연결
- `CS_ExhibitUIController`가 패널 표시 시 `SetInputLocked(true)`를 호출한다.
- `CS_ExhibitFlowController`가 재시작 시 `ResetToLobbyStart()`를 호출한다.
- 아직 다른 클래스가 없으면 임시 테스트용 키로 잠금/해제를 확인해도 된다.

## 완료 기준
- 플레이어가 로비에서 `WASD`와 마우스로 자연스럽게 움직인다.
- 입력 잠금 중에는 이동과 시점 회전이 멈춘다.
- 잠금 해제 직후 다시 정상 이동한다.

## 미구현 유지
- 점프, 달리기, 물리 상호작용, New Input System 전환은 넣지 않는다.
