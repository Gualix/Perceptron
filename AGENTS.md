# PERCEPTRON — Project Instructions & Agent Rules

## Project Identity

**Perceptron** is a single-player VR adventure RPG focused on floating-island exploration, collectible synthetic companions (**8 Agents** with 3 evolution stages), and offline STEAM-based puzzles.

* **Engine:** Unity `6000.3.29f1` (Unity 6.3 LTS)
* **Language:** C# (English identifiers for code/assets; Spanish for UI & documentation)
* **Rendering:** URP `17.3.0` (MSAA 4x, Linear, HDR Off, Single-Pass Instanced, GPU Instancing)
* **XR:** OpenXR `1.16.1` + Meta XR All-in-One SDK `209.0.0` (Meta Quest 2 / Quest 3 / PC VR)
* **Android Package:** `com.perceptron.vr` (`Product Name`: `Perceptron`, API 34, IL2CPP, ARM64, Vulkan, GameActivity)
* **Art Direction:** `Stylized Low-Poly Floating Island Diorama` (faceted geometry, matte materials, floating white clouds, sky gradient, chunky chibi characters)

---

## 1. Non-Negotiable Game Design Rules

1. **Mito is the only playable protagonist.** All world interactions (movement, talking, collecting, activating terminals, ordering Agent skills) are performed by Mito.
2. **Agents are collectible companions** acquired via rescue, repair, exploration, and bond missions — never violent capture.
3. **Elevated 3/4 VR Diorama perspective (6DoF natural tracking):** The VR camera never replaces Mito and never forces artificial head tilt/rotation during gameplay. The player observes floating islands at `35°–45°` downward framing, rotates the diorama root (`Diorama_WorldRoot`) smoothly, and zooms comfortably with Right Stick Up/Down.
4. **STEAM scientific challenges replace traditional combat.** Distinguish accurately between data classification, physics, circuits, optimization, logic, and fluid control; do not falsely describe every challenge as "training an AI".
5. **Each island is an independent scene** connected via portals and spawn markers, with exact polygonal walkable bounds matching the green terrain.
6. **Offline-first by default:** Local versioned JSON saves in `Application.persistentDataPath` with atomic backup. No Firebase, cloud servers, or runtime AI APIs required.
7. **Build small, validate first:** Complete **`v0.1 — The First Signal`** (`Aldea Brisa` + `Plaza de la Ciencia` + `Nimbo` + crystal classification challenge) before producing all 24 evolutionary models and 8 regions.

---

## 2. Source of Truth & Context Hygiene

Consult `Docs/` before designing or implementing any module:
* `Docs/GDD.md` — Vision, 3-Act story (NEXO & Noise Storm), NPCs, `v0.1` slice.
* `Docs/ART_BIBLE.md` — Low-Poly floating island style, polygon budgets, palettes, textures.
* `Docs/ARCHITECTURE.md` — 7 modular systems & strict `.asmdef` dependency direction.
* `Docs/ROADMAP.md` — 12 phases (00–11) & version milestones (`0.0.1` → `1.0.0`).
* `Docs/BACKLOG.md` — Ordered tasks (`PER-001`..`PER-030`).
* `Docs/AGENT_DESIGN.md` — 8 Synthetic Agents (`Nimbo..Nodo`), 3 stages, cooperation.
* `Docs/LEVEL_DESIGN.md` — 8 Regions, `Aldea Brisa`, `Plaza de la Ciencia`, island rules.
* `Docs/DECISIONS.md` — Architectural Decision Records (ADRs).

**Context Rules:**
* Never scan or read generated folders (`Library/`, `Temp/`, `.utmp/`, `Builds/`, `Logs/`, `*.csproj`).
* Check `Temp\UnityLockfile` before running `Unity.exe -batchmode`.
* Never edit files inside `Library/PackageCache/`.
* Never delete existing `.meta` files or change Unity/package versions without explicit user approval.
* Keep `.agents/memory/STATE.md` (<80 lines), `BACKLOG.md` (<80 lines), and `DECISIONS.md` (<100 lines) updated at every milestone.

---

## 3. Software Architecture Invariants (`.asmdef`)

```text
Perceptron.Core (Pure C#, noEngineReferences: true)
  ▲
Perceptron.Data (ScriptableObjects)
  ▲
Perceptron.XR (OpenXR / Meta XR isolated)   &   Perceptron.Gameplay (XR-independent!)
  ▲
Perceptron.Editor  /  Perceptron.Tests.EditMode (NUnit)
```

* **FORBIDDEN in `Assets/_Core/`:** `UnityEngine`, `Unity.XR`, `OVR*`, or scene APIs (`noEngineReferences: true`).
* **Gameplay stays XR-independent:** `Assets/_Gameplay/` reads input and camera framing through clean interfaces/adapters in `Perceptron.XR` so WASD/Desktop and Meta Quest Touch work identically.
* **Single `OVRCameraRig`:** Owned exclusively by `Assets/_Scenes/Persistent_Core.unity`, loaded additively by `PersistentCoreBootstrap`. **Build Index `0` MUST always be a playable island scene** (never `Persistent_Core.unity`).
* **Unified Interaction:** All interactive objects implement `IInteractable` (`InteractableBase`).

---

## 4. Mandatory Development Cycle & Quest 2 Performance

1. Pick one task from `Docs/BACKLOG.md` → 2. Plan → 3. Implement → 4. Compile cleanly in Unity → 5. Run EditMode NUnit tests (`Tools\run-editmode-tests.ps1`) → 6. Visually validate → 7. Deploy/verify on Meta Quest 2 (`Tools\deploy-quest2.ps1`) → 8. Update `Docs/` & `.agents/memory/` & commit in Git.
* **Quest 2 Targets:** 72 FPS (`13.89 ms/frame`), Quest 3 90 FPS (`11.11 ms/frame`). Zero GC allocations in `Update()`. GPU Instancing enabled on all shared Low-Poly materials. Textures `<= 1024px` compressed with mipmaps (except palette textures: `Point`, `Uncompressed`, mipmaps OFF).
