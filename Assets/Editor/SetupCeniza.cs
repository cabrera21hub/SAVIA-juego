using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Collections.Generic;

public class SetupCeniza
{
    [MenuItem("SAVIA/Configurar Ceniza Automaticamente")]
    static void Setup()
    {
        // ── 1. Importar sprites y slicear ────────────────────────────────────
        SliceSprite("Assets/Sprites/Ceniza/idle.png", 64, 64);
        SliceSprite("Assets/Sprites/Ceniza/run.png",  64, 64);
        AssetDatabase.Refresh();

        // ── 2. Crear clips de animación ──────────────────────────────────────
        var idleClip = CreateClip("Assets/Sprites/Ceniza/idle.png", "CenizaIdle", 64, 64, 8f);
        var runClip  = CreateClip("Assets/Sprites/Ceniza/run.png",  "CenizaRun",  64, 64, 12f);

        // ── 3. Configurar el AnimatorController ──────────────────────────────
        string ctrlPath = "Assets/Controllers/CenizaController.controller";
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
        if (ctrl == null)
        {
            ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        }

        // Limpiar estados existentes
        var layer = ctrl.layers[0];
        var sm    = layer.stateMachine;
        foreach (var s in sm.states) sm.RemoveState(s.state);
        foreach (var t in ctrl.parameters) ctrl.RemoveParameter(t);

        // Parámetro Speed
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);

        // Estados
        var idleState = sm.AddState("Idle", new Vector3(250, 150, 0));
        var runState  = sm.AddState("Run",  new Vector3(550, 150, 0));
        idleState.motion = idleClip;
        runState.motion  = runClip;
        sm.defaultState  = idleState;

        // Transiciones
        var toRun  = idleState.AddTransition(runState);
        toRun.AddCondition(AnimatorConditionMode.Greater, 0.5f, "Speed");
        toRun.duration = 0.1f; toRun.hasExitTime = false;

        var toIdle = runState.AddTransition(idleState);
        toIdle.AddCondition(AnimatorConditionMode.Less, 0.5f, "Speed");
        toIdle.duration = 0.1f; toIdle.hasExitTime = false;

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();

        // ── 4. Crear prefab de Ceniza ─────────────────────────────────────────
        CreateCenizaPrefab(ctrl);

        Debug.Log("✓ Ceniza configurada correctamente. Busca el prefab en Assets/Prefabs/Ceniza.prefab");
        EditorUtility.DisplayDialog("SAVIA", "✓ Ceniza configurada.\n\nArrastra el prefab Ceniza desde Assets/Prefabs/ a tu escena, justo al lado del jugador.", "OK");
    }

    static void SliceSprite(string path, int fw, int fh)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;
        ti.spriteImportMode      = SpriteImportMode.Multiple;
        ti.filterMode            = FilterMode.Point;
        ti.textureCompression    = TextureImporterCompression.Uncompressed;
        ti.alphaIsTransparency   = true;

        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (tex == null) { ti.SaveAndReimport(); tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path); }
        if (tex == null) return;

        int cols = tex.width  / fw;
        int rows = tex.height / fh;
        var metas = new List<SpriteMetaData>();
        string baseName = System.IO.Path.GetFileNameWithoutExtension(path);
        int idx = 0;
        for (int r = rows - 1; r >= 0; r--)
        {
            for (int c = 0; c < cols; c++)
            {
                metas.Add(new SpriteMetaData
                {
                    name   = $"{baseName}_{idx++}",
                    rect   = new Rect(c * fw, r * fh, fw, fh),
                    pivot  = new Vector2(0.5f, 0.5f),
                    alignment = (int)SpriteAlignment.Center
                });
            }
        }
        ti.spritesheet = metas.ToArray();
        ti.SaveAndReimport();
    }

    static AnimationClip CreateClip(string texPath, string clipName, int fw, int fh, float fps)
    {
        string clipPath = $"Assets/Animations/{clipName}.anim";
        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (existing != null) AssetDatabase.DeleteAsset(clipPath);

        var sprites = new List<Sprite>();
        foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(texPath))
        {
            if (obj is Sprite s) sprites.Add(s);
        }
        sprites.Sort((a, b) =>
        {
            int na = int.Parse(a.name.Split('_')[1]);
            int nb = int.Parse(b.name.Split('_')[1]);
            return na.CompareTo(nb);
        });

        var clip  = new AnimationClip { frameRate = fps };
        var binding = new EditorCurveBinding
        {
            type         = typeof(SpriteRenderer),
            path         = "",
            propertyName = "m_Sprite"
        };

        float dt = 1f / fps;
        var kfs  = new ObjectReferenceKeyframe[sprites.Count + 1];
        for (int i = 0; i < sprites.Count; i++)
        {
            kfs[i] = new ObjectReferenceKeyframe { time = i * dt, value = sprites[i] };
        }
        kfs[sprites.Count] = new ObjectReferenceKeyframe { time = sprites.Count * dt, value = sprites[0] };

        AnimationUtility.SetObjectReferenceCurve(clip, binding, kfs);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.CreateAsset(clip, clipPath);
        return clip;
    }

    static void CreateCenizaPrefab(AnimatorController ctrl)
    {
        string prefabPath = "Assets/Prefabs/Ceniza.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
        {
            AssetDatabase.DeleteAsset(prefabPath);
        }

        var go = new GameObject("Ceniza");
        var sr = go.AddComponent<SpriteRenderer>();

        // Asignar primer sprite del idle
        var sprites = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Ceniza/idle.png");
        foreach (var obj in sprites)
        {
            if (obj is Sprite s && s.name.EndsWith("_0"))
            {
                sr.sprite = s;
                break;
            }
        }
        sr.sortingLayerName = "Default";
        sr.sortingOrder     = 1;

        var anim = go.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;

        go.AddComponent<CenizaCompanion>();

        PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        Object.DestroyImmediate(go);
    }
}
