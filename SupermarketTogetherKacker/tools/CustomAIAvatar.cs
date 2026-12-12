using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using BepInEx;
using UnityEngine;

namespace SupermarketTogetherKacker.tools
{
    public class CustomAIAvatarAnimator : MonoBehaviour
    {
        public Transform halo;
        public Transform leftWing;
        public Transform rightWing;
        public Transform bodyRoot;
        private Vector3 basePos;

        private void Start()
        {
            if (bodyRoot != null) basePos = bodyRoot.localPosition;
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            if (bodyRoot != null)
            {
                bodyRoot.localPosition = basePos + new Vector3(0f, Mathf.Sin(t * 2.6f) * 0.05f, 0f);
            }
            if (halo != null)
            {
                halo.Rotate(Vector3.up, 75f * Time.unscaledDeltaTime, Space.Self);
            }
            if (leftWing != null && rightWing != null)
            {
                float flap = Mathf.Sin(t * 3.5f) * 10f;
                leftWing.localRotation = Quaternion.Euler(10f, -20f - flap, 15f);
                rightWing.localRotation = Quaternion.Euler(10f, 20f + flap, -15f);
            }
        }
    }

    public static class CustomAIAvatar
    {
        public const string AIName = "Kurotsuki [IA]";
        private static Shader cachedShader;

        private static Material MakeMat(Color color, bool emissive = false)
        {
            if (cachedShader == null)
            {
                cachedShader = Shader.Find("Universal Render Pipeline/Lit");
                if (cachedShader == null) cachedShader = Shader.Find("Standard");
                if (cachedShader == null) cachedShader = Shader.Find("Unlit/Color");
            }
            Material m = new Material(cachedShader);
            m.color = color;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (emissive && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", color * 1.6f);
            }
            return m;
        }

        public static void ApplyIfNeeded(GameObject npcObj)
        {
            if (npcObj == null) return;
            if (npcObj.transform.Find("KurotsukiCustomAvatar") != null) return;

            // Hide vanilla employee renderers locally on mod clients
            foreach (SkinnedMeshRenderer smr in npcObj.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr != null) smr.enabled = false;
            }
            foreach (MeshRenderer mr in npcObj.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr != null && !mr.gameObject.name.Contains("Name") && !mr.gameObject.name.Contains("TMP"))
                {
                    mr.enabled = false;
                }
            }

            GameObject root = new GameObject("KurotsukiCustomAvatar");
            root.transform.SetParent(npcObj.transform, false);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;

            // If user drops an ai_model.obj in BepInEx\scripts\, load it automatically
            string objPath = Path.Combine(Path.Combine(Paths.BepInExRootPath, "scripts"), "ai_model.obj");
            if (File.Exists(objPath))
            {
                Mesh customMesh = LoadObjMesh(objPath);
                if (customMesh != null)
                {
                    GameObject modelGo = new GameObject("CustomObjModel");
                    modelGo.transform.SetParent(root.transform, false);
                    MeshFilter mf = modelGo.AddComponent<MeshFilter>();
                    mf.sharedMesh = customMesh;
                    MeshRenderer mr = modelGo.AddComponent<MeshRenderer>();
                    Material mat = MakeMat(Color.white, false);
                    string texPath = Path.Combine(Path.Combine(Paths.BepInExRootPath, "scripts"), "ai_texture.png");
                    if (File.Exists(texPath))
                    {
                        Texture2D tex = new Texture2D(2, 2);
                        tex.LoadImage(File.ReadAllBytes(texPath));
                        mat.mainTexture = tex;
                        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                    }
                    mr.sharedMaterial = mat;
                    return;
                }
            }

            // Built-in stylized Cyber-Neko Anime Companion 3D model
            Material darkCoat = MakeMat(new Color(0.10f, 0.11f, 0.16f));
            Material accentCyan = MakeMat(new Color(0.0f, 0.88f, 1.0f), true);
            Material accentPink = MakeMat(new Color(1.0f, 0.28f, 0.72f), true);
            Material skinMat = MakeMat(new Color(0.98f, 0.87f, 0.82f));
            Material hairMat = MakeMat(new Color(0.14f, 0.10f, 0.24f));

            GameObject body = new GameObject("BodyRoot");
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = Vector3.zero;

            // Dress / Coat
            CreatePart(PrimitiveType.Cylinder, "Torso", body.transform, new Vector3(0f, 0.95f, 0f), new Vector3(0.42f, 0.36f, 0.32f), Vector3.zero, darkCoat);
            CreatePart(PrimitiveType.Cylinder, "Skirt", body.transform, new Vector3(0f, 0.58f, 0f), new Vector3(0.56f, 0.20f, 0.50f), Vector3.zero, hairMat);
            CreatePart(PrimitiveType.Cylinder, "Belt", body.transform, new Vector3(0f, 0.76f, 0f), new Vector3(0.46f, 0.04f, 0.36f), Vector3.zero, accentCyan);

            // Head & Anime Hair
            CreatePart(PrimitiveType.Sphere, "Head", body.transform, new Vector3(0f, 1.48f, 0f), new Vector3(0.36f, 0.36f, 0.36f), Vector3.zero, skinMat);
            CreatePart(PrimitiveType.Sphere, "HairTop", body.transform, new Vector3(0f, 1.54f, -0.02f), new Vector3(0.40f, 0.36f, 0.40f), Vector3.zero, hairMat);
            CreatePart(PrimitiveType.Cube, "HairBack", body.transform, new Vector3(0f, 1.32f, -0.16f), new Vector3(0.34f, 0.44f, 0.10f), new Vector3(8f, 0f, 0f), hairMat);

