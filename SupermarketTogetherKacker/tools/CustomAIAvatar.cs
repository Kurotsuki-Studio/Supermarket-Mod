using System;
using System.IO;
using BepInEx;
using UnityEngine;

namespace SupermarketTogetherKacker.tools
{
    public class CustomAIAvatarRigMotion : MonoBehaviour
    {
        public Transform hips, spine, chest, head;
        public Transform leftUpperArm, leftLowerArm, rightUpperArm, rightLowerArm;
        public Transform leftUpperLeg, leftLowerLeg, rightUpperLeg, rightLowerLeg;

        private Quaternion baseSpine, baseChest, baseHead;
        private Quaternion baseLUA, baseLLA, baseRUA, baseRLA;
        private Quaternion baseLUL, baseLLL, baseRUL, baseRLL;
        private UnityEngine.AI.NavMeshAgent parentAgent;
        public float workUntil = -999f;
        public Vector3 workLookTarget = Vector3.zero;
        public bool hasWorkLookTarget = false;

        private void Start()
        {
            parentAgent = GetComponentInParent<UnityEngine.AI.NavMeshAgent>();

            if (spine != null) baseSpine = spine.localRotation;
            if (chest != null) baseChest = chest.localRotation;
            if (head != null) baseHead = head.localRotation;
            if (leftUpperArm != null) baseLUA = leftUpperArm.localRotation;
            if (leftLowerArm != null) baseLLA = leftLowerArm.localRotation;
            if (rightUpperArm != null) baseRUA = rightUpperArm.localRotation;
            if (rightLowerArm != null) baseRLA = rightLowerArm.localRotation;
            if (leftUpperLeg != null) baseLUL = leftUpperLeg.localRotation;
            if (leftLowerLeg != null) baseLLL = leftLowerLeg.localRotation;
            if (rightUpperLeg != null) baseRUL = rightUpperLeg.localRotation;
            if (rightLowerLeg != null) baseRLL = rightLowerLeg.localRotation;
        }

        private void LateUpdate()
        {
            if (parentAgent == null)
                parentAgent = GetComponentInParent<UnityEngine.AI.NavMeshAgent>();

            float t = Time.unscaledTime;
            bool moving = parentAgent != null && parentAgent.velocity.sqrMagnitude > 0.08f;
            bool working = !moving && t < workUntil;
            float walkCycle = moving ? Mathf.Sin(t * 8.0f) : 0f;
            float workCycle = working ? Mathf.Sin(t * 11.0f) : 0f;
            float breath = Mathf.Sin(t * 2.2f);

            // Smoothly face work target or nearby player when idle
            bool waving = false;
            if (!moving && transform.parent != null)
            {
                if (working && hasWorkLookTarget)
                {
                    Vector3 toTarget = workLookTarget - transform.parent.position;
                    toTarget.y = 0f;
                    if (toTarget.sqrMagnitude > 0.04f)
                    {
                        Quaternion targetRot = Quaternion.LookRotation(toTarget);
                        transform.parent.rotation = Quaternion.Slerp(transform.parent.rotation, targetRot, Time.unscaledDeltaTime * 8.0f);
                    }
                }
                else
                {
                    GameObject lp = GameObject.Find("LocalGamePlayer");
                    if (lp != null)
                    {
                        Vector3 toPlayer = lp.transform.position - transform.parent.position;
                        toPlayer.y = 0f;
                        float dist = toPlayer.magnitude;
                        if (dist < 4.0f && dist > 0.2f)
                        {
                            Quaternion targetRot = Quaternion.LookRotation(toPlayer);
                            transform.parent.rotation = Quaternion.Slerp(transform.parent.rotation, targetRot, Time.unscaledDeltaTime * 3.5f);
                        }
                        if (dist < 2.6f) waving = true;
                    }
                }
            }

            if (leftUpperArm != null)
            {
                if (working)
                    leftUpperArm.localRotation = baseLUA * Quaternion.Euler(-38f + workCycle * 16f, 10f, 52f);
                else
                    leftUpperArm.localRotation = baseLUA * Quaternion.Euler(walkCycle * 24f, 0f, 66f + breath * 1.5f);
            }
            if (rightUpperArm != null)
            {
                if (working)
                    rightUpperArm.localRotation = baseRUA * Quaternion.Euler(-42f - workCycle * 18f, -10f, -52f);
                else if (waving)
                    rightUpperArm.localRotation = baseRUA * Quaternion.Euler(-20f, 0f, 25f + Mathf.Sin(t * 7f) * 18f);
                else
                    rightUpperArm.localRotation = baseRUA * Quaternion.Euler(-walkCycle * 24f, 0f, -66f - breath * 1.5f);
            }

            if (leftLowerArm != null)
            {
                if (working)
                    leftLowerArm.localRotation = baseLLA * Quaternion.Euler(-28f, 0f, 22f + workCycle * 12f);
                else
                    leftLowerArm.localRotation = baseLLA * Quaternion.Euler(0f, 0f, 12f + (moving ? Mathf.Max(0f, -walkCycle) * 14f : 0f));
            }
            if (rightLowerArm != null)
            {
                if (working)
                    rightLowerArm.localRotation = baseRLA * Quaternion.Euler(-28f, 0f, -22f - workCycle * 12f);
                else if (waving)
                    rightLowerArm.localRotation = baseRLA * Quaternion.Euler(0f, 0f, 35f + Mathf.Sin(t * 7f) * 15f);
                else
                    rightLowerArm.localRotation = baseRLA * Quaternion.Euler(0f, 0f, -12f - (moving ? Mathf.Max(0f, walkCycle) * 14f : 0f));
            }

            // Walk leg swing
            if (leftUpperLeg != null)
                leftUpperLeg.localRotation = baseLUL * Quaternion.Euler(-walkCycle * 26f, 0f, 0f);
            if (rightUpperLeg != null)
                rightUpperLeg.localRotation = baseRUL * Quaternion.Euler(walkCycle * 26f, 0f, 0f);
            if (leftLowerLeg != null)
                leftLowerLeg.localRotation = baseLLL * Quaternion.Euler(moving ? Mathf.Max(0f, walkCycle) * 28f : 0f, 0f, 0f);
            if (rightLowerLeg != null)
                rightLowerLeg.localRotation = baseRLL * Quaternion.Euler(moving ? Mathf.Max(0f, -walkCycle) * 28f : 0f, 0f, 0f);

            // Subtle breathing & head look
            if (chest != null)
                chest.localRotation = baseChest * Quaternion.Euler((working ? 6f : 0f) + breath * 1.5f, 0f, 0f);
            if (head != null)
                head.localRotation = baseHead * Quaternion.Euler((working ? 8f : 0f) + breath * 1.8f, working ? 0f : Mathf.Sin(t * 0.9f) * 6f, 0f);
        }
    }

