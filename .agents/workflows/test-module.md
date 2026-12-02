---
description: Run automated NUnit EditMode tests for Perceptron modules.
---
1. Verify Unity Editor is not locking `Temp\UnityLockfile`.
2. Run `powershell -ExecutionPolicy Bypass -File Tools\run-editmode-tests.ps1`.
3. Confirm 0 compilation errors, 0 failed tests, and 0 skipped tests.
4. Report total passed count and duration.
