# Informe final de QA — Simulador de Evacuación e Incendios FICCT

**Fecha:** 12 de diciembre de 2026  
**Editor:** Unity 6000.4.9f1  
**Escena inspeccionada:** `Assets/Scenes/EscenaPrincipal_FICCT.unity`  
**Veredicto:** **PROYECTO NO VALIDADO — REQUIERE PRUEBAS ADICIONALES.**

La escena se abrió en Unity y se observó el Game View en Play Mode. En la reproducción final Play Mode se mantuvo activo durante aproximadamente 25 segundos hasta detenerlo manualmente; el HUD mostró salud `100/100`, el estado `NORMAL` y contadores iniciales, y se observaron NPC caminando por la escalera. La salida espontánea mencionada en la ejecución previa no se reprodujo. El registro contiene excepciones antiguas de TextMeshPro al inicializar el HUD/resultados sin `TMP_Settings.defaultFontAsset`, pero no demuestran que el Editor saliera de Play Mode; en la reproducción final no se observó salida espontánea. La causa de la transición previa sigue sin determinarse. No se completó el recorrido ni el ciclo de emergencia. Por este motivo no se certifica que esté listo para presentación.

## Alcance y método

- Se inspeccionaron la escena principal, la jerarquía del Canvas, scripts de los sistemas, controles configurados y documentación de pendientes.
- Se usó la interfaz de escritorio de Unity para iniciar Play Mode, observar el Game View y revisar/limpiar la consola. Tras finalizar la importación inicial, la sesión final se mantuvo activa aproximadamente 25 segundos y fue detenida manualmente.
- Los valores `100 HP`, `12 HP/s` de pie y `4 HP/s` agachado se comprobaron en los scripts. Esto confirma la configuración, no el efecto en ejecución.
- `Packages/manifest.json` incluye Unity Test Framework 1.6.0, pero no se encontraron suites automatizadas del simulador. No se ejecutaron pruebas del Test Runner ni se generó un build ejecutable.
- Las capturas se inspeccionaron en la sesión de escritorio; no quedaron archivadas como archivos dentro del proyecto.

## Resultados por requisito

| Requisito | Estado | Evidencia y límite |
|---|---|---|
| Abrir la escena principal en Unity | **APROBADO** | Se abrió `EscenaPrincipal_FICCT.unity` en Unity 6000.4.9f1 y se observó el Game View. |
| Canvas, HUD y componentes UI conectados | **APROBADO CON OBSERVACIONES** | Se observaron `SimulationHUD`, `SimulationMessageUI` y `SimulationResultsUI` en el Canvas existente. El HUD de inicio apareció durante Play Mode. La tipografía y disposición se ven pequeñas en el Game View con escala 0.59; no se comprobó en pantalla completa ni en un build. |
| Salud inicial 100/100 | **APROBADO** | El HUD mostró `100/100` y la barra completa durante una observación de Play Mode. |
| Estado inicial y contadores | **APROBADO CON OBSERVACIONES** | El HUD mostró `NORMAL`, 24 pendientes, 3 atrapados y 0/3 rescatados. No se validó que coincidan con todos los objetos activos de la escena. |
| Jugador en el edificio y NPC visibles | **APROBADO CON OBSERVACIONES** | Se observó la cámara en una escalera y NPC humanoides en Game View. No se midió su cantidad ni se probó que avanzaran entre destinos. |
| Edificio de cinco pisos, aulas/laboratorio, patio, dos salidas y colisiones | **NO PROBADO** | La escena se abrió, pero no se recorrieron los espacios ni se verificaron alturas, destinos y colisiones de forma sistemática. |
| Movimiento WASD, carrera, agacharse, cámara y recorrido sin bloqueos | **NO PROBADO** | Se envió una pulsación breve de `W`; la herramienta de control de escritorio en Windows no permite mantener una tecla pulsada, así que no se pudo confirmar desplazamiento del jugador. No se probaron carrera/agacharse ni el recorrido. El Editor permaneció en Play Mode en las observaciones posteriores; esa pulsación no reprodujo la salida espontánea previa. El registro histórico de colisiones no demuestra un recorrido correcto. |
| Interacción con E y activación de alarma | **NO PROBADO** | El código configura `E`; no se alcanzó ni activó la alarma como jugador. |
| Extintores recogibles, tecla F, carga y segundo extintor | **NO PROBADO** | El código configura `F`; el HUD indicó inicialmente “No equipado”. No se recogió ni usó un extintor. El inventario del proyecto documenta 10 pickups, pero su presencia/acceso en los cinco pisos no se verificó en Play Mode. |
| Inicio de emergencia, temporizador, iluminación y señales | **NO PROBADO** | No se activó la alarma. El temporizador permaneció en `00:00` y el estado en `NORMAL` durante la observación inicial. |
| Evacuación de NPC, salidas y llegada al punto de encuentro | **NO PROBADO** | No se activó una emergencia ni se contabilizó movimiento o llegada de NPC. El HUD informa 24 evacuados configurados, no 24 desplazándose. |
| Rescate de tres atrapados y orientación del NPC desorientado | **NO PROBADO** | No se interactuó con NPC. Seguimiento, rescate, registro único y misión automática no se validaron. |
| Fuegos pequeños/grandes, partículas y propagación | **NO PROBADO** | Se revisó el código de `FireZone` y `FirePropagationManager`, pero no se inició ni apagó fuego en Unity. |
| Daño por humo y diferencia de postura | **APROBADO CON OBSERVACIONES** | `SmokeZone.cs` configura 12 HP/s de pie y 4 HP/s agachado; `PlayerHealth.cs` configura máximo e inicial de 100 HP. No se midieron valores durante una exposición real. |
| Indicadores de salud, humo y recuperación al salir | **APROBADO CON OBSERVACIONES** | El HUD inicial y la barra se vieron. Viñeta, advertencia de humo, transiciones por daño y recuperación no se activaron en Play Mode. |
| Bloqueo dinámico, carving y recálculo de ruta | **NO PROBADO** | Se inspeccionó la implementación con `NavMeshObstacle.carving`, pero no se activó ningún bloqueador ni se observó a un NPC recalcular ruta. |
| Pantallas de fracaso y éxito por eventos reales | **NO PROBADO** | En Edit Mode se ve un panel con el texto “SIMULACIÓN COMPLETADA” y datos 0/24; esto es una previsualización de la escena, no evidencia de que el evento de éxito o fracaso funcione. No se provocó ninguno de los estados. |
| Diferenciar evacuados, pendientes, rescatados y misiones | **APROBADO CON OBSERVACIONES** | La interfaz muestra campos separados y en resultados de previsualización se ven valores separados. No se contrastaron contra una simulación real. |
| Botón Reintentar y restauración total | **NO PROBADO** | No se pulsó Reintentar. Reinicio de salud, jugador, NPC, fuego, humo, pickups, señales, luces, bloqueadores y eventos queda pendiente. |
| Menú principal condicionado a escena configurada | **NO PROBADO** | No se configuró ni probó navegación a una escena de menú. |
| Consola sin mensajes duplicados | **NO PROBADO** | Antes de la corrección se observó la consola con 999+ registros y mensajes `[FICCT-BLOQUEO]` repetidos para el mismo collider. Se cambió el registro para emitir como máximo un mensaje por collider durante cada sesión. El build final de C# fue limpio. En la reproducción final no se generaron contactos del jugador con obstáculos, por lo que la corrección aún requiere confirmación en una sesión con colisiones. |
| Sin errores de ejecución | **APROBADO CON OBSERVACIONES** | Consola limpia al inicio de la reproducción final y sin mensajes visibles de error/advertencia durante la observación. El `Editor.log` conserva dos `NullReferenceException` en una pasada de inicialización de `SimulationResultsUI.EnsureDescriptionText()` y `SimulationHUD.ResolveSceneReferences()` al consultar `TMP_Settings.defaultFontAsset` (líneas de código entonces 322 y 347). Son del historial anterior a la reproducción final y no se vio que detuvieran Play Mode; quedan como errores reales de inicialización pendientes de verificar/resolver si reaparecen. También aparecen avisos del ensamblado de pruebas de Collections no válido que Unity omite al cargar. |

## Acciones realizadas como jugador

1. Abrí la escena principal en Unity y limpié la consola.
2. Pulsé Play; Unity realizó una importación de assets y entró a Play Mode una vez finalizada.
3. Observé HUD `100/100`, estado normal, contadores iniciales y NPC moviéndose por la escalera.
4. La sesión permaneció activa aproximadamente 25 segundos. La pulsación de `W` fue breve y no permite concluir que el jugador se desplazara.
5. Detuve Play Mode explícitamente desde el control del Editor. No se reprodujo una salida espontánea durante esta sesión.
6. No pude activar la alarma, usar el extintor, rescatar NPC, recorrer el edificio o completar/reiniciar la simulación.

La salida a Edit Mode reportada anteriormente no se reprodujo y su causa no está confirmada. La búsqueda del código no encontró asignaciones a `EditorApplication.isPlaying = false` ni llamadas a `Application.Quit`; `FICCTExtinguisherDistributor.DistributeBatch()` sí usa `EditorApplication.Exit`, pero ese método solo está ligado a la operación de distribución por lote y no se ejecutó en esta prueba. En Edit Mode la escena muestra un panel de resultado estático; no se usó esa previsualización para declarar que la simulación hubiese terminado correctamente.

## Pruebas ejecutadas y pendientes

- **Ejecutada en Unity:** inicio de Play Mode después de importar assets; observación estable durante aproximadamente 25 s; HUD visible; NPC visibles caminando por la escalera; parada manual. No se reprodujo la salida inesperada.
- **Automatizada:** compilación C# con `dotnet build Assembly-CSharp.csproj --no-restore`, 0 errores y 0 advertencias. Unity Test Framework 1.6.0 está instalado, pero no se encontraron suites de pruebas propias del simulador; no se ejecutó el Test Runner.
- **Manuales pendientes:** controles sostenidos, recorrido por las cinco plantas, alarma, evacuación completa, rescates, extintores, fuego, humo/daño, rutas bloqueadas, llegada al punto de encuentro, resultados de éxito/fracaso y reinicios.
- **No comprobable con el control de escritorio disponible:** mantener teclas WASD/carrera/agacharse presionadas para realizar desplazamiento controlado. No se simuló esa sesión.

## Corrección realizada

`FICCTFirstPersonController.OnControllerColliderHit` limitaba los mensajes del mismo objeto a uno cada 0,35 segundos, lo que seguía generando muchos registros durante un contacto sostenido. Se cambió el límite a un registro por `EntityId` de collider durante la sesión. No se tocaron movimiento, colisiones, controles, edificio ni NavMesh.

Backup previo: `Backups/QA_FICCT_20261212/FICCTFirstPersonController.cs`.

**Validación posterior:** `dotnet build Assembly-CSharp.csproj --no-restore` terminó con **0 errores y 0 advertencias**. El registro del Editor aún contiene advertencias `CS0618` de una compilación intermedia anterior; la compilación final del código actual no las reproduce. La supresión de mensajes repetidos necesita una comprobación prolongada en Play Mode.

## Pendientes para aceptación

1. Mantener Unity en Play Mode y probar WASD, carrera, cámara, agacharse y colisiones con entradas sostenidas desde teclado.
2. Completar un ciclo normal: alarma, NPC, humo/fuego, rutas, salidas, extintores y rescates, registrando cifras antes/después.
3. Probar daño de pie/agachado, fracaso, éxito y Reintentar dos veces.
4. Reproducir la salida espontánea original con registro en vivo y determinar su causa; la sesión final no la reprodujo.
5. Repetir la prueba de consola durante un recorrido con contactos y verificar que no reaparezcan registros duplicados.
6. Revisar legibilidad del HUD a la resolución objetivo y validar el build final en el equipo de presentación.

No se modificó la escena, el edificio, NavMesh ni los valores de salud/daño. No se ejecutó el integrador general, no se generó un ejecutable y no se realizó commit ni push.

## Revisión de lógica de rescate — 12 de diciembre de 2026

**Estado:** **PROYECTO NO VALIDADO — REQUIERE PRUEBAS ADICIONALES.**

### Hallazgos y corrección

- El contador genérico `Misiones completadas` también aumenta al activar la alarma. Por eso `1/2` puede aparecer antes de rescatar a alguien; no representa por sí solo el estado de la misión de rescate. No se pudo reproducir la observación del usuario en Play Mode.
- Antes del cambio, `SavedPeopleCount` solo recibía incrementos desde `EvacuationNPC.RegisterRescued()` cuando el rol era `Trapped`; los NPC normales no llamaban a `RegisterSavedPerson`. El manager, sin embargo, aceptaba incrementos arbitrarios y no deduplicaba por identidad del NPC.
- El registro de rescate ahora valida que el NPC sea `Trapped` y esté en estado `Rescued`, cuenta como máximo una vez a cada NPC, y completa la misión al alcanzar `TotalPeopleToSave`. El contador de evacuados aumenta solo para NPC no atrapados. Los pendientes consideran ambos contadores.
- La alarma tiene un método de registro separado e idempotente. `autoCompleteRescueMission` se conserva para compatibilidad con serialización/herramientas existentes y se fuerza a `true` al validar e iniciar. HUD y resultados muestran el progreso/estado del rescate aparte del total genérico de misiones.
- Los eventos de manager revisados ya usan patrón de quitar y volver a agregar el mismo handler (`-=` seguido de `+=`); no se encontró duplicación de suscripción en los archivos revisados.

### Requisitos funcionales y pruebas

| Prueba | Estado | Evidencia / límite |
|---|---|---|
| Evacuar NPC normales sin rescatar atrapados: rescate permanece incompleto | **NO PROBADO** | No se ejecutó en Play Mode. La comprobación estática confirma que la rama de NPC no atrapado solo llama a `RegisterEvacuatedPerson`. |
| Rescatar una persona: 1/3 | **NO PROBADO** | No se ejecutó la interacción ni llegada al punto en Unity. |
| Rescatar dos personas: 2/3 | **NO PROBADO** | No se ejecutó en Unity. |
| Rescatar tres y llevarlas al punto: 3/3 y misión completada | **NO PROBADO** | No se ejecutó en Unity. La inspección confirma que la finalización queda ligada al umbral `SavedPeopleCount >= totalPeopleToSave`. |
| Reiniciar y volver todos los contadores a cero | **NO PROBADO** | No se reinició en Unity. La inspección confirma que el reset limpia evacuados, rescatados, misiones y el conjunto de identidades deduplicadas. |
| Compilación C# | **APROBADO** | `dotnet build Assembly-CSharp.csproj --no-restore`: 0 errores, 0 advertencias. |
| Comprobaciones automáticas estáticas | **APROBADO CON OBSERVACIONES** | Ocho aserciones de fuente pasaron: validación de rol/estado, deduplicación, compatibilidad y obligatoriedad de `autoCompleteRescueMission`, umbral, rama normal, limpieza del reset, ruta de alarma separada y ausencia del registro genérico anterior. No ejecutan el ciclo real de NPC ni sustituyen Play Mode. |

### Backup

Copias previas a la edición en `Backups/Logica_Rescate_20261212/`: `SimulationManager.cs`, `EvacuationNPC.cs`, `AlarmButton.cs`, `SimulationHUD.cs`, `SimulationResultsUI.cs` e `INFORME_FINAL_QA_FICCT.md`.

No se modificaron NPCSpawner, MeetingPointTrigger, salud/daño, edificio ni NavMesh. No se ejecutó el integrador general.



## Reubicación de NPC atrapados — 12 de diciembre de 2026

**Estado general:** configuración guardada actualizada; validación visual y funcional pendiente en Unity.

### Nueva distribución guardada

| Punto | NPC que genera el spawner | Planta / zona | Posición guardada X, Y, Z | Estado |
|---|---|---|---|---|
| `FICCT_TrappedSpawns_1` | `NPC_Atrapado_1` | P1, Aula 11 | (21.19935, 3.62000, 21.49741) | **APROBADO** — conservado |
| `FICCT_TrappedSpawns_2` | `NPC_Atrapado_2` | P2, Aula 22 | (4.84000, 7.22000, 21.50000) | **APROBADO** — conservado |
| `FICCT_TrappedSpawns_3` | `NPC_Atrapado_3` | P2, Aula 22 | (6.80000, 7.22000, 21.50000) | **APROBADO** — trasladado desde P3; queda a 1.96 m del punto 2 |

El punto guardado se modificó directamente en `Assets/Scenes/EscenaPrincipal_FICCT.unity`, escena incluida en Build Settings. Se cambió solo la posición del tercer punto; no se ejecutó el integrador ni se editó geometría o NavMesh. También se actualizó la coordenada correspondiente en `FICCTSceneIntegrator.cs` para una futura integración manual.

`NPCSpawner` conserva tres atrapados y valida el punto de Aula 22 mediante `NavMesh.SamplePosition`, límites de planta/zona y separación mínima de 1.4 m. Si el tercer punto guardado no cumple, busca una alternativa dentro del aula; si no encuentra una posición válida, informa error en vez de enviar al NPC a P3.

### Validación realizada

- **Automática/estática:** comprobación de los tres transforms guardados: P1/P2/P2; ningún punto atrapado permanece en P3. Distancia guardada entre los dos puntos de P2: 1.96 m. Comprobación de que el spawner mantiene tres NPC y usa comprobación de NavMesh/separación: **APROBADO**.
- **Compilación:** `dotnet build Assembly-CSharp.csproj --no-restore` y `dotnet build Assembly-CSharp-Editor.csproj --no-restore`: ambos 0 errores y 0 advertencias.
- **Sin ejecución del integrador general.**

### Pruebas funcionales pendientes

| Requisito | Estado | Evidencia / límite |
|---|---|---|
| 1 atrapado en P1/Aula 11, 2 en P2/Aula 22, ninguno en P3 | **APROBADO CON OBSERVACIONES** | Los puntos guardados verifican esa distribución; no se inspeccionó Game View. |
| Tres GameObjects aparecen al iniciar con nombres únicos | **NO PROBADO** | El código genera `NPC_Atrapado_1..3` al iniciar; no se ejecutó Play Mode para observarlos. |
| Los tres esperan antes de la alarma y cambian a atrapados después | **NO PROBADO** | La lógica estática mantiene el comportamiento existente; no se verificó la transición en Unity. |
| Ambos puntos de Aula 22 son distintos y no se superponen | **APROBADO CON OBSERVACIONES** | Separación de anclajes guardados 1.96 m y umbral de 1.4 m en el spawner. La separación final tras el muestreo real del NavMesh queda pendiente. |
| Ambos puntos están en el NavMesh cargado | **NO PROBADO** | Hay validación de `NavMesh.SamplePosition` en el spawner, pero no fue ejecutada contra el NavMesh de Play Mode. |
| Interacción individual con los tres NPC | **NO PROBADO** | Requiere interacción manual en Play Mode. |
| Contador 1/3, 2/3, 3/3 y misión completa | **NO PROBADO** | HUD/resultados siguen leyendo los contadores existentes; no se realizó el rescate en juego. |
| HUD y pantalla final mantienen contadores | **APROBADO CON OBSERVACIONES** | No se modificaron sus scripts en esta tarea; dependen de `SavedPeopleCount` y `TotalPeopleToSave`. Falta observarlos en partida. |

La compilación no verifica la carga de la escena binaria ni las posiciones finales tras el muestreo del NavMesh. Por eso la reubicación queda **pendiente de validación visual y funcional en Unity**.

### Backups

Copias previas en `Backups/Reubicacion_NPC_Atrapados_20261212/`: `NPCSpawner.cs`, `FICCTSceneIntegrator.cs`, `INFORME_FINAL_QA_FICCT.md` y `EscenaPrincipal_FICCT.unity`.
