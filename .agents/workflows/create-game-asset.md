---
description: Import, optimize, and turn a 3D Low-Poly model into a Quest 2-ready prefab.
---
1. Inspect source `.fbx`/`.obj` and textures (triangle count vs `Docs/ART_BIBLE.md` budget).
2. Configure `ModelImporter` (`Humanoid` for characters with looped clips, `None` for buildings/props/nature; `Normals: Import` for faceted `.obj`).
3. Configure textures (`<= 1024px` Compressed + mipmaps for painted models; `Point` + Uncompressed + no mipmaps for UV color palettes).
4. Create/assign a URP Lit Matte material (`Smoothness 0.08`, `Metallic 0`, `enableInstancing = true`).
5. Normalize scale, ground pivot at `Y = 0`, add clean `BoxCollider` or `CapsuleCollider`, and save prefab under `Assets/_Art/Prefabs/`.
6. Render visual audit via `PerceptronVisualInspector` and inspect PNG before deploying.
