---
description: Implement a single backlog feature following Perceptron's 8-step mandatory cycle.
---
1. Read `Docs/BACKLOG.md`, `Docs/ARCHITECTURE.md`, and `.agents/memory/STATE.md`.
2. Present a concise implementation plan (files, `.asmdef` boundaries, acceptance criteria) before editing.
3. Implement pure logic in `Assets/_Core/` (no Unity refs), data in `Assets/_Data/`, presentation/gameplay in `Assets/_Gameplay/` or `Assets/_XR/`.
4. Add or update NUnit EditMode tests in `Assets/Tests/EditMode/`.
5. Run `powershell -ExecutionPolicy Bypass -File Tools\run-editmode-tests.ps1` and verify 0 failures.
6. Visually inspect any 3D scene/model changes via `PerceptronVisualInspector`.
7. Update `Docs/BACKLOG.md`, `Docs/ROADMAP.md`, and `.agents/memory/STATE.md`.
8. Summarize tested vs untested items clearly for Git commit.
