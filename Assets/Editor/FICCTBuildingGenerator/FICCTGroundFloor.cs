// Assets/Editor/FICCTBuildingGenerator/FICCTGroundFloor.cs
// Construccion de la planta baja (Piso_0) y construccion comun de ambientes.
using System.Collections.Generic;
using UnityEngine;

public static partial class FICCTBuildingGenerator
{
    // Distribucion definitiva ampliada de Planta Baja (Piso_0, Z: 0..90.80 m) segun plano arquitectonico:
    // - Nucleo vertical (Escaleras Z: 5.8..14.2, Ascensores Z: 7.5..11.5 mirando a -X) anclado a Piso_1..4.
    // - Recojo de llaves: puerta en muro este (X = 9, Z = 15.15, ancho 0.90 m).
    // - Sistemas y Atiende biblioteca ampliados hasta Z = 24.0; Atiende conectado a Biblioteca (X = 16.25).
    // - Biblioteca ampliada (20.50 x 42.00 m, Z: 24..66), doble hoja vidrio al este (Z = 45.0).
    // - Info y Robotica (+ Area estudio) y Tienda en Z: 66..76; Pasillo Norte + Plaza en Z: 76..84; Bano docentes en Z: 84..90.8.
    static List<Room> GroundRooms()
    {
        var l = new List<Room>();
        l.Add(Rm("Sala de docentes", new R(0, 3, 11, 6), "servicio", 'N', 10f));
        l.Add(Rm("Recojo de llaves", new R(0, 14.4f, 9, 15.9f), "servicio", 'E', 15.15f, 0.9f));
        l.Add(Rm("Centro interno Sistemas", new R(0, 15.9f, 12, 24f), "especial", 'S', 10.5f));
        l.Add(Rm("Atiende biblioteca", new R(12, 16, 20.5f, 24f), "servicio", 'N', 16.25f));
        l.Add(Rm("Recepcion Caja", new R(12, 13.5f, 20.5f, 16), "servicio", 'S', 16f));
        l.Add(Rm("Biblioteca", new R(0, 24f, 20.5f, 66f), "especial", 'E', 45.0f, 2.4f));
        l.Add(Rm("Centro interno Info y Robotica", new R(0, 66f, 15.5f, 76f), "especial", 'N', 2.5f));
        l.Add(Rm("Tienda", new R(15.5f, 66f, 20.5f, 76f), "servicio", 'N', 18.0f));
        l.Add(Rm("Bano docentes", new R(8.5f, 84f, 19.5f, 90.8f), "bano", 'S', 14.0f));
        l.Add(Rm("Ascensores", new R(18, 7.5f, 20.6f, 11.5f), "ascensor"));
        return l;
    }

    static void BuildGroundFloor()
    {
        const int n = 0;
        const float y0 = 0f;
        var fl = NewGroup("Piso_0");
        var wm = WallMat();

        roomWallKeys.Clear();
        var rooms = GroundRooms();
        foreach (var rm in rooms)
            BuildRoom(fl, rm, y0, n);

        BuildStairwellCore(fl, n, y0, wm);
        BuildPerimeterAndSides(fl, n, y0);
        BuildGroundCirculationCeramic(fl, y0, rooms);
        BuildGroundFloorBenches(fl, y0);
        BuildLevelInfrastructure(fl, n, y0);
    }

    static void BuildRoom(Transform fl, Room rm, float y0, int n)
    {
        R r = rm.r;
        bool classroom = rm.type == "aula";
        bool library = rm.name == "Biblioteca";
        float roomDoorWidth = classroom ? CLASSROOM_DOOR_W : rm.dw;
        float roomDoorHeight = (classroom || library) ? CLASSROOM_DOOR_H : DOOR_H;
        var g = NewGroup(rm.name, fl);

        if (rm.type == "ascensor")
        {
            BuildElevatorModule(g, rm, y0, n);
            return;
        }

        if (classroom || library)
        {
            var ceramic = NewGroup("Pavimento_Ceramico", g);
            BuildCeramicRegion(ceramic, r, y0 + CERAMIC_SURFACE_OFFSET, "Baldosa");
        }
        else
            Box(g, "Suelo", new Vector3(r.Cx, y0 + 0.011f, r.Cz), new Vector3(r.x1 - r.x0, 0.02f, r.z1 - r.z0), FloorMat(rm.type), false);

        if (!library && !(n >= 2 && Mathf.Approximately(r.z0, 0f)))
        {
            if (rm.name == "Recojo de llaves" && n == 0)
                RoomWallOnce(g, "Muro_S", r.x0, r.z0, 8.8f, r.z0, y0, WALL_H, Gap(rm, 'S'), roomDoorWidth, roomDoorHeight);
            else if (rm.name == "Bano mujeres" && n == 2)
                RoomWallOnce(g, "Muro_S", r.x0, r.z0, 17.5f - WT * 0.5f, r.z0, y0, WALL_H, Gap(rm, 'S'), roomDoorWidth, roomDoorHeight);
            else
                RoomWallOnce(g, "Muro_S", r.x0, r.z0, r.x1, r.z0, y0, WALL_H, Gap(rm, 'S'), roomDoorWidth, roomDoorHeight);
        }
        if (!library && !Mathf.Approximately(r.z1, L))
        {
            if (rm.name == "Aula extra I1" && n == 2)
                RoomWallOnce(g, "Muro_N", r.x0 + WT * 0.5f, r.z1, r.x1, r.z1, y0, WALL_H, Gap(rm, 'N'), roomDoorWidth, roomDoorHeight);
            else
                RoomWallOnce(g, "Muro_N", r.x0, r.z1, r.x1, r.z1, y0, WALL_H, Gap(rm, 'N'), roomDoorWidth, roomDoorHeight);
        }
        if (n == 0 || r.x0 > WT * 0.5f)
            RoomWallOnce(g, "Muro_W", r.x0, r.z0, r.x0, r.z1, y0, WALL_H, Gap(rm, 'W'), roomDoorWidth, roomDoorHeight);
        if (n == 0 || !Mathf.Approximately(r.x1, W))
            RoomWallOnce(g, "Muro_E", r.x1, r.z0, r.x1, r.z1, y0, WALL_H, Gap(rm, 'E'), roomDoorWidth, roomDoorHeight);

        if (rm.type == "vacio") return;

        var sp = NewGroup("Spawn_P" + n + "_" + rm.name, spawns);
        sp.localPosition = new Vector3(library ? 18.8f : r.Cx, y0 + 0.05f, library ? 45.0f : r.Cz);

        if (ROOM_LIGHTS && !library)
            AddLight(lightsN, "Luz_P" + n + "_" + rm.name, new Vector3(r.Cx, y0 + 3.0f, r.Cz), 7f, 2f, new Color(1f, 0.97f, 0.9f));

        if (library)
        {
            BuildLibraryGlassDoorEast(g, r.x1, 45.0f, y0, roomDoorWidth, roomDoorHeight);
            BuildLibraryFurnishings(g, rm, y0);
        }
        else if (classroom)
        {
            BuildClassroomDoor(g, rm, y0, Gap(rm, rm.door), roomDoorWidth, roomDoorHeight);
            BuildClassroomFurnishings(g, rm, y0);
        }
        else if (rm.name == "Centro interno Info y Robotica" && n == 0)
        {
            BuildInfoRoboticaStudyArea(g, y0);
        }
    }
}
