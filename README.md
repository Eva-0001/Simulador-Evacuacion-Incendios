# Simulador de Evacuación e Incendios FICCT

Simulador 3D en primera persona ambientado en un edificio académico de cinco niveles (Planta Baja y cuatro pisos). El jugador afronta una emergencia por incendio: activa la alarma, se desplaza por el edificio, puede orientar y rescatar personas, y evacúa hasta el punto de encuentro mientras gestiona humo, fuego y rutas bloqueadas.

El proyecto se desarrolla en el contexto académico de la FICCT. Su objetivo es representar situaciones de evacuación y permitir observar cómo interactúan navegación de NPC, rutas de salida, sistemas de emergencia y acciones del jugador. Este README describe la implementación disponible y separa esa implementación de las pruebas funcionales que aún faltan.

## Tecnologías y estado del proyecto

- **Motor:** Unity 6, versión `6000.4.9f1` (Unity 6.4), según `ProjectSettings/ProjectVersion.txt`.
- **Renderizado:** Universal Render Pipeline (URP) `17.4.0`, con `Assets/Settings/PC_RPAsset.asset` y `Assets/Settings/PC_Renderer.asset`.
- **Navegación:** AI Navigation `2.0.12` y NavMesh (`Assets/Scripts/Navigation/FICCTNavMeshSetup.cs`).
- **Entrada:** el código del jugador lee ejes, teclas y mouse mediante `UnityEngine.Input`; el paquete Input System `1.19.0` también está instalado (`Assets/InputSystem_Actions.inputactions`).
- **Interfaz:** uGUI y TextMeshPro.
- **Recursos visuales:** Shader Graph para señalización (`Assets/Shaders/SG_SenalSalida.shadergraph`) y recursos de partículas bajo `Assets/UnityTechnologies/ParticlePack/`.
- **Pruebas automatizadas:** Unity Test Framework `1.6.0` está instalado; no se localizaron suites propias del simulador.

