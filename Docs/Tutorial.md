# Full Count 튜토리얼

## 실행과 편집

- Unity Editor나 Development Build에서는 TitleScene 오른쪽 위의 ‘튜토리얼 테스트’를 누른다. 일반 배포 빌드에서는 숨긴다. LobbyScene의 ‘튜토리얼’은 완료 여부에 상관없이 재실행한다.
- 이 버전에는 독립된 팀 생성 화면이 없다. TitleMenuController.RegisterName에서 이름이 없었던 사용자가 처음 이름과 유니폼을 저장할 때 TutorialSession.TeamCreated를 호출한다. 이름이나 유니폼 수정에는 자동 실행하지 않는다. 정식 팀 생성 UI가 추가되면 이 호출을 그쪽으로 옮긴다.
- 세 씬은 Assets/FullCount/09. Scenes에 있다. TitleScene과 LobbyScene은 FC_Tutorial/Tutorial_Button, GameScene은 FC_Tutorial/Coach_Card와 Pause_Skip에서 편집한다. 비활성 카드는 편집 후 꺼둔다. 씬 레퍼런스와 폰트는 연결되어 있다. 프리팹 추가나 수동 설정은 필요 없다. 문구는 Gameplay/TutorialCopy.json, 타격 정지 기준은 TutorialView의 Swing Lead에서 관리한다. 런타임에는 단계에 따라 카드와 버튼 위치가 달라진다.
- 전용 로컬 키 FullCount.Tutorial.v1은 미진행 0, 완료 1, 건너뛰기 2다. 일반 기록과 선수단 저장 키는 사용하지 않는다.

## 첫 타석 시각 안내

- GameScene에서 Power_Bonus 아래 Tutorial_Power_Source가 현재 타자의 파워 수치를 표시한다. 4번 타자의 파워 60으로 1루타 두 칸이 2루타와 홈런으로 한 칸씩 바뀐다. 첫 타석의 공격 보너스 연출은 최소 1.35초 동안 보인다.
- SwingBTN 아래 Tutorial_Swing_Glow는 타격을 기다릴 때만 나타난다. 색상, 초당 맥동 횟수와 테두리 굵기를 인스펙터에서 조정할 수 있다. Raycast Target은 꺼 둔다. 일시정지와 건너뛰기 창에서 숨고, 타격하면 사라진다.

## 진행

1. 시작 또는 건너뛰기를 선택한다. 9회 초 원정팀 4번 타자부터 시작한다. 외야 기본 슬롯이 정해지면 설명을 읽고 파워 60 연출을 확인한다.
2. 방향 버튼으로 선택한다. 중앙은 기본 선택이다. 예측 확정 후 첫 직구가 다가오면 멈춘다. 실제 타격 버튼을 누르면 정타와 홈런을 체험한다. 첫 타석만 기존 9칸 중 홈런 위치를 중앙으로 배치하고, 물리 공의 초기 속도와 펜스 반사 후 방향을 보정한다. 홈런 및 득점 처리는 실제 슬롯 판정에 맡긴다.
3. 5번 타자부터 자유 타격한다. 3아웃 후 9회 말에 체력 설명과 방향 조절을 거쳐 직구, 중앙 포크볼, 슬라이더를 던진다. 직구와 슬라이더에서 AI가 일찍 스윙한다. 포크볼은 트랩 진입을 확인한다. 학습 중 타석이 바뀌어도 학습 단계는 유지한다.
4. 세 번째 구종을 던진 타석이 끝나면 일시정지와 교체를 누르고 4번째 후보인 구위 60 투수를 선택해 확정한다. 구원 등판 후 자유 투구한다. 홈팀이 앞서도 9회 말의 세 번째 아웃까지 진행한다.
5. 완료 화면에서 로비로 이동한다. 도중에는 일시정지 메뉴의 건너뛰기를 누른 뒤 확인 또는 취소한다.

## 변경 파일

경로는 Assets/FullCount/01. Script/Gameplay 기준이다.

