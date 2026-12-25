# Reframe

사진이나 그림의 색 구성을 단순하게 정리해서 보여 주는 윈도우 프로그램입니다. 게임 배경 아티스트를 위해 만들었고, 시각 디자이너와 사진 작가도 쓸 수 있습니다.

## 내려받기

[**Reframe.exe 내려받기**](https://github.com/Toryongman/Reframe/releases/latest/download/Reframe.exe) — 설치 없이 바로 실행합니다.

- 윈도우 10 또는 11이 필요합니다. 화면을 그리는 데 [Microsoft Edge WebView2 런타임](https://developer.microsoft.com/microsoft-edge/webview2/)을 쓰는데, 대부분의 PC에는 이미 들어 있습니다.
- 서명되지 않은 프로그램이라 처음 실행할 때 "Windows의 PC 보호" 창이 뜰 수 있습니다. 이 저장소에서 받은 파일이라면 **추가 정보 → 실행**을 누르면 됩니다.
- 이미지는 내 PC 안에서만 처리하며 어디로도 보내지 않습니다.

## 기능

- **컬러 스와치**: 주요 색 5가지와 각 색이 이미지에서 차지하는 비율을 많이 쓰인 순서로 보여 줍니다. 칸의 폭이 곧 비율이고, 누르면 색상값이 복사됩니다.
- **컬러키**: 이미지를 5~10가지 색의 큰 면으로 줄입니다. **명암**을 끄면 모든 색을 같은 밝기로 맞춰 색조만 남깁니다.
- **명도**: 컬러키에서 색을 빼고 밝고 어두움만 보여 줍니다.
- **레퍼런스 비교**: 레퍼런스와 내 작업 화면을 나란히 놓고 같은 설정으로 비교합니다.

이미지는 끌어다 놓거나, 클릭해서 고르거나, `Ctrl+V`로 붙여넣습니다. 보고 있는 결과는 PNG로 저장할 수 있습니다.

## 직접 만들기

윈도우에 기본으로 들어 있는 C# 컴파일러만 씁니다. PowerShell에서 실행하세요.

```powershell
powershell -ExecutionPolicy Bypass -File .\app\build.ps1
```

- `Reframe.html`: 분석 엔진과 화면. 브라우저에서 바로 열어도 동작합니다.
- `app/`: 실행 파일로 감싸는 코드
- `test.js`: 분석 엔진 테스트 (`node test.js`)

## 포함된 외부 구성 요소

Microsoft WebView2 SDK 1.0.2903.40 — [라이선스](app/WebView2-LICENSE.txt)
