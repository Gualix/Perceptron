---
name: quest2-build-deploy
description: Build Perceptron.apk (com.perceptron.vr), detect Meta Quest 2 via ADB, install, launch, and check logs.
---
1. Check `Temp\UnityLockfile` before running headless commands.
2. Detect headset: `powershell -ExecutionPolicy Bypass -File Tools\deploy-quest2.ps1 -DetectOnly`
3. Build + Install + Launch: `powershell -ExecutionPolicy Bypass -File Tools\deploy-quest2.ps1`
4. Verify process alive: `& "C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe" shell pidof com.perceptron.vr`
