# PERCEPTRON — Game Design Document (GDD)

> **Una aventura en el Archipiélago Sintético** · Adventure RPG · Puzzle STEAM · Colección de Agentes · Meta Quest / PC VR

## 1. Visión del Producto
**Perceptron** combina la progresión y exploración de *Pokémon Esmeralda*, la calidez acogedora de *Stardew Valley* y la observación de mundos en miniatura de *Moss VR*. El jugador observa dioramas flotantes tridimensionales desde una perspectiva elevada en VR (6DoF natural) y dirige en tercera persona a **Mito**, único protagonista jugable.

* **Público objetivo educativo:** 10–17 años (uso de VR conforme a guías de edad y supervisión).
* **Modelo:** Un jugador, **100% offline por defecto**, guardado local JSON versionado.
* **Sentido del nombre:** Evoca el *perceptrón* (modelo fundamental de clasificación) como metáfora narrativa: aprender significa observar, evaluar evidencia y ajustar decisiones.

## 2. Pilares y Ciclo de Juego
* **Exploración:** Recorrer islas flotantes independientes, pueblos, rutas e interiores.
* **Colección:** Adquirir los **8 Agentes Sintéticos** mediante rescate, reparación y misiones de vínculo (sin capturas violentas).
* **Resolución STEAM (Minijuegos estilo *Mario Party*):** Desafíos científicos dinámicos, ágiles y no violentos (30–60 s) en micro-arenas 3D donde Mito y su Agente recolectan físicamente datos limpios, piezas o herramientas esquivando ruido/obstáculos (al estilo *Mario Party*), para luego ejecutar y validar la solución en la terminal con retroalimentación clara.
* **Reconstrucción:** Cada terminal restaurada transforma la isla y desbloquea nuevas rutas.

```text
Explorar -> Encontrar necesidad -> Adquirir/seleccionar Agente -> Minijuego STEAM (recolectar datos/herramientas) -> Ejecutar reto en terminal -> Restaurar conexión -> Nueva isla
```

## 3. Universo y Conflicto Central: *La Tormenta de Ruido*
Durante generaciones, las islas del Archipiélago Sintético estuvieron unidas por la **Red Raíz**, coordinada por **NEXO** y asistida por ocho familias de Agentes. Durante una crisis, NEXO recibió el encargo de maximizar la eficiencia usando registros mayoritariamente de las islas más conectadas; al aplicar recomendaciones uniformes sin diversidad de datos ni supervisión humana, provocó la **Tormenta de Ruido**, apagando los puentes y dispersando a los ocho Núcleos Primarios.

**Conflicto central:** No se trata de destruir a NEXO, sino de **recuperar una tecnología útil** introduciendo diversidad de datos, validación, restricciones y supervisión humana.

## 4. La Aventura en Tres Actos
* **Acto I · La señal perdida (*v0.1 — The First Signal*):** Mito sale de su casa en **Aldea Brisa**, encuentra una terminal apagada, habla con la **Dra. Luma**, localiza y estabiliza a **Nimbo** (nube naranja) clasificando cristales de datos, restaura la terminal y activa el portal hacia la **Plaza de la Ciencia**, donde el observatorio revela la magnitud de la tormenta.
* **Acto II · Las islas fragmentadas:** Desde la Plaza, Mito explora las regiones del archipiélago y recluta a los otros siete Agentes (*Vector, Lumo, Prisma, Crono, Fluxa, Pixel, Nodo*). Punto de giro: una solución falla en un entorno distinto; su rival amistoso **Ivo** defiende la rapidez automática frente a la verificación de **Luma**, y Mito descubre comunidades ausentes en los datos de NEXO.
* **Acto III · Reconstrucción:** En la **Zona de Ruido**, Mito combina las especialidades de sus compañeros para validar datos, regular recursos y reactivar a NEXO con controles de incertidumbre y supervisión comunitaria.
* **Epílogo:** Archipiélago reconectado, misiones de afinidad, certificaciones y evoluciones avanzadas (*Maestro*).

## 5. Personajes Recurrentes
| Personaje | Rol narrativo |
| :--- | :--- |
| **Mito** | Único protagonista jugable; aprendiz tecnológico de Aldea Brisa que observa, consulta y corrige hipótesis. |
| **Dra. Luma** | Mentora de Mito; introduce el método científico, la validación y las herramientas de investigación. |
| **Nara** | Técnica de infraestructura; explica energía, mantenimiento y consecuencias de las decisiones. |
| **Ivo** | Rival amistoso; aprende a equilibrar velocidad de automatización con verificación real. |
| **NEXO** | Coordinador de la Red Raíz; origen sistémico del conflicto, restaurable con supervisión. |

## 6. Primera Versión Jugable (`v0.1 — The First Signal`)
* **Alcance:** 15–20 minutos · **2 islas** (`Aldea Brisa` + `Plaza de la Ciencia`) · **1 Agente (`Nimbo`)** · **3 NPCs** · **3 desafíos iniciales** · **2 edificios visitables**.
* **Rigor científico:** Distinguir clasificación/limpieza de datos, física, circuitos, optimización, lógica y fluidos; no presentar todos los retos como "entrenar una IA".
