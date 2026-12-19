using System.Collections.Generic;
using UnityEngine;

namespace LowPolyMapGen
{
    /// <summary>
    /// Shared Low-Poly helpers for the City Map Generator:
    /// recursive layer assignment, stylized park trees, and LootChest visual builder.
    /// </summary>
    public static class LowPolyModels
    {
        public const string LootAnchorName = "LootAnchor";

        private static Mesh _trunkMesh;
        private static Mesh _crownMesh;

        private static Material _matLeaf;
        private static Material _matTrunk;
        private static Material _matWoodWall;
        private static Material _matWoodDark;
        private static Material _matGoldTrim;

        private static void EnsureAssets()
        {
            if (_trunkMesh == null) _trunkMesh = BuildCylinderMesh(6, 0.25f, 1f);
            if (_crownMesh == null) _crownMesh = BuildPolySphereMesh();

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (_matLeaf == null) _matLeaf = CreateMaterial(shader, new Color(0.30f, 0.56f, 0.22f));
            if (_matTrunk == null) _matTrunk = CreateMaterial(shader, new Color(0.38f, 0.25f, 0.15f));
            if (_matWoodWall == null) _matWoodWall = CreateMaterial(shader, new Color(0.56f, 0.39f, 0.24f));
            if (_matWoodDark == null) _matWoodDark = CreateMaterial(shader, new Color(0.35f, 0.23f, 0.14f));
            if (_matGoldTrim == null) _matGoldTrim = CreateMaterial(shader, new Color(0.92f, 0.74f, 0.18f));
        }

        public static void ApplyLayerRecursive(GameObject root, int layer)
        {
            if (root == null || layer < 0 || layer > 31) return;
            root.layer = layer;
            foreach (Transform child in root.transform)
                ApplyLayerRecursive(child.gameObject, layer);
        }

        public static GameObject CreateOakTree(Vector3 pos, Quaternion rot, float scale, Transform parent)
        {
            EnsureAssets();
            GameObject root = new GameObject("CityTree");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);
            root.transform.localScale = Vector3.one * scale;

            AddPart(root.transform, "Trunk", _trunkMesh, _matTrunk, Vector3.zero, new Vector3(1.55f, 4.4f, 1.55f));
            AddPart(root.transform, "CrownMain", _crownMesh, _matLeaf, new Vector3(0f, 5.9f, 0f), new Vector3(3.0f, 2.5f, 3.0f));
            AddPart(root.transform, "CrownSideA", _crownMesh, _matLeaf, new Vector3(1.25f, 5.2f, 0.65f), new Vector3(1.75f, 1.55f, 1.75f));
            AddPart(root.transform, "CrownSideB", _crownMesh, _matLeaf, new Vector3(-1.10f, 5.5f, -0.60f), new Vector3(1.60f, 1.45f, 1.60f));

            CapsuleCollider trunkCol = root.AddComponent<CapsuleCollider>();
            trunkCol.center = new Vector3(0f, 3.0f, 0f);
            trunkCol.radius = 0.62f;
            trunkCol.height = 6.0f;

            GameObject crownAnchor = new GameObject("GrappleCrown");
            crownAnchor.transform.SetParent(root.transform, false);
            crownAnchor.transform.localPosition = new Vector3(0f, 5.8f, 0f);
            SphereCollider crownCol = crownAnchor.AddComponent<SphereCollider>();
            crownCol.radius = 2.3f;

            return root;
        }

        public static GameObject CreateLootChest(Vector3 pos, Quaternion rot, Transform parent)
        {
            EnsureAssets();
            GameObject root = new GameObject("LootChest");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(pos, rot);

            AddBox(root.transform, "ChestBody", new Vector3(0f, 0.32f, 0f), new Vector3(1.15f, 0.64f, 0.75f), _matWoodDark);
            AddBox(root.transform, "ChestLid", new Vector3(0f, 0.74f, 0f), new Vector3(1.20f, 0.24f, 0.80f), _matWoodWall);
            AddBox(root.transform, "BandLeft", new Vector3(-0.36f, 0.48f, 0f), new Vector3(0.11f, 0.80f, 0.83f), _matGoldTrim);
            AddBox(root.transform, "BandRight", new Vector3(0.36f, 0.48f, 0f), new Vector3(0.11f, 0.80f, 0.83f), _matGoldTrim);
            AddBox(root.transform, "LockClasp", new Vector3(0f, 0.56f, 0.41f), new Vector3(0.22f, 0.26f, 0.10f), _matGoldTrim);

            root.AddComponent<LootChest>();
            return root;
        }

        private static void AddPart(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Vector3 scale)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = pos;
            obj.transform.localScale = scale;
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void AddBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.name = name;
            c.transform.SetParent(parent, false);
            c.transform.localPosition = pos;
            c.transform.localScale = scale;
            c.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static Material CreateMaterial(Shader shader, Color color)
        {
            Material m = new Material(shader) { color = color };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.06f);
            return m;
        }

        private static Mesh BuildCylinderMesh(int sides, float radius, float height)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;
                Vector3 b0 = new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                Vector3 b1 = new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
                Vector3 t0 = new Vector3(b0.x * 0.8f, height, b0.z * 0.8f);
                Vector3 t1 = new Vector3(b1.x * 0.8f, height, b1.z * 0.8f);
                AddTriangle(verts, tris, b1, b0, t0);
                AddTriangle(verts, tris, b1, t0, t1);
            }
            return FinalizeMesh("Trunk", verts, tris);
        }

        private static Mesh BuildPolySphereMesh()
        {
            float f = (1f + Mathf.Sqrt(5f)) * 0.5f;
            Vector3[] raw =
            {
                new Vector3(-1,f,0), new Vector3(1,f,0), new Vector3(-1,-f,0), new Vector3(1,-f,0),
                new Vector3(0,-1,f), new Vector3(0,1,f), new Vector3(0,-1,-f), new Vector3(0,1,-f),
                new Vector3(f,0,-1), new Vector3(f,0,1), new Vector3(-f,0,-1), new Vector3(-f,0,1)
            };
            System.Random rng = new System.Random(42);
            for (int i = 0; i < raw.Length; i++)
            {
                raw[i] = raw[i].normalized * Mathf.Lerp(0.78f, 1.12f, (float)rng.NextDouble());
                raw[i].y *= 0.84f;
            }
            int[] idx =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };
            List<Vector3> verts = new List<Vector3>(idx.Length);
            List<int> tris = new List<int>(idx.Length);
            for (int i = 0; i < idx.Length; i += 3)
                AddTriangle(verts, tris, raw[idx[i]], raw[idx[i + 1]], raw[idx[i + 2]]);
            return FinalizeMesh("Crown", verts, tris);
        }

        private static void AddTriangle(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c)
        {
            int start = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c);
            tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
        }

        private static Mesh FinalizeMesh(string name, List<Vector3> verts, List<int> tris)
        {
            Mesh m = new Mesh { name = name };
            m.SetVertices(verts);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
