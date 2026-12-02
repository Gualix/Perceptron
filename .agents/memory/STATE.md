# Estado Actual — PERCEPTRON (`Stylized Low-Poly Floating Island Diorama` · VR)

* **Versión actual:** `v0.0.5-foundation` (Proyecto limpio migrado y optimizado para Meta Quest 2)
* **Paquete Android:** `com.perceptron.vr` (`Product Name: Perceptron`)
* **Motor:** Unity `6000.3.29f1` (6.3 LTS) · URP `17.3.0` · OpenXR `1.16.1` · Meta XR SDK `209.0.0` · NUnit `1.6.0`
* **Escenas jugables activas:**
  1. `Assets/_Scenes/PlazaDeLaCiencia.unity` (`Build Index 0`, Hub con 8 estaciones interactivas, polígono caminable de 12 lados, cielo degradado y 12 nubes flotantes)
  2. `Assets/_Scenes/AldeaBrisa.unity` (`Build Index 1`, Isla inicial de Mito con `houseA`, Dra. Luma, **Nimbo** provisional, terminal de datos y portal de regreso a Plaza de la Ciencia)
  3. `Assets/_Scenes/Persistent_Core.unity` (`Build Index 2`, único `OVRCameraRig` cargado aditivamente)
* **Arquitectura limpia:** `Perceptron.Core` (C# puro `noEngineReferences: true`), `Perceptron.Data`, `Perceptron.XR`, `Perceptron.Gameplay`, `Perceptron.Editor`, `Perceptron.Tests.EditMode`.

## Próximo Hito Prioritario (`v0.1 — The First Signal`)
1. `PER-021`: UI World-Space interactiva del desafío de clasificación de cristales de **Nimbo**.
2. `PER-022`: Cadena narrativa completa del Acto I en `AldeaBrisa` → desbloqueo de `Nimbo` y portal a `PlazaDeLaCiencia`.
3. `PER-023`: Menú de Agentes (`X`) e Inventario (`Y`) en World-Space.
