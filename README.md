# PERCEPTRON

> **Una aventura en el Archipiélago Sintético** — Adventure RPG · Puzzle STEAM · Colección de Agentes para **Meta Quest / PC VR** construido en **Unity 6.3 LTS (URP + OpenXR + Meta XR SDK)**.

## Identidad
* **Protagonista:** **Mito**, aprendiz tecnológico de Aldea Brisa, controlado en tercera persona sobre dioramas de islas flotantes en miniatura.
* **Compañeros:** **8 Agentes Sintéticos** (*Nimbo, Vector, Lumo, Prisma, Crono, Fluxa, Pixel, Nodo*) con 3 etapas evolutivas (*Núcleo → Especialista → Maestro*).
* **Jugabilidad:** Exploración de islas flotantes + desafíos científicos STEAM no violentos + reconstrucción de la Red Raíz (100% offline, guardado JSON local).

## Estructura del Repositorio
```text
Perceptron/
├── AGENTS.md          # Reglas persistentes del proyecto para Antigravity
├── README.md          # Guía rápida de entorno, pruebas y despliegue
├── .gitignore         # Ignorados estándar de Unity y builds
├── .agents/           # Reglas, workflows (/implement-feature, etc.), skills y memoria
├── Docs/              # Documentación canónica (GDD, ART_BIBLE, ARCHITECTURE, ROADMAP, BACKLOG, AGENT_DESIGN, LEVEL_DESIGN, DECISIONS)
├── Tools/             # Scripts CLI de pruebas NUnit y despliegue ADB a Meta Quest 2
└── Assets/
    ├── _Core/         # C# puro testeable con NUnit (sin referencias a Unity)
    ├── _Data/         # ScriptableObjects (AgentDefinitionSO, IslandConfigSO, ChallengeDefinitionSO)
    ├── _XR/           # Rig VR Diorama 6DoF, Input Touch/Desktop y bootstrap aditivo
    ├── _Gameplay/     # Mito, límites poligonales, portales, IInteractable, Agentes y UI World-Space
    ├── _Art/          # Modelos 3D Low-Poly optimizados (Mito, houseA, 4 árboles, 6 nubes), shaders y prefabs
    ├── _Scenes/       # PlazaDeLaCiencia.unity, AldeaBrisa.unity, Persistent_Core.unity
    ├── Editor/        # Generador de escenas/prefabs, inspector visual y build Quest 2
    └── Tests/         # Pruebas automatizadas EditMode (NUnit)
```

## Comandos Rápidos (PowerShell, con Unity Editor cerrado)
* **Ejecutar pruebas NUnit (EditMode):**
  ```powershell
  powershell -ExecutionPolicy Bypass -File Tools\run-editmode-tests.ps1
  ```
* **Detectar Meta Quest 2 vía ADB:**
  ```powershell
  powershell -ExecutionPolicy Bypass -File Tools\deploy-quest2.ps1 -DetectOnly
  ```
* **Compilar, instalar y ejecutar APK en Meta Quest 2 (`com.perceptron.vr`):**
  ```powershell
  powershell -ExecutionPolicy Bypass -File Tools\deploy-quest2.ps1
  ```

## Controles (Meta Quest Touch / Escritorio)
| Acción | Meta Quest Touch | Escritorio (Editor) |
| :--- | :--- | :--- |
| Mover a Mito (8 dir.) | Stick Izquierdo | `WASD` / Flechas |
| Rotar isla (`±90°`) | Stick Derecho Izq / Der | `Q` / `E` |
| Zoom suave diorama | Stick Derecho Arriba / Abajo | `+/PageUp` / `-/PageDown` |
| Interactuar / Confirmar | Botón `A` | `Enter` / `Espacio` |
| Cancelar / Cerrar | Botón `B` | `Esc` / `Backspace` |
| Menú de Agentes | Botón `X` | `X` |
| Inventario | Botón `Y` | `Y` / `I` |
| Habilidad de Agente | Gatillo Derecho | `F` |
| Recentrar cámara y zoom | Clic Stick Derecho | `R` |
| Pausa / Guardar | Botón Menú (Izq.) | `M` / `Tab` |
