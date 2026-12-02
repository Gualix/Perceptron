# PERCEPTRON — Diseño de los Ocho Agentes Sintéticos

## 1. Identidad General
Los **Agentes Sintéticos** son objetos animados con ojos expresivos, extremidades pequeñas, colores distintivos y siluetas inmediatamente legibles en VR. Representan las ocho capacidades complementarias de **NEXO**. Mito los adquiere mediante rescate, reparación, exploración y misiones de vínculo (nunca captura violenta).

## 2. Catálogo Oficial de los 8 Agentes (24 Formas Evolutivas)

| Agente | Forma Base (Núcleo) | Color | Especialidad STEAM | Evolución Visual Propuesta (`Núcleo → Especialista → Maestro`) | Primer Desafío Propuesto |
| :--- | :--- | :---: | :--- | :--- | :--- |
| **Nimbo** | Nube naranja | `#F28430` | Datos y procesamiento | Nube → cristales de datos → núcleo orbital | Clasificar y limpiar un conjunto de cristales |
| **Vector** | Cubo azul con flecha | `#3B82F6` | Física y movimiento | Cubo direccional → aletas → brújula vectorial | Orientar un vehículo virtual hacia un destino |
| **Lumo** | Bombilla amarilla | `#FACC15` | Energía y electricidad | Bombilla → anillos → halo energético | Completar un circuito eléctrico virtual |
| **Prisma** | Cristal violeta | `#A855F7` | Matemáticas y optimización | Prisma → tres cristales → conjunto orbital | Encontrar una ruta de menor costo |
| **Crono** | Reloj de arena coral | `#F97352` | Tiempo y predicción | Reloj → aro giratorio → anillos temporales | Predecir el siguiente elemento de una secuencia |
| **Fluxa** | Gota turquesa | `#22D3EE` | Fluidos y adaptación | Gota → fragmentos → corrientes orbitales | Regular el nivel de agua de un depósito virtual |
| **Pixel** | Cámara rosa | `#EC4899` | Visión artificial | Cámara → sensores → lentes multifocales | Reconocer y clasificar imágenes |
| **Nodo** | Cubo verde | `#65C43E` | Programación y lógica | Cubo → nodos conectados → estructura modular | Construir una secuencia de instrucciones lógicas |

## 3. Etapas Evolutivas y Estados
* **Etapas:** `Nucleus` (inicial) → `Specialist` (habilidad adicional y nuevos elementos visuales) → `Master` (dominio avanzado y silueta ampliada). Conservan siempre su nombre original.
* **Estados de ciclo de vida:** `Unacquired` → `Acquired` → `{ Stored | Available | Following }` → `SkillActive`.
* **Cooperación:** Terminales avanzadas combinan varios Agentes bajo dirección de Mito (ej. *Pixel* identifica → *Nodo* valida lógica → *Prisma* optimiza → *Lumo* energiza).

## 4. Prioridad de Producción
1. **Fase 05 (`v0.0.5` / `v0.1`):** Implementar y pulir completamente a **Nimbo** (adquisición, seguimiento, afinidad, primer desafío de clasificación).
2. **Fase 10 (`v0.3+`):** Incorporar los otros 7 Agentes y sus 21 evoluciones usando el mismo `AgentDefinitionSO` + prefabs sin cambiar el motor.
