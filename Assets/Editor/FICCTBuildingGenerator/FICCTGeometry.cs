// Assets/Editor/FICCTBuildingGenerator/FICCTGeometry.cs
// Metodos auxiliares para crear cubos, paredes, grupos y operaciones geometricas.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static partial class FICCTBuildingGenerator
{
    static Transform NewGroup(string n, Transform parent = null)
    {
        var t = new GameObject(n).transform;
        t.SetParent(parent != null ? parent : root, false);
        return t;
    }

    internal static GameObject Box(Transform p, string n, Vector3 c, Vector3 s, Material m, bool collider = true)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = n;
        g.transform.SetParent(p, false);
        g.transform.localPosition = c;
        g.transform.localScale = s;
        if (m != null) g.GetComponent<MeshRenderer>().sharedMaterial = m;
        if (!collider) Object.DestroyImmediate(g.GetComponent<BoxCollider>());
        g.isStatic = true;
        return g;
    }

    static GameObject CreateBox(Transform parent, string name, float x0, float x1, float y0, float y1, float z0, float z1, Material mat, bool collider = true)
    {
        var center = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f);
        var size = new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0));
        return Box(parent, name, center, size, mat, collider);
    }

    // Muro recto alineado a un eje, con vano de puerta real opcional (gc = centro absoluto del hueco)
    internal static void Wall(Transform p, string n, float ax, float az, float bx, float bz, float y0, float h,
                              float gc = float.NaN, float gw = 0f, Material m = null, float doorHeight = DOOR_H)
    {
        if (m == null) m = WallMat();
        bool alongX = Mathf.Approximately(az, bz);
        float s0 = alongX ? Mathf.Min(ax, bx) : Mathf.Min(az, bz);
        float s1 = alongX ? Mathf.Max(ax, bx) : Mathf.Max(az, bz);
        float fx = alongX ? az : ax;
        float e = WT * 0.5f;
        var segs = new List<Vector2>();

        if (float.IsNaN(gc))
        {
            segs.Add(new Vector2(s0 - e, s1 + e));
        }
        else
        {
            float g0 = gc - gw * 0.5f, g1 = gc + gw * 0.5f;
            if (g0 - s0 > 0.05f) segs.Add(new Vector2(s0 - e, g0));
            if (s1 - g1 > 0.05f) segs.Add(new Vector2(g1, s1 + e));
            if (h > doorHeight + 0.05f)
            {
                float len = g1 - g0, mid = (g0 + g1) * 0.5f, lh = h - doorHeight;
                Vector3 c = alongX ? new Vector3(mid, y0 + doorHeight + lh * 0.5f, fx) : new Vector3(fx, y0 + doorHeight + lh * 0.5f, mid);
                Vector3 s = alongX ? new Vector3(len, lh, WT) : new Vector3(WT, lh, len);
                Box(p, n + "_dintel", c, s, m);
            }
        }

        int i = 0;
        foreach (var sg in segs)
        {
            float len = sg.y - sg.x, mid = (sg.x + sg.y) * 0.5f;
            Vector3 c = alongX ? new Vector3(mid, y0 + h * 0.5f, fx) : new Vector3(fx, y0 + h * 0.5f, mid);
            Vector3 s = alongX ? new Vector3(len, h, WT) : new Vector3(WT, h, len);
            Box(p, n + "_" + (i++), c, s, m);
        }
    }

    static void RoomWallOnce(Transform p, string n, float ax, float az, float bx, float bz, float y0, float h,
                             float gc, float gw, float doorHeight)
    {
        bool alongX = Mathf.Approximately(az, bz);
        int fixedCoord = Mathf.RoundToInt((alongX ? az : ax) * 1000f);
        int start = Mathf.RoundToInt((alongX ? Mathf.Min(ax, bx) : Mathf.Min(az, bz)) * 1000f);
        int end = Mathf.RoundToInt((alongX ? Mathf.Max(ax, bx) : Mathf.Max(az, bz)) * 1000f);
        int gapCenter = float.IsNaN(gc) ? int.MinValue : Mathf.RoundToInt(gc * 1000f);
        int gapWidth = float.IsNaN(gc) ? 0 : Mathf.RoundToInt(gw * 1000f);
        int keyDoorHeight = float.IsNaN(gc) ? 0 : Mathf.RoundToInt(doorHeight * 1000f);
        string key = string.Format("{0}:{1}:{2}:{3}:{4}:{5}:{6}", alongX ? 0 : 1, fixedCoord, start, end, gapCenter, gapWidth, keyDoorHeight);
        if (!roomWallKeys.Add(key)) return;
        Wall(p, n, ax, az, bx, bz, y0, h, gc, gw, null, doorHeight);
    }

    static float Gap(Room rm, char side)
    {
        if (rm.door != side) return float.NaN;
        if (rm.type == "aula" && (side == 'E' || side == 'W'))
        {
            float halfOpening = CLASSROOM_DOOR_W * 0.5f;
            if (rm.r.x1 <= CentralX && side == 'E')
                return rm.r.z1 - CLASSROOM_DOOR_CORNER_MARGIN - halfOpening; // Ala izquierda: esquina opuesta (norte)
            return side == 'E'
                ? rm.r.z0 + CLASSROOM_DOOR_CORNER_MARGIN + halfOpening
                : rm.r.z1 - CLASSROOM_DOOR_CORNER_MARGIN - halfOpening;     // Ala derecha: intacta
        }
        if (!float.IsNaN(rm.dc)) return rm.dc;
        return (side == 'N' || side == 'S') ? rm.r.Cx : rm.r.Cz;
    }

    static List<R> Sub(R b, List<R> holes)
    {
        var cur = new List<R> { b };
        foreach (var h in holes)
        {
            var next = new List<R>();
            foreach (var r in cur)
            {
                if (h.x1 <= r.x0 || h.x0 >= r.x1 || h.z1 <= r.z0 || h.z0 >= r.z1) { next.Add(r); continue; }
                if (h.x0 > r.x0) next.Add(new R(r.x0, r.z0, h.x0, r.z1));
                if (h.x1 < r.x1) next.Add(new R(h.x1, r.z0, r.x1, r.z1));
                float ix0 = Mathf.Max(r.x0, h.x0), ix1 = Mathf.Min(r.x1, h.x1);
                if (h.z0 > r.z0) next.Add(new R(ix0, r.z0, ix1, h.z0));
                if (h.z1 < r.z1) next.Add(new R(ix0, h.z1, ix1, r.z1));
            }
            cur = next;
        }
        return cur;
    }

    static void Invisible(Transform p, string n, Vector3 c, Vector3 s)
    {
        var g = Box(p, n, c, s, M("Muro", Color.white));
        Object.DestroyImmediate(g.GetComponent<MeshRenderer>());
        Object.DestroyImmediate(g.GetComponent<MeshFilter>());
    }

    static void DestroyChildrenNamed(Transform parent, string childName)
    {
        var toDestroy = new List<GameObject>();
        for (int i = 0; i < parent.childCount; i++)
        {
            var child = parent.GetChild(i);
            if (child.name == childName) toDestroy.Add(child.gameObject);
        }
        foreach (var go in toDestroy)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
    }

    static void SetLocalBox(Transform parent, string childName, Vector3 localPos, Vector3? localScale)
    {
        var child = parent.Find(childName);
        if (child == null) return;

        child.localPosition = localPos;
        if (localScale.HasValue) child.localScale = localScale.Value;
        EditorUtility.SetDirty(child.gameObject);
    }
}
