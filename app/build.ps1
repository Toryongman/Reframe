# Reframe.html을 고친 뒤 실행하면 Reframe.exe를 다시 만든다. 윈도우에 기본으로 있는 C# 컴파일러만 쓴다.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x86 /optimize+ /codepage:65001 `
  "/out:$root\Reframe.exe" "/win32icon:$PSScriptRoot\icon.ico" "/win32manifest:$PSScriptRoot\app.manifest" `
  "/reference:$PSScriptRoot\Microsoft.Web.WebView2.Core.dll" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll `
  "/resource:$root\Reframe.html,page.html" "/resource:$PSScriptRoot\Microsoft.Web.WebView2.Core.dll,core.dll" "/resource:$PSScriptRoot\WebView2Loader.dll,loader.dll" `
  "$PSScriptRoot\Reframe.cs"
if ($LASTEXITCODE) { throw '빌드하지 못했습니다. Reframe이 켜져 있으면 끄고 다시 실행해 주세요.' }
"완성: $root\Reframe.exe"
