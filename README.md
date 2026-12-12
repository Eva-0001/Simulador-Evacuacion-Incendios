# Simulador de Evacuación e Incendios FICCT

Simulador 3D en primera persona ambientado en un edificio académico de cinco niveles (Planta Baja y cuatro pisos). El jugador afronta una emergencia por incendio: activa la alarma, se desplaza por el edificio, puede orientar y rescatar personas, y evacúa hasta el punto de encuentro mientras gestiona humo, fuego y rutas bloqueadas.

El proyecto se desarrolla en el contexto académico de la FICCT. Su objetivo es representar situaciones de evacuación y permitir observar cómo interactúan navegación de NPC, rutas de salida, sistemas de emergencia y acciones del jugador. Este README describe la implementación disponible y separa esa implementación de las pruebas funcionales que aún faltan.

## Tecnologías y estado del proyecto

- **Motor:** Unity 6, versión `6000.4.9f1` (Unity 6.4), según `ProjectSettings/ProjectVersion.txt`.
- **Renderizado:** Universal Render Pipeline (`17.4.0`).
- **Navegación:** AI Navigation (`2.0.12`) y NavMesh.
- **Entrada:** el código del jugador lee ejes, teclas y mouse mediante `UnityEngine.Input`; el paquete Input System `1.19.0` también está instalado en el proyecto.
- **Interfaz:** uGUI y TextMeshPro.
- **Recursos visuales:** Shader Graph para señalización y recursos de partículas conservados bajo `Assets/UnityTechnologies/ParticlePack/`.
- **Pruebas automatizadas:** Unity Test Framework `1.6.0` está instalado; el informe de QA indica que no encontró suites propias del simulador.

**Estado de validación:** **PROYECTO NO VALIDADO — REQUIERE PRUEBAS ADICIONALES.** La compilación estática fue satisfactoria. La última sesión documentada en Unity duró unos 25 segundos y permitió observar el HUD inicial y NPC, pero no completó el ciclo de emergencia ni las pruebas críticas de juego. Consulta el [informe final de QA](Documentacion/INFORME_FINAL_QA_FICCT.md).

## Características implementadas

- Escena principal configurada para Planta Baja y cuatro pisos superiores, con zonas académicas, circulación vertical, salidas y punto de encuentro.
- NPC de rutina y evacuación, personas atrapadas y una persona desorientada, gestionados mediante `NavMeshAgent` y waypoints.
- Alarma que inicia el estado de emergencia y coordina iluminación, señalización, evacuación e inicio de incendios.
- Zonas de fuego pequeñas y grandes, efectos de partículas y propagación entre zonas relacionadas.
- Zonas de humo que aplican daño configurado distinto según el jugador esté de pie o agachado.
- Recogida y uso de extintores. El código impide extinguir fuegos grandes.
- Bloqueador dinámico con `NavMeshObstacle` y `carving`, con eventos para que los NPC actualicen su ruta.
- HUD con tiempo, estado, contadores, salud, extintor e interacción; interfaz temporal de mensajes y panel de resultados/reinicio.

Estas características se contrastaron con scripts y documentación del proyecto. Salvo las observaciones de inicio indicadas en el informe QA, **no se consideran funcionalmente validadas en una partida completa**.

## Requisitos del sistema y dependencias

### Desarrollo en Unity

- El entorno de desarrollo registrado es Windows y la versión del Editor del proyecto es Unity `6000.4.9f1`.
- Abrir con esa versión evita diferencias de Editor y de paquetes. El proyecto depende, entre otros, de URP `17.4.0`, AI Navigation `2.0.12`, Input System `1.19.0` y uGUI `2.0.0`, declarados en `Packages/manifest.json`.
- Se necesita Unity Hub y espacio para el proyecto, su caché de paquetes y los recursos incluidos. **No hay un mínimo de CPU, memoria, GPU o almacenamiento documentado para este simulador.**

### Ejecución de un futuro Build