    public static class CustomAIAvatar
    {
        public const string AIName = "Kurotsuki [IA]";
        private const string AvatarNodeName = "KurotsukiCustomAvatar_V3";

        private struct BoneDef
        {
            public int parent;
            public Vector3 pos;
            public Quaternion rot;
        }

        private static Mesh cachedMesh;
        private static Material[] cachedMaterials;
        private static BoneDef[] cachedBones;
        private static int[] cachedHuman;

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
            if (cachedMesh != null && cachedMaterials != null && cachedBones != null) return true;

            string binPath = Path.Combine(Path.Combine(Paths.BepInExRootPath, "scripts"), "ai_model.bin");
            if (!File.Exists(binPath)) return false;

            try
            {
                using (BinaryReader br = new BinaryReader(File.OpenRead(binPath)))
                {
                    byte[] magic = br.ReadBytes(4);
                    if (magic.Length < 4 || magic[0] != 'K' || magic[1] != 'M' || magic[2] != 'R' || magic[3] != 'G')
                        return false;

                    int vertCount = br.ReadInt32();
                    int subCount = br.ReadInt32();
                    int boneCount = br.ReadInt32();

                    Vector3[] verts = new Vector3[vertCount];
                    for (int i = 0; i < vertCount; i++)
                        verts[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());

                    Vector3[] norms = new Vector3[vertCount];
                    for (int i = 0; i < vertCount; i++)
                        norms[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());

                    Vector2[] uvs = new Vector2[vertCount];
                    for (int i = 0; i < vertCount; i++)
                        uvs[i] = new Vector2(br.ReadSingle(), br.ReadSingle());

                    BoneWeight[] bws = new BoneWeight[vertCount];
                    for (int i = 0; i < vertCount; i++)
                    {
                        bws[i] = new BoneWeight
                        {
                            boneIndex0 = br.ReadInt32(),
                            boneIndex1 = br.ReadInt32(),
                            boneIndex2 = br.ReadInt32(),
                            boneIndex3 = br.ReadInt32(),
                            weight0 = br.ReadSingle(),
                            weight1 = br.ReadSingle(),
                            weight2 = br.ReadSingle(),
                            weight3 = br.ReadSingle()
                        };
                    }

                    BoneDef[] bones = new BoneDef[boneCount];
                    for (int b = 0; b < boneCount; b++)
                    {
                        bones[b] = new BoneDef
                        {
                            parent = br.ReadInt32(),
                            pos = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle()),
                            rot = new Quaternion(br.ReadSingle(), br.ReadSingle(), br.ReadSingle(), br.ReadSingle())
                        };
                    }

                    int[] human = new int[12];
                    for (int h = 0; h < 12; h++) human[h] = br.ReadInt32();

                    Mesh mesh = new Mesh();
                    mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    mesh.vertices = verts;
                    mesh.normals = norms;
                    mesh.uv = uvs;
                    mesh.boneWeights = bws;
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
                    cachedBones = bones;
                    cachedHuman = human;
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

            Transform oldV1 = npcObj.transform.Find("KurotsukiCustomAvatar");
            if (oldV1 != null) UnityEngine.Object.Destroy(oldV1.gameObject);
            Transform oldV2 = npcObj.transform.Find("KurotsukiCustomAvatar_V2");
            if (oldV2 != null) UnityEngine.Object.Destroy(oldV2.gameObject);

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

            Transform[] boneTransforms = new Transform[cachedBones.Length];
            for (int i = 0; i < cachedBones.Length; i++)
            {
                GameObject bgo = new GameObject("B_" + i);
                int p = cachedBones[i].parent;
                bgo.transform.SetParent(p >= 0 && p < i ? boneTransforms[p] : root.transform, false);
                bgo.transform.localPosition = cachedBones[i].pos;
                bgo.transform.localRotation = cachedBones[i].rot;
                boneTransforms[i] = bgo.transform;
            }

            // Compute bindposes in initial T-pose
            Matrix4x4[] bindposes = new Matrix4x4[boneTransforms.Length];
            for (int i = 0; i < boneTransforms.Length; i++)
            {
                bindposes[i] = boneTransforms[i].worldToLocalMatrix * root.transform.localToWorldMatrix;
            }
            cachedMesh.bindposes = bindposes;

            SkinnedMeshRenderer smrOut = root.AddComponent<SkinnedMeshRenderer>();
            smrOut.sharedMesh = cachedMesh;
            smrOut.bones = boneTransforms;
            smrOut.rootBone = (cachedHuman[0] >= 0 && cachedHuman[0] < boneTransforms.Length) ? boneTransforms[cachedHuman[0]] : boneTransforms[0];
            smrOut.sharedMaterials = cachedMaterials;
            smrOut.updateWhenOffscreen = true;

            CustomAIAvatarRigMotion rig = root.AddComponent<CustomAIAvatarRigMotion>();
            rig.hips = GetBone(boneTransforms, cachedHuman[0]);
            rig.spine = GetBone(boneTransforms, cachedHuman[1]);
            rig.chest = GetBone(boneTransforms, cachedHuman[2]);
            rig.head = GetBone(boneTransforms, cachedHuman[3]);
            rig.leftUpperArm = GetBone(boneTransforms, cachedHuman[4]);
            rig.leftLowerArm = GetBone(boneTransforms, cachedHuman[5]);
            rig.rightUpperArm = GetBone(boneTransforms, cachedHuman[6]);
            rig.rightLowerArm = GetBone(boneTransforms, cachedHuman[7]);
            rig.leftUpperLeg = GetBone(boneTransforms, cachedHuman[8]);
            rig.leftLowerLeg = GetBone(boneTransforms, cachedHuman[9]);
            rig.rightUpperLeg = GetBone(boneTransforms, cachedHuman[10]);
            rig.rightLowerLeg = GetBone(boneTransforms, cachedHuman[11]);
        }

        private static Transform GetBone(Transform[] arr, int idx)
        {
            return (idx >= 0 && idx < arr.Length) ? arr[idx] : null;
        }

        public static void RemoveIfPresent(GameObject npcObj)
        {
            if (npcObj == null) return;
            foreach (string name in new[] { "KurotsukiCustomAvatar", "KurotsukiCustomAvatar_V2", AvatarNodeName })
            {
                Transform t = npcObj.transform.Find(name);
                if (t != null) UnityEngine.Object.Destroy(t.gameObject);
            }
            foreach (SkinnedMeshRenderer smr in npcObj.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (smr != null) smr.enabled = true;
            foreach (MeshRenderer mr in npcObj.GetComponentsInChildren<MeshRenderer>(true))
                if (mr != null) mr.enabled = true;
        }
    }
}
