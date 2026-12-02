# Memoria Corta — Decisiones Clave (PERCEPTRON)

* **ADR-001:** Unity 6.3 LTS (`6000.3.29f1`), URP `17.3.0`, OpenXR `1.16.1`, Meta XR SDK `209.0.0`, IL2CPP/ARM64/Vulkan/API 34/MSAA 4x/Linear/Single-Pass Instanced/HDR Off.
* **ADR-002:** Dirección artística `Stylized Low-Poly Floating Island Diorama` — islas flotantes facetadas, GPU Instancing en materiales compartidos, texturas `<= 1024px`, paletas UV en `Point` sin mipmaps.
* **ADR-003:** Cámara VR Diorama antimareo (`35°–45°`, 6DoF natural, rotación `±90°` del mapa + zoom suave Stick Der. Arriba/Abajo).
* **ADR-004:** Proyecto independiente limpio `C:\Users\Arkantos\Documents\Unity\Perceptron` (`com.perceptron.vr`).
* **ADR-005:** 100% offline con guardado JSON versionado + `.bak` en `Application.persistentDataPath`.
* **ADR-006:** Vertical slice `v0.1 — The First Signal` con **Nimbo** antes de los otros 7 Agentes y 24 evoluciones.
* **ADR-007:** `Build Index 0` siempre es una isla jugable (`AldeaBrisa.unity` en `v0.1`); `Persistent_Core` se carga aditivamente.
* **ADR-008:** Paneles World-Space navegados por foco (`Stick Izq. + A / B`) sin láser obligatorio, e interiores (`Interior_CasaMito`, `Interior_LabLuma`) como escenas independientes con `useSolidBackdrop = true`.
