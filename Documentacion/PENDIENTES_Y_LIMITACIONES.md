# Pendientes y Limitaciones Conocidas

## 1. Sincronización de la escena en Unity
- La escena se guardó por última vez el `2026-12-11 23:33` tras distribuir los 10 extintores recogibles. El integrador general `FICCTSceneIntegrator` **no** se ejecutó en esta tarea.
- Si se requiere regenerar la escena completa, revisar que el integrador conserve los 10 pickups o volver a ejecutar `FICCT -> Herramientas -> Distribuir Extintores por Pisos`.

## 2. Pruebas en Play Mode pendientes (no ejecutadas aún)
- Recorrido completo del jugador por los 5 pisos y colisiones perimetrales.
- Patrullaje de los 24 NPC humanoides atravesando puertas de `0.90 m` con `AgentRadius = 0.22 m`.
- Rescate de los 3 NPC atrapados (`E`), orientación del desorientado (`E`) y seguimiento hasta `PuntoDeEncuentro`.
- Verificar los 10 extintores: 2 por piso, prompt `F`, recogida, HUD al 100%, consumo y aviso de agotado.
- Recoger otro extintor con el extintor agotado: debe mostrar “Extintor recargado”, reponer el HUD al 100% y permitir seguir rociando.
- Reiniciar la simulación: los 10 extintores deben reaparecer, el jugador debe quedar sin extintor equipado y no debe haber duplicados.
- Extinción de fuegos pequeños (`MediumFlames`), persistencia de fuegos grandes (`LargeFlames`) y daño diferenciado por humo (`12` de pie vs `4` agachado).
- Cambio visual de los 3 estados del Shader Graph (`SG_SenalSalida`) y apagado de `LucesNormales` / encendido de `LucesEmergencia`.
- Bloqueo dinámico (`DynamicRouteBlocker`) y recálculo de ruta.
- Botón **Reintentar** de `SimulationResultsUI` y generación + prueba del ejecutable Windows (`FICCT -> Integracion -> 2.`).
