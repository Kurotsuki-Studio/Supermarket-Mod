using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using UnityEngine;

namespace SupermarketTogetherKacker.tools
{
    public class CustomAIAvatarMotion : MonoBehaviour
    {
        private UnityEngine.AI.NavMeshAgent parentAgent;

        private void Start()
        {
            if (transform.parent != null)
                parentAgent = transform.parent.GetComponent<UnityEngine.AI.NavMeshAgent>();
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            bool moving = parentAgent != null && parentAgent.velocity.sqrMagnitude > 0.05f;
            float bob = moving ? Mathf.Abs(Mathf.Sin(t * 8f)) * 0.04f : Mathf.Sin(t * 2.4f) * 0.025f;
            float lean = moving ? 6f : 0f;
            transform.localPosition = new Vector3(0f, bob, 0f);
            transform.localRotation = Quaternion.Euler(lean, 0f, 0f);
        }
    }

    public static class CustomAIAvatar
    {
        public const string AIName = "Kurotsuki [IA]";
        private const string AvatarNodeName = "KurotsukiCustomAvatar_V2";
        private static Mesh cachedMesh;
        private static Material[] cachedMaterials;

        private static Material MakeMat(Color color, bool alphaCutout, byte[] texBytes)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Unlit/Texture");

            Material m = new Material(shader);
            m.color = color;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);

            if (texBytes != null && texBytes.Length > 0)
            {
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (tex.LoadImage(texBytes))
                {
                    m.mainTexture = tex;
                    if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                }
            }

            if (alphaCutout)
            {
                if (m.HasProperty("_AlphaClip")) m.SetFloat("_AlphaClip", 1f);
                if (m.HasProperty("_Cutoff")) m.SetFloat("_Cutoff", 0.35f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = 2450;
            }
            return m;
        }

        private static bool EnsureModelLoaded()
        {
            if (cachedMesh != null && cachedMaterials != null) return true;

            string binPath = Path.Combine(Path.Combine(Paths.BepInExRootPath, "scripts"), "ai_model.bin");
            if (!File.Exists(binPath)) return false;

            try
            {
                using (BinaryReader br = new BinaryReader(File.OpenRead(binPath)))
                {
                    byte[] magic = br.ReadBytes(4);
                    if (magic.Length < 4 || magic[0] != 'K' || magic[1] != 'M' || magic[2] != 'O' || magic[3] != 'D')
                        return false;

                    int vertCount = br.ReadInt32();
                    int subCount = br.ReadInt32();

                    Vector3[] verts = new Vector3[vertCount];
                    for (int i = 0; i < vertCount; i++)
                        verts[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());

                    Vector3[] norms = new Vector3[vertCount];
                    for (int i = 0; i < vertCount; i++)
                        norms[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());

                    Vector2[] uvs = new Vector2[vertCount];
                    for (int i = 0; i < vertCount; i++)
                        uvs[i] = new Vector2(br.ReadSingle(), br.ReadSingle());

                    Mesh mesh = new Mesh();
                    mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    mesh.vertices = verts;
                    mesh.normals = norms;
                    mesh.uv = uvs;
                    mesh.subMeshCount = subCount;

                    Material[] mats = new Material[subCount];
                    for (int s = 0; s < subCount; s++)
                    {
                        int idxCount = br.ReadInt32();
                        Color col = new Color(br.ReadSingle(), br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                        bool isAlpha = br.ReadByte() != 0;
                        int texLen = br.ReadInt32();

                        int[] tris = new int[idxCount];
                        for (int t = 0; t < idxCount; t++)
                            tris[t] = br.ReadInt32();

                        byte[] texBytes = texLen > 0 ? br.ReadBytes(texLen) : null;
                        mesh.SetTriangles(tris, s);
                        mats[s] = MakeMat(col, isAlpha, texBytes);
                    }

                    mesh.RecalculateBounds();
                    cachedMesh = mesh;
                    cachedMaterials = mats;
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.Log("[DiaMod] CustomAIAvatar load error: " + ex.Message);
                return false;
            }
        }

        public static void ApplyIfNeeded(GameObject npcObj)
        {
            if (npcObj == null) return;

            // Remove any old V1 primitive avatar if present
            Transform oldV1 = npcObj.transform.Find("KurotsukiCustomAvatar");
            if (oldV1 != null) UnityEngine.Object.Destroy(oldV1.gameObject);

            if (npcObj.transform.Find(AvatarNodeName) != null) return;
            if (!EnsureModelLoaded()) return;

            foreach (SkinnedMeshRenderer smr in npcObj.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (smr != null) smr.enabled = false;
            foreach (MeshRenderer mr in npcObj.GetComponentsInChildren<MeshRenderer>(true))
                if (mr != null && !mr.gameObject.name.Contains("Name") && !mr.gameObject.name.Contains("TMP"))
                    mr.enabled = false;

            GameObject root = new GameObject(AvatarNodeName);
            root.transform.SetParent(npcObj.transform, false);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;

            MeshFilter mf = root.AddComponent<MeshFilter>();
            mf.sharedMesh = cachedMesh;
            MeshRenderer modelMr = root.AddComponent<MeshRenderer>();
            modelMr.sharedMaterials = cachedMaterials;
            root.AddComponent<CustomAIAvatarMotion>();
        }

        public static void RemoveIfPresent(GameObject npcObj)
        {
            if (npcObj == null) return;
            Transform v1 = npcObj.transform.Find("KurotsukiCustomAvatar");
            if (v1 != null) UnityEngine.Object.Destroy(v1.gameObject);
            Transform v2 = npcObj.transform.Find(AvatarNodeName);
            if (v2 != null)
            {
                UnityEngine.Object.Destroy(v2.gameObject);
                foreach (SkinnedMeshRenderer smr in npcObj.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (smr != null) smr.enabled = true;
                foreach (MeshRenderer mr in npcObj.GetComponentsInChildren<MeshRenderer>(true))
                    if (mr != null) mr.enabled = true;
            }
        }
    }
}
