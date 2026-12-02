# PERCEPTRON — Roadmap Maestro de Desarrollo (12 Fases)

## 1. Fases del Proyecto

| Fase | Nombre | Estado | Resultado Verificable |
| :---: | :--- | :---: | :--- |
| **00** | Preproducción y configuración | `[x]` | Documentación (`Docs/`), `AGENTS.md`, `.agents/`, Unity 6.3 LTS, Git |
| **01** | Prueba técnica VR | `[x]` | URP + OpenXR + Meta XR SDK compilando y corriendo en Meta Quest 2 |
| **02** | Movimiento de Mito | `[x]` | Mito 3D animado, controles Touch + WASD, colisiones y cámara diorama + zoom |
| **03** | Sistema de mundo e islas | `[x]` | Islas flotantes facetadas (`PlazaDeLaCiencia`, `AldeaBrisa`), nubes, límites poligonales y portales |
| **04** | Interacciones y diálogos | `[x]` | `IInteractable`, carteles `[A]` auto-escalados, diálogos World-Space y portales |
| **05** | Sistema de Agentes | `[~]` | Base `_Core`/`_Data`/`_Gameplay` creada con **Nimbo**; falta misión de adquisición y Menú de Agentes (`X`) |
| **06** | Motor de desafíos STEAM | `[~]` | Evaluador puro `CrystalClassificationChallenge` en `_Core`; falta UI interactiva 3D/World-Space de cristales |
| **07** | Progresión RPG | `[~]` | `SaveSystem` JSON con respaldo y `StoryFlagStore` listos; falta UI de Inventario (`Y`), Misiones y Evolución |
| **08** | Vertical Slice (`v0.1`) | `[ ]` | Aventura completa *The First Signal* (15–20 min: Aldea Brisa → Nimbo → Terminal → Plaza de la Ciencia) |
| **09** | Optimización y validación | `[ ]` | Perfilado CPU/GPU a 72 FPS en Quest 2 / 90 FPS en Quest 3 + prueba de escala *Moss VR* |
| **10** | Producción de contenido | `[ ]` | 8 Agentes (24 evoluciones), 8 regiones, campaña completa de 3 Actos |
| **11** | Alpha, Beta y publicación | `[ ]` | QA integral, pulido final y distribución en Meta Horizon / PC VR |

## 2. Estrategia de Versiones

| Versión | Nombre | Objetivo | Estado |
| :--- | :--- | :--- | :---: |
| `0.0.1` | Foundation | Proyecto limpio, `Docs/`, `.asmdef` y Git | `[x]` |
| `0.0.2` | First View | Realidad virtual funcional en Meta Quest 2 | `[x]` |
| `0.0.3` | First Steps | Movimiento 3D de Mito, colisiones y diorama VR | `[x]` |
| `0.0.4` | Floating Worlds | Islas flotantes (`Plaza de la Ciencia` ↔ `Aldea Brisa`), nubes y portales | `[x]` |
| `0.0.5` | First Companion | Sistema completo de Agentes con **Nimbo** en juego | `[~]` (en curso) |
| `0.1.0` | **The First Signal** | **Primera aventura completa jugable (Vertical Slice)** | `[ ]` |
| `0.2.0` | Connected Islands | Expansión de regiones + `Island Builder` | `[ ]` |
| `0.3.0` | Agent Awakening | Evoluciones (*Especialista* / *Maestro*) y habilidades cooperativas | `[ ]` |
| `0.5.0` | Alpha | Sistemas principales completos | `[ ]` |
| `0.9.0` | Beta | Validación, rendimiento y correcciones | `[ ]` |
| `1.0.0` | Perceptron | Primera publicación | `[ ]` |
