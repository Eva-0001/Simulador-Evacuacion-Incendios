# Arquitectura del Proyecto — Simulador FICCT

## 1. Organización de carpetas
- `Assets/Scripts/Core/`: Estado global, temporizador, contadores y eventos (`SimulationManager`).
- `Assets/Scripts/Jugador/`: Control en primera persona, salud, interfaz e interacción por raycast.
- `Assets/Scripts/NPC/`: Generación (`NPCSpawner`), patrullaje (`NPCWaypointPatrol`), evacuación/rescate (`EvacuationNPC`), apariencia humanoide (`NPCHumanoidAppearance`) y bloqueo dinámico (`DynamicRouteBlocker`).
- `Assets/Scripts/Incendios/`: Zonas de fuego (`FireZone`), propagación (`FirePropagationManager`), humo (`SmokeZone`) y extintor (`ExtinguisherPickup`, `ExtinguisherTool`).
- `Assets/Scripts/Emergencias/`: Alarma (`AlarmButton`), luces (`EmergencyLightingController`), señalización (`EmergencySignController`) y punto de encuentro (`MeetingPointTrigger`).
- `Assets/Scripts/UI/`: HUD en tiempo real (`SimulationHUD`), alertas temporales (`SimulationMessageUI`) y resultados/reinicio (`SimulationResultsUI`).
- `Assets/Scripts/Navigation/` y `Assets/Scripts/Edificio/`: Configuración de `NavMeshSurface` y puertas de ascensor.
- `Assets/Editor/`: Generador arquitectónico (`FICCTBuildingGenerator/`), auditoría/bake NavMesh (`FICCTNavMeshBakeAndValidate.cs`), constructor humanoide (`FICCTHumanoidNPCBuilder.cs`) e integrador de escena (`FICCTSceneIntegrator.cs`).

## 2. Comunicación entre sistemas (basada en eventos)
`SimulationManager` actúa como bus central de eventos (`OnStateChanged`, `OnEmergencyStarted`, `OnSimulationCompleted`, `OnSimulationFailed`, `OnSimulationReset`, `OnStatsChanged`):
1. `AlarmButton.Interact()` → `SimulationManager.StartEmergency()` + `RegisterMissionCompleted(1)`.
2. `OnEmergencyStarted` dispara simultáneamente:
   - `EvacuationNPC` (los normales evacuan; los atrapados y el desorientado esperan interacción `E`).
   - `EmergencyLightingController` (apaga `LucesNormales`, enciende `LucesEmergencia`).
   - `EmergencySignController` (cambia `SenalSalida.mat` a parpadeo de emergencia).
   - `FirePropagationManager` (enciende `initialEmergencyFires` e inicia corrutina de propagación).
   - `SmokeZone` (activa daño por humo).
   - `DynamicRouteBlocker` (tras `activationDelay`, habilita `NavMeshObstacle` con `carving` y emite `OnRouteChanged`).
3. `MeetingPointTrigger` detecta al jugador en `PuntoDeEncuentro` durante `Emergency` → `SimulationManager.CompleteSimulation()`.
4. `PlayerHealth.OnDied` → `SimulationManager.FailSimulation()`.
5. `SimulationResultsUI.RetrySimulation()` llama `SimulationManager.ResetSimulation()`, que invoca `OnSimulationReset` en todos los subsistemas.
