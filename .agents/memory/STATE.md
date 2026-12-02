# Estado Actual — PERCEPTRON (`Stylized Low-Poly Floating Island Diorama` · VR)

* **Versión actual:** `v0.1.0-rc3` (*The First Signal* — Portal vórtice realista, islas/suelos hiper-detallados y los **5 interiores** completos)
* **Paquete Android:** `com.perceptron.vr` (`Product Name: Perceptron`)
* **Motor:** Unity `6000.3.29f1` (6.3 LTS) · URP `17.3.0` · OpenXR `1.16.1` · Meta XR SDK `209.0.0` · NUnit `1.6.0`
* **Repositorio GitHub:** `https://github.com/Gualix/Perceptron.git` (`origin/main` conectado)
* **Escenas activas en Build Settings (8 escenas):**
  0. `Assets/_Scenes/AldeaBrisa.unity` (`Index 0` — Arco de portal con vórtice parallax, puente catenario, riscos con enredaderas, 4 islotes satélite, estanque cristalino, torre de viento, briznas 3D, hongos y 2 casas visitables)
  1. `Assets/_Scenes/PlazaDeLaCiencia.unity` (`Index 1` — Hub con portal vórtice, riscos/islotes satélite y puertas visitables a sus 3 edificios principales)
  2. `Assets/_Scenes/Interior_CasaMito.unity` (`Index 2` — Vigas expuestas, rayos de sol, chimenea encendida, cocina/comedor, cama con dosel, librero, maqueta e información de campo)
  3. `Assets/_Scenes/Interior_LabLuma.unity` (`Index 3` — Racks de telemetría, pizarra de dispersión, microscopio, matraces y simulador STEAM)
  4. `Assets/_Scenes/Interior_Observatorio.unity` (`Index 4` — Gran telescopio refractor, planetario holográfico de las 8 islas y archivo de cartas estelares)
  5. `Assets/_Scenes/Interior_Taller.unity` (`Index 5` — Muro cinético de 4 engranajes, fragua sintética, yunque y Cámara de Evolución de Agentes)
  6. `Assets/_Scenes/Interior_Invernadero.unity` (`Index 6` — Canal de riego con puente de madera, 3 terrarios de biomas y estación de biodiversidad)
  7. `Assets/_Scenes/Persistent_Core.unity` (`Index 7` — Único `OVRCameraRig` cargado aditivamente)

## Próximo Hito Prioritario (`Minijuegos STEAM estilo Mario Party`)
1. `PER-029`: Framework `SteamMinigameSession` (`_Core`) + `DioramaMinigameArena` (`_Gameplay`) (`3-2-1-¡YA!`).
2. `PER-030`: Minijuego 3D de **Nimbo** (*Cosecha de Cristales Limpios*) en `AldeaBrisa`.
3. `PER-028`: Perfilado final a 72 FPS estables en Meta Quest 2.
