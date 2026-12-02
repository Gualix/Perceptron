# Memoria Corta — Backlog Activo (PERCEPTRON)

## Completados (`PER-001` – `PER-026`)
* **Base VR y Mundo (`PER-001`–`PER-020`):** Arquitectura limpia `.asmdef`, URP + OpenXR + Meta XR SDK, `MitoPlayerController`, `IslandWalkableBounds`, portales aditivos, `SaveSystem` JSON con `.bak`, `AldeaBrisa` y `PlazaDeLaCiencia`.
* **Core Jugable `v0.1` (`PER-021`–`PER-026`):**
  * `PER-021`: `WorldSpaceCrystalChallengePanel` (foco `Stick Izq. + A/B`) + `SteamTerminalInteractable` + `CrystalChallengeSession`.
  * `PER-022`: `ActOneQuestEvaluator`, diálogos reactivos (`ActOneNpcDialogueInteractable`), portal norte condicional y arranque en `AldeaBrisa` (`Index 0`).
  * `PER-023`: `WorldSpaceAgentsMenuPanel` (`X`) + `WorldSpaceInventoryPanel` (`Y`) con objetivo actual y guardado rápido.
  * `PER-024`: `AgentSkillController` (`Gatillo Der.` / `F`) + `ScannableDataNode` (pulso naranja cero GC).
  * `PER-025`: Escenas independientes `Interior_CasaMito.unity` e `Interior_LabLuma.unity` con retorno por `SpawnPointMarker`.
  * `PER-026`: Ventana `Perceptron — Island Builder` (`PerceptronIslandBuilderWindow`) sobre `IslandConfigSO`.
* **Estado de pruebas:** `14/14` NUnit EditMode en verde.

## Siguientes Prioridades (Cierre `v0.1`)
1. **PER-027 · XR:** Calibrar escala aparente *Moss VR* (`1.5–3.0 m`) en Meta Quest 2.
2. **PER-028 · QA:** Perfilado a 72 FPS estables en Meta Quest 2 y playthrough completo de 15–20 min.
