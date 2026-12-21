# FULL COUNT 경기 구현 점검

## Phase 1 · 현행 구조

- Unity 6000.3.27f1. TitleScene → LobbyScene → LoadingScene → GameScene, RoomScene. TestScene은 에디터 검증 전용이다. 기존 UI는 씬 안에 배치되어 있다. 확인된 Prefab 30개는 디버그 UI 계열이다.
- Assets/FullCount/01. Script 아래 기존 C# 파일 116개. Gameplay의 GameController, PlayerController, BaseballRules, GameStateManager가 경기와 판정을 맡는다. MatchSkills, BonusDirector, OutfieldResultLayout, DoublePlayRoulette가 효과를 처리한다.
- 기본 9칸은 OUT 2개, 1루타 3개, 2루타 2개, 3루타 1개, 홈런 1개다. 희생플라이는 성공 5칸이다. 최신 지시와 차이가 있다. 컨택·파워는 동일 기본판을 보고 서로 다른 원본만 변경한다. 수비는 공격이 바꾼 칸을 먼저 찾는다. 대상 부족 시 새 대체 규칙을 추가하지 않는다.
- 기존 투구는 컨디션을 공수교대마다 복구하며 체력이 투구 게이지 상한이다. 제구는 릴리스 허용폭이다. 정타는 예측 일치와 입력 시점 판정이며 시간·공간 점수 변환식과 정타율 분모가 없다. 기존 포크볼은 중앙 트랩이다. 도루 입력 기능은 확인되지 않았다.
- 싱글 홈팀 성장 기록은 TeamLineup과 PlayerPrefs, 팀 통계는 MatchProfileStats, 별도 완료 기록은 MatchRecordStore가 맡는다. ERA는 아웃당 27 환산으로 9이닝 기준이다. 교체는 경기 복사본의 슬롯과 원래 인덱스를 대응한다.
- Mirror.dll 및 NetworkGameSession이 있다. Firebase 인증 SDK, 앱 설정, 도루 입력, KBO 전체 색상표는 발견하지 못했다. 현재 Portraits는 네이비와 레드를 지원한다.
- 사용자 범위 변경에 따라 로그인·팀 생성·저장·보상·성장 데이터와 네트워크 재설계는 보류한다. 로컬 검증용 별도 프로젝트에서 실행하며 실제 선수단 저장소를 사용하지 않는다.

## 경기 기능 변경 보고

1. 기존 타석 슬롯, 공격 후 수비 연출, 타자·투수 교체 메뉴, 타격 판정, 경고와 주자 모델을 재사용했다.
2. 다섯 투구 위치, 예상 체력 소모량, 추가 진루 및 SAFE 표시, 정타 히트스톱과 제목, 일시정지 예약·횟수·제한 시간을 추가했다.
3. 슬롯 3/3/2/0/1, 양쪽 룰렛 4 대 4, 체력과 구속, 컨택 가로·세로, 3이닝 친선 호스트 홈 고정을 적용했다. 수비는 내야 포지션과 외야에서 가장 가까운 수비 앵커를 사용한다.
4. 변경 스크립트는 Assets/FullCount/01. Script/Gameplay 아래에 있다. 판정은 BaseballRules, GameStateManager, GameState, GameController, MatchSkills, DoublePlayRoulette, OutfieldResultLayout에서 처리한다. 투타와 연출은 PitchStamina, PitchPreviewUI, PlayerController, BatImpactProfile, HitterUIController, ContactBonusPreview, BonusDirector, SweetSpotImpactEffect, PlayResultPresentation, TeamUniforms에서 처리한다. 메뉴와 통신은 PauseMenuUI, NetworkGameSession, NetworkGameView, GameFrameMessage, RoomPlayerNameMessage, RoomUIController에서 처리한다.
5. Assets/FullCount/09. Scenes의 GameScene과 TestScene을 수정했다. 프리팹 변경은 없다.
6. 추가 진루 출발 베이스 비트, 정지 시간과 횟수, 원정 수비 포지션을 경기 중 동기화용 메시지에 추가했다. 두 기기는 같은 버전이 필요하다. 로그인, 저장 형식, 경험치 지급 코드는 변경하지 않았다.
7. 필수 수동 설정은 없다. 하이어라키에서 Perfect_Hit_Title, Stamina_Track을 검색한다. BonusDirector의 확률 배열은 기본과 1~3단계 순서다. PauseMenuUI의 Pause Limit과 Pause Seconds 기본값은 5와 30이다.
8. 외부 인증이나 새 패키지는 필요하지 않다.
9. Unity 6000.3.27f1 분리 복사본에서 컴파일했다. 두 씬을 열어 슬롯·룰렛 단계별 상쇄 및 게이지 연결을 확인했다. 단타·2루타 주자 배치와 마스크 128조합에서 주자 수와 득점 합계를 확인했다. TestScene 플레이 모드에서 투수 교체, 체력 구간, 0체력 발사, 정지 5회와 기한 만료 처리, 정타 제목과 속도 복귀를 검사했다. 기본 제구 중앙 판정 1,000회 중 경계 395회였다. 실제 투구 1,000회 측정은 아니다. 마감 시간을 앞당겨 자동 재개를 확인했다. Docs/GameplayCheck.cs.txt에 별도 검증용 Editor 스크립트를 보관했다. 실행은 별도 프로젝트에서만 한다. 로그는 Logs/GameplayTest.log에 있다.
10. 임시 에디터의 UnityEditor.Search.SearchDatabase.EnumerateAll에서 ArgumentOutOfRangeException이 발생했다. 검증은 FC PASS로 종료했다. 실 프로젝트에서 재현 여부는 확인하지 못했다.
11. 친선 경기의 기존 이닝 및 홈 변경 버튼을 숨겼다. 일반 경기의 동작과 UI를 유지하는 범위에서 추가했다. 친선 경기 선수교체는 기존 잠금 상태다.
12. 두 기기 실전, 실제 모바일 진동, 주루 카메라와 SAFE 표시, 모든 해상도, 전체 3이닝과 결과 화면, 튜토리얼은 검증 완료 범위 밖이다. 로그인과 저장, 보상은 이번 요청에 따라 보류했다.
13. 사용자 확인대로 희생플라이 실패는 타자만 아웃, 주자는 복귀한다. 정타는 점수 변환식 확정 전까지 기존 예측과 타이밍으로 판정한다. 슬롯 부족 시 대체 대상은 추가하지 않았다.
