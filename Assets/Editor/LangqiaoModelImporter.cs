using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BridgeViz.EditorTools
{
    /// <summary>
    /// 将 Blender 导出的高精度廊桥 FBX 按“部件 × 材质”合并为轻量 Prefab：
    /// 8 个部件根节点保持不变，每个部件下每个材质只保留 1 个 MeshRenderer / MeshCollider。
    /// 这样既保留 2446 个原始构件的细节，又把 Draw Call 从 2446 降到约 80。
    /// </summary>
    public static class LangqiaoModelImporter
    {
        private const string FbxPath = "Assets/Models/Langqiao/langqiao.fbx";
        private const string MeshDir = "Assets/Models/Langqiao/Generated";
        private const string MaterialDir = "Assets/Resources/Materials/Langqiao";
        private const string PrefabPath = "Assets/Resources/Models/LangqiaoHighDetail.prefab";

        private static readonly string[] PartIds =
        {
            "foundation", "arch_lower", "arch_upper", "beams", "deck", "columns", "roof", "railing"
        };

        [MenuItem("Bridge/Import High Detail Langqiao")]
        public static void ImportAndBuildPrefab()
        {
            try
            {
                Build();
            }
            catch (Exception e)
            {
                Debug.LogError("[LangqiaoImport] FAILED: " + e);
                EditorApplication.Exit(1);
            }
        }

        public static void Build()
        {
            AssetDatabase.Refresh();
            var importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError("[LangqiaoImport] FBX not found: " + FbxPath);
                EditorApplication.Exit(1);
                return;
            }
            if (!importer.isReadable || importer.meshCompression != ModelImporterMeshCompression.Off)
            {
                importer.isReadable = true;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.SaveAndReimport();
            }

            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (fbx == null)
            {
                Debug.LogError("[LangqiaoImport] Cannot load FBX asset.");
                EditorApplication.Exit(1);
                return;
            }

            Directory.CreateDirectory(MeshDir);
            Directory.CreateDirectory(MaterialDir);
            Directory.CreateDirectory("Assets/Resources/Models");
            AssetDatabase.Refresh();

            var materials = CreatePaletteMaterials();
            var source = UnityEngine.Object.Instantiate(fbx);
            source.transform.position = Vector3.zero;
            source.transform.rotation = Quaternion.identity;
            source.transform.localScale = Vector3.one;

            var root = new GameObject("LangqiaoHighDetail");
            int totalGroups = 0;
            int totalTris = 0;
            long totalVerts = 0;
            int unknownMats = 0;

            foreach (var partId in PartIds)
            {
                Transform srcPart = FindDirectChild(source.transform, partId);
                if (srcPart == null)
                {
                    Debug.LogError("[LangqiaoImport] Missing part root: " + partId);
                    EditorApplication.Exit(1);
                    return;
                }

                var partGo = new GameObject(partId);
                partGo.transform.SetParent(root.transform, false);

                var groups = new Dictionary<string, List<CombineInstance>>();
                var order = new List<string>();
                var renderers = srcPart.GetComponentsInChildren<MeshRenderer>(true);
                foreach (var r in renderers)
                {
                    var mf = r.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    var mesh = mf.sharedMesh;
                    Matrix4x4 matrix = source.transform.worldToLocalMatrix * r.transform.localToWorldMatrix;
                    int subCount = Mathf.Max(1, mesh.subMeshCount);
                    for (int s = 0; s < subCount; s++)
                    {
                        string matName = "unknown";
                        if (s < r.sharedMaterials.Length && r.sharedMaterials[s] != null)
                            matName = CleanMaterialName(r.sharedMaterials[s].name);
                        else if (r.sharedMaterial != null)
                            matName = CleanMaterialName(r.sharedMaterial.name);

                        if (!materials.ContainsKey(matName))
                        {
                            unknownMats++;
                            matName = "unknown";
                        }
                        if (!groups.TryGetValue(matName, out var list))
                        {
                            list = new List<CombineInstance>();
                            groups[matName] = list;
                            order.Add(matName);
                        }
                        list.Add(new CombineInstance
                        {
                            mesh = mesh,
                            subMeshIndex = Mathf.Min(s, subCount - 1),
                            transform = matrix
                        });
                    }
                }

                foreach (var matName in order)
                {
                    var list = groups[matName];
                    if (list.Count == 0) continue;
                    long verts = 0;
                    foreach (var ci in list) verts += ci.mesh.vertexCount;
                    var combined = new Mesh();
                    combined.name = "LQ_" + partId + "_" + matName;
                    if (verts > 65000) combined.indexFormat = IndexFormat.UInt32;
                    combined.CombineMeshes(list.ToArray(), true, true);
                    combined.RecalculateBounds();
                    string meshPath = MeshDir + "/" + combined.name + ".asset";
                    AssetDatabase.DeleteAsset(meshPath);
                    AssetDatabase.CreateAsset(combined, meshPath);

                    var groupGo = new GameObject("mat_" + matName);
                    groupGo.transform.SetParent(partGo.transform, false);
                    var groupMf = groupGo.AddComponent<MeshFilter>();
                    groupMf.sharedMesh = combined;
                    var groupMr = groupGo.AddComponent<MeshRenderer>();
                    groupMr.sharedMaterial = materials[matName];
                    groupMr.shadowCastingMode = ShadowCastingMode.On;
                    groupMr.receiveShadows = true;
                    groupMr.lightProbeUsage = LightProbeUsage.Off;
                    groupMr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    var groupMc = groupGo.AddComponent<MeshCollider>();
                    groupMc.sharedMesh = combined;

                    totalGroups++;
                    totalTris += combined.triangles.Length / 3;
                    totalVerts += combined.vertexCount;
                    Debug.Log("[LangqiaoImport] " + partId + "/" + matName + " inst=" + list.Count +
                              " verts=" + combined.vertexCount + " tris=" + combined.triangles.Length / 3);
                }
            }

            if (unknownMats > 0) Debug.LogWarning("[LangqiaoImport] Unmapped submeshes: " + unknownMats);

            var bounds = new Bounds();
            bool hasBounds = false;
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (!hasBounds) { bounds = r.bounds; hasBounds = true; }
                else bounds.Encapsulate(r.bounds);
            }
            Debug.Log("[LangqiaoImport] DONE parts=" + root.transform.childCount + " groups=" + totalGroups +
                      " verts=" + totalVerts + " tris=" + totalTris + " bounds=" + bounds.ToString("F2") +
                      " size=" + bounds.size.ToString("F2"));

            UnityEngine.Object.DestroyImmediate(source);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LangqiaoImport] Prefab saved: " + PrefabPath);
        }

        private static Dictionary<string, Material> CreatePaletteMaterials()
        {
            var result = new Dictionary<string, Material>();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogError("[LangqiaoImport] URP Lit shader not found.");
                EditorApplication.Exit(1);
                return result;
            }

            foreach (var e in LangqiaoPalette.Entries)
            {
                string path = MaterialDir + "/M_lq_" + e.name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(shader);
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.shader = shader;
                mat.name = "M_lq_" + e.name;
                Color baseCol = new Color(e.r, e.g, e.b, 1f);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseCol);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", e.metallic);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", Mathf.Clamp01(1f - e.roughness));
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f);
                if (mat.HasProperty("_WorkflowMode")) mat.SetFloat("_WorkflowMode", 1f);
                if (mat.HasProperty("_ReceiveShadows")) mat.SetFloat("_ReceiveShadows", 1f);
                if (mat.HasProperty("_EmissionColor"))
                {
                    Color em = new Color(e.er, e.eg, e.eb, 1f);
                    if (em.maxColorComponent > 0f) em *= 1.6f;
                    mat.SetColor("_EmissionColor", em);
                    mat.EnableKeyword("_EMISSION");
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                EditorUtility.SetDirty(mat);
                result[e.name] = mat;
            }

            var unknownPath = MaterialDir + "/M_lq_unknown.mat";
            var unknown = AssetDatabase.LoadAssetAtPath<Material>(unknownPath);
            if (unknown == null)
            {
                unknown = new Material(shader);
                AssetDatabase.CreateAsset(unknown, unknownPath);
            }
            if (unknown.HasProperty("_BaseColor")) unknown.SetColor("_BaseColor", new Color(0.45f, 0.42f, 0.36f, 1f));
            if (unknown.HasProperty("_Smoothness")) unknown.SetFloat("_Smoothness", 0.25f);
            if (unknown.HasProperty("_EmissionColor"))
            {
                unknown.SetColor("_EmissionColor", Color.black);
                unknown.EnableKeyword("_EMISSION");
            }
            result["unknown"] = unknown;
            return result;
        }

        private static Transform FindDirectChild(Transform parent, string name)
        {
            foreach (Transform t in parent)
                if (t.name == name) return t;
            foreach (Transform t in parent)
            {
                var found = FindDirectChild(t, name);
                if (found != null) return found;
            }
            return null;
        }

        private static string CleanMaterialName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "unknown";
            int idx = raw.IndexOf(" (Instance)", StringComparison.Ordinal);
            if (idx >= 0) raw = raw.Substring(0, idx);
            return raw.Trim();
        }
    }
}