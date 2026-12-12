# Guía de la Escena Principal (`Assets/Scenes/EscenaPrincipal_FICCT.unity`)

## Jerarquía principal
- `FICCT_Edificio`: Geometría generada por `FICCTBuildingGenerator` (`Piso_0..Piso_4`, fachada, escaleras, ascensores, mobiliario, `LucesNormales`, `LucesEmergencia`, `Marcadores` con `NPC_Spawns`, `SalidaPrincipal`, `SalidaEmergencia`, `PuntoDeEncuentro`, `Senal_SalidaPrincipal`, `Senal_SalidaEmergencia`).
- `FICCT_Navigation`: `NavMeshSurface` (`AgentRadius = 0.22 m`), `FICCTNavMeshSetup` y 3 `NavMeshLink`s (`NavMeshLink_Piso_1`, `NavMeshLink_Piso_2`, `NavMeshLink_Piso_3`).
- `Player` y `PlayerStartPoint`: Controlador primera persona, cámara con `ExtinguisherHeld/SprayParticles`, `PlayerHealth`, `PlayerInteraction` y `ExtinguisherTool`.
- `SimulationManager`: Controlador central de la simulación.
- `NPCSpawner`, `FICCT_Waypoints`, `FICCT_TrappedSpawns`, `FICCT_DisorientedSpawns`: Sistema de generación y rutas de los 24 NPC.
- `DynamicRouteBlocker`: Bloqueador dinámico con `NavMeshObstacle` (`carving = true`) próximo a `SalidaEmergencia`.
- `AlarmButton`: Pulsador rojo interactuable en Planta Baja (`X = 9.25, Y = 1.35, Z = 7.5`).
- `EmergencyLightingController` y `EmergencySignController`: Controladores de iluminación y señalización URP Shader Graph.
- `FICCT_Incendios`: `FirePropagationManager`, `Fire_Small_Lobby`, `Fire_Small_Piso1`, `Fire_Large_Piso1`, `Fire_Small_Piso2`, `Smoke_Piso0`, `Smoke_Piso1` y 10 extintores recogibles `ExtinguisherPickup_*` (2 por piso).
- `FICCT_Canvas` y `EventSystem`: Interfaz completa (`HUD_Panel`, `InteractionPrompt`, `MessagePanel`, `ResultsPanel`).
