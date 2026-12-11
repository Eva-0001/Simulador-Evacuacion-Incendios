// Assets/Editor/FICCTBuildingGenerator/FICCTBuildingGenerator.Core.cs
// Dimensiones, variables compartidas y estructuras de datos del generador FICCT.
using System.Collections.Generic;
using UnityEngine;

public static partial class FICCTBuildingGenerator
{
    const string BuildingRootName = "FICCT_Edificio";
    const string FacadeRootName = "Fachada_Frontal";
    const string UnderStairGroupName = "Cerramiento_BajoEscalera";
    const string MaterialsRootFolder = "Assets/Materiales";
    const string MaterialsFolder = "Assets/Materiales/FICCT";

    // Dimensiones generales y arquitectonicas del edificio
    const float FH = 3.6f;           // altura entre pisos
    const float SLAB = 0.3f;         // grosor de losa
    internal const float WallHeight = 3.3f;
    const float WALL_H = WallHeight; // altura de muros
    const float WT = 0.2f;           // grosor de muros
    internal const float DoorWidth = 1.2f;
    const float DOOR_W = DoorWidth;  // ancho de puerta estandar
    const float DOOR_H = 2.2f;       // alto de puerta estandar
    const float CLASSROOM_DOOR_W = 0.9f;
    const float CLASSROOM_DOOR_H = 2.1f;
    const float CLASSROOM_DOOR_CORNER_MARGIN = 0.2f;
    const float CERAMIC_TILE_SIZE = 0.6f;
    const float CERAMIC_JOINT = 0.008f;
    const float CERAMIC_SURFACE_OFFSET = 0.021f;
    const float TABLE_W = 1.2f;
    const float TABLE_D = 0.7f;
    const float TABLE_H = 0.76f;
    const float LONG_TABLE_W = 2.0f;
    const float LONG_TABLE_D = 0.60f;
    const float W = 25f;             // ancho total del edificio (X: 0..25)
    const float L = 91f;             // huella longitudinal definitiva del edificio (Z: 0..91)
    const float NORTH_WALL_AXIS_Z = L - WT * 0.5f; // cara exterior del muro norte en Z = 91
    const float CLASSROOM_BAND_START_Z = 14f;
    const float CLASSROOM_BAND_END_Z = 33f;
    const float CLASSROOM_BAND_NEW_END_Z = 86.5f;
    const bool ROOM_LIGHTS = true;   // luz puntual por ambiente
    const int LAB_FLOOR = 2;         // piso donde "Aula extra D" es Laboratorio de Computacion

    // Parametros de fachada frontal y acceso principal centrado
    const float CentralX = W * 0.5f;   // 12.5 m: eje central exacto del edificio
    const float EntranceHalfW = 3.8f;  // 7.6 m de abertura libre (X: 8.7..16.3)
    const float PorticoPillarW = 0.9f; // pilares del portico en X: 7.8..8.7 y 16.3..17.2
    const float ZWallFront = -0.10f;   // cara exterior del plano de muros en Z = 0
    const float ZGap = 0.01f;          // separacion minima para evitar Z-fighting

    struct R
    {
        public float x0, z0, x1, z1;
        public R(float a, float b, float c, float d) { x0 = a; z0 = b; x1 = c; z1 = d; }
        public float Cx { get { return (x0 + x1) * 0.5f; } }
        public float Cz { get { return (z0 + z1) * 0.5f; } }
    }

    class Room
    {
        public string name, type;
        public R r;
        public char door;
        public float dc, dw;
    }

    static Room Rm(string n, R r, string type, char door = ' ', float dc = float.NaN, float dw = DOOR_W)
    {
        return new Room { name = n, r = r, type = type, door = door, dc = dc, dw = dw };
    }

    // Conversion plano en pixeles -> metros (0.02 m/px, ajustado a cuadricula de 0.5 m)
    static float Sn(float v) { return Mathf.Round(v * 2f) / 2f; }
    static R P(float x1, float y1, float x2, float y2)
    {
        return new R(Sn((x1 - 40f) * 0.02f), Sn((2005f - y2) * 0.02f), Sn((x2 - 40f) * 0.02f), Sn((2005f - y1) * 0.02f));
    }

    // Expande solamente la banda longitudinal de aulas aprobada (Z = 14..33 -> 14..55.5).
    static float MapClassroomZ(float z)
    {
        float ratio = (CLASSROOM_BAND_NEW_END_Z - CLASSROOM_BAND_START_Z) /
                      (CLASSROOM_BAND_END_Z - CLASSROOM_BAND_START_Z);
        return CLASSROOM_BAND_START_Z + (z - CLASSROOM_BAND_START_Z) * ratio;
    }

    static float MapUpperCirculationZ(float z)
    {
        if (z <= CLASSROOM_BAND_START_Z) return z;
        if (z <= CLASSROOM_BAND_END_Z) return MapClassroomZ(z);
        return z + (CLASSROOM_BAND_NEW_END_Z - CLASSROOM_BAND_END_Z);
    }

    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static Transform root, markers, spawns, waypoints, lightsN, lightsE;
    static readonly HashSet<string> roomWallKeys = new HashSet<string>();
    static int generatedTables, generatedChairs, generatedBoards, generatedFans, generatedTiles;
}
