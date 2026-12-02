---
description: Review code for architectural isolation, VR comfort, and Quest 2 performance.
---
1. Verify `Assets/_Core/` has zero `UnityEngine` / `XR` / `OVR` references.
2. Verify `Assets/_Gameplay/` has no direct `OVRInput` or headset-locking calls.
3. Audit `Update()` / `LateUpdate()` for per-frame allocations (`new`, LINQ, `Find*`, string concat).
4. Check all materials for `enableInstancing = true` and textures against `Docs/ART_BIBLE.md` limits.
5. Verify every `IInteractable` has reachable `InteractRadius` outside its `Collider`.
6. Report concrete findings with file links and severity.
