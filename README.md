# DevelopKit-BasicTemplate

## ACTk 연동

ACTk가 설치된 프로젝트에서는 `TimeScaleLayerManager`가 자동으로
`SpeedHackDetector.SetTimeScale()`을 사용합니다. ACTk가 없으면 Unity의
`Time.timeScale`을 사용합니다. 별도 심볼 설정은 필요 없습니다.

속도 조작을 감지하려면 게임에서 ACTk의 `Speed Hack Detector`를 설정하고
탐지 이벤트를 연결하세요. 슬로모션이나 일시정지는 `TimeScaleLayerManager`를
통해 적용하면 Detector의 Time Scale 감시와 함께 사용할 수 있습니다.
