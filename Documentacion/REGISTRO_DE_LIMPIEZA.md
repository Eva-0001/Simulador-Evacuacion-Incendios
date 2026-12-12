# Registro de Limpieza y Optimización

## 1. Particle Pack (`Assets/UnityTechnologies/ParticlePack/`)
- **Tamaño original:** `195.42 MB`
- **Tamaño final conservado:** `10.28 MB` (`15` recursos + `.meta`)
- **Espacio ahorrado:** `185.14 MB` (`94.7 %`)
- **Archivos eliminados:** `921` archivos no referenciados (`Scenes/`, `Settings/`, `Shared/`, `TextMesh Pro/`, `TutorialInfo/`, efectos de explosiones, magia, agua, armas y legado).
- **Respaldo íntegro previo fuera de `Assets/`:** `Backups\ParticlePack_Original_20261211_193000\ParticlePack\`.

## 2. Carpetas vacías eliminadas en `Assets/`
Se eliminaron 8 carpetas completamente vacías (sin ningún archivo ni referencia) y sus `.meta` de carpeta:
- `Assets/Audio`
- `Assets/EfectosVisuales`
- `Assets/Modelos`
- `Assets/Texturas`
- `Assets/Prefabricados/Edificio`
- `Assets/Prefabricados/Entorno`
- `Assets/Scripts/Interfaz`
- `Assets/Scripts/Utilidades`

## 3. Elementos conservados pendientes de confirmación (Categoría D)
No se eliminaron automáticamente para evitar pérdida accidental de historial o pruebas:
- Copias de escenas de respaldo y prueba (`Assets/EscenaPrincipal_FICCT.unity`, `EscenaPrincipal_Respaldo*.unity`, `FICCT_Fase1_60m_Test.unity` de `133.61 MB`, `SampleScene.unity`).
- `Assets/Scripts/Jugador/TestInteractable.cs` (script de prueba temporal de Fase 1).
- `Assets/TutorialInfo/` (carpeta de plantilla URP).
- Archivos de log en raíz (`Auditoria_NavMesh_*.txt`, `Validacion_NavMesh_*.txt`) y carpeta `CPROYECTO-UNITYRespaldos` / `Respaldos/` / `Backups/`.
