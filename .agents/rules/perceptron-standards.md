# Perceptron Engineering Standards (Persistent Rule)

1. Never import `UnityEngine`, `Unity.XR`, or `OVR*` inside `Assets/_Core/` (`noEngineReferences: true`).
2. Keep `Assets/_Gameplay/` independent of XR hardware APIs; read inputs via `IPerceptronInputSource` (`Perceptron.XR`).
3. Preserve protected Meta Quest 2/3 settings: `IL2CPP`, `ARM64`, `Vulkan`, `GameActivity`, `API 34`, `Linear`, `MSAA 4x`, `Single-Pass Instanced`, `HDR Off`, `OpenXR`.
4. Never put `Persistent_Core.unity` at `Build Index 0`. Index 0 must always be a playable floating island scene.
5. Enable GPU Instancing (`enableInstancing = true`) on all shared Low-Poly materials. Keep 3D textures `<= 1024px` compressed with mipmaps; keep UV color palettes (`TreePalette.png`, `Cloud_Albedo.png`) as `Point`, `Uncompressed`, mipmaps OFF.
6. Zero GC allocations inside `Update()` / `LateUpdate()` / `FixedUpdate()`.
7. Every change to `_Core`, `_Data`, `_XR`, or `_Gameplay` must pass `Tools\run-editmode-tests.ps1` before closing a task.