- No se encontró un ejecutable Windows del simulador ni una medición de sus requisitos mínimos.
- `ProjectSettings/EditorBuildSettings.asset` incluye `Assets/Scenes/EscenaPrincipal_FICCT.unity`; eso confirma la escena listada, no que exista un Build.
- El sistema operativo compatible y los requisitos de hardware del Build deben determinarse al generar y probar una versión de Windows. No se publican aquí valores mínimos no medidos.

## Instalación y ejecución

### Clonar el repositorio

El remoto configurado en Git es:

```powershell
git clone https://github.com/Eva-0001/Simulador-Evacuacion-Incendios.git
```

### Abrir y ejecutar en Unity

1. En Unity Hub, selecciona **Add project from disk** y elige la carpeta raíz del repositorio, donde están `Assets/`, `Packages/` y `ProjectSettings/`.
2. Abre el proyecto con Unity `6000.4.9f1` y espera a que Unity termine de importar y resolver los paquetes.
3. Abre `Assets/Scenes/EscenaPrincipal_FICCT.unity`. Es la escena habilitada en Build Settings.
4. Pulsa **Play** para iniciar la escena.

La herramienta `Assets/Editor/FICCTSceneIntegrator.cs` es una utilidad de Editor y puede sobrescribir contenido de escena. **No es un paso necesario para abrir o ejecutar la escena existente**; no la ejecutes como parte de la instalación rutinaria.

### Generar y ejecutar un Build de Windows

El Build aún no está disponible. Cuando se autorice su generación: instala Windows Build Support para la versión de Unity usada; abre Build Profiles, selecciona Windows, confirma que `Assets/Scenes/EscenaPrincipal_FICCT.unity` esté incluida y genera el Build en una ubicación elegida. Después, prueba el ejecutable en un equipo Windows de destino. No se ha generado ni validado ese ejecutable.

## Controles del jugador

Los controles se verificaron en `FICCTFirstPersonController.cs`, `PlayerInteraction.cs` y los scripts del extintor. Su respuesta práctica todavía requiere pruebas sostenidas en Play Mode.

| Acción | Control |
|---|---|
| Moverse | `W`, `A`, `S`, `D` (ejes `Vertical` y `Horizontal`) |
| Mirar | Mouse |
| Correr | `Shift` izquierdo |
| Agacharse | Mantener `Ctrl` izquierdo |
| Interactuar con alarma o NPC | `E` |
| Recoger un extintor | `F` |
| Usar extintor equipado | Mantener clic izquierdo mientras se apunta al fuego |
| Liberar cursor | `Esc` |
| Capturar cursor | Clic izquierdo |

## Misiones, objetivos y fin de la simulación

La configuración del `SimulationManager` contiene **24 evacuados**, **3 personas atrapadas** y **2 misiones contabilizadas**. `NPCSpawner` genera 20 NPC normales, 3 atrapados y 1 desorientado. Evacuados normales y rescatados se registran en contadores separados; la misión de rescate incrementa su contador al completar los tres rescates.

| Objetivo | Funcionamiento según el código |
|---|---|
| Activar emergencia | Interactuar con `AlarmButton` usando `E`. El pulsador registra la misión de alarma cuando `countsAsMission` está habilitado. |
| Evacuar personas | Los NPC normales inician su evacuación durante `Emergency`; su registro ocurre cuando llegan al destino de encuentro según el flujo de `EvacuationNPC`. |
| Rescatar atrapados | Encontrar cada NPC `NPCRole.Trapped`, interactuar con `E` durante la emergencia y guiarlo. El manager registra cada NPC atrapado una sola vez cuando llega al punto de encuentro; al llegar a 3/3 registra la misión de rescate. |
| Ayudar al desorientado | Interactuar con el NPC desorientado usando `E`; después evacúa mediante su propio flujo. |
| Extinguir incendios | Recoger un extintor con `F` y mantener clic izquierdo apuntando a un fuego pequeño. El objetivo es opcional; el código rechaza la extinción de un fuego `Large`. |
| Llegar al punto de encuentro | `MeetingPointTrigger` completa la simulación cuando detecta al jugador durante el estado `Emergency`. El código del trigger no exige que el contador de misiones esté completo. |
| Fracaso | `PlayerHealth` notifica muerte al llegar a cero y el manager cambia a `Failed`. |
| Reiniciar | El botón **Reintentar** llama `SimulationResultsUI.RetrySimulation()` y solicita el reinicio del manager y de los sistemas suscritos. El ciclo completo no está probado. |