| 파일 | 담당 |
| --- | --- |
| TutorialSession.cs, TutorialEntry.cs | 세션 시작, 전용 경기 상태와 초기 선수단, 완료 상태, 씬 전환과 정리 |
| TutorialView.cs, TutorialCopy.json | 학습 단계와 이벤트 전환, 설명 카드와 건너뛰기 |
| TutorialFocus.cs, TutorialDrive.cs | 기존 버튼의 입력 제한과 강조, 첫 타구와 펜스 반사 |
| TitleMenuController.cs, Managers.cs, GameModeSelection.cs | 최초 등록 연결, 독립 경기 상태 선택, 원정 플레이 |
| GameState.cs, GameStateManager.cs, BaseballRules.cs | 9회 초 4번 타자, 끝내기 및 연장전 제외 |
| GameController.cs, MatchResultPanel.cs | 투구 시계, 교체 검증, 경험치·결과 저장 차단 |
| MatchSkills.cs, BonusDirector.cs, OutfieldResultLayout.cs | 원정 능력치, 타자 소개와 파워 설명 시점, 첫 홈런 위치 |
| BroadcastOverlay.cs, PlayerProfile.cs, Portraits.cs, StadiumScoreboard.cs | 원정 선수 소개, 전광판, 팀명과 홈 흰색 유니폼 |
| DemoAutoPitcher.cs, DemoKeyboardInput.cs, PlayerController.cs | 첫 투구와 스윙 시점, 헛스윙, 키보드 우회 제한 |
| HitterUIController.cs, PitcherUIController.cs, PitchInput.cs | 실조작 버튼 연결 및 충전 제한 |
| PitchPreviewUI.cs, PitchStamina.cs, PitchTrapdoor.cs | 첫 투구 도착 위치와 슬라이더 방향, 원정 투수 체력, 첫 직구 시 트랩 방지 |
| PauseMenuUI.cs, SubstitutionMenu.cs, SweetSpotImpactEffect.cs | 정지 제한 해제, 지정 투수 직접 교체, 정타 중 정지와 복귀 |

## 검증 범위

Unity 6000.3.27f1에서 제품명을 분리한 복사본으로 컴파일 및 플레이 모드 검증을 수행했다. 일반 경기 저장과 연결된 Managers의 원래 GameStateManager는 별도로 유지된다.

- 타이틀 버튼 및 최초 이름 등록 경로, 선수 파워 60, 세 방향 예측, 실제 스윙과 펜스 충돌, 홈런 1득점과 다음 타순을 확인했다.
- 투구 게이지 입력, 포크볼과 슬라이더 버튼 이벤트, 타석 완료 후 교체, 구위 60, 자유 투구 진입과 종료를 확인했다. 자유 공격과 수비의 아웃은 검증 스크립트가 기존 판정 함수에 입력했다. 실제 플레이로 한 이닝 전체를 소화한 테스트는 아니다. 홈팀이 역전한 상황에서도 즉시 종료되지 않음을 검사했다.
- 타격 정지 시 건너뛰기 취소, 경기 중 건너뛰기, 로비 재실행과 시작 전 건너뛰기, 로스터 비교, 일반 7회 초 복귀와 시간 배율을 확인했다. 모든 단계마다 건너뛰기를 반복 검사하지는 않았다.
- 기본 테스트 화면에서 버튼 중앙의 EventSystem 레이캐스트를 검사했다. Android와 iOS 실기기 및 다양한 화면 비율은 별도 검증이 필요하다.
- UnityEditor.Search.SearchDatabase 인덱스 예외와 로비 전환 시 Mirror의 중복 NetworkManager 경고가 기록됐다. 인증 및 멀티플레이 코드는 수정하지 않았다.
- 도루 입력이 없어 자연 출루 후 도루 안내는 보류했다. 필수 학습 전 세 번째 아웃은 검증 중 발생하지 않았다. 발생 시 이닝을 임의 연장하지 않고 기존 종료 규칙을 유지한다. 필요하면 미완료 학습 재시도 선택지를 별도 기획할 수 있다.


## 예측 확정 오류 재검증

예측을 확정한 뒤 공이 이동하는 내부 단계 Flight와 슬라이더 활성화 문구가 배열 16번을 함께 사용했다. Flight에서 제목과 본문을 나눌 줄바꿈이 없어 Substring의 길이가 음수가 됐다.

- TutorialCopy.json의 sliderAim 필드로 슬라이더 활성화 문구를 분리했다. pages는 설명 단계에만 쓴다.
- TutorialView.Show는 설명 범위 밖의 내부 단계에서 카드를 숨긴다. 한 줄 문구는 제목만 표시한다.
- 예측 확정부터 정타와 홈런까지, 일시정지에서 취소와 건너뛰기, 로비 재실행 후 일반 경기 7회 초 복귀를 다시 확인했다. 테스트용 복사본 로그는 Logs/TutorialRetest.log에 남겼다.
- 슬라이더 활성화 문구 표시, 투구, 타석 종료, 구원 투수 교체, 역전 후 3아웃 종료, 로비에서의 선수단 일치 검사를 통과했다. Logs/TutorialFinal.log에 QA SESSION PASS가 기록됐다.