            // Glowing Anime Eyes
            CreatePart(PrimitiveType.Cube, "EyeL", body.transform, new Vector3(-0.08f, 1.48f, 0.17f), new Vector3(0.06f, 0.04f, 0.02f), Vector3.zero, accentCyan);
            CreatePart(PrimitiveType.Cube, "EyeR", body.transform, new Vector3(0.08f, 1.48f, 0.17f), new Vector3(0.06f, 0.04f, 0.02f), Vector3.zero, accentCyan);

            // Neko / Kitsune Ears
            CreatePart(PrimitiveType.Cube, "EarL", body.transform, new Vector3(-0.14f, 1.74f, 0.02f), new Vector3(0.10f, 0.16f, 0.06f), new Vector3(0f, 0f, 22f), accentPink);
            CreatePart(PrimitiveType.Cube, "EarR", body.transform, new Vector3(0.14f, 1.74f, 0.02f), new Vector3(0.10f, 0.16f, 0.06f), new Vector3(0f, 0f, -22f), accentPink);

            // Floating Cyber Halo
            GameObject halo = CreatePart(PrimitiveType.Cube, "Halo", body.transform, new Vector3(0f, 1.96f, 0f), new Vector3(0.28f, 0.025f, 0.28f), new Vector3(0f, 45f, 0f), accentCyan);

            // Cyber Wings
            GameObject wingL = CreatePart(PrimitiveType.Cube, "WingL", body.transform, new Vector3(-0.34f, 1.12f, -0.18f), new Vector3(0.48f, 0.16f, 0.03f), new Vector3(10f, -20f, 15f), accentCyan);
            GameObject wingR = CreatePart(PrimitiveType.Cube, "WingR", body.transform, new Vector3(0.34f, 1.12f, -0.18f), new Vector3(0.48f, 0.16f, 0.03f), new Vector3(10f, 20f, -15f), accentCyan);

            CustomAIAvatarAnimator anim = root.AddComponent<CustomAIAvatarAnimator>();
            anim.bodyRoot = body.transform;
            anim.halo = halo.transform;
            anim.leftWing = wingL.transform;
            anim.rightWing = wingR.transform;
        }

        private static GameObject CreatePart(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Vector3 rot, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            UnityEngine.Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localEulerAngles = rot;
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return go;
        }

        private static Mesh LoadObjMesh(string path)
        {
            try
            {
                List<Vector3> verts = new List<Vector3>();
                List<Vector2> uvs = new List<Vector2>();
                List<Vector3> norms = new List<Vector3>();
                List<Vector3> outVerts = new List<Vector3>();
                List<Vector2> outUvs = new List<Vector2>();
                List<Vector3> outNorms = new List<Vector3>();
                List<int> tris = new List<int>();
                var ci = CultureInfo.InvariantCulture;

                foreach (string rawLine in File.ReadLines(path))
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0 || line[0] == '#') continue;
                    string[] p = line.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (p[0] == "v" && p.Length >= 4)
                    {
                        verts.Add(new Vector3(float.Parse(p[1], ci), float.Parse(p[2], ci), float.Parse(p[3], ci)));
                    }
                    else if (p[0] == "vt" && p.Length >= 3)
                    {
                        uvs.Add(new Vector2(float.Parse(p[1], ci), float.Parse(p[2], ci)));
                    }
                    else if (p[0] == "vn" && p.Length >= 4)
                    {
                        norms.Add(new Vector3(float.Parse(p[1], ci), float.Parse(p[2], ci), float.Parse(p[3], ci)));
                    }
                    else if (p[0] == "f" && p.Length >= 4)
                    {
                        int[] faceIdx = new int[p.Length - 1];
                        for (int i = 1; i < p.Length; i++)
                        {
                            string[] seg = p[i].Split('/');
                            int vi = int.Parse(seg[0]) - 1;
                            int ti = (seg.Length > 1 && seg[1].Length > 0) ? int.Parse(seg[1]) - 1 : -1;
                            int ni = (seg.Length > 2 && seg[2].Length > 0) ? int.Parse(seg[2]) - 1 : -1;
                            outVerts.Add(vi >= 0 && vi < verts.Count ? verts[vi] : Vector3.zero);
                            outUvs.Add(ti >= 0 && ti < uvs.Count ? uvs[ti] : Vector2.zero);
                            outNorms.Add(ni >= 0 && ni < norms.Count ? norms[ni] : Vector3.up);
                            faceIdx[i - 1] = outVerts.Count - 1;
                        }
                        for (int i = 1; i + 1 < faceIdx.Length; i++)
                        {
                            tris.Add(faceIdx[0]);
                            tris.Add(faceIdx[i]);
                            tris.Add(faceIdx[i + 1]);
                        }
                    }
                }

                Mesh m = new Mesh();
                if (outVerts.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(outVerts);
                m.SetUVs(0, outUvs);
                m.SetNormals(outNorms);
                m.SetTriangles(tris, 0);
                m.RecalculateBounds();
                return m;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
