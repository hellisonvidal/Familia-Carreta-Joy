cd "C:\Users\Hellison Vidal\Desktop\Carreta Joy\Familia-Carreta-Joy"
& "C:\Program Files\Git\bin\git.exe" add -A
& "C:\Program Files\Git\bin\git.exe" commit -m "fix(v0.10.26): Android SDK platform-33 no CI + minSdkVersion 33 + log erros detalhado

- Workflow: android-actions/setup-android@v3 (API 33, NDK r27c)
- Builder.cs: minSdkVersion 26 to 33 (Google Play 2024)
- BuildAndroid/BuildWindows: log detalhado erros (s.messages.Where LogType.Error)
- Versao 0.10.26 / build 37

Co-Authored-By: Claude Opus 4 <noreply@anthropic.com>"