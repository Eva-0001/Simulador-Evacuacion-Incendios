# Informe de Implementación y Correcciones

**Proyecto:** Simulador de Evacuación e Incendios FICCT  
**Motor:** Unity `6000.4.9f1` / URP 17.4.0  
**Fecha:** 11/12/2026  
**Escena principal:** `Assets/Scenes/EscenaPrincipal_FICCT.unity`

## 1. Resumen ejecutivo

Se implementaron y consolidaron las funcionalidades pendientes del simulador sin reconstruir la escena ni reemplazar la arquitectura existente:

- Contadores y misiones con límites estrictos y sin incrementos duplicados.
- NPC atrapados no rescatables antes de la alarma y rescatables únicamente durante la emergencia.
- Rescate registrado solo al llegar al punto de encuentro.
- HUD ampliado con información de rescatados, seguimiento, misiones, incendios y rutas, con fallback si faltan referencias.
- Sincronización entre bloqueo de ruta y señalización de emergencia.
- Mensajes contextuales antiduplicados.
- Pantalla de resultados con datos autoritativos del `SimulationManager`.
- Reinicio integral de NPC, fuegos, humo, luces, señales, rutas, contadores, salud y controles.

La compilación estática de `Assembly-CSharp` y `Assembly-CSharp-Editor` finalizó con **0 errores y 0 advertencias**.  
**No se ejecutó Play Mode**, por lo que las funcionalidades quedan pendientes de validación funcional dentro de Unity.

## 2. Restricciones respetadas

- No se modificó `Assets/Editor/FICCTBuildingGenerator.cs`.
- No se editaron escenas, prefabs, geometría, materiales ni configuraciones de URP.
- No se modificó el Input System ni configuraciones globales de Unity.
- No se eliminaron estados, animaciones, componentes ni funcionalidades existentes.
- No se volvió a ejecutar `FICCTSceneIntegrator`, ya que reconstruiría y sobrescribiría la escena actual.
- No se realizaron commits ni push.
- Se conservaron copias de seguridad de los scripts modificados.

## 3. Archivos analizados

### Núcleo y emergencias
- `Assets/Scripts/Core/SimulationManager.cs`
- `Assets/Scripts/Emergencias/AlarmButton.cs`
- `Assets/Scripts/Emergencias/EmergencyLightingController.cs`
- `Assets/Scripts/Emergencias/MeetingPointTrigger.cs`
- `Assets/Scripts/Emergencias/EmergencySignController.cs`

### NPC y navegación
- `Assets/Scripts/NPC/EvacuationNPC.cs`
- `Assets/Scripts/NPC/NPCSpawner.cs`
- `Assets/Scripts/NPC/NPCWaypointPatrol.cs`
- `Assets/Scripts/NPC/DynamicRouteBlocker.cs`

### Jugador
- `Assets/Scripts/Jugador/FICCTFirstPersonController.cs`
- `Assets/Scripts/Jugador/PlayerInteraction.cs`
- `Assets/Scripts/Jugador/PlayerHealth.cs`
- `Assets/Scripts/Jugador/IInteractable.cs`

### Incendios y humo
- `Assets/Scripts/Incendios/FireZone.cs`
- `Assets/Scripts/Incendios/FirePropagationManager.cs`
- `Assets/Scripts/Incendios/ExtinguisherTool.cs`
- `Assets/Scripts/Incendios/ExtinguisherPickup.cs`
- `Assets/Scripts/Incendios/SmokeZone.cs`

### Interfaz
- `Assets/Scripts/UI/SimulationHUD.cs`
- `Assets/Scripts/UI/SimulationMessageUI.cs`
- `Assets/Scripts/UI/SimulationResultsUI.cs`

### Editor y configuración
- `Assets/Editor/FICCTSceneIntegrator.cs`
- `Assets/Editor/FICCTHumanoidNPCBuilder.cs`
- `Assets/Editor/FICCTNavMeshBakeAndValidate.cs`
- `Assets/Editor/FICCTSceneNavigationAudit.cs`
- `Assets/Scenes/EscenaPrincipal_FICCT.unity`
- `ProjectSettings/EditorBuildSettings.asset`
- `ProjectSettings/EditorSettings.asset`

## 4. Archivos modificados

| Archivo | Cambios principales |
|---|---|
| `Assets/Scripts/Core/SimulationManager.cs` | Límites de contadores, misiones únicas, sanitización y reset completo |
| `Assets/Scripts/NPC/EvacuationNPC.cs` | Interacción solo en emergencia, atrapados pre-alarma, rescate único, seguimiento y reset |
| `Assets/Scripts/NPC/DynamicRouteBlocker.cs` | Resolución de señales, bloqueo por fuente, eventos de transición y recálculo de rutas |
| `Assets/Scripts/Emergencias/EmergencySignController.cs` | Estados `Normal` / `Emergency` / `Blocked` con múltiples fuentes de bloqueo |
| `Assets/Scripts/Incendios/FireZone.cs` | Registro estático, conteo de fuegos y extinción idempotente |
| `Assets/Scripts/Incendios/ExtinguisherTool.cs` | Reset sin falso mensaje de recogida |
| `Assets/Scripts/Jugador/PlayerHealth.cs` | Instancia estática de respaldo |
| `Assets/Scripts/UI/SimulationHUD.cs` | Datos ampliados de rescatados, seguimiento, misiones, fuegos y rutas |
| `Assets/Scripts/UI/SimulationMessageUI.cs` | Mensajes de emergencia, rescate, rutas, salud, extintor y fin de simulación |
| `Assets/Scripts/UI/SimulationResultsUI.cs` | Resultados autoritativos y refresco del panel |

## 5. Detalle de correcciones

### 5.1 Contadores y misiones

`Assets/Scripts/Core/SimulationManager.cs`

- `RegisterEvacuatedPerson` calcula el faltante real y limita el incremento con `Mathf.Min`.
- `RegisterSavedPerson` aplica la misma lógica y registra la misión automática de rescate una sola vez.
- `TryAddMissions` impide superar `totalMissions`.
- Los eventos `OnStatsChanged` solo se emiten cuando el valor cambia.
- `ResetSimulation` restaura tiempo, evacuados, rescatados, misiones y la bandera `rescueMissionRegistered`.

### 5.2 NPC atrapados y desorientados

`Assets/Scripts/NPC/EvacuationNPC.cs`

- `CanInteract` exige `SimulationManager.IsEmergencyActive`.
- Antes de la alarma, los NPC con rol `Trapped` permanecen en `NPCState.Routine`.
- Al activarse la alarma pasan a `NPCState.Trapped`.
- El desorientado permanece en `Disoriented` hasta la interacción y emite `OnDisorientedNeedsHelp`.
- `RegisterRescued` solo acepta estados `Evacuating` o `Following` y bloquea duplicados.
- El recálculo de ruta se difiere `0.2 s` para esperar el carving del `NavMeshObstacle`.
- `ResetNPC` restaura posición, rotación, ruta, temporizadores, flags y estado inicial.

### 5.3 Rescate y seguimiento

- El jugador solo puede rescatar durante la emergencia.
- El atrapado rescatado sigue al jugador.
- El registro de evacuado/rescatado ocurre al llegar al punto de encuentro.
- El desorientado, tras la interacción, evacúa por su cuenta.
- Los NPC normales continúan evacuando automáticamente.

### 5.4 HUD

`Assets/Scripts/UI/SimulationHUD.cs`

- Se añadieron campos opcionales: `rescuedText`, `followingText`, `missionsText`, `smallFiresText`, `largeFiresText`, `routesText`.
- Si los campos dedicados no están asignados en la escena binaria, la información se integra en los textos existentes.
- “Atrapados” se calcula por rol pendiente, por lo que antes de la alarma refleja las personas configuradas sin habilitar su rescate.
- Los conteos de evacuados, pendientes, rescatados y misiones usan el `SimulationManager` como fuente autoritativa.
- Los fuegos se consultan mediante `FireZone.CountActive`.
- Las rutas se consultan mediante `DynamicRouteBlocker`.

### 5.5 Rutas y señales

- `DynamicRouteBlocker` resuelve señales mediante `associatedSigns`, jerarquía padre/hijo o el único `EmergencySignController` activo.
- `EmergencySignController` admite bloqueos de múltiples fuentes con prioridad `Blocked > Emergency > Normal`.
- Los eventos de ruta y señal se emiten solo en transiciones reales.
- Al reiniciar se limpian bloqueos y las señales vuelven a `Normal`.
- `FireZone.Extinguish` ya no puede marcar repetidamente un fuego ya extinguido.

### 5.6 Mensajes

`Assets/Scripts/UI/SimulationMessageUI.cs`

- Alarma activada.
- Ruta bloqueada y ruta disponible nuevamente, con cooldown.
- Persona desorientada necesita ayuda.
- Persona atrapada rescatada.
- Extintor recogido, extintor agotado e incendio pequeño extinguido.
- Advertencias de salud por humo en umbrales de 50% y 25%, sin repetirse cada frame.
- Simulación completada y simulada fallida.
- Reinicio de banderas y cooldowns en `HandleSimulationReset`.
- Suscripción a salud reforzada en `Start` por posible orden de inicialización.

### 5.7 Resultados

`Assets/Scripts/UI/SimulationResultsUI.cs`

- Tiempo, evacuados, pendientes, rescatados y misiones se obtienen del `SimulationManager`.
- El panel se refresca si cambian las estadísticas mientras está visible.
- Se conserva el fallback a la lista de NPC si no hubiera manager.
- El botón Reintentar restaura salud, posición, controles, contadores, NPC, incendios, humo, luces, señales y rutas.

## 6. Validación realizada

### Compilación estática

| Comando | Resultado |
|---|---|
| `dotnet build Assembly-CSharp.csproj` | 0 errores, 0 advertencias |
| `dotnet build Assembly-CSharp-Editor.csproj` | 0 errores, 0 advertencias |

### Validación en Unity

- Se intentó una compilación batch con Unity, pero se abortó porque ya existe otra instancia de Unity abierta con este proyecto:
  `It looks like another Unity instance is running with this project open.`
- **No se ejecutó Play Mode.**
- No se modificó la escena ni se guardaron cambios desde Unity.
- Los scripts están sin rastrear en Git, por lo que `git diff` no muestra sus ediciones; la revisión se realizó comparando contra `Documentacion/Respaldos_20261211/`.

## 7. Clasificación de funcionalidades

| Funcionalidad | Clasificación |
|---|---|
| Límites de evacuados, rescatados y misiones | IMPLEMENTADA / PENDIENTE DE PRUEBA EN UNITY |
| NPC atrapado no rescatable antes de la alarma | IMPLEMENTADA / PENDIENTE DE PRUEBA EN UNITY |
| Rescate único al llegar al punto de encuentro | IMPLEMENTADA / PENDIENTE DE PRUEBA EN UNITY |
| Seguimiento del jugador y evacuación del desorientado | IMPLEMENTADA / PENDIENTE DE PRUEBA EN UNITY |
| HUD ampliado con fallback | IMPLEMENTADA / PENDIENTE DE PRUEBA EN UNITY |
| Campos dedicados nuevos del HUD asignados en escena | PARCIAL: código listo, escena binaria no editada |
| Bloqueo de ruta y sincronización con señal | IMPLEMENTADA / PENDIENTE DE PRUEBA EN UNITY |
| Múltiples controladores de señal sin `associatedSigns` | PARCIAL: asociación explícita o un único controlador activo |
| Mensajes contextuales y antiduplicados | IMPLEMENTADA / PENDIENTE DE PRUEBA EN UNITY |
| Resultados autoritativos y refresco | IMPLEMENTADA / PENDIENTE DE PRUEBA EN UNITY |
| Reinicio integral del simulador | IMPLEMENTADA / PENDIENTE DE PRUEBA EN UNITY |
| Compilación estática | IMPLEMENTADA Y VALIDADA |
| Validación en Play Mode | NO IMPLEMENTADA: no ejecutada |

## 8. Pruebas manuales pendientes en Unity

1. Abrir la escena y entrar en Play: HUD sin errores, tiempo 0, estado `NORMAL`, atrapados 3, siguiendo 0.
2. Antes de la alarma, intentar interactuar con un atrapado y con el desorientado: no debe aparecer prompt ni cambiar contadores.
3. Activar la alarma: estado `EMERGENCIA`, inicia el tiempo, los atrapados pasan a `Trapped` y aparece el mensaje de desorientado.
4. Interactuar con un atrapado durante la emergencia: debe seguirlo; “Atrapados” baja y “Siguiendo” sube.
5. Llevarlo al punto de encuentro: evacuados y rescatados deben subir solo al llegar.
6. Pulsar E repetidamente sobre el mismo NPC: el rescate debe contarse una sola vez.
7. Dejar evacuar a todos los NPC normales: evacuados nunca debe superar 24 y pendientes debe ser coherente.
8. Rescatar los 3 atrapados: rescatados máximo 3/3, misión automática una sola vez y sin desbordar misiones.
9. Completar la misión de alarma si `countsAsMission` está activo: no debe superar el total de misiones.
10. Verificar HUD de incendios pequeños/grandes, rutas y misiones durante la partida.
11. Extinguir un fuego pequeño: mensaje una vez, contador de fuegos baja y no se repite.
12. Vaciar el extintor: aviso único de agotado; el fuego grande no debe poder extinguirse.
13. Esperar el bloqueo de ruta: mensaje “Ruta bloqueada”, señal en estado bloqueado y NPCs buscando salida alternativa.
14. Invocar `ClearBlock` durante la emergencia: mensaje “Ruta disponible nuevamente”, señal vuelve a emergencia y NPCs recalculan.
15. Entrar en humo: salud baja y aparecen avisos en 50% y 25% sin repetirse cada frame.
16. Morir por humo: estado `Failed`, panel de resultados con datos reales y controles bloqueados.
17. Llegar al punto de encuentro: estado `Completed`, resultados coincidentes con el manager.
18. Pulsar Reintentar: tiempo/counters a 0, NPCs en spawn, fuegos y humo reseteados, señales en `Normal`, ruta desbloqueada y controles restaurados.
19. Repetir ciclo emergencia-reinicio dos veces: sin suscripciones duplicadas, mensajes duplicados ni contadores corruptos.
20. Con Unity cerrado, validar compilación batch y revisar la consola de Play Mode sin excepciones.

## 9. Riesgos y limitaciones

- La escena es binaria y no se editó: los campos nuevos opcionales del HUD no están asignados visualmente; funcionan mediante fallback sobre `TimerText`, `StateText`, `PendingText`, `TrappedText`, etc.
- `associatedSigns` no está serializado en la escena actual; el fallback usa el único `EmergencySignController` activo. Si se agregan varios controladores, deben asignarse en el inspector.
- No existe desbloqueo automático por tiempo: la ruta se libera al reiniciar o mediante `DynamicRouteBlocker.ClearBlock()`.
- El recálculo de rutas tras el carving del NavMesh está implementado con `0.2 s` de espera, pero no se validó en Play Mode.
- Los registros estáticos (`FireZone`, `DynamicRouteBlocker`, `EmergencySignController`) dependen de `OnDisable`; funcionan con el ciclo normal de Unity, pero no se probaron con recarga de dominio desactivada.
- El repositorio ya contenía múltiples cambios previos sin rastrear; esta tarea no los revirtió ni los commiteó.
- No se ejecutó Unity ni Play Mode; no debe considerarse validada la funcionalidad en tiempo de ejecución hasta completar el checklist.

## 10. Respaldos

Copias de seguridad de los 10 scripts modificados:

`Documentacion/Respaldos_20261211/`

Archivos respaldados:

- `SimulationManager.cs`
- `EvacuationNPC.cs`
- `DynamicRouteBlocker.cs`
- `EmergencySignController.cs`
- `FireZone.cs`
- `ExtinguisherTool.cs`
- `PlayerHealth.cs`
- `SimulationHUD.cs`
- `SimulationMessageUI.cs`
- `SimulationResultsUI.cs`

## 11. Estado final

- Implementación estática completada.
- Compilación validada con `dotnet build`.
- Validación funcional en Unity Play Mode pendiente.
- Escena, geometría, materiales y configuraciones protegidas intactas.
- Sin commits ni push realizados.
