# PERCEPTRON — Level Design & Regiones del Archipiélago

## 1. Reglas Fundamentales de Cada Isla
* Cada isla es una **escena Unity independiente** cargada aditivamente junto a `Persistent_Core.unity`.
* Superficie orgánica de césped low-poly rodeada de risco rocoso facetado y cielo con degradado + nubes blancas flotantes.
* **Límites caminables poligonales exactos (`IslandWalkableBounds`):** Mito siempre permanece sobre el terreno verde sin esquinas invisibles cuadradas.
* Cada isla contiene: identificador único (`IslandConfigSO`), puntos de aparición (`SpawnPointMarker`), NPCs/exhibiciones (`IInteractable`), terminales STEAM, portales señalizados y estado de restauración persistente.

## 2. Las Ocho Regiones del Archipiélago

| # | Región | Función Narrativa y Jugable | Estado en Unity |
| :-: | :--- | :--- | :---: |
| 1 | **Aldea Brisa** | Hogar de Mito, tutorial, Dra. Luma, terminal apagada y encuentro con **Nimbo** | `[x]` Prototipo jugable (`AldeaBrisa.unity`) |
| 2 | **Plaza de la Ciencia** | Centro de operaciones (Hub): Fuente Atómica, Observatorio, Taller, Laboratorio-Invernadero y Portal de Expediciones | `[x]` Activa en arranque (`PlazaDeLaCiencia.unity`) |
| 3 | **Bosque de Datos** | Clasificación, representatividad y descubrimiento de compañeros | `[ ]` Fase 10 |
| 4 | **Montañas Vectoriales** | Movimiento, fuerzas y transporte virtual (**Vector**) | `[ ]` Fase 10 |
| 5 | **Valle Glacial** | Cambio de condiciones, fricción y generalización (**Fluxa** / **Crono**) | `[ ]` Fase 10 |
| 6 | **Isla Termodinámica** | Energía, refrigeración y equilibrio térmico (**Lumo**) | `[ ]` Fase 10 |
| 7 | **Isla Sináptica** | Grafos, programación, lógica y rutas (**Nodo** / **Prisma** / **Pixel**) | `[ ]` Fase 10 |
| 8 | **Zona de Ruido** | Recuperación final de **NEXO** y desafíos cooperativos combinados | `[ ]` Fase 10 |

## 3. Estaciones Funcionales de la Plaza de la Ciencia
* **Fuente Atómica Central:** Progreso global de restauración del Archipiélago.
* **Observatorio de Datos:** Mapa del Archipiélago y estado de rutas.
* **Taller de Ingeniería (Engranajes):** Mejora, equipamiento y evolución de Agentes.
* **Laboratorio-Invernadero:** Organización de datos y recursos recolectados.
* **Portal de Expediciones + Puente Colgante:** Viaje directo a `Aldea Brisa` y regiones desbloqueadas.
