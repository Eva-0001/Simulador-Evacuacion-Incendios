# Simulador de Evacuación e Incendios FICCT

Simulador 3D en primera persona ambientado en un edificio académico de cinco niveles (Planta Baja y cuatro pisos). El jugador afronta una emergencia por incendio: activa la alarma, se desplaza por el edificio, puede orientar y rescatar personas, y evacúa hasta el punto de encuentro mientras gestiona humo, fuego y rutas bloqueadas.

🎥 **Video de demostración (3:08):** [Ver video en Google Drive](https://drive.google.com/drive/folders/1h0DKWxCViE_UduTRGaqS75MwDowtmHGt?usp=sharing)

El proyecto se desarrolla en el contexto académico de la FICCT. Su objetivo es representar situaciones de evacuación y permitir observar cómo interactúan navegación de NPC, rutas de salida, sistemas de emergencia y acciones del jugador. Este README describe la implementación disponible y los resultados de la partida de prueba registrada.

## Tecnologías y estado del proyecto

- **Motor:** Unity 6, versión `6000.4.9f1` (Unity 6.4), según `ProjectSettings/ProjectVersion.txt`.
- **Renderizado:** Universal Render Pipeline (URP) `17.4.0`, con `Assets/Settings/PC_RPAsset.asset` y `Assets/Settings/PC_Renderer.asset`.
- **Navegación:** AI Navigation `2.0.12` y NavMesh (`Assets/Scripts/Navigation/FICCTNavMeshSetup.cs`).
- **Entrada:** el código del jugador lee ejes, teclas y mouse mediante `UnityEngine.Input`; el paquete Input System `1.19.0` también está instalado (`Assets/InputSystem_Actions.inputactions`).
- **Interfaz:** uGUI y TextMeshPro.
- **Recursos visuales:** Shader Graph para señalización (`Assets/Shaders/SG_SenalSalida.shadergraph`) y recursos de partículas bajo `Assets/UnityTechnologies/ParticlePack/`.
- **Pruebas automatizadas:** Unity Test Framework `1.6.0` está instalado; no se localizaron suites propias del simulador.

**Estado de validación:** el 14/12/2026 se jugó una partida completa con el build de Windows, desde la alarma hasta la pantalla de resultados y el reinicio. Todos los requisitos de la tabla de trazabilidad se verificaron en ejecución. No hay pendientes conocidos.

## Características implementadas

- Escena principal con Planta Baja y pisos `Piso_0` a `Piso_4`, con zonas académicas, circulación vertical, dos salidas y punto de encuentro.
- NPC de rutina y evacuación, tres personas atrapadas y una persona desorientada, gestionados mediante `NavMeshAgent` y waypoints.
- Alarma que inicia el estado de emergencia y coordina iluminación, señalización, evacuación e inicio de incendios.
- Señalización de salida controlada por `EmergencySignController` sobre un conjunto de renderers, con estados `Normal`, `Emergency` y `Blocked`.
- Zonas de fuego pequeñas y grandes, efectos de partículas y propagación entre zonas relacionadas.
- Zonas de humo que aplican daño distinto según el jugador esté de pie o agachado.
- Recogida y uso de extintores. El código impide extinguir fuegos grandes.
- Bloqueador dinámico con `NavMeshObstacle` y `carving`, que notifica a los NPC y a las señales de salida.
- HUD con tiempo, estado, salud, extintor, interacción y contadores de evacuación y rescate; línea `Siguiéndote`, mensajes temporales, menú de pausa con `Esc` y pantalla de resultados con botones **Reintentar** y **Salir**.

Estas características se contrastaron con scripts y con la escena, y se verificaron en la partida de prueba registrada en [Pruebas realizadas](#pruebas-realizadas).

## Requisitos del sistema y dependencias

### Desarrollo en Unity

- El entorno de desarrollo registrado es Windows y la versión del Editor del proyecto es Unity `6000.4.9f1`.
- Abrir con esa versión evita diferencias de Editor y de paquetes. El proyecto depende, entre otros, de URP `17.4.0`, AI Navigation `2.0.12`, Input System `1.19.0` y uGUI `2.0.0`, declarados en `Packages/manifest.json`.
- Se necesita Unity Hub y espacio para el proyecto, su caché de paquetes y los recursos incluidos. **No hay un mínimo de CPU, memoria, GPU o almacenamiento documentado para este simulador.**

### Ejecución del build

- El build de Windows está incluido en el repositorio dentro de `Builds/` y se versiona con Git LFS (ver [Ejecutable (build)](#ejecutable-build)).
- Los requisitos mínimos de hardware y la compatibilidad final del ejecutable **no están medidos**; deben determinarse probándolo en un equipo Windows de destino.

## Instalación y ejecución

### Clonar el repositorio

El remoto configurado en Git es:

```powershell
git clone https://github.com/Eva-0001/Simulador-Evacuacion-Incendios.git
```

El repositorio versiona `Builds/` con Git LFS. Antes de clonar, instala Git LFS y ejecuta `git lfs install`. Si ya clonaste el repositorio sin LFS, ejecuta `git lfs pull` dentro de la carpeta. Sin este paso, el ejecutable y los archivos de datos llegan como punteros de texto.

### Abrir y ejecutar en Unity

1. En Unity Hub, selecciona **Add project from disk** y elige la carpeta raíz del repositorio, donde están `Assets/`, `Packages/` y `ProjectSettings/`.
2. Abre el proyecto con Unity `6000.4.9f1` y espera a que Unity termine de importar y resolver los paquetes.
3. Abre `Assets/Scenes/EscenaPrincipal_FICCT.unity`. Es la escena habilitada en Build Settings (`ProjectSettings/EditorBuildSettings.asset`).
4. Pulsa **Play** para iniciar la escena.

La herramienta `Assets/Editor/FICCTSceneIntegrator.cs` es una utilidad de Editor y puede sobrescribir contenido de escena. **No es un paso necesario para abrir o ejecutar la escena existente**; no la ejecutes como parte de la instalación rutinaria. Lo mismo aplica a `Assets/Editor/FICCTNavMeshBakeAndValidate.cs` y `Assets/Editor/ColocarEscombros.cs`.

### Generar un Build de Windows

1. Instala **Windows Build Support** para Unity `6000.4.9f1`.
2. Abre **Build Profiles**, selecciona Windows y confirma que `Assets/Scenes/EscenaPrincipal_FICCT.unity` esté incluida.
3. Genera el build en una carpeta local (por convención, `Builds/`).

## Ejecutable (build)

**Enlace del build:** [Descargar build (.zip) en Google Drive](https://drive.google.com/drive/folders/1h0DKWxCViE_UduTRGaqS75MwDowtmHGt?usp=sharing)

> La carpeta de Drive contiene el video de la partida completa y el build ejecutable (.zip). Si Drive avisa que no puede analizar el archivo por su tamaño, pulsa 'Descargar de todos modos'.

El ejecutable de Windows está incluido en el repositorio dentro de `Builds/` y se versiona con Git LFS. El build probado es el generado después de las correcciones de las partes A, B y C.

Antes de clonar, instala Git LFS y ejecuta:

```powershell
git lfs install
```

Si el repositorio ya estaba clonado, ejecuta `git lfs pull` para descargar los binarios reales. De lo contrario, el `.exe` y los archivos de datos llegan como punteros de texto.

| Dato                      | Valor                                                                |
| ------------------------- | -------------------------------------------------------------------- |
| Carpeta en el repositorio | `Builds/`                                                            |
| Ejecutable                | `Builds/Simulador de Evacuación e Incendios FICCT.exe`               |
| Plataforma                | Windows x86-64                                                       |
| Generado con              | Unity `6000.4.9f1`                                                   |
| Build probado             | Windows, generado después de las correcciones de las partes A, B y C |
| Fecha de la prueba        | 14/12/2026                                                         |

## Video de demostración

Grabación del recorrido y de las mecánicas principales (alarma, NPC, rescate, incendios, extintor, punto de encuentro y pantalla de resultados).

**Enlace del video (3:08):** [Ver video en Google Drive](https://drive.google.com/drive/folders/1h0DKWxCViE_UduTRGaqS75MwDowtmHGt?usp=sharing)

## Controles del jugador

Controles implementados en `Assets/Scripts/Jugador/FICCTFirstPersonController.cs`, `Assets/Scripts/Jugador/PlayerInteraction.cs`, `Assets/Scripts/Incendios/ExtinguisherPickup.cs`, `Assets/Scripts/Incendios/ExtinguisherTool.cs` y `Assets/Scripts/UI/SimulationResultsUI.cs`, y comprobados en la partida de prueba.

| Acción                          | Control                                                                     |
| ------------------------------- | --------------------------------------------------------------------------- |
| Moverse                         | `W`, `A`, `S`, `D` (ejes `Vertical` y `Horizontal`)                         |
| Mirar                           | Mouse                                                                       |
| Correr                          | `Shift` izquierdo                                                           |
| Agacharse                       | Mantener `Ctrl` izquierdo                                                   |
| Interactuar con alarma o NPC    | `E`                                                                         |
| **Recoger un extintor**         | **`F`** (`ExtinguisherPickup.pickupKey`)                                    |
| **Usar el extintor equipado**   | **Mantener clic izquierdo** (`ExtinguisherTool`, `Input.GetMouseButton(0)`) |
| Abrir o cerrar el menú de pausa | `Esc` (opciones **Continuar** y **Salir**; libera el cursor)                |
| Capturar el cursor              | Clic izquierdo                                                              |

En la pantalla de resultados, **Reintentar** reinicia la simulación y **Salir** cierra la ejecución (en el Editor detiene el Play Mode). Ambos botones se operan con el mouse.

## Misiones, objetivos y fin de la simulación

La configuración de `Assets/Scripts/Core/SimulationManager.cs` define **24 evacuados** (`totalEvacuees`), **3 personas a rescatar** (`totalPeopleToSave`) y **2 misiones** (`totalMissions`). `NPCSpawner.cs` genera 20 NPC normales, 3 atrapados (juntos en el Aula 12) y 1 desorientado. Evacuados y rescatados se registran en contadores separados.

El HUD muestra los contadores con este formato:

- `Evacuados: X / 24 (Y por su cuenta + Z rescatadas)`
- `Pendientes: N`, donde `N = 24 - Y - Z`
- `Rescatados: Z / 3`
- `Siguiéndote: W`, con las personas atrapadas que siguen al jugador en ese momento
- `Rescate: PENDIENTE`, `Rescate: EN CURSO (W siguiéndote)` o `Rescate: COMPLETADO`

Al interactuar con una persona atrapada aparece el mensaje temporal `Persona encontrada. Llévala al punto de encuentro (1/3)` y, al llegar al punto de encuentro, `Persona rescatada (1/3)`. El número mostrado es el progreso real de la partida.

| Objetivo                     | Funcionamiento según el código                                                                                                                                                                                                                                                                                                                       |
| ---------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Activar emergencia           | Interactuar con `AlarmButton` usando `E`. Con `countsAsMission = true` registra una de las dos misiones.                                                                                                                                                                                                                                             |
| Evacuar personas             | Los NPC normales inician su evacuación durante `Emergency`; se registran al llegar a su salida asignada según `EvacuationNPC`.                                                                                                                                                                                                                       |
| Rescatar atrapados           | Interactuar con `E` sobre cada NPC `Trapped` durante la emergencia y guiarlo. El HUD pasa a `Siguiéndote` hasta que la persona llega al punto de encuentro; si se queda atrás, el rescate no se cuenta. `SimulationManager` registra cada rescate una sola vez al llegar; al llegar a 3/3 marca `IsRescueMissionCompleted` y suma la segunda misión. |
| Ayudar al desorientado       | Interactuar con el NPC desorientado usando `E`; después evacúa por su propio flujo.                                                                                                                                                                                                                                                                  |
| Extinguir incendios          | Recoger un extintor con `F` y mantener clic izquierdo apuntando a un fuego. `FireZone.ApplyExtinguisher` devuelve `false` si el fuego es `Large`. Objetivo opcional.                                                                                                                                                                                 |
| Llegar al punto de encuentro | `MeetingPointTrigger` completa la simulación **solo si** el jugador está dentro del trigger, el estado es `Emergency` **y** `IsRescueMissionCompleted` es verdadero (3/3 rescates).                                                                                                                                                                  |
| Fracaso                      | `PlayerHealth` notifica la muerte al llegar a 0 y el manager pasa a `Failed`.                                                                                                                                                                                                                                                                        |
| Reiniciar o salir            | El botón **Reintentar** llama a `SimulationResultsUI.RetrySimulation()`, que reinicia el manager y los sistemas suscritos. El botón **Salir** cierra la ejecución. Ambos se probaron en la partida registrada.                                                                                                                                       |

La alarma es necesaria para iniciar el estado de emergencia. **El éxito ya no depende únicamente de pisar el punto de encuentro: `MeetingPointTrigger.OnTriggerStay` exige los tres rescates completos** (`IsRescueMissionCompleted`) además del estado `Emergency`. La extinción de fuegos pequeños y la ayuda al desorientado siguen siendo acciones opcionales.

`Esc` abre y cierra un menú de pausa con **Continuar** y **Salir**. Mientras está abierto se detiene el tiempo, se libera el cursor y no se activa cuando la pantalla de resultados está visible.

## Trazabilidad de requisitos académicos

**PROBADO** indica que la funcionalidad se verificó en la partida de prueba registrada. **PARCIAL** indica una limitación identificada en el extra de las computadoras Mac, que no está integrado en la escena oficial.

| Requisito académico                          | Dónde está implementado (ruta verificada)                                                                                                                                                                                                                                                                                             | Estado  |
| -------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------- |
| 1. Edificio de al menos cuatro pisos         | `Assets/Scenes/EscenaPrincipal_FICCT.unity` (objetos `Piso_0`…`Piso_4`); `Assets/Editor/FICCTBuildingGenerator/FICCTUpperFloors.cs`; `Assets/Editor/FICCTBuildingGenerator/FICCTGroundFloor.cs`                                                                                                                                       | PROBADO |
| 2. Aulas, laboratorio, escaleras y patio     | `Assets/Editor/FICCTBuildingGenerator/FICCTFurniture.cs`; `Assets/Editor/FICCTBuildingGenerator/FICCTStairs.cs`; escena (`Aula 11`, `Aula 12`, `Laboratorio de Computacion`, `Bancas_PlantaBaja`)                                                                                                                                     | PROBADO |
| 3. Dos salidas como mínimo                   | Escena (`SalidaPrincipal`, `SalidaEmergencia`); `Assets/Scripts/NPC/NPCSpawner.cs` (`exitPoints`); `Assets/Scripts/NPC/EvacuationNPC.cs`                                                                                                                                                                                              | PROBADO |
| 4. Colisiones                                | `Assets/Scripts/Jugador/FICCTFirstPersonController.cs` (`CharacterController`); colliders de la escena                                                                                                                                                                                                                                | PROBADO |
| 5. Al menos 20 NPC                           | `Assets/Scripts/NPC/NPCSpawner.cs` (20 + 3 + 1); `Assets/Prefabricados/Personajes/NPC_Evacuacion.prefab`                                                                                                                                                                                                                              | PROBADO |
| 6. Navegación NavMesh                        | `Assets/Scripts/Navigation/FICCTNavMeshSetup.cs`; `Assets/Scripts/NPC/EvacuationNPC.cs`; `Assets/Scripts/NPC/NPCWaypointPatrol.cs`                                                                                                                                                                                                    | PROBADO |
| 7. Rutina previa a la emergencia             | `Assets/Scripts/NPC/NPCWaypointPatrol.cs`; `Assets/Scripts/NPC/EvacuationNPC.cs`                                                                                                                                                                                                                                                      | PROBADO |
| 8. Evacuación tras activar la alarma         | `Assets/Scripts/Emergencias/AlarmButton.cs`; `Assets/Scripts/Core/SimulationManager.cs`; `Assets/Scripts/NPC/EvacuationNPC.cs`                                                                                                                                                                                                        | PROBADO |
| 9. Personas atrapadas y rescate              | `Assets/Scripts/NPC/NPCSpawner.cs`; `Assets/Scripts/NPC/EvacuationNPC.cs`; `Assets/Scripts/Core/SimulationManager.cs`                                                                                                                                                                                                                 | PROBADO |
| 10. Al menos una misión adicional            | `Assets/Scripts/Emergencias/AlarmButton.cs` (`countsAsMission`); `Assets/Scripts/Core/SimulationManager.cs` (`totalMissions = 2`)                                                                                                                                                                                                     | PROBADO |
| 11. Pantalla de resultados                   | `Assets/Scripts/UI/SimulationResultsUI.cs`; `Assets/Scripts/UI/SimulationHUD.cs`                                                                                                                                                                                                                                                      | PROBADO |
| 12. Recogida y uso de extintores             | `Assets/Scripts/Incendios/ExtinguisherPickup.cs` (tecla `F`); `Assets/Scripts/Incendios/ExtinguisherTool.cs` (clic izquierdo)                                                                                                                                                                                                         | PROBADO |
| 13. Extinción de incendios pequeños          | `Assets/Scripts/Incendios/FireZone.cs` (`ApplyExtinguisher`); `Assets/Scripts/Incendios/ExtinguisherTool.cs`                                                                                                                                                                                                                          | PROBADO |
| 14. Incendios grandes no extinguibles        | `Assets/Scripts/Incendios/FireZone.cs` (`if (fireSize == FireSize.Large) return false;`)                                                                                                                                                                                                                                              | PROBADO |
| 15. Propagación de fuego y humo              | `Assets/Scripts/Incendios/FirePropagationManager.cs`; `Assets/Scripts/Incendios/FireZone.cs`; `Assets/Scripts/Incendios/SmokeZone.cs`                                                                                                                                                                                                 | PROBADO |
| 16. Daño por humo y postura                  | `Assets/Scripts/Incendios/SmokeZone.cs` (12 HP/s de pie, 4 HP/s agachado); `Assets/Scripts/Jugador/PlayerHealth.cs`                                                                                                                                                                                                                   | PROBADO |
| 17. Bloqueo dinámico de rutas                | `Assets/Scripts/NPC/DynamicRouteBlocker.cs` (`NavMeshObstacle` + carving)                                                                                                                                                                                                                                                             | PROBADO |
| 18. Recálculo de rutas de NPC                | `Assets/Scripts/NPC/DynamicRouteBlocker.cs` (eventos); `Assets/Scripts/NPC/EvacuationNPC.cs`                                                                                                                                                                                                                                          | PROBADO |
| 19. Señalización de emergencia               | `Assets/Scripts/Emergencias/EmergencySignController.cs` (controla las **7** señales de salida vía `signRenderers`; estados `Normal`/`Emergency`/`Blocked`); `Assets/Editor/AsignarSenalesEmergencia.cs` (asigna las 7 señales al controlador); `Assets/Shaders/SG_SenalSalida.shadergraph`; `Assets/Materiales/FICCT/SenalSalida.mat` | PROBADO |
| 20. Iluminación normal y de emergencia       | `Assets/Scripts/Emergencias/EmergencyLightingController.cs` (`normalLightsRoot` / `emergencyLightsRoot`)                                                                                                                                                                                                                              | PROBADO |
| 21. Reinicio de la simulación                | `Assets/Scripts/UI/SimulationResultsUI.cs`; `Assets/Scripts/Core/SimulationManager.cs` (`OnSimulationReset`)                                                                                                                                                                                                                          | PROBADO |
| Extra: computadoras interactivas del Aula 11 | `Assets/Scripts/Edificio/MacComputerInteractable.cs`; `Assets/Prefabricados/Entorno/Mac_Computer.prefab`; `Assets/Editor/FICCTAula11MacBuilder.cs` (implementado; no integrado en la escena oficial)                                                                                                                                  | PARCIAL |

## Pruebas realizadas

Partida completa con el build de Windows generado después de las correcciones de las partes A, B y C.

| #   | Prueba                                                           | Resultado | Fecha        |
| --- | ---------------------------------------------------------------- | --------- | ------------ |
| 1   | Movimiento / correr / agacharse                                  | OK        | 14/12/2026 |
| 2   | Alarma con E                                                     | OK        | 14/12/2026 |
| 3   | Rescate de los 3 atrapados, con "Siguiéndote" y mensaje temporal | OK        | 14/12/2026 |
| 4   | Extintor en fuego pequeño                                        | OK        | 14/12/2026 |
| 5   | Fuego grande no se apaga                                         | OK        | 14/12/2026 |
| 6   | Daño por humo de pie y agachado                                  | OK        | 14/12/2026 |
| 7   | Ruta bloqueada y recálculo de NPC                                | OK        | 14/12/2026 |
| 8   | Llegada al punto de encuentro y pantalla de resultados           | OK        | 14/12/2026 |
| 9   | Botones Reintentar y Salir                                       | OK        | 14/12/2026 |
| 10  | Menú de pausa con Esc (Continuar / Salir)                        | OK        | 14/12/2026 |

## Arquitectura y organización

| Carpeta / sistema             | Responsabilidad                                                                                                                           |
| ----------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------- |
| `Assets/Scripts/Core/`        | Estado, cronómetro, contadores y eventos globales (`SimulationManager`).                                                                  |
| `Assets/Scripts/Jugador/`     | Cámara, movimiento, salud e interacción del jugador (`FICCTFirstPersonController`, `PlayerInteraction`, `PlayerHealth`, `IInteractable`). |
| `Assets/Scripts/NPC/`         | Generación, patrullaje, evacuación, rescate y bloqueo de rutas.                                                                           |
| `Assets/Scripts/Navigation/`  | Configuración del NavMesh de FICCT.                                                                                                       |
| `Assets/Scripts/Emergencias/` | Alarma, iluminación, señalización y punto de encuentro.                                                                                   |
| `Assets/Scripts/Incendios/`   | Fuego, propagación, humo y recogida/uso de extintores.                                                                                    |
| `Assets/Scripts/Edificio/`    | Puertas de ascensor y computadoras interactivas.                                                                                          |
| `Assets/Scripts/UI/`          | HUD, mensajes temporales, resultados, pausa y reinicio.                                                                                   |
| `Assets/Editor/`              | Herramientas de Editor, auditoría, construcción de NPC e integración. No son necesarias para iniciar la escena existente.                 |

Scripts de referencia:

- `SimulationManager.cs`: estados `Ready`, `Emergency`, `Completed` y `Failed`, cronómetro, misiones y contadores.
- `FICCTFirstPersonController.cs`, `PlayerInteraction.cs`, `PlayerHealth.cs`: control, entrada y estado del jugador.
- `NPCSpawner.cs`, `NPCWaypointPatrol.cs`, `EvacuationNPC.cs`, `NPCHumanoidAppearance.cs`: generación, rutina, evacuación y rescate.
- `FireZone.cs`, `FirePropagationManager.cs`, `SmokeZone.cs`, `ExtinguisherPickup.cs`, `ExtinguisherTool.cs`: incendio, humo y extinción.
- `AlarmButton.cs`, `MeetingPointTrigger.cs`, `EmergencyLightingController.cs`, `EmergencySignController.cs`: emergencia y salidas.
- `SimulationHUD.cs`, `SimulationMessageUI.cs`, `SimulationResultsUI.cs`: presentación de estado, mensajes, pausa y resultados.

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
├── Builds/            # ejecutable de Windows versionado con Git LFS
├── Packages/
└── ProjectSettings/
```

`Assets/Scenes/EscenaPrincipal_FICCT.unity` es la escena incluida en Build Settings. El proyecto también conserva escenas auxiliares y recursos de prueba; no se deben tratar automáticamente como escenas de entrega.

**Carpetas que no están en el repositorio** (excluidas por `.gitignore`): `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Backups/`, `Respaldos/`, `Documentacion/` y los archivos generados por el IDE. `Builds/` sí está versionada con Git LFS. Por eso este README no enlaza a la documentación interna: no viaja con el repositorio.

## Limitaciones

- Las 14 computadoras Mac del Aula 11 (`Assets/Prefabricados/Entorno/Mac_Computer.prefab`) son un detalle de ambientación extra: no están integradas en `Assets/Scenes/EscenaPrincipal_FICCT.unity` y no son requeridas por el enunciado.
- No existe una suite automatizada propia del simulador que certifique el comportamiento más allá de la partida de prueba registrada.
- No se midieron los requisitos mínimos de hardware ni la compatibilidad con equipos Windows distintos al utilizado en la prueba.

## Equipo y créditos

El proyecto es un trabajo académico de la FICCT.

Integrantes: [completar]

Los recursos de partículas provienen de `Assets/UnityTechnologies/ParticlePack/`. No se encontró un archivo de licencia dentro de `Assets/UnityTechnologies` en este repositorio, por lo que no se añaden créditos adicionales.