La alarma es necesaria para iniciar el estado de emergencia. El rescate y la evacuación tienen contadores distintos. La llegada del jugador al punto de encuentro es la condición de éxito implementada en el trigger; no debe confundirse con haber completado todos los rescates. La extinción de fuegos pequeños y la ayuda al desorientado son acciones adicionales, no condiciones que el trigger compruebe antes de completar.

## Trazabilidad de requisitos académicos

Los estados se limitan a los valores solicitados. **IMPLEMENTADO, NO PROBADO** significa que la estructura o lógica se encontró en los archivos/escena/documentación, sin una prueba funcional suficiente en Play Mode. **PARCIAL** indica una limitación identificada. La compilación no cuenta como prueba funcional.

| Requisito académico | Implementación | Archivo o componente | Estado de validación |
|---|---|---|---|
| 1. Edificio de al menos cuatro pisos | Planta Baja y pisos `Piso_0..Piso_4` según la guía de escena | `Assets/Scenes/EscenaPrincipal_FICCT.unity`; `Assets/Editor/FICCTBuildingGenerator/` | IMPLEMENTADO, NO PROBADO |
| 2. Aulas, laboratorio, escaleras y patio | Aulas, laboratorio, escaleras y patio de luz descritos por el generador | `FICCT_Edificio`; `Assets/Editor/FICCTBuildingGenerator/` | IMPLEMENTADO, NO PROBADO |
| 3. Dos salidas como mínimo | `SalidaPrincipal` y `SalidaEmergencia` documentadas | Escena principal; `NPCSpawner.exitPoints` | IMPLEMENTADO, NO PROBADO |
| 4. Colisiones | `CharacterController`, colliders de escena y manejo de colisiones | `FICCTFirstPersonController.cs`; escena principal | IMPLEMENTADO, NO PROBADO |
| 5. Al menos 20 NPC | Configuración de 20 normales, 3 atrapados y 1 desorientado | `NPCSpawner.cs`; `NPC_Evacuacion.prefab` | IMPLEMENTADO, NO PROBADO |
| 6. Navegación NavMesh | `NavMeshAgent`, `NavMeshSurface`, enlaces y muestreo de posiciones | `EvacuationNPC.cs`; `NPCWaypointPatrol.cs`; `FICCTNavMeshSetup.cs` | IMPLEMENTADO, NO PROBADO |
| 7. Rutina previa a la emergencia | Patrullaje entre waypoints antes de evacuar | `NPCWaypointPatrol.cs`; `EvacuationNPC.cs` | IMPLEMENTADO, NO PROBADO |
| 8. Evacuación tras activar alarma | El evento de emergencia cambia el comportamiento de evacuación | `AlarmButton.cs`; `SimulationManager.cs`; `EvacuationNPC.cs` | IMPLEMENTADO, NO PROBADO |
| 9. Personas atrapadas y rescate mediante interacción | Tres roles `Trapped`, interacción `E`, seguimiento y registro en encuentro | `NPCSpawner.cs`; `EvacuationNPC.cs`; `SimulationManager.cs` | IMPLEMENTADO, NO PROBADO |
| 10. Al menos una misión adicional | La activación de alarma se contabiliza; completar 3 rescates registra otra misión | `AlarmButton.cs`; `SimulationManager.cs` | IMPLEMENTADO, NO PROBADO |
| 11. Pantalla de resultados | Panel de éxito/fracaso y datos del manager | `SimulationResultsUI.cs`; `SimulationHUD.cs` | IMPLEMENTADO, NO PROBADO |
| 12. Recogida y uso de extintores | Recogida con `F`, raycast y pulverización con clic izquierdo | `ExtinguisherPickup.cs`; `ExtinguisherTool.cs` | IMPLEMENTADO, NO PROBADO |
| 13. Extinción de incendios pequeños | `FireZone.ApplyExtinguisher` permite apagar `Small` | `FireZone.cs`; `ExtinguisherTool.cs` | IMPLEMENTADO, NO PROBADO |
| 14. Incendios grandes no extinguibles | `FireZone` rechaza extinción cuando el tamaño es `Large` | `FireZone.cs` | IMPLEMENTADO, NO PROBADO |
| 15. Propagación de fuego y humo | Manager propaga entre zonas relacionadas; `SmokeZone` aplica efectos al entrar en su área | `FirePropagationManager.cs`; `FireZone.cs`; `SmokeZone.cs` | IMPLEMENTADO, NO PROBADO |
| 16. Daño por humo y diferencia de postura | Valores configurados de 12 HP/s de pie y 4 HP/s agachado | `SmokeZone.cs`; `PlayerHealth.cs`; `FICCTFirstPersonController.cs` | IMPLEMENTADO, NO PROBADO |
| 17. Bloqueo dinámico de rutas | `NavMeshObstacle` con `carving` y activación diferida | `DynamicRouteBlocker.cs` | IMPLEMENTADO, NO PROBADO |
| 18. Recálculo de rutas de NPC | Los NPC reciben cambios de ruta y recalculan su navegación | `DynamicRouteBlocker.cs`; `EvacuationNPC.cs` | IMPLEMENTADO, NO PROBADO |
| 19. Señalización de emergencia | Material/Shader Graph con estados normal, emergencia y bloqueado | `EmergencySignController.cs`; `Assets/Shaders/SG_SenalSalida.shadergraph`; `Assets/Materiales/FICCT/SenalSalida.mat` | IMPLEMENTADO, NO PROBADO |
| 20. Iluminación normal y de emergencia | Alterna raíces de luces normales y de emergencia | `EmergencyLightingController.cs`; escena principal | IMPLEMENTADO, NO PROBADO |
| 21. Reinicio de la simulación | Botón de reintento y eventos de reinicio para sistemas | `SimulationResultsUI.cs`; `SimulationManager.cs` | IMPLEMENTADO, NO PROBADO |

