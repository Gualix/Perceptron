---
description: Validate project health, compile Perceptron.apk, and deploy to Meta Quest 2.
---
1. Confirm `EditorBuildSettings.scenes[0]` is a playable island (`PlazaDeLaCiencia.unity` or `AldeaBrisa.unity`), NOT `Persistent_Core.unity`.
2. Run `powershell -ExecutionPolicy Bypass -File Tools\run-editmode-tests.ps1` (must be 100% green).
3. Detect headset: `powershell -ExecutionPolicy Bypass -File Tools\deploy-quest2.ps1 -DetectOnly`.
4. Build, install & launch: `powershell -ExecutionPolicy Bypass -File Tools\deploy-quest2.ps1`.
5. Confirm app process alive via `adb shell pidof com.perceptron.vr`.
