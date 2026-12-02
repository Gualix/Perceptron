# PERCEPTRON — Development Backlog

## Bloque Inicial (`PER-001` – `PER-020`)

- [x] **PER-001 · Core** — Crear documentación inicial (`AGENTS.md`, `README.md`, 8 archivos en `Docs/`)
- [x] **PER-002 · Core** — Configurar repositorio Git + `.gitignore`
- [x] **PER-003 · Core** — Crear estructura modular de carpetas y `.asmdef` (`Core`, `Data`, `XR`, `Gameplay`, `Editor`, `Tests`)
- [x] **PER-004 · Rendering** — Validar configuración de URP 17.3 (MSAA 4x, Linear, HDR Off, GPU Instancing)
- [x] **PER-005 · XR** — Configurar OpenXR + Meta XR SDK (`com.perceptron.vr`, API 34, IL2CPP, ARM64, Vulkan)
- [x] **PER-006 · XR** — Crear `Persistent_Core.unity` + bootstrap aditivo automático
- [x] **PER-007 · XR** — Validar compilación e instalación en Meta Quest 2 (`Tools/deploy-quest2.ps1`)
- [x] **PER-008 · Player** — Crear `PerceptronInputReader` (Meta Quest Touch + WASD escritorio)
- [x] **PER-009 · Player** — Implementar movimiento de Mito con colisiones y límites poligonales exactos
- [x] **PER-010 · Player** — Implementar rotación suave de Mito (8 direcciones) y animación `Idle ↔ Walk`
- [x] **PER-011 · Camera** — Implementar vista elevada de diorama (`35°–45°`), rotación `±90°` y zoom con Stick Der.
- [x] **PER-012 · World** — Crear terrenos de islas flotantes facetadas (`PlazaDeLaCiencia` + `AldeaBrisa`)
- [x] **PER-013 · Art** — Importar modelos de nubes (`Nubes_LowPoly_Unity`), árboles (`LowPolyTrees`), `HeroMito` y `houseA`
- [x] **PER-014 · World** — Crear sistema de puntos de aparición (`SpawnPointMarker`)
- [x] **PER-015 · World** — Crear sistema de cambio de isla aditivo (`AdditiveIslandLoader` + `PortalInteractable`)
- [x] **PER-016 · Interaction** — Implementar interfaz unificada `IInteractable` + `InteractableBase`
- [x] **PER-017 · NPC** — Crear NPCs iniciales (`Dra. Luma` en Aldea Brisa + exhibiciones interactivas en Plaza de la Ciencia)
- [x] **PER-018 · Dialogue** — Implementar diálogos World-Space legibles en VR
- [x] **PER-019 · Agents** — Crear `AgentDefinitionSO`, `AgentInstance`, `AgentCollection` y `Agent_Nimbo.asset`
- [x] **PER-020 · Agents** — Crear prefab provisional de **Nimbo** + `AgentFollowerController`

## Siguiente Bloque — Hacia `v0.1 — The First Signal` (`PER-021` – `PER-028`)

- [x] **PER-021 · STEAM** — Construir UI World-Space interactiva del primer desafío de **Nimbo** (selección y evaluación de cristales naranjas en terminal)
- [x] **PER-022 · Quest** — Implementar cadena narrativa completa del Acto I en `AldeaBrisa` (despertar → Dra. Luma → rescatar a Nimbo → reparar terminal → activar portal a `PlazaDeLaCiencia`)
- [x] **PER-023 · UI** — Implementar Menú de Agentes (`Botón X`) e Inventario (`Botón Y`) en World-Space
- [x] **PER-024 · Agents** — Implementar habilidad contextual de **Nimbo** con `Gatillo Derecho` (escaneo de datos/cristales en el diorama)
- [x] **PER-025 · World** — Crear 2 interiores visitables en `AldeaBrisa` (Casa de Mito + Laboratorio de Dra. Luma)
- [x] **PER-026 · World** — Construir ventana `Perceptron — Island Builder` sobre `IslandConfigSO`
- [ ] **PER-027 · XR** — Probar y calibrar escala aparente tipo *Moss VR* (`1.5–3.0 m`) vs escala actual en Meta Quest 2
- [ ] **PER-028 · QA** — Perfilado de rendimiento (72 FPS estables en Quest 2) y prueba completa de 15–20 min de `v0.1`
