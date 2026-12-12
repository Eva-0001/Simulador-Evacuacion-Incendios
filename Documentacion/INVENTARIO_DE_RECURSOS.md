# Inventario de Recursos del Proyecto

## 1. Prefabs utilizados
- `Assets/Prefabricados/Personajes/NPC_Evacuacion.prefab`: Rig humanoide 3D articulado (`NavMeshAgent`, `CapsuleCollider`, `EvacuationNPC`, `NPCWaypointPatrol`, `NPCHumanoidAppearance`, `Animator`).
- `Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/MediumFlames.prefab`: Fuego pequeño (`FireSize.Small`).
- `Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/LargeFlames.prefab`: Fuego grande con brasas (`FireSize.Large`).
- `Assets/UnityTechnologies/ParticlePack/EffectExamples/Smoke & Steam Effects/Prefabs/SmokeEffect.prefab`: Humo (`SmokeZone`).
- `Assets/UnityTechnologies/ParticlePack/EffectExamples/Smoke & Steam Effects/Prefabs/PressurisedSteam.prefab`: Chorro del extintor (`ExtinguisherTool`).

## 2. Animaciones y Controladores
- `Assets/Animaciones/NPC_Humanoid.controller`
- `Assets/Animaciones/NPC_Idle.anim`, `NPC_Walk.anim`, `NPC_Run.anim`, `NPC_Trapped.anim`, `NPC_Disoriented.anim`

## 3. Shaders y Materiales
- `Assets/Shaders/SG_SenalSalida.shadergraph`: Shader Graph URP 17.4.0 para señales de salida (`_BaseColor`, `_EmissionColor`).
- `Assets/Materiales/FICCT/SenalSalida.mat`: Material conectado a `SG_SenalSalida.shadergraph`.
- `Assets/Materiales/FICCT/NPC_HumanoidBase.mat` (y materiales arquitectónicos en `Assets/Materiales/FICCT/`).
- `Assets/UnityTechnologies/ParticlePack/.../Materials/`: `MediumFlame01.mat`, `LargeFlame01.mat`, `Embers.mat`, `SmokeLight.mat`, `SmokeySteam01.mat`.

## 4. Texturas de Particle Pack conservadas
- `MediumFlame01.tif`, `MediumFlame01Emission.tif`, `LargeFlame01.tif`, `SmokePuff.png`, `SmokePuffNormal.tif`, `smokeysteam.tif`.

## 5. Escenas
- **Principal (en Build Settings):** `Assets/Scenes/EscenaPrincipal_FICCT.unity` (`35.21 MB`).
- **Auxiliares / Respaldo / Pruebas (Categoría D — confirmar antes de borrar):**
  - `Assets/EscenaPrincipal_FICCT.unity` (copia en raíz de Assets).
  - `Assets/Escenas/EscenaPrincipal.unity`, `Assets/Scenes/Escena_Trabajo.unity`, `Assets/Scenes/SampleScene.unity`.
  - `Assets/Scenes/EscenaPrincipal_Respaldo*.unity` (6 archivos).
  - `Assets/Scenes/Pruebas/FICCT_Fase1_60m_Test.unity` (`133.61 MB`).