## Arquitectura y organización

| Carpeta / sistema | Responsabilidad |
|---|---|
| `Assets/Scripts/Core/` | Estado, cronómetro, contadores y eventos globales (`SimulationManager`). |
| `Assets/Scripts/Jugador/` | Cámara, movimiento, salud e interacción del jugador. |
| `Assets/Scripts/NPC/` | Generación, patrullaje, evacuación, rescate y bloqueo de rutas. |
| `Assets/Scripts/Navigation/` | Configuración del NavMesh de FICCT. |
| `Assets/Scripts/Emergencias/` | Alarma, iluminación, señalización y punto de encuentro. |
| `Assets/Scripts/Incendios/` | Fuego, propagación, humo y recogida/uso de extintores. |
| `Assets/Scripts/UI/` | HUD, mensajes temporales, resultados y reinicio. |
| `Assets/Editor/` | Herramientas de Editor, auditoría, construcción de NPC e integración. No son necesarias para iniciar la escena existente. |

Scripts de referencia:

- `SimulationManager.cs`: estado `Ready`, `Emergency`, `Completed` y `Failed`, cronómetro, misiones y contadores.
- `FICCTFirstPersonController.cs`, `PlayerInteraction.cs`, `PlayerHealth.cs`: control, entrada y estado del jugador.
- `NPCSpawner.cs`, `NPCWaypointPatrol.cs`, `EvacuationNPC.cs`: generación, rutina, evacuación y rescate.
- `FireZone.cs`, `FirePropagationManager.cs`, `SmokeZone.cs`, `ExtinguisherTool.cs`: incendio, humo y extinción.
- `AlarmButton.cs`, `MeetingPointTrigger.cs`, `EmergencyLightingController.cs`, `EmergencySignController.cs`: emergencia y salidas.
- `SimulationHUD.cs`, `SimulationMessageUI.cs`, `SimulationResultsUI.cs`: presentación de estado y resultados.

