# Estado Actual — PERCEPTRON (`Stylized Low-Poly Floating Island Diorama` · VR)

* **Versión actual:** `v0.1.0-rc2` (*The First Signal* — Cámara cercana, Mito `1.5x` y suelos/interiores detallados)
* **Paquete Android:** `com.perceptron.vr` (`Product Name: Perceptron`)
* **Motor:** Unity `6000.3.29f1` (6.3 LTS) · URP `17.3.0` · OpenXR `1.16.1` · Meta XR SDK `209.0.0` · NUnit `1.6.0`
* **Repositorio GitHub:** `https://github.com/Gualix/Perceptron.git` (`origin/main` conectado)
* **Validación automatizada:** `14/14` pruebas NUnit EditMode en verde; APK verificado en Meta Quest 2 (`1WMHHA42YC2132`)
* **Escenas activas en Build Settings:**
  0. `Assets/_Scenes/AldeaBrisa.unity` (`Index 0` — Cámara `15.5 m`, Mito `1.725 m` (`1.5x`), césped en capas, adoquines, faroles, cercas, flores, Dra. Luma `1.5x`, rescate de **Nimbo**, nodos escaneables, terminal STEAM y portal norte condicional)
  1. `Assets/_Scenes/PlazaDeLaCiencia.unity` (`Index 1` — Cámara `16.8 m`, mosaico central, faroles, jardineras, Observatorio sincronizado al Acto I y nodo escaneable)
  2. `Assets/_Scenes/Interior_CasaMito.unity` (`Index 2` — Cámara `10.2 m`, piso de tablones, ventana iluminada, estantería con libros, cama detallada, maqueta flotante y escritorio con cuaderno)
  3. `Assets/_Scenes/Interior_LabLuma.unity` (`Index 3` — Cámara `10.8 m`, baldosas ajedrezadas, racks de telemetría, pizarra de datos vs ruido, microscopio, matraces y consola STEAM)
  4. `Assets/_Scenes/Persistent_Core.unity` (`Index 4` — Único `OVRCameraRig` cargado aditivamente)

## Próximo Hito Prioritario (`Minijuegos STEAM estilo Mario Party`)
1. `PER-029`: Framework `SteamMinigameSession` (`_Core`) + `DioramaMinigameArena` (`_Gameplay`) con tarjeta rápida, cuenta `3-2-1-¡YA!`, cronómetro y marcador.
2. `PER-030`: Minijuego 3D de **Nimbo** (*Cosecha de Cristales Limpios*) en `AldeaBrisa`.
3. `PER-028`: Perfilado final a 72 FPS estables en Meta Quest 2.
