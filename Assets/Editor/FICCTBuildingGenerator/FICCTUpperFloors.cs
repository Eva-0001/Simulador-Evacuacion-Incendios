// Assets/Editor/FICCTBuildingGenerator/FICCTUpperFloors.cs
// Construccion de los pisos superiores (Piso_1 a Piso_4).
using System.Collections.Generic;

public static partial class FICCTBuildingGenerator
{
    static List<Room> UpperRooms(int f)
    {
        var l = new List<Room>();
        l.Add(Rm("Bano hombres", P(40, 120, 487, 355), "bano", 'E', 35.5f));
        l.Add(Rm("Bano mujeres", P(878, 120, 1300, 403), "bano", 'W', 35f));
        l.Add(Rm("Patio de luz", new R(11, 33, 15, 37.5f), "vacio"));

        float[,] left = { { 1138, 1310 }, { 985, 1135 }, { 806, 982 }, { 657, 803 } };
        float[,] right = { { 1121, 1290 }, { 986, 1118 }, { 808, 983 }, { 658, 805 } };
        int b = (f == 4) ? 38 : 10 * f;
        for (int i = 0; i < 4; i++)
        {
            l.Add(Rm("Aula " + (b + 2 + 2 * i), P(43, left[i, 0], 512, left[i, 1]), "aula", 'E', float.NaN));
            l.Add(Rm("Aula " + (b + 1 + 2 * i), P(905, right[i, 0], 1297, right[i, 1]), "aula", 'W', float.NaN));
        }

        bool lab = (f == LAB_FLOOR);
        l.Add(Rm(lab ? "Laboratorio de Computacion" : "Aula extra D", P(905, 405, 1297, 655), lab ? "lab" : "aula", 'W'));
        if (f >= 3)
        {
            l.Add(Rm("Aula extra I1", P(43, 357, 512, 503), "aula", 'E'));
            l.Add(Rm("Aula extra I2", P(43, 507, 512, 655), "aula", 'E'));
        }
        // Soporte del laboratorio: muro oeste continuo, sin vano de puerta.
        l.Add(Rm("Soporte del lab", P(982, 1292, 1297, 1410), "servicio"));
        l.Add(Rm("Ascensores", P(905, 1412, 1297, 1603), "ascensor"));
        l.Add(Rm("Secretaria docente", P(982, 1605, 1297, 1712), "servicio", 'W', 7f));

        if (f == 1)
        {
            l.Add(Rm("Secretaria I", P(43, 1717, 487, 1845), "servicio", 'E', 4.5f));
            l.Add(Rm("Secretaria D", P(905, 1717, 1297, 1845), "servicio", 'W', 4.5f));
        }
        else if (f == 2)
        {
            l.Add(Rm("Direccion Informatica", new R(0, 0, 10.5f, 6), "servicio", 'N', 9.75f));
            l.Add(Rm("Direccion Sistemas", new R(10.5f, 0, 17.5f, 6), "servicio", 'N', 14f));
            l.Add(Rm("Direccion Redes y Telecom", new R(17.5f, 0, 25, 6), "servicio", 'N', 18.25f));
        }
        else if (f == 3)
        {
            l.Add(Rm("Aula de defensa de grado", new R(0, 0, 13, 6), "especial", 'N', 11f, 2f));
            l.Add(Rm("Sala de reuniones ICU", new R(13, 0, 25, 6), "especial", 'N', 15f));
        }
        else if (f == 4)
        {
            l.Add(Rm("Auditorio", new R(0, 0, 25, 6), "especial", 'N', 13f, 3f));
        }

        // Redistribucion longitudinal para 42 puestos (6 columnas x 7 filas) en todas las aulas normales.
        // Todas las aulas obtienen >= 12.0 m de profundidad manteniendo pasillos, bano, patio y laboratorio.
        const float westStartZ = 14.4f;
        // En P1 y P2 las 4 aulas izquierdas llegan hasta Z = 72.0 (14.40 m c/u), recuperando
        // Z = 72.0..86.5 (9.50 x 14.50 m) para la Sala de estudio abierta junto a Bano hombres.
        float westEndZ = (f <= 2) ? 72.0f : 86.5f;
        const float eastStartZ = 14.5f;
        const float eastEndZ = 85.5f;

        int westCount = (f >= 3) ? 6 : 4;
        float westStep = (westEndZ - westStartZ) / westCount;

        int bCode = (f == 4) ? 38 : 10 * f;
        var westSlots = new Dictionary<string, int>
        {
            { "Aula " + (bCode + 2), 0 },
            { "Aula " + (bCode + 4), 1 },
            { "Aula " + (bCode + 6), 2 },
            { "Aula " + (bCode + 8), 3 }
        };
        if (f >= 3)
        {
            westSlots["Aula extra I2"] = 4;
            westSlots["Aula extra I1"] = 5;
        }

        int eastCount = 5;
        float eastStep = (eastEndZ - eastStartZ) / eastCount; // 14.2 m
        var eastSlots = new Dictionary<string, int>
        {
            { "Aula " + (bCode + 1), 0 },
            { "Aula " + (bCode + 3), 1 },
            { "Aula " + (bCode + 5), 2 },
            { "Aula " + (bCode + 7), 3 },
            { "Aula extra D", 4 }
        };

        foreach (var rm in l)
        {
            if (rm.type == "aula")
            {
                int slot;
                if (westSlots.TryGetValue(rm.name, out slot))
                {
                    rm.r = new R(rm.r.x0, westStartZ + slot * westStep, rm.r.x1, westStartZ + (slot + 1) * westStep);
                }
                else if (eastSlots.TryGetValue(rm.name, out slot))
                {
                    if (f == 2)
                    {
                        const float eastP2Step = 12.5f; // 4 aulas (14.5..64.5) + Lab (64.5..72.5) + extra I1 (72.5..85.5)
                        rm.r = new R(rm.r.x0, eastStartZ + slot * eastP2Step, rm.r.x1, eastStartZ + (slot + 1) * eastP2Step);
                    }
                    else
                    {
                        rm.r = new R(rm.r.x0, eastStartZ + slot * eastStep, rm.r.x1, eastStartZ + (slot + 1) * eastStep);
                    }
                }
            }
            else if (rm.type == "lab")
            {
                rm.r = new R(rm.r.x0, 64.5f, rm.r.x1, 72.5f);
            }
            else if (rm.name == "Bano hombres")
            {
                rm.r = new R(rm.r.x0, 86.5f, rm.r.x1, L);
                rm.dc = 89f;
            }
            else if (rm.name == "Bano mujeres")
            {
                rm.r = new R(rm.r.x0, 85.5f, rm.r.x1, L);
                rm.dc = 88.25f;
            }
            else if (rm.name == "Patio de luz")
            {
                rm.r = new R(rm.r.x0, 86.5f, rm.r.x1, L);
            }
        }
        if (f == 2)
        {
            // Banda este del Piso 2 entre el laboratorio (72.5) y el bano de mujeres (85.5).
            l.Add(Rm("Aula extra I1", new R(17.5f, 72.5f, 25f, 85.5f), "aula", 'W'));
        }
        return l;
    }

    static void BuildUpperFloor(int n)
    {
        float y0 = n * FH;
        var fl = NewGroup("Piso_" + n);
        var wm = WallMat();

        BuildFloorSlab(fl, y0);
        roomWallKeys.Clear();
        var rooms = UpperRooms(n);
        foreach (var rm in rooms)
            BuildRoom(fl, rm, y0, n);

        BuildStairwellCore(fl, n, y0, wm);
        BuildPerimeterAndSides(fl, n, y0);
        BuildCorridorCeramic(fl, n, y0, rooms);
        BuildStudyAreaP1P2(fl, n, y0);
        if (n == 1) BuildTerraceBenches(fl, y0);
        BuildLevelInfrastructure(fl, n, y0);
    }
}
