// Положить в Assets/YOHaku/Editor/. FBX и Textures: Assets/YOHaku/Station и Assets/YOHaku/Listener.
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

public class YohakuImporter : AssetPostprocessor
{
    const bool HUMANOID = false;            // см. Listener_Import_Guide.md
    const string Root = "Assets/YOHaku";

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Root)) return;
        var m = (ModelImporter)assetImporter;
        m.importCameras = false; m.importLights = false;
        bool listener = assetPath.Contains("Listener");
        m.generateSecondaryUV = !listener;
        if (listener) m.animationType = HUMANOID ? ModelImporterAnimationType.Human : ModelImporterAnimationType.Generic;
        else m.animationType = ModelImporterAnimationType.None;
    }

    void OnPreprocessAnimation()
    {
        if (!assetPath.StartsWith(Root) || !assetPath.Contains("Listener")) return;
        var m = (ModelImporter)assetImporter;
        var clips = m.defaultClipAnimations;
        foreach (var c in clips)
        {
            c.name = c.takeName.Split('|').Last();
            c.loopTime = c.name != "Lunge" && c.name != "StandOver";
        }
        m.clipAnimations = clips;
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root)) return;
        var t = (TextureImporter)assetImporter;
        if (assetPath.EndsWith("_Normal.png")) t.textureType = TextureImporterType.NormalMap;
        if (assetPath.EndsWith("_MetallicSmoothness.png")) t.sRGBTexture = false;
        t.maxTextureSize = assetPath.Contains("Listener") ? 2048 : 1024;
        var ios = t.GetPlatformTextureSettings("iPhone");
        ios.overridden = true; ios.maxTextureSize = t.maxTextureSize; ios.format = TextureImporterFormat.ASTC_6x6;
        t.SetPlatformTextureSettings(ios);
    }

    static Texture2D Tex(string dir, string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/Textures/{name}.png");

    static Material Mat(string dir, string name)
    {
        string path = $"{dir}/Materials/{name}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat) return mat;
        Directory.CreateDirectory($"{dir}/Materials");
        mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        var b = Tex(dir, name + "_BaseColor");
        if (b) mat.SetTexture("_BaseMap", b);
        var n = Tex(dir, name + "_Normal");
        if (n) { mat.SetTexture("_BumpMap", n); mat.EnableKeyword("_NORMALMAP"); }
        var ms = Tex(dir, name + "_MetallicSmoothness");
        if (ms) { mat.SetTexture("_MetallicGlossMap", ms); mat.EnableKeyword("_METALLICSPECGLOSSMAP"); mat.SetFloat("_Smoothness", 1f); }

        Color? flat = name switch
        {
            "LampCool" => new Color(.59f, .88f, 1f), "LampRed" => new Color(1f, .16f, .1f), "LampAmber" => new Color(1f, .65f, .24f),
            "ListenerEye" => new Color(.55f, .53f, .5f), "ListenerPupil" => new Color(.03f, .02f, .02f), "ListenerTeeth" => new Color(.6f, .55f, .42f),
            _ => null
        };
        if (flat.HasValue) mat.SetColor("_BaseColor", flat.Value);
        if (name.StartsWith("Lamp") || name == "Screen")
        {
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            if (name == "Screen") { mat.SetTexture("_EmissionMap", b); mat.SetColor("_EmissionColor", Color.white * 1.2f); }
            else mat.SetColor("_EmissionColor", flat.Value * 3f);
        }
        if (name == "ListenerEye") mat.SetFloat("_Smoothness", .92f);
        if (name == "GlassFrost")
        {
            mat.SetFloat("_Surface", 1); mat.SetFloat("_Smoothness", .85f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0); mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
        }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static void Remap(GameObject go, string dir)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            r.sharedMaterials = r.sharedMaterials.Select(m => m ? Mat(dir, m.name.Split('.')[0]) : null).ToArray();
    }

    [MenuItem("YOHaku/Build Station Prefab")]
    static void Station()
    {
        string dir = Root + "/Station";
        var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(dir + "/YOHaku_Station_Blockout.fbx"));
        go.name = "YOHaku_Station";
        foreach (var t in go.GetComponentsInChildren<Transform>(true).ToArray())
        {
            string n = t.name;
            if (n.StartsWith("COL_"))
            {
                t.gameObject.AddComponent<BoxCollider>();
                Object.DestroyImmediate(t.GetComponent<MeshRenderer>());
                Object.DestroyImmediate(t.GetComponent<MeshFilter>());
            }
            else if (n.StartsWith("LIGHT_"))
            {
                var l = new GameObject("Light").AddComponent<Light>();
                l.transform.SetParent(t, false);
                bool red = n.Contains("_Red_"), amber = n.Contains("_Amber_");
                l.type = LightType.Point; l.range = 9; l.intensity = red ? 4 : 6;
                l.color = red ? new Color(1f, .12f, .08f) : amber ? new Color(1f, .6f, .25f) : new Color(.5f, .78f, 1f);
                l.lightmapBakeType = LightmapBakeType.Baked;
            }
            else if (n == "Ground_Snow") t.gameObject.AddComponent<MeshCollider>();
            else
            {
                var lod0 = t.Find(n + "_LOD0"); var lod1 = t.Find(n + "_LOD1");
                if (lod0 && lod1 && !t.GetComponent<LODGroup>())
                {
                    var g = t.gameObject.AddComponent<LODGroup>();
                    g.SetLODs(new[] { new LOD(.12f, new[] { lod0.GetComponent<Renderer>() }), new LOD(.01f, new[] { lod1.GetComponent<Renderer>() }) });
                    g.RecalculateBounds();
                }
            }
            bool moving = n.StartsWith("Door_") || n.StartsWith("Interact_") || n.StartsWith("Chair_");
            if (!moving && !t.GetComponentsInParent<Transform>(true).Any(p => p.name.StartsWith("Door_") || p.name.StartsWith("Interact_") || p.name.StartsWith("Chair_")))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic);
        }
        Remap(go, dir);
        PrefabUtility.SaveAsPrefabAssetAndConnect(go, dir + "/YOHaku_Station.prefab", InteractionMode.UserAction);
    }

    [MenuItem("YOHaku/Build Listener Prefab")]
    static void Listener()
    {
        string dir = Root + "/Listener", fbx = dir + "/YOHaku_Listener.fbx";
        var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
        go.name = "YOHaku_Listener";
        Remap(go, dir);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(dir + "/Listener.controller");
        var sm = ctrl.layers[0].stateMachine;
        foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")))
        {
            var s = sm.AddState(clip.name); s.motion = clip;
            if (clip.name == "Idle") sm.defaultState = s;
        }
        var anim = go.GetComponent<Animator>(); if (!anim) anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl; anim.applyRootMotion = false;
        var lods = go.GetComponentsInChildren<Renderer>().OrderBy(r => r.name).ToArray();
        var lg = go.GetComponent<LODGroup>(); if (!lg) lg = go.AddComponent<LODGroup>();
        if (lods.Length == 2) { lg.SetLODs(new[] { new LOD(.25f, new[] { lods[0] }), new LOD(.01f, new[] { lods[1] }) }); lg.RecalculateBounds(); }
        PrefabUtility.SaveAsPrefabAssetAndConnect(go, dir + "/YOHaku_Listener.prefab", InteractionMode.UserAction);
    }
}
