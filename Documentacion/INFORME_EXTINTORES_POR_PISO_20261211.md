# Informe: Extintores Recogibles por Piso

Fecha: 2026-12-11  
Escena: `Assets/Scenes/EscenaPrincipal_FICCT.unity`  
Herramienta: `Assets/Editor/FICCTExtinguisherDistributor.cs`

## Objetivo
Distribuir dos extintores recogibles por piso (10 en total) reutilizando el sistema existente, permitir recoger otro extintor después de agotar el actual y mantener el reinicio de la simulación sin duplicar instancias.

## Cambios realizados
- `Assets/Scripts/Incendios/ExtinguisherPickup.cs`: `CanInteract` ya no bloquea la recogida cuando el jugador tiene un extintor equipado. El prompt quedó unificado con la tecla real `F`.
- `Assets/Scripts/Incendios/ExtinguisherTool.cs`: `Equip()` recarga el agente, detiene el chorro y actualiza HUD/mensajes al recoger un extintor, incluso si ya había uno equipado.
- `Assets/Scripts/UI/SimulationMessageUI.cs`: al recoger otro extintor muestra “Extintor recargado...” y reinicia el aviso de agotado.
- `Assets/Editor/FICCTExtinguisherDistributor.cs`: herramienta idempotente por nombre que clona el pickup existente, valida espacio libre y NavMesh, asigna referencias y guarda la escena. No ejecuta `FICCTSceneIntegrator`.
- No se modificó la geometría, materiales, iluminación, Input System global ni el extintor original.

## Distribución final
| Piso | Pickup | Posición (X, Y, Z) |
|---|---|---|
| 0 | `ExtinguisherPickup_P0` | (12.8, 0.35, 8.0) |
| 0 | `ExtinguisherPickup_P0_B` | (21.9, 0.35, 45.0) |
| 1 | `ExtinguisherPickup_P1` | (16.5, 3.95, 12.0) |
| 1 | `ExtinguisherPickup_P1_B` | (16.8, 3.95, 48.526) |
| 2 | `ExtinguisherPickup_P2_A` | (16.5, 7.55, 12.0) |
| 2 | `ExtinguisherPickup_P2_B` | (16.8, 7.55, 48.526) |
| 3 | `ExtinguisherPickup_P3_A` | (16.5, 11.15, 12.0) |
| 3 | `ExtinguisherPickup_P3_B` | (16.8, 11.15, 48.526) |
| 4 | `ExtinguisherPickup_P4_A` | (16.5, 14.75, 12.0) |
| 4 | `ExtinguisherPickup_P4_B` | (16.8, 14.75, 48.526) |

## Validación ejecutada
- 10 componentes `ExtinguisherPickup` en la escena.
- 2 pickups por piso (P0 a P4), sin nombres duplicados.
- Todos son hijos de `FICCT_Incendios`.
- `pickupVisual` apunta al hijo `Visual` propio de cada pickup, no a la plantilla.
- `pickupCollider` es un `CapsuleCollider` habilitado sobre el `Visual`.
- `extinguisherTool` y `simulationManager` asignados en los 10.
- `pickupKey = 102` (`F`) y prompt “Presiona F para recoger el extintor”.
- Segunda ejecución de la herramienta: `Creados: 0`, `Actualizados: 10`, `Total pickups: 10`; sin duplicados.
- Escena guardada correctamente.

## Respaldos
- `Backups/ExtintoresPorPiso_20261211_2323/` (escena y scripts previos a los cambios).
- `Backups/ExtintoresPorPiso_20261211_232913/` (respaldo automático antes de la primera ejecución).
- `Backups/ExtintoresPorPiso_20261211_233337/` (respaldo automático antes de la segunda ejecución).
- Logs: `Logs/Extintores_Distribucion_20261211_232913.log` y `Logs/Extintores_Distribucion_20261211_233337.log`.

## Pruebas pendientes en Play Mode
1. Recorrer los 5 pisos y confirmar visualmente que hay 2 extintores por piso y que todos son alcanzables.
2. Acercarse a cada pickup y comprobar el prompt “Presiona F para recoger el extintor”.
3. Recoger un extintor: el visual debe ocultarse, el HUD debe mostrar 100% y el mensaje “Extintor recogido...”.
4. Vaciar el extintor contra un fuego pequeño: debe aparecer “Extintor agotado” y el HUD debe indicar agotado.
5. Con el extintor agotado, recoger otro: debe mostrarse “Extintor recargado...”, el HUD debe volver a 100% y debe permitir seguir rociando.
6. Repetir la recogida en pisos distintos para confirmar que no se requiere volver al punto inicial.
7. Reiniciar la simulación y verificar que los 10 extintores reaparezcan, que el extintor del jugador quede sin equipar y que no haya duplicados.
8. Confirmar que los fuegos grandes siguen sin poder extinguirse y que los pequeños se apagan con el chorro.