La [guía de scripts](Documentacion/GUIA_DE_SCRIPTS.md), la [arquitectura detallada](Documentacion/ARQUITECTURA_DEL_PROYECTO.md) y la [guía de escena](Documentacion/GUIA_DE_ESCENA.md) amplían estas relaciones.

## Estructura resumida

```text
Simulador-Evacuacion-Incendios/
├── Assets/
│   ├── Animaciones/
│   ├── Editor/
│   ├── Materiales/FICCT/
│   ├── Prefabricados/Personajes/
│   ├── Scenes/
│   ├── Scripts/{Core,Edificio,Emergencias,Incendios,Jugador,Navigation,NPC,UI}/
│   ├── Shaders/
│   └── UnityTechnologies/ParticlePack/
├── Documentacion/
├── Packages/
└── ProjectSettings/
```

`Assets/Scenes/EscenaPrincipal_FICCT.unity` es la escena incluida en Build Settings. El proyecto también conserva escenas auxiliares, copias de respaldo y recursos de prueba; no se deben tratar automáticamente como escenas de entrega.

## Limitaciones y validación pendiente

El estado oficial documentado continúa siendo **PROYECTO NO VALIDADO — REQUIERE PRUEBAS ADICIONALES**.

- La observación más reciente documentada en Play Mode duró aproximadamente 25 segundos. Se vio HUD con salud 100/100, estado `NORMAL`, contadores iniciales y algunos NPC caminando; no se completó el ciclo de emergencia.
- El informe QA no confirma movimiento del jugador: solo se envió una pulsación breve de `W`, insuficiente para verificar desplazamiento. Carrera, agacharse, interacciones y recorrido por los cinco niveles siguen pendientes.
- No se probaron activación de alarma, evacuación completa, rescate de 3/3, extintores, fuegos, propagación, daño real por humo, bloqueo/recálculo, éxito, fracaso ni reinicio integral.
- El informe QA registra excepciones `NullReferenceException` históricas en la inicialización de `SimulationResultsUI` y `SimulationHUD` al acceder a `TMP_Settings.defaultFontAsset`. No se demostró que provocaran la salida de Play Mode; su resolución o ausencia actual no quedó certificada.
- No se encontró una suite automatizada propia ni se generó un Build para Windows.
- Los requisitos mínimos de hardware, la compatibilidad final del Build y su rendimiento/temperatura no están medidos.

Para el detalle de pruebas y observaciones, consulta [INFORME_FINAL_QA_FICCT.md](Documentacion/INFORME_FINAL_QA_FICCT.md), que es el registro más reciente. [PENDIENTES_Y_LIMITACIONES.md](Documentacion/PENDIENTES_Y_LIMITACIONES.md) y el [informe de extintores](Documentacion/INFORME_EXTINTORES_POR_PISO_20261211.md) contienen notas de seguimiento anteriores; si difieren, prevalece el informe QA fechado el 12 de diciembre de 2026.

## Equipo y créditos

La documentación identifica al proyecto como trabajo académico de la FICCT, pero no especifica nombres de integrantes ni autores. Por ello no se atribuyen personas. El inventario registra recursos de partículas bajo `Assets/UnityTechnologies/ParticlePack/`; los créditos individuales y las condiciones de licencia no están detallados en la documentación disponible.

