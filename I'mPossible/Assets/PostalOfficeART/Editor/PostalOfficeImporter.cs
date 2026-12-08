#if UNITY_EDITOR
// Put this file in Assets/PostalOffice/Editor, then run
// Tools > Postal Office > Build Modular Prefabs And Place In SampleScene.
// The importer only adds PostalOffice_Imported to the active SampleScene.
// It never deletes or changes other scene roots (including the user's desk).

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PostalOfficeImporter
{
    private const string Root = "Assets/PostalOffice";
    private const string Models = Root + "/Models";
    private const string Textures = Root + "/Textures";
    private const string Materials = Root + "/Materials";
    private const string Prefabs = Root + "/Prefabs";
    private const string AtlasPath = Textures + "/postal_detail_atlas.png";
    private const string UserAtlasMaterialPath = Textures + "/New Material.mat";
    private const string LayoutPath = Root + "/Data/unity_layout.json";
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string SceneRootName = "PostalOffice_Imported";
    private const string DetailName = "Postal_Detail_Atlas_UV";
    private const string LeafName = "Postal_Leaves_AlphaUV";

    private static readonly string[] AssetNames = {
        "Arched_Window", "Bin_Close", "Bin_Deliver", "Bin_Hold", "Bin_Return",
        "Book_Stack", "Coat_Rack", "Coffee_Cup", "Coffee_Pot", "Desk_Lamp",
        "Desk_Large", "Desk_Small", "Envelope_1", "Envelope_2", "Envelope_3",
        "Filing_Cabinet_Short", "Filing_Cabinet_Tall", "Globe", "Ladder",
        "Mail_Stack_1", "Mail_Stack_2", "Mail_Stack_3", "Narrow_Bookcase",
        "Office_Chair", "Open_Mail_Bin", "Parcel_1", "Parcel_2", "Parcel_3",
        "Pen_Cup", "Pendant_Lamp", "Plant_1", "Plant_2", "Plant_3",
        "Poster_1", "Poster_2", "Poster_3", "Service_Cart", "Sorting_Shelf_Bay",
        "Staff_Door", "Stamp_Set", "Tea_Shelf", "Wall_Clock", "Wastebasket",
        "Wood_Stool"
    };

    // sRGB colors sampled from the original atlas. These become numeric URP
    // Base Colors; none of these materials receives the atlas as a texture.
    private static readonly Dictionary<string, string> SolidHex = new Dictionary<string, string> {
        {"Solid_brass", "AC8549"}, {"Solid_chair", "3D4150"},
        {"Solid_charcoal", "32343B"}, {"Solid_desk_pad", "4F5C51"},
        {"Solid_door", "855A3D"}, {"Solid_file_drawer", "4A5553"},
        {"Solid_floor_shadow", "8B7D75"}, {"Solid_glass", "D7E5E9"},
        {"Solid_lamp", "46584D"}, {"Solid_leaf_stem", "4D613C"},
        {"Solid_metal_blue", "485356"}, {"Solid_metal_green", "49564E"},
        {"Solid_paper_cream", "E8D6BB"}, {"Solid_paper_gray", "B8B4AA"},
        {"Solid_paper_warm", "D8BD96"}, {"Solid_pot", "A35C3F"},
        {"Solid_soil", "4B4133"}, {"Solid_trim_dark", "33333A"},
        {"Solid_wall", "BFA68F"}, {"Solid_wall_shadow", "A9927F"},
        {"Solid_window_frame", "303D3C"}, {"Solid_wood_dark", "593C2E"},
        {"Solid_wood_light", "9B6543"}, {"Solid_wood_mid", "785039"}
    };

    [Serializable]
    private sealed class LayoutFile
    {
        public LayoutItem[] instances;
    }

    [Serializable]
    private sealed class LayoutItem
    {
        public string name;
        public string asset;
        public float[] position_xyz_m;
        public float rotation_z_degrees;
        public float uniform_scale;
    }

    [MenuItem("Tools/Postal Office/Build Modular Prefabs And Place In SampleScene")]
    public static void BuildAndPlace()
    {
        try
        {
            BuildAndPlaceCore();
        }
        catch (Exception ex)
        {
            Debug.LogError("Postal Office import stopped: " + ex);
            throw;
        }
    }

    private static void BuildAndPlaceCore()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before importing.");

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Open " + ScenePath + " as the active scene first. Current: " + scene.path);

        AssetDatabase.Refresh();
        LayoutFile layout = ReadLayout();
        ValidateLayout(layout);
        GameObject existingRoot = FindExistingRoot(scene);
        if (existingRoot != null && existingRoot.transform.childCount != layout.instances.Length + 1)
            throw new InvalidOperationException(SceneRootName + " already exists but its contents differ. It was left untouched.");

        EnsureFolder(Materials);
        EnsureFolder(Prefabs);
        ConfigureAtlasImporter();
        Texture2D atlas = RequireAsset<Texture2D>(AtlasPath);
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null)
            throw new InvalidOperationException("URP Lit shader is unavailable. Confirm that this project uses Universal Render Pipeline.");

        Dictionary<string, Material> materials = CreateMaterials(lit, atlas);
        Dictionary<string, GameObject> models = ImportAndRemapModels(materials);
        Dictionary<string, GameObject> prefabs = CreatePrefabs(models);
        AssetDatabase.SaveAssets();

        if (existingRoot != null)
        {
            ValidateSceneRoot(existingRoot, layout, prefabs);
            ApplyLayoutPoses(existingRoot, layout);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Unity could not save " + ScenePath);
            Debug.Log("Postal Office: corrected 156 modular prefab placements from unity_layout.json; " +
                      "all other scene roots, including Desk, were untouched.");
            return;
        }

        GameObject importedRoot = null;
        try
        {
            importedRoot = new GameObject(SceneRootName);
            SceneManager.MoveGameObjectToScene(importedRoot, scene);
            GameObject shell = Instantiate(prefabs["Room_Shell"], scene, importedRoot.transform, "Room_Shell");
            shell.transform.localPosition = Vector3.zero;
            shell.transform.localRotation = Quaternion.identity;
            shell.transform.localScale = Vector3.one;

            foreach (LayoutItem item in layout.instances)
            {
                GameObject go = Instantiate(prefabs[item.asset], scene, importedRoot.transform, item.name);
                ApplyLayoutPose(go.transform, item);
            }

            ValidateSceneRoot(importedRoot, layout, prefabs);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Unity could not save " + ScenePath);
        }
        catch
        {
            // Roll back only the root created by this invocation. In particular,
            // do not touch the user's pre-existing desk or any other scene root.
            if (importedRoot != null)
                UnityEngine.Object.DestroyImmediate(importedRoot);
            throw;
        }

        Debug.Log("Postal Office import complete: 44 reusable module prefabs, 1 Room_Shell prefab, " +
                  "24 solid URP materials, the user's atlas material, 156 prefab instances in " +
                  SceneRootName + ". SampleScene saved; pre-existing scene roots were untouched.");
    }

    private static LayoutFile ReadLayout()
    {
        TextAsset data = RequireAsset<TextAsset>(LayoutPath);
        LayoutFile layout = JsonUtility.FromJson<LayoutFile>(data.text);
        if (layout == null || layout.instances == null)
            throw new InvalidDataException("Invalid layout JSON: " + LayoutPath);
        return layout;
    }

    private static void ValidateLayout(LayoutFile layout)
    {
        if (layout.instances.Length != 156)
            throw new InvalidDataException("Expected 156 layout instances, got " + layout.instances.Length);
        HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> assets = new HashSet<string>(AssetNames, StringComparer.Ordinal);
        foreach (LayoutItem item in layout.instances)
        {
            if (string.IsNullOrEmpty(item.name) || !names.Add(item.name))
                throw new InvalidDataException("Missing or duplicate layout name: " + item.name);
            if (string.IsNullOrEmpty(item.asset) || !assets.Contains(item.asset))
                throw new InvalidDataException("Unknown layout asset: " + item.asset);
            if (item.position_xyz_m == null || item.position_xyz_m.Length != 3 || item.uniform_scale <= 0)
                throw new InvalidDataException("Invalid transform in layout: " + item.name);
        }
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string leaf = Path.GetFileName(path);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }

    private static T RequireAsset<T>(string path) where T : UnityEngine.Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null) throw new FileNotFoundException("Required Unity asset missing or not imported", path);
        return asset;
    }

    private static void ConfigureAtlasImporter()
    {
        TextureImporter importer = AssetImporter.GetAtPath(AtlasPath) as TextureImporter;
        if (importer == null) throw new FileNotFoundException("Texture importer missing", AtlasPath);
        bool changed = importer.textureType != TextureImporterType.Default ||
                       importer.alphaSource != TextureImporterAlphaSource.FromInput ||
                       !importer.alphaIsTransparency || !importer.sRGBTexture ||
                       importer.wrapMode != TextureWrapMode.Clamp || importer.mipmapEnabled ||
                       importer.maxTextureSize != 4096 ||
                       importer.textureCompression != TextureImporterCompression.Uncompressed;
        if (!changed) return;
        importer.textureType = TextureImporterType.Default;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = true;
        importer.sRGBTexture = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.mipmapEnabled = false; // keep nearby atlas islands from bleeding into text/leaf cards
        importer.maxTextureSize = 4096;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    private static Dictionary<string, Material> CreateMaterials(Shader lit, Texture2D atlas)
    {
        var result = new Dictionary<string, Material>(StringComparer.Ordinal);
        foreach (var color in SolidHex)
        {
            Material mat = LoadOrCreateMaterial(color.Key, lit);
            ColorUtility.TryParseHtmlString("#" + color.Value, out Color srgb);
            Color numeric = QualitySettings.activeColorSpace == ColorSpace.Linear ? srgb.linear : srgb;
            ConfigureLit(mat, numeric, null, false);
            result.Add(color.Key, mat);
        }

        // The artist has already authored the textured URP material in Unity.
        // Reuse it for both atlas slots without changing its settings. The image
        // has opaque poster/text islands and transparent leaf islands.
        Material userAtlas = RequireAsset<Material>(UserAtlasMaterialPath);
        if (userAtlas.shader != lit || userAtlas.GetTexture("_BaseMap") != atlas)
            throw new InvalidDataException("The user's material must be URP Lit and reference " + AtlasPath + ": " + UserAtlasMaterialPath);
        if (userAtlas.GetFloat("_AlphaClip") < 0.5f || userAtlas.GetFloat("_Cull") > 0.5f)
            throw new InvalidDataException("The user's atlas material needs Alpha Clip and two-sided rendering for leaf cards: " + UserAtlasMaterialPath);
        result.Add(DetailName, userAtlas);
        result.Add(LeafName, userAtlas);
        AssetDatabase.SaveAssets();
        return result;
    }

    private static Material LoadOrCreateMaterial(string name, Shader lit)
    {
        string path = Materials + "/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(lit) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != lit)
        {
            mat.shader = lit;
        }
        return mat;
    }

    private static void ConfigureLit(Material mat, Color color, Texture2D image, bool cutout)
    {
        mat.SetColor("_BaseColor", color);
        mat.SetTexture("_BaseMap", image); // null for every Solid_* material
        mat.SetFloat("_Metallic", 0f);
        mat.SetFloat("_Smoothness", 0.15f);
        mat.SetFloat("_Surface", 0f); // opaque/cutout, never transparent blending
        mat.SetFloat("_AlphaClip", cutout ? 1f : 0f);
        mat.SetFloat("_Cutoff", cutout ? 0.5f : 0f);
        mat.SetFloat("_Cull", cutout ? 0f : 2f); // leaf cards visible from both sides
        if (cutout) mat.EnableKeyword("_ALPHATEST_ON");
        else mat.DisableKeyword("_ALPHATEST_ON");
        mat.SetOverrideTag("RenderType", cutout ? "TransparentCutout" : "Opaque");
        mat.renderQueue = cutout ? (int)UnityEngine.Rendering.RenderQueue.AlphaTest : -1;
        mat.doubleSidedGI = cutout;
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
    }

    private static Dictionary<string, GameObject> ImportAndRemapModels(Dictionary<string, Material> materials)
    {
        var result = new Dictionary<string, GameObject>(StringComparer.Ordinal);
        foreach (string name in AssetNames)
            result.Add(name, ImportAndRemapModel(name, materials));
        result.Add("Room_Shell", ImportAndRemapModel("Room_Shell", materials));
        return result;
    }

    private static GameObject ImportAndRemapModel(string name, Dictionary<string, Material> materials)
    {
        string path = Models + "/" + name + ".fbx";
        ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) throw new FileNotFoundException("Model importer missing", path);

        bool changed = false;
        if (!importer.preserveHierarchy) { importer.preserveHierarchy = true; changed = true; }
        if (importer.materialImportMode != ModelImporterMaterialImportMode.ImportStandard)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            changed = true;
        }
        if (importer.materialLocation != ModelImporterMaterialLocation.InPrefab)
        {
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            changed = true;
        }
        if (changed) { importer.SaveAndReimport(); changed = false; }

        // Unity 6 exposes the FBX's imported material sub-assets through its
        // renderers, not ModelImporter.sourceMaterials. Build remap keys from
        // those actual sub-assets (the supported SourceAssetIdentifier ctor).
        GameObject initialModel = RequireAsset<GameObject>(path);
        var sourceMaterials = new HashSet<Material>();
        foreach (Renderer renderer in initialModel.GetComponentsInChildren<Renderer>(true))
            foreach (Material source in renderer.sharedMaterials)
                if (source != null) sourceMaterials.Add(source);
        if (sourceMaterials.Count == 0)
            throw new InvalidDataException("No source materials found in " + path);
        var existing = importer.GetExternalObjectMap();
        var allowed = new HashSet<Material>(materials.Values);
        foreach (Material source in sourceMaterials)
        {
            if (allowed.Contains(source)) continue; // already remapped on a previous run
            if (!materials.TryGetValue(source.name, out Material target))
                throw new InvalidDataException("Unmapped FBX material '" + source.name + "' in " + path);
            var identifier = new AssetImporter.SourceAssetIdentifier(source);
            if (!existing.TryGetValue(identifier, out UnityEngine.Object current) || current != target)
            {
                importer.AddRemap(identifier, target);
                changed = true;
            }
        }
        if (changed) importer.SaveAndReimport();

        GameObject model = RequireAsset<GameObject>(path);
        int slots = 0;
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            foreach (Material mat in renderer.sharedMaterials)
            {
                slots++;
                if (mat == null || !allowed.Contains(mat))
                    throw new InvalidDataException("Unmapped material on " + path + "/" + renderer.name +
                                                   ": " + (mat == null ? "<null>" : mat.name));
            }
        }
        if (slots == 0) throw new InvalidDataException("FBX has no renderer material slots: " + path);
        return model;
    }

    private static Dictionary<string, GameObject> CreatePrefabs(Dictionary<string, GameObject> models)
    {
        var result = new Dictionary<string, GameObject>(StringComparer.Ordinal);
        Scene preview = EditorSceneManager.NewPreviewScene();
        try
        {
            foreach (var pair in models)
            {
                string name = pair.Key;
                string path = Prefabs + "/" + name + ".prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    GameObject wrapper = new GameObject(name);
                    SceneManager.MoveGameObjectToScene(wrapper, preview);
                    try
                    {
                        GameObject modelInstance = PrefabUtility.InstantiatePrefab(pair.Value, preview) as GameObject;
                        if (modelInstance == null) throw new InvalidOperationException("Could not instantiate " + name);
                        modelInstance.name = name + "_Model";
                        modelInstance.transform.SetParent(wrapper.transform, false);
                        prefab = PrefabUtility.SaveAsPrefabAsset(wrapper, path);
                        if (prefab == null) throw new IOException("Could not save prefab: " + path);
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(wrapper);
                    }
                }

                Transform nested = prefab.transform.Find(name + "_Model");
                if (nested == null || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(nested.gameObject) !=
                    Models + "/" + name + ".fbx")
                    throw new InvalidDataException("Prefab is missing its linked FBX model: " + path);
                result.Add(name, prefab);
            }
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
        return result;
    }

    private static GameObject Instantiate(GameObject prefab, Scene scene, Transform parent, string name)
    {
        GameObject go = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
        if (go == null) throw new InvalidOperationException("Could not instantiate prefab " + prefab.name);
        go.transform.SetParent(parent, false);
        go.name = name;
        return go;
    }

    private static void ApplyLayoutPoses(GameObject root, LayoutFile layout)
    {
        foreach (LayoutItem item in layout.instances)
        {
            Transform instance = root.transform.Find(item.name);
            if (instance == null) throw new InvalidDataException("Missing instance: " + item.name);
            ApplyLayoutPose(instance, item);
        }
    }

    private static void ApplyLayoutPose(Transform wrapper, LayoutItem item)
    {
        // Blender metres and Z-up -> this Unity FBX import's Y-up coordinates.
        // The model importer maps Blender X to -Unity X and Blender Y to
        // -Unity Z. A Blender Z rotation therefore becomes negative Y yaw.
        // The child FBX already contains its axis and unit correction.
        wrapper.localPosition = new Vector3(-item.position_xyz_m[0],
                                            item.position_xyz_m[2],
                                           -item.position_xyz_m[1]);
        wrapper.localRotation = Quaternion.Euler(0f, -item.rotation_z_degrees, 0f);
        wrapper.localScale = Vector3.one * item.uniform_scale;
    }

    private static GameObject FindExistingRoot(Scene scene)
    {
        GameObject result = null;
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            if (go.name != SceneRootName) continue;
            if (result != null) throw new InvalidOperationException("Multiple " + SceneRootName + " roots exist; none was touched.");
            result = go;
        }
        return result;
    }

    private static void ValidateSceneRoot(GameObject root, LayoutFile layout,
                                          Dictionary<string, GameObject> prefabs)
    {
        if (root.transform.childCount != layout.instances.Length + 1)
            throw new InvalidDataException("Imported root has unexpected child count: " + root.transform.childCount);
        CheckChildPrefab(root.transform, "Room_Shell", prefabs["Room_Shell"]);
        foreach (LayoutItem item in layout.instances)
            CheckChildPrefab(root.transform, item.name, prefabs[item.asset]);
    }

    private static void CheckChildPrefab(Transform root, string name, GameObject expected)
    {
        Transform child = root.Find(name);
        if (child == null) throw new InvalidDataException("Imported root lacks " + name);
        string actualPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(child.gameObject);
        string expectedPath = AssetDatabase.GetAssetPath(expected);
        if (actualPath != expectedPath)
            throw new InvalidDataException(name + " references " + actualPath + " instead of " + expectedPath);
    }

    [MenuItem("Tools/Postal Office/Frame Scene For Review")]
    private static void FrameSceneForReview()
    {
        SceneView view = SceneView.lastActiveSceneView;
        if (view == null) return;
        Vector3 pivot = new Vector3(0f, 1.2f, 0f);
        Vector3 cameraPosition = new Vector3(16f, 17f, 15f);
        view.orthographic = false;
        view.LookAt(pivot,
            Quaternion.LookRotation(pivot - cameraPosition, Vector3.up), 10f, true);
        view.Repaint();
    }
}
#endif
