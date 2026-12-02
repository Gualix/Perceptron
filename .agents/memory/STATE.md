# Estado Actual — PERCEPTRON (`Stylized Low-Poly Floating Island Diorama` · VR)

* **Versión actual:** `v0.1.0-rc1` (*The First Signal* — Core jugable completo implementado)
* **Paquete Android:** `com.perceptron.vr` (`Product Name: Perceptron`)
* **Motor:** Unity `6000.3.29f1` (6.3 LTS) · URP `17.3.0` · OpenXR `1.16.1` · Meta XR SDK `209.0.0` · NUnit `1.6.0`
* **Validación automatizada:** `14/14` pruebas NUnit EditMode en verde (`4.70 s`, cero errores de compilación)
* **Escenas activas en Build Settings:**
  0. `Assets/_Scenes/AldeaBrisa.unity` (`Build Index 0` — Isla inicial del Acto I: Casa de Mito, Lab de Luma, Dra. Luma reactiva, rescate de **Nimbo**, nodos escaneables, terminal STEAM reparable y portal norte condicional)
  1. `Assets/_Scenes/PlazaDeLaCiencia.unity` (`Build Index 1` — Hub central con Observatorio sincronizado al Acto I, Fuente Atómica, Taller, Laboratorio-Invernadero y nodo escaneable)
  2. `Assets/_Scenes/Interior_CasaMito.unity` (`Build Index 2` — Interior independiente cutaway con cuaderno de campo coleccionable)
  3. `Assets/_Scenes/Interior_LabLuma.unity` (`Build Index 3` — Interior independiente cutaway con muestras de calibración y simulador STEAM de práctica)
  4. `Assets/_Scenes/Persistent_Core.unity` (`Build Index 4` — Único `OVRCameraRig` cargado aditivamente)
* **Herramientas Editor:** `Perceptron/Generar Proyecto Completo` y `Perceptron/Island Builder...` (`PER-026`).

## Próximo Hito Prioritario (Cierre de `v0.1 — The First Signal`)
1. Conectar y subir rama `main` a GitHub (`https://github.com/Gualix/Perceptron.git`).
2. `PER-027`: Prueba en visor Meta Quest 2 y calibración de escala aparente tipo *Moss VR* (`1.5–3.0 m`).
3. `PER-028`: Perfilado de 72 FPS estables en Quest 2 y recorrido completo de 15–20 min.