**Estado de validación:** **PROYECTO NO VALIDADO — REQUIERE PRUEBAS ADICIONALES.** La compilación estática fue satisfactoria y el proyecto compila, pero no se completó una partida funcional de principio a fin. Los puntos concretos que siguen sin verificarse están listados en [Limitaciones y validación pendiente](#limitaciones-y-validación-pendiente).

## Características implementadas

- Escena principal con Planta Baja y pisos `Piso_0` a `Piso_4`, con zonas académicas, circulación vertical, dos salidas y punto de encuentro.
- NPC de rutina y evacuación, tres personas atrapadas y una persona desorientada, gestionados mediante `NavMeshAgent` y waypoints.
- Alarma que inicia el estado de emergencia y coordina iluminación, señalización, evacuación e inicio de incendios.
- Señalización de salida controlada por `EmergencySignController` sobre un conjunto de renderers, con estados `Normal`, `Emergency` y `Blocked`.
- Zonas de fuego pequeñas y grandes, efectos de partículas y propagación entre zonas relacionadas.
- Zonas de humo que aplican daño distinto según el jugador esté de pie o agachado.
- Recogida y uso de extintores. El código impide extinguir fuegos grandes.
- Bloqueador dinámico con `NavMeshObstacle` y `carving`, que notifica a los NPC y a las señales de salida.
- HUD con tiempo, estado, contadores, salud, extintor e interacción; mensajes temporales y panel de resultados/reinicio.
- Detalle de ambientación: 14 computadoras Mac en el Aula 11 (`Mac_Computer.prefab`), presentes en el proyecto pero **aún no consolidadas en la escena oficial** (ver *Limitaciones*).

Estas características se contrastaron con scripts y con la escena del proyecto. **No se consideran funcionalmente validadas en una partida completa.**

## Requisitos del sistema y dependencias

### Desarrollo en Unity

- El entorno de desarrollo registrado es Windows y la versión del Editor del proyecto es Unity `6000.4.9f1`.
- Abrir con esa versión evita diferencias de Editor y de paquetes. El proyecto depende, entre otros, de URP `17.4.0`, AI Navigation `2.0.12`, Input System `1.19.0` y uGUI `2.0.0`, declarados en `Packages/manifest.json`.
- Se necesita Unity Hub y espacio para el proyecto, su caché de paquetes y los recursos incluidos. **No hay un mínimo de CPU, memoria, GPU o almacenamiento documentado para este simulador.**

### Ejecución del build

- El build de Windows existe, pero **no se distribuye a través del repositorio** por su tamaño (ver [Ejecutable (build)](#ejecutable-build)).
- Los requisitos mínimos de hardware y la compatibilidad final del ejecutable **no están medidos**; deben determinarse probándolo en un equipo Windows de destino.

## Instalación y ejecución

### Clonar el repositorio

El remoto configurado en Git es:

```powershell
git clone https://github.com/Eva-0001/Simulador-Evacuacion-Incendios.git
```

### Abrir y ejecutar en Unity

1. En Unity Hub, selecciona **Add project from disk** y elige la carpeta raíz del repositorio, donde están `Assets/`, `Packages/` y `ProjectSettings/`.
2. Abre el proyecto con Unity `6000.4.9f1` y espera a que Unity termine de importar y resolver los paquetes.
3. Abre `Assets/Scenes/EscenaPrincipal_FICCT.unity`. Es la escena habilitada en Build Settings (`ProjectSettings/EditorBuildSettings.asset`).
4. Pulsa **Play** para iniciar la escena.

La herramienta `Assets/Editor/FICCTSceneIntegrator.cs` es una utilidad de Editor y puede sobrescribir contenido de escena. **No es un paso necesario para abrir o ejecutar la escena existente**; no la ejecutes como parte de la instalación rutinaria. Lo mismo aplica a `Assets/Editor/FICCTNavMeshBakeAndValidate.cs`, `Assets/Editor/ColocarEscombros.cs` y `Assets/Editor/FICCTAula11MacBuilder.cs`.

### Generar un Build de Windows

1. Instala **Windows Build Support** para Unity `6000.4.9f1`.
2. Abre **Build Profiles**, selecciona Windows y confirma que `Assets/Scenes/EscenaPrincipal_FICCT.unity` esté incluida.
3. Genera el build en una carpeta local (por convención, `Builds/`).

La carpeta `Builds/` está excluida por `.gitignore`: **no se sube al repositorio**.

## Ejecutable (build)

El ejecutable de Windows **no está incluido en el repositorio** porque la carpeta `Builds/` ocupa más de 200 MB y está excluida por `.gitignore`. Se distribuye mediante un enlace externo (Google Drive o GitHub Releases).

| Dato | Valor |
|---|---|
| Carpeta local del build | `Builds/` |
| Ejecutable | `Builds/Simulador de Evacuación e Incendios FICCT.exe` |
| Plataforma | Windows x86-64 |
| Generado con | Unity `6000.4.9f1` |
| Fecha del build local verificado | 2026-12-13 |
| **Descarga** | **ENLACE_DE_DESCARGA_AQUI** |

> Nota de honestidad: el build del 2026-12-13 se generó desde la escena oficial de esa fecha, que **no incluye** las computadoras Mac del Aula 11. Si se regenera el build después de consolidar esa escena, hay que reemplazar este enlace.

## Video de demostración

Grabación del recorrido y de las mecánicas principales (alarma, NPC, rescate, incendios, extintor, punto de encuentro y pantalla de resultados).

**Enlace del video:** **ENLACE_DEL_VIDEO_AQUI**

## Controles del jugador

Controles verificados en `Assets/Scripts/Jugador/FICCTFirstPersonController.cs`, `Assets/Scripts/Jugador/PlayerInteraction.cs`, `Assets/Scripts/Incendios/ExtinguisherPickup.cs` y `Assets/Scripts/Incendios/ExtinguisherTool.cs`. Su respuesta práctica en una partida completa sigue pendiente de validación.

| Acción | Control |
|---|---|
| Moverse | `W`, `A`, `S`, `D` (ejes `Vertical` y `Horizontal`) |
| Mirar | Mouse |
| Correr | `Shift` izquierdo |
| Agacharse | Mantener `Ctrl` izquierdo |
| Interactuar con alarma o NPC | `E` |
| **Recoger un extintor** | **`F`** (`ExtinguisherPickup.pickupKey`) |
| **Usar el extintor equipado** | **Mantener clic izquierdo** (`ExtinguisherTool`, `Input.GetMouseButton(0)`) |
| Liberar cursor | `Esc` |
| Capturar cursor | Clic izquierdo |

## Misiones, objetivos y fin de la simulación

La configuración de `Assets/Scripts/Core/SimulationManager.cs` define **24 evacuados** (`totalEvacuees`), **3 personas a rescatar** (`totalPeopleToSave`) y **2 misiones** (`totalMissions`). `NPCSpawner.cs` genera 20 NPC normales, 3 atrapados (juntos en el Aula 12) y 1 desorientado. Evacuados y rescatados se registran en contadores separados.

| Objetivo | Funcionamiento según el código |
|---|---|
| Activar emergencia | Interactuar con `AlarmButton` usando `E`. Con `countsAsMission = true` registra una de las dos misiones. |
| Evacuar personas | Los NPC normales inician su evacuación durante `Emergency`; se registran al llegar a su salida asignada según `EvacuationNPC`. |
| Rescatar atrapados | Interactuar con `E` sobre cada NPC `Trapped` durante la emergencia y guiarlo. `SimulationManager` registra cada rescate una sola vez al llegar al punto de encuentro; al llegar a 3/3 marca `IsRescueMissionCompleted` y suma la segunda misión. |
| Ayudar al desorientado | Interactuar con el NPC desorientado usando `E`; después evacúa por su propio flujo. |
| Extinguir incendios | Recoger un extintor con `F` y mantener clic izquierdo apuntando a un fuego. `FireZone.ApplyExtinguisher` devuelve `false` si el fuego es `Large`. Objetivo opcional. |
| Llegar al punto de encuentro | `MeetingPointTrigger` completa la simulación **solo si** el jugador está dentro del trigger, el estado es `Emergency` **y** `IsRescueMissionCompleted` es verdadero (3/3 rescates). |
| Fracaso | `PlayerHealth` notifica la muerte al llegar a 0 y el manager pasa a `Failed`. |
| Reiniciar | El botón **Reintentar** llama a `SimulationResultsUI.RetrySimulation()`, que solicita el reinicio del manager y de los sistemas suscritos. El ciclo completo no está probado. |

La alarma es necesaria para iniciar el estado de emergencia. **El éxito ya no depende únicamente de pisar el punto de encuentro: `MeetingPointTrigger.OnTriggerStay` exige los tres rescates completos** (`IsRescueMissionCompleted`) además del estado `Emergency`. La extinción de fuegos pequeños y la ayuda al desorientado siguen siendo acciones opcionales.

## Trazabilidad de requisitos académicos

**IMPLEMENTADO, NO PROBADO** indica que la lógica existe en el código y en la escena, sin una prueba funcional suficiente en Play Mode. **PARCIAL** indica una limitación identificada. **PENDIENTE** indica que no se pudo verificar. La compilación no cuenta como prueba funcional.

| Requisito académico | Dónde está implementado (ruta verificada) | Estado |
|---|---|---|
| 1. Edificio de al menos cuatro pisos | `Assets/Scenes/EscenaPrincipal_FICCT.unity` (objetos `Piso_0`…`Piso_4`); `Assets/Editor/FICCTBuildingGenerator/FICCTUpperFloors.cs`; `Assets/Editor/FICCTBuildingGenerator/FICCTGroundFloor.cs` | IMPLEMENTADO, NO PROBADO |
| 2. Aulas, laboratorio, escaleras y patio | `Assets/Editor/FICCTBuildingGenerator/FICCTFurniture.cs`; `Assets/Editor/FICCTBuildingGenerator/FICCTStairs.cs`; escena (`Aula 11`, `Aula 12`, `Laboratorio de Computacion`, `Bancas_PlantaBaja`) | IMPLEMENTADO, NO PROBADO |
| 3. Dos salidas como mínimo | Escena (`SalidaPrincipal`, `SalidaEmergencia`); `Assets/Scripts/NPC/NPCSpawner.cs` (`exitPoints`); `Assets/Scripts/NPC/EvacuationNPC.cs` | IMPLEMENTADO, NO PROBADO |
| 4. Colisiones | `Assets/Scripts/Jugador/FICCTFirstPersonController.cs` (`CharacterController`); colliders de la escena | IMPLEMENTADO, NO PROBADO |
| 5. Al menos 20 NPC | `Assets/Scripts/NPC/NPCSpawner.cs` (20 + 3 + 1); `Assets/Prefabricados/Personajes/NPC_Evacuacion.prefab` | IMPLEMENTADO, NO PROBADO |
| 6. Navegación NavMesh | `Assets/Scripts/Navigation/FICCTNavMeshSetup.cs`; `Assets/Scripts/NPC/EvacuationNPC.cs`; `Assets/Scripts/NPC/NPCWaypointPatrol.cs` | IMPLEMENTADO, NO PROBADO |
| 7. Rutina previa a la emergencia | `Assets/Scripts/NPC/NPCWaypointPatrol.cs`; `Assets/Scripts/NPC/EvacuationNPC.cs` | IMPLEMENTADO, NO PROBADO |
| 8. Evacuación tras activar la alarma | `Assets/Scripts/Emergencias/AlarmButton.cs`; `Assets/Scripts/Core/SimulationManager.cs`; `Assets/Scripts/NPC/EvacuationNPC.cs` | IMPLEMENTADO, NO PROBADO |
| 9. Personas atrapadas y rescate | `Assets/Scripts/NPC/NPCSpawner.cs`; `Assets/Scripts/NPC/EvacuationNPC.cs`; `Assets/Scripts/Core/SimulationManager.cs` | IMPLEMENTADO, NO PROBADO |
| 10. Al menos una misión adicional | `Assets/Scripts/Emergencias/AlarmButton.cs` (`countsAsMission`); `Assets/Scripts/Core/SimulationManager.cs` (`totalMissions = 2`) | IMPLEMENTADO, NO PROBADO |
| 11. Pantalla de resultados | `Assets/Scripts/UI/SimulationResultsUI.cs`; `Assets/Scripts/UI/SimulationHUD.cs` | IMPLEMENTADO, NO PROBADO |
| 12. Recogida y uso de extintores | `Assets/Scripts/Incendios/ExtinguisherPickup.cs` (tecla `F`); `Assets/Scripts/Incendios/ExtinguisherTool.cs` (clic izquierdo) | IMPLEMENTADO, NO PROBADO |
| 13. Extinción de incendios pequeños | `Assets/Scripts/Incendios/FireZone.cs` (`ApplyExtinguisher`); `Assets/Scripts/Incendios/ExtinguisherTool.cs` | IMPLEMENTADO, NO PROBADO |
| 14. Incendios grandes no extinguibles | `Assets/Scripts/Incendios/FireZone.cs` (`if (fireSize == FireSize.Large) return false;`) | IMPLEMENTADO, NO PROBADO |
| 15. Propagación de fuego y humo | `Assets/Scripts/Incendios/FirePropagationManager.cs`; `Assets/Scripts/Incendios/FireZone.cs`; `Assets/Scripts/Incendios/SmokeZone.cs` | IMPLEMENTADO, NO PROBADO |
| 16. Daño por humo y postura | `Assets/Scripts/Incendios/SmokeZone.cs` (12 HP/s de pie, 4 HP/s agachado); `Assets/Scripts/Jugador/PlayerHealth.cs` | IMPLEMENTADO, NO PROBADO |
| 17. Bloqueo dinámico de rutas | `Assets/Scripts/NPC/DynamicRouteBlocker.cs` (`NavMeshObstacle` + carving) | IMPLEMENTADO, NO PROBADO |
| 18. Recálculo de rutas de NPC | `Assets/Scripts/NPC/DynamicRouteBlocker.cs` (eventos); `Assets/Scripts/NPC/EvacuationNPC.cs` | IMPLEMENTADO, NO PROBADO |
| 19. Señalización de emergencia | `Assets/Scripts/Emergencias/EmergencySignController.cs` (controla **todas** las señales vía `signRenderers`, estados `Normal`/`Emergency`/`Blocked`); `Assets/Shaders/SG_SenalSalida.shadergraph`; `Assets/Materiales/FICCT/SenalSalida.mat` | IMPLEMENTADO, NO PROBADO |
| 20. Iluminación normal y de emergencia | `Assets/Scripts/Emergencias/EmergencyLightingController.cs` (`normalLightsRoot` / `emergencyLightsRoot`) | IMPLEMENTADO, NO PROBADO |
| 21. Reinicio de la simulación | `Assets/Scripts/UI/SimulationResultsUI.cs`; `Assets/Scripts/Core/SimulationManager.cs` (`OnSimulationReset`) | IMPLEMENTADO, NO PROBADO |
| Extra: computadoras interactivas del Aula 11 | `Assets/Scripts/Edificio/MacComputerInteractable.cs`; `Assets/Prefabricados/Entorno/Mac_Computer.prefab` | IMPLEMENTADO, NO INTEGRADO EN LA ESCENA OFICIAL |

## Arquitectura y organización

| Carpeta / sistema | Responsabilidad |
|---|---|
| `Assets/Scripts/Core/` | Estado, cronómetro, contadores y eventos globales (`SimulationManager`). |
| `Assets/Scripts/Jugador/` | Cámara, movimiento, salud e interacción del jugador (`FICCTFirstPersonController`, `PlayerInteraction`, `PlayerHealth`, `IInteractable`). |
| `Assets/Scripts/NPC/` | Generación, patrullaje, evacuación, rescate y bloqueo de rutas. |
| `Assets/Scripts/Navigation/` | Configuración del NavMesh de FICCT. |
| `Assets/Scripts/Emergencias/` | Alarma, iluminación, señalización y punto de encuentro. |
| `Assets/Scripts/Incendios/` | Fuego, propagación, humo y recogida/uso de extintores. |
| `Assets/Scripts/Edificio/` | Puertas de ascensor y computadoras interactivas. |
| `Assets/Scripts/UI/` | HUD, mensajes temporales, resultados y reinicio. |
| `Assets/Editor/` | Herramientas de Editor, auditoría, construcción de NPC e integración. No son necesarias para iniciar la escena existente. |

Scripts de referencia:

- `SimulationManager.cs`: estados `Ready`, `Emergency`, `Completed` y `Failed`, cronómetro, misiones y contadores.
- `FICCTFirstPersonController.cs`, `PlayerInteraction.cs`, `PlayerHealth.cs`: control, entrada y estado del jugador.
- `NPCSpawner.cs`, `NPCWaypointPatrol.cs`, `EvacuationNPC.cs`, `NPCHumanoidAppearance.cs`: generación, rutina, evacuación y rescate.
- `FireZone.cs`, `FirePropagationManager.cs`, `SmokeZone.cs`, `ExtinguisherPickup.cs`, `ExtinguisherTool.cs`: incendio, humo y extinción.
- `AlarmButton.cs`, `MeetingPointTrigger.cs`, `EmergencyLightingController.cs`, `EmergencySignController.cs`: emergencia y salidas.
- `SimulationHUD.cs`, `SimulationMessageUI.cs`, `SimulationResultsUI.cs`: presentación de estado y resultados.

## Estructura del repositorio

```text
Simulador-Evacuacion-Incendios/
├── Assets/
│   ├── Animaciones/
│   ├── Editor/
│   │   └── FICCTBuildingGenerator/
│   ├── Materiales/FICCT/
│   ├── Prefabricados/
│   │   ├── Entorno/
│   │   └── Personajes/
│   ├── Scenes/
│   │   └── Pruebas/
│   ├── Scripts/{Core,Edificio,Emergencias,Incendios,Jugador,Navigation,NPC,UI}/
│   ├── Settings/
│   ├── Shaders/
│   └── UnityTechnologies/ParticlePack/
├── Packages/
└── ProjectSettings/
```

`Assets/Scenes/EscenaPrincipal_FICCT.unity` es la escena incluida en Build Settings. El proyecto también conserva escenas auxiliares y recursos de prueba; no se deben tratar automáticamente como escenas de entrega.

**Carpetas que no están en el repositorio** (excluidas por `.gitignore`): `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Builds/`, `Backups/`, `Respaldos/`, `Documentacion/` y los archivos generados por el IDE. Por eso este README no enlaza a la documentación interna: no viaja con el repositorio.

## Limitaciones y validación pendiente

El estado oficial continúa siendo **PROYECTO NO VALIDADO — REQUIERE PRUEBAS ADICIONALES**.

- No se completó una partida funcional de principio a fin en Play Mode.
- No se verificaron de forma sostenida: desplazamiento, carrera, agacharse, interacción con alarma, rescate de 3/3, llegada al punto de encuentro, extinción de fuegos, propagación, daño real por humo, bloqueo/recálculo de rutas, éxito, fracaso ni reinicio integral.
- `MeetingPointTrigger` exige `IsRescueMissionCompleted`, pero **no se comprobó en ejecución** que los tres rescates se registren correctamente y desbloqueen el final.
- `EmergencySignController` controla el conjunto de renderers de señal, pero **no se verificó visualmente** que todos los carteles de la escena estén asignados en ese arreglo.
- Las 14 computadoras Mac del Aula 11 (`Assets/Prefabricados/Entorno/Mac_Computer.prefab`) existen en el proyecto, pero **no están integradas en `Assets/Scenes/EscenaPrincipal_FICCT.unity`**; el build del 2026-12-13 tampoco las incluye.
- El build de Windows no se probó en un equipo de destino distinto al de desarrollo; los requisitos mínimos de hardware no están medidos.
- No se localizaron excepciones activas en la última compilación, pero tampoco existe una suite automatizada propia que lo certifique.
- Los enlaces de descarga del build y del video son marcadores pendientes de reemplazo (`ENLACE_DE_DESCARGA_AQUI`, `ENLACE_DEL_VIDEO_AQUI`).

## Equipo y créditos

El proyecto es un trabajo académico de la FICCT. Este README no atribuye nombres de integrantes porque no están registrados en los archivos del repositorio. Los recursos de partículas provienen de `Assets/UnityTechnologies/ParticlePack/`; los créditos individuales y las condiciones de licencia de esos recursos no están detallados en el repositorio.
