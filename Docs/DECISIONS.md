# PERCEPTRON — Architectural Decision Records (DECISIONS)

## ADR-001 · Motor y Plataforma XR
* **Decisión:** Unity `6000.3.29f1` (Unity 6.3 LTS), URP `17.3.0`, OpenXR `1.16.1`, Meta XR All-in-One SDK `209.0.0`, IL2CPP, ARM64, Vulkan, GameActivity, API 34, MSAA 4x, Linear, Single-Pass Instanced, HDR Off.
* **Motivo:** Configuración probada en hardware real Meta Quest 2 con 72 FPS estables y soporte LTS hasta diciembre de 2027.

## ADR-002 · Dirección Artística `Stylized Low-Poly Floating Island Diorama`
* **Decisión:** Terrenos de islas flotantes modulares construidos en Unity (polígono facetado + risco inferior en 3 tonos) + personajes, edificios, árboles y nubes Low-Poly mates con **GPU Instancing** y texturas `<= 1024px` (paletas UV en `Point` sin mipmaps).
* **Motivo:** Estética coherente tipo maqueta miniatura con presupuesto gráfico ideal para VR standalone.

## ADR-003 · Confort VR (Diorama 6DoF Antimareo)
* **Decisión:** Cámara VR sin locomoción POV ni inclinación/rotación forzada de la cabeza. Encuadre elevado `35°–45°`; Stick Izq. mueve a Mito en 8 direcciones, Stick Der. Izq/Der rota `Diorama_WorldRoot` `±90°` suavemente y Stick Der. Arriba/Abajo ajusta el zoom cómodamente dentro de límites seguros.
* **Motivo:** Cero mareo en Quest 2 tanto sentado como de pie; seguimiento natural 6DoF.

## ADR-004 · Repositorio Limpio e Independiente (`Perceptron`)
* **Decisión:** Crear `C:\Users\Arkantos\Documents\Unity\Perceptron` (`com.perceptron.vr`) migrando únicamente el núcleo VR, shaders y modelos Low-Poly validados, sin arrastrar código ni assets de prototipos anteriores.
* **Motivo:** Evita deuda técnica, acelera compilación/APK y respeta la arquitectura modular de 7 sistemas del Plan Maestro.

## ADR-005 · Arquitectura Offline-First y Guardado Local Versionado
* **Decisión:** Sin Firebase, sin servidores remotos y sin APIs de IA en runtime. Guardado local JSON versionado en `Application.persistentDataPath` con copia de seguridad `.bak`.
* **Motivo:** Máxima estabilidad, privacidad para público educativo (10–17 años) y cero dependencias externas.

## ADR-006 · Estrategia Vertical Slice (`Nimbo` primero)
* **Decisión:** Validar primero el ciclo completo con **Nimbo**, **Aldea Brisa**, **Plaza de la Ciencia** y el desafío de clasificación de cristales (`v0.1 — The First Signal`) antes de producir las 24 formas evolutivas y las 8 regiones.
* **Motivo:** Minimiza riesgo de retrabajo y demuestra el valor real del juego en visor desde las primeras semanas.

## ADR-007 · Build Index 0 Siempre es una Isla Jugable
* **Decisión:** `Persistent_Core.unity` nunca ocupa `Build Index 0`; se carga automáticamente de forma aditiva mediante `PersistentCoreBootstrap`. Para `v0.1`, `AldeaBrisa.unity` ocupa `Build Index 0` para iniciar directamente en el Acto I (*The First Signal*).
* **Motivo:** Garantiza que Android/Quest 2 arranque siempre directamente dentro de la isla inicial de Mito con iluminación, skybox y diorama activos.

## ADR-008 · UI World-Space por Foco (`Stick Izq. + A / B`) e Interiores Aditivos
* **Decisión:** Todos los paneles World-Space (Desafío STEAM de Cristales, Menú de Agentes `X`, Inventario `Y` y Diálogos) se operan por foco con `Stick Izquierdo + A / B`, sin puntero láser obligatorio. Los interiores (`Interior_CasaMito`, `Interior_LabLuma`) son escenas independientes cargadas aditivamente con `useSolidBackdrop = true` y retorno exacto por `SpawnPointMarker`.
* **Motivo:** Paridad 100% entre Meta Quest Touch y teclado de escritorio, cero fatiga de brazo en sesiones de 20 minutos y arquitectura escalable para futuros edificios.
