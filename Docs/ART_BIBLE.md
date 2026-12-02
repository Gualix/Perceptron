# PERCEPTRON — Art Bible (`Stylized Low-Poly Floating Island Diorama`)

## 1. Dirección Artística Oficial
* **Estilo:** Maquetas tridimensionales de islas flotantes en **Low-Poly estilizado**, geometría facetada (*flat-shaded*), materiales mates (`Smoothness 0.06–0.12`, `Metallic 0`), colores cálidos y saturados, sin pixel art y sin fotorrealismo.
* **Personajes:** Proporciones *Chunky Low-Poly Chibi* legibles a distancia de diorama VR.
  * **Mito:** cabello negro, ojos verdes, chaqueta oscura con detalles claros (o versión aprobada actual `HeroMito.fbx`), camiseta verde/turquesa y jeans.
  * **Agentes:** 8 objetos animados expresivos con siluetas y colores inmediatamente distinguibles (*Nimbo* naranja, *Vector* azul, *Lumo* amarillo, *Prisma* violeta, *Crono* coral, *Fluxa* turquesa, *Pixel* rosa, *Nodo* verde).
* **Entorno flotante:** Islas con borde superior de césped orgánico facetado y risco rocoso inferior en 3 tonos tierra, rodeadas de **nubes blancas poligonales flotantes** (`Nubes_LowPoly_Unity`) sobre un **cielo degradado turquesa suave** (`EmeraldVR/CozyDiorama_SkyGradient`).

## 2. Presupuesto Gráfico y Rendimiento (Meta Quest 2 / Quest 3)
* **Objetivo FPS:** Meta Quest 2 **72 FPS** (`13.89 ms/frame`) · Meta Quest 3 **90 FPS** (`11.11 ms/frame`).
* **Pipeline URP Mobile:** `MSAA 4x`, `Color Space = Linear`, `Single-Pass Instanced`, `HDR = Off`, **GPU Instancing activo** en todos los materiales compartidos, sin *Depth of Field* ni SSAO de pantalla completa.

| Categoría de Modelo | Presupuesto Objetivo (triángulos) | Nota de Producción |
| :--- | :---: | :--- |
| Mito (Protagonista) | 2,000 – 4,000 (actual `5,985`, aceptado al ser único) | Humanoid Rig, Quads, Delighting ON |
| NPC | 1,000 – 3,000 | Humanoid o simple idle |
| Agente — Fase Núcleo | 300 – 800 | Geometría limpia y expresiva |
| Agente — Fase Especialista | 600 – 1,200 | Añade piezas/accesorios distintivos |
| Agente — Fase Maestro | 1,000 – 2,000 | Silueta ampliada manteniendo estilo simple |
| Árbol | 80 – 300 (actual `140–400` faces, 1 material compartido) | `TreePalette.png` Point, sin mipmaps |
| Nube | 80 – 400 (actual `240–400` faces, 1 material compartido) | `Cloud_Albedo.png` Point, sin sombras |
| Roca / Prop menor | 20 – 80 | Malla facetada plana |
| Casa | 300 – 1,000 (actual `houseA.fbx` `2,099`, optimizado `1024px`) | Sin rig, pivote en el suelo |
| Edificio principal | 1,000 – 2,500 | Observatorio, Taller, Laboratorio |
| Base de isla flotante | 300 – 1,500 | 12 lados + 3 anillos de risco facetado |

## 3. Reglas de Texturas y Materiales
* **Texturas fotográficas / Tripo 3D (`HeroMito`, `houseA`):** `maxTextureSize <= 1024`, `Compressed`, `Mipmaps ON`.
* **Texturas de paleta UV (`TreePalette.png`, `Cloud_Albedo.png`):** `FilterMode = Point`, `Compression = None`, `Mipmaps = OFF`, `WrapMode = Clamp` para evitar sangrado de color.
* **Iluminación:** Una sola luz direccional cálida (`#FFF5DD`, sombras suaves) + iluminación ambiental *Trilight* limpia (`#A8E6F0` / `#7BB8A2` / `#3F6875`).
