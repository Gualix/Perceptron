# PERCEPTRON — Arquitectura de Software

## 1. Principios Arquitectónicos
1. **Aislamiento total del dominio (`Perceptron.Core`):** C# puro con `noEngineReferences: true`, 100% testeable con NUnit EditMode sin abrir escenas ni requerir visor VR.
2. **Gameplay independiente de XR:** `Perceptron.Gameplay` nunca acopla su lógica a APIs específicas de Meta Quest; lee acciones normalizadas desde `IPerceptronInputSource` (`Perceptron.XR`).
3. **Contenido *Data-Driven*:** Agentes (`AgentDefinitionSO`), islas (`IslandConfigSO`) y desafíos (`ChallengeDefinitionSO`) viven en `ScriptableObjects` (`Assets/_Data/`) para escalar sin reescribir código.
4. **Un único `OVRCameraRig`:** Vive exclusivamente en `Assets/_Scenes/Persistent_Core.unity`, cargado de forma aditiva por `PersistentCoreBootstrap`. **Build Index `0` siempre es una isla jugable.**

## 2. Los 7 Sistemas Modulares y Grafo `.asmdef`

```text
                ┌─────────────────────────────┐
                │       Perceptron.Core       │  (C# puro: Estados, Agentes, Desafíos STEAM, SaveSystem JSON)
                └──────────────▲──────────────┘
                               │
                ┌──────────────┴──────────────┐
                │       Perceptron.Data       │  (ScriptableObjects: AgentDefinitionSO, IslandConfigSO, ChallengeDefinitionSO)
                └──────────────▲──────────────┘
                               │
         ┌─────────────────────┴─────────────────────┐
         │                                           │
┌────────┴────────┐                         ┌────────┴───────────┐
│  Perceptron.XR  │◄────────────────────────│ Perceptron.Gameplay│
│ (DioramaRig,    │  (IPerceptronInput,     │ (Player, World,    │
│  Input, Boot)   │   DioramaCameraRig)     │  IInteractable,    │
└─────────────────┘                         │  Agents, UI)       │
                                            └────────────────────┘
                               ▲
         ┌─────────────────────┴─────────────────────┐
         │                                           │
┌────────┴──────────┐                       ┌────────┴────────────────┐
│ Perceptron.Editor │                       │ Perceptron.Tests.Edit   │
└───────────────────┘                       └─────────────────────────┘
```

## 3. Contratos Clave
* **`IInteractable` (`Assets/_Gameplay/Interaction/IInteractable.cs`):**
  ```csharp
  public interface IInteractable
  {
      bool CanInteract(PlayerContext player);
      string GetInteractionLabel();
      Vector3 GetPromptWorldPosition();
      float GetInteractRadius();
      void Interact(PlayerContext player);
  }
  ```
* **`IslandWalkableBounds` (`Assets/_Gameplay/World/IslandWalkableBounds.cs`):** Recorte exacto mediante polígono convexo 2D en espacio local de `Diorama_WorldRoot` (cero GC), garantizando que Mito nunca abandone la superficie verde de ninguna isla flotante.
* **Arquitectura de Agentes (3 capas):**
  1. `AgentDefinitionSO` (`_Data`) — identidad, color, especialidad, habilidades y 3 etapas evolutivas.
  2. `AgentInstance` (`_Core`) — afinidad, experiencia, etapa (`Nucleus`/`Specialist`/`Master`), estado (`Unacquired`/`Stored`/`Available`/`Following`/`SkillActive`).
  3. `AgentFollowerController` (`_Gameplay`) — representación visual 3D y seguimiento suave detrás de Mito.
* **`SaveSystem` (`_Core/Persistence/SaveSystem.cs`):** Guardado local JSON versionado en `Application.persistentDataPath` con archivo de respaldo `.bak` para recuperación segura ante cierres inesperados.
