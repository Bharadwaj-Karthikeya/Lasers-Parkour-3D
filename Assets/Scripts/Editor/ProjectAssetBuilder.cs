using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class ProjectAssetBuilder
{
    public const string ResourcesRoot = "Assets/Resources";
    public const string MeshesFolder = "Assets/Resources/Meshes";
    public const string MaterialsFolder = "Assets/Resources/Materials";
    public const string AnimatorPath = "Assets/Character/DreyarAnimator.controller";
    public const string VolumeProfilePath = "Assets/Resources/LabVolumeProfile.asset";
    public const string SkyboxPath = "Assets/Resources/Materials/LabSkybox.mat";

    public static void BuildAllAssets()
    {
        EnsureFolder(ResourcesRoot);
        EnsureFolder(MeshesFolder);
        EnsureFolder(MaterialsFolder);

        FixScifiOfficeMaterials();
        CreateOrUpdateSkyboxMaterial();

        Mesh prismMesh = CreateOrUpdatePrismMesh();
        Mesh lensMesh = CreateOrUpdateLensMesh();

        Material frameMat = CreateOrUpdateOpaqueMaterial("FrameMetal", Palette.FloorGunmetal, 0.8f, 0.65f, Color.black);
        Material prismMat = CreateOrUpdateTransparentMaterial("PrismGlass", new Color(0.75f, 0.96f, 1f, 0.56f), Color.black);
        Material lensMat = CreateOrUpdateTransparentMaterial("LensGlass", new Color(0.65f, 1f, 0.9f, 0.50f), Color.black);
        Material beamMat = CreateOrUpdateBeamMaterial("BeamUniversal");

        CreateOrUpdateMirrorPrefabs(frameMat);
        CreateOrUpdatePrismPrefab(prismMesh, prismMat, frameMat);
        CreateOrUpdateLensPrefab(lensMesh, lensMat, frameMat);
        CreateOrUpdateFilterPrefabs(frameMat);
        CreateOrUpdateLaserPrefabs(beamMat, frameMat);
        CreateOrUpdateAudioManagerPrefab();
        ConfigureCharacterAnimationImports();
        CreateOrUpdateCharacterAnimator();
        CreateOrUpdateVolumeProfile();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path).Replace("\\", "/");
        string name = Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent))
            EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    private static Shader GetUrpLitShader()
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        return s != null ? s : Shader.Find("Standard");
    }

    private static Shader GetUrpUnlitShader()
    {
        Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (s == null) s = Shader.Find("Universal Render Pipeline/Unlit");
        if (s == null) s = Shader.Find("Sprites/Default");
        return s;
    }

    private static Material CreateOrUpdateOpaqueMaterial(string name, Color baseColor, float metallic, float smoothness, Color emission)
    {
        string path = $"{MaterialsFolder}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(GetUrpLitShader());
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = GetUrpLitShader();
        }

        mat.SetColor("_BaseColor", baseColor);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        if (emission.maxColorComponent > 0.01f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission);
        }
        else
        {
            mat.DisableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", Color.black);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrUpdateTransparentMaterial(string name, Color baseColor, Color emission)
    {
        string path = $"{MaterialsFolder}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(GetUrpLitShader());
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = GetUrpLitShader();
        }

        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = 3000;
        mat.SetColor("_BaseColor", baseColor);
        mat.SetFloat("_Metallic", 0.05f);
        mat.SetFloat("_Smoothness", 0.92f);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", emission);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrUpdateBeamMaterial(string name)
    {
        string path = $"{MaterialsFolder}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = GetUrpUnlitShader();
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
        }

        mat.SetColor("_BaseColor", Color.white);
        mat.SetColor("_Color", Color.white);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", Color.white * 2.2f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Mesh CreateOrUpdatePrismMesh()
    {
        string path = $"{MeshesFolder}/PrismMesh.asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        Mesh mesh = existing != null ? existing : new Mesh();
        mesh.Clear();
        mesh.name = "PrismMesh";

        float r = 0.44f;
        float h = 0.85f;
        Vector3[] top = new Vector3[3];
        Vector3[] bot = new Vector3[3];
        for (int i = 0; i < 3; i++)
        {
            float angle = (90f + i * 120f) * Mathf.Deg2Rad;
            float x = Mathf.Cos(angle) * r;
            float z = Mathf.Sin(angle) * r;
            top[i] = new Vector3(x, h * 0.5f, z);
            bot[i] = new Vector3(x, -h * 0.5f, z);
        }

        var verts = new System.Collections.Generic.List<Vector3>();
        var tris = new System.Collections.Generic.List<int>();

        void AddTri(Vector3 a, Vector3 b, Vector3 c)
        {
            int idx = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            tris.Add(idx);
            tris.Add(idx + 1);
            tris.Add(idx + 2);
        }

        // Top and Bottom faces
        AddTri(top[0], top[2], top[1]);
        AddTri(bot[0], bot[1], bot[2]);

        // 3 Side quads
        for (int i = 0; i < 3; i++)
        {
            int next = (i + 1) % 3;
            AddTri(bot[i], top[i], top[next]);
            AddTri(bot[i], top[next], bot[next]);
        }

        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        if (existing == null)
            AssetDatabase.CreateAsset(mesh, path);
        else
            EditorUtility.SetDirty(mesh);

        return mesh;
    }

    private static Mesh CreateOrUpdateLensMesh()
    {
        string path = $"{MeshesFolder}/LensMesh.asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        Mesh mesh = existing != null ? existing : new Mesh();
        mesh.Clear();
        mesh.name = "LensMesh";

        const int rings = 6;
        const int segs = 24;
        const float radius = 0.48f;
        const float halfThickness = 0.14f;

        var verts = new System.Collections.Generic.List<Vector3>();
        var tris = new System.Collections.Generic.List<int>();

        void BuildCap(float zSign)
        {
            int centerIndex = verts.Count;
            verts.Add(new Vector3(0f, 0f, zSign * halfThickness));

            for (int r = 1; r <= rings; r++)
            {
                float t = (float)r / rings;
                float rad = t * radius;
                float z = zSign * halfThickness * (1f - t * t);
                for (int s = 0; s < segs; s++)
                {
                    float a = (float)s / segs * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * rad, Mathf.Sin(a) * rad, z));
                }
            }

            // Center fan
            for (int s = 0; s < segs; s++)
            {
                int next = (s + 1) % segs;
                if (zSign > 0f)
                {
                    tris.Add(centerIndex);
                    tris.Add(centerIndex + 1 + next);
                    tris.Add(centerIndex + 1 + s);
                }
                else
                {
                    tris.Add(centerIndex);
                    tris.Add(centerIndex + 1 + s);
                    tris.Add(centerIndex + 1 + next);
                }
            }

            // Outer rings
            for (int r = 1; r < rings; r++)
            {
                int rowA = centerIndex + 1 + (r - 1) * segs;
                int rowB = centerIndex + 1 + r * segs;
                for (int s = 0; s < segs; s++)
                {
                    int next = (s + 1) % segs;
                    if (zSign > 0f)
                    {
                        tris.Add(rowA + s);
                        tris.Add(rowA + next);
                        tris.Add(rowB + next);

                        tris.Add(rowA + s);
                        tris.Add(rowB + next);
                        tris.Add(rowB + s);
                    }
                    else
                    {
                        tris.Add(rowA + s);
                        tris.Add(rowB + next);
                        tris.Add(rowA + next);

                        tris.Add(rowA + s);
                        tris.Add(rowB + s);
                        tris.Add(rowB + next);
                    }
                }
            }
        }

        BuildCap(1f);
        BuildCap(-1f);

        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        if (existing == null)
            AssetDatabase.CreateAsset(mesh, path);
        else
            EditorUtility.SetDirty(mesh);

        return mesh;
    }

    private static void CreateOrUpdateMirrorPrefabs(Material frameMat)
    {
        // Update Mirror Flat pickup type & add subtle pedestal/frame while keeping collider & Mirror clean.
        GameObject flat = Resources.Load<GameObject>("Mirror Flat");
        if (flat != null)
        {
            string path = AssetDatabase.GetAssetPath(flat);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            var pickup = root.GetComponent<OpticalComponentPickup>();
            if (pickup == null) pickup = root.AddComponent<OpticalComponentPickup>();
            pickup.ComponentType = OpticalComponentType.FlatMirror;
            if (root.GetComponent<Mirror>() == null) root.AddComponent<Mirror>();
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = new Vector3(1.15f, 1.25f, 0.08f);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // Update Mirror Spherical pickup type to SphericalMirror.
        GameObject spherical = Resources.Load<GameObject>("Mirror Spherical");
        if (spherical != null)
        {
            string path = AssetDatabase.GetAssetPath(spherical);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            var pickup = root.GetComponent<OpticalComponentPickup>();
            if (pickup == null) pickup = root.AddComponent<OpticalComponentPickup>();
            pickup.ComponentType = OpticalComponentType.SphericalMirror;
            if (root.GetComponent<Mirror>() == null) root.AddComponent<Mirror>();
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = new Vector3(1.15f, 1.15f, 1.15f);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void CreateOrUpdatePrismPrefab(Mesh prismMesh, Material prismMat, Material frameMat)
    {
        string path = $"{ResourcesRoot}/Prism.prefab";
        GameObject root = new GameObject("Prism");

        GameObject baseStand = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        baseStand.name = "Stand";
        baseStand.transform.SetParent(root.transform);
        baseStand.transform.localPosition = new Vector3(0f, 0.14f, 0f);
        baseStand.transform.localScale = new Vector3(0.76f, 0.14f, 0.76f);
        baseStand.GetComponent<MeshRenderer>().sharedMaterial = frameMat;
        Object.DestroyImmediate(baseStand.GetComponent<Collider>());

        GameObject crystal = new GameObject("PrismCrystal");
        crystal.transform.SetParent(root.transform);
        crystal.transform.localPosition = new Vector3(0f, 0.72f, 0f);
        crystal.AddComponent<MeshFilter>().sharedMesh = prismMesh;
        crystal.AddComponent<MeshRenderer>().sharedMaterial = prismMat;

        BoxCollider col = root.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.65f, 0f);
        col.size = new Vector3(0.85f, 1.0f, 0.85f);

        root.AddComponent<Prism>();
        var pickup = root.AddComponent<OpticalComponentPickup>();
        pickup.ComponentType = OpticalComponentType.Prism;

        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
    }

    private static void CreateOrUpdateLensPrefab(Mesh lensMesh, Material lensMat, Material frameMat)
    {
        string path = $"{ResourcesRoot}/Lens.prefab";
        GameObject root = new GameObject("Lens");

        GameObject baseStand = GameObject.CreatePrimitive(PrimitiveType.Cube);
        baseStand.name = "Stand";
        baseStand.transform.SetParent(root.transform);
        baseStand.transform.localPosition = new Vector3(0f, 0.14f, 0f);
        baseStand.transform.localScale = new Vector3(0.68f, 0.28f, 0.34f);
        baseStand.GetComponent<MeshRenderer>().sharedMaterial = frameMat;
        Object.DestroyImmediate(baseStand.GetComponent<Collider>());

        GameObject lensGlass = new GameObject("LensGlass");
        lensGlass.transform.SetParent(root.transform);
        lensGlass.transform.localPosition = new Vector3(0f, 0.78f, 0f);
        lensGlass.AddComponent<MeshFilter>().sharedMesh = lensMesh;
        lensGlass.AddComponent<MeshRenderer>().sharedMaterial = lensMat;

        BoxCollider col = root.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.78f, 0f);
        col.size = new Vector3(0.95f, 1.0f, 0.28f);

        root.AddComponent<Lens>();
        var pickup = root.AddComponent<OpticalComponentPickup>();
        pickup.ComponentType = OpticalComponentType.Lens;

        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
    }

    private static void CreateOrUpdateFilterPrefabs(Material frameMat)
    {
        CreateFilterPrefab("Filter - Red", OpticalComponentType.RedFilter, LightFrequency.Red, Palette.BeamRed, frameMat);
        CreateFilterPrefab("Filter - Green", OpticalComponentType.GreenFilter, LightFrequency.Green, Palette.BeamGreen, frameMat);
        CreateFilterPrefab("Filter - Blue", OpticalComponentType.BlueFilter, LightFrequency.Blue, Palette.BeamBlue, frameMat);
        CreateFilterPrefab("Filter - Violet", OpticalComponentType.VioletFilter, LightFrequency.Violet, Palette.BeamViolet, frameMat);
        CreateFilterPrefab("Filter - UV", OpticalComponentType.UVFilter, LightFrequency.UV, Palette.BeamUV, frameMat);
    }

    private static void CreateFilterPrefab(
        string prefabName,
        OpticalComponentType compType,
        LightFrequency passFreq,
        Color tint,
        Material frameMat)
    {
        Color glassColor = new Color(tint.r, tint.g, tint.b, 0.55f);
        Material glassMat = CreateOrUpdateTransparentMaterial($"Filter_{passFreq}", glassColor, Color.black);

        string path = $"{ResourcesRoot}/{prefabName}.prefab";
        GameObject root = new GameObject(prefabName);

        GameObject baseStand = GameObject.CreatePrimitive(PrimitiveType.Cube);
        baseStand.name = "Stand";
        baseStand.transform.SetParent(root.transform);
        baseStand.transform.localPosition = new Vector3(0f, 0.12f, 0f);
        baseStand.transform.localScale = new Vector3(0.9f, 0.24f, 0.26f);
        baseStand.GetComponent<MeshRenderer>().sharedMaterial = frameMat;
        Object.DestroyImmediate(baseStand.GetComponent<Collider>());

        GameObject topBar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        topBar.name = "TopFrame";
        topBar.transform.SetParent(root.transform);
        topBar.transform.localPosition = new Vector3(0f, 1.24f, 0f);
        topBar.transform.localScale = new Vector3(0.95f, 0.08f, 0.12f);
        topBar.GetComponent<MeshRenderer>().sharedMaterial = frameMat;
        Object.DestroyImmediate(topBar.GetComponent<Collider>());

        GameObject leftBar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        leftBar.name = "LeftFrame";
        leftBar.transform.SetParent(root.transform);
        leftBar.transform.localPosition = new Vector3(-0.435f, 0.72f, 0f);
        leftBar.transform.localScale = new Vector3(0.08f, 1.0f, 0.12f);
        leftBar.GetComponent<MeshRenderer>().sharedMaterial = frameMat;
        Object.DestroyImmediate(leftBar.GetComponent<Collider>());

        GameObject rightBar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rightBar.name = "RightFrame";
        rightBar.transform.SetParent(root.transform);
        rightBar.transform.localPosition = new Vector3(0.435f, 0.72f, 0f);
        rightBar.transform.localScale = new Vector3(0.08f, 1.0f, 0.12f);
        rightBar.GetComponent<MeshRenderer>().sharedMaterial = frameMat;
        Object.DestroyImmediate(rightBar.GetComponent<Collider>());

        GameObject pane = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pane.name = "FilterPane";
        pane.transform.SetParent(root.transform);
        pane.transform.localPosition = new Vector3(0f, 0.72f, 0f);
        pane.transform.localScale = new Vector3(0.80f, 0.96f, 0.04f);
        pane.GetComponent<MeshRenderer>().sharedMaterial = glassMat;
        Object.DestroyImmediate(pane.GetComponent<Collider>());

        BoxCollider col = root.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.72f, 0f);
        col.size = new Vector3(0.95f, 1.08f, 0.14f);

        OpticalFilter filter = root.AddComponent<OpticalFilter>();
        filter.PassFrequency = passFreq;

        OpticalComponentPickup pickup = root.AddComponent<OpticalComponentPickup>();
        pickup.ComponentType = compType;

        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
    }

    private static void CreateOrUpdateLaserPrefabs(Material beamMat, Material frameMat)
    {
        CreateLaserPair("White", LightFrequency.White, beamMat, frameMat);
        CreateLaserPair("Red", LightFrequency.Red, beamMat, frameMat);
        CreateLaserPair("Green", LightFrequency.Green, beamMat, frameMat);
        CreateLaserPair("Blue", LightFrequency.Blue, beamMat, frameMat);
        CreateLaserPair("Violet", LightFrequency.Violet, beamMat, frameMat);
        CreateLaserPair("UV", LightFrequency.UV, beamMat, frameMat);
        CreateLaserPair("XR", LightFrequency.XR, beamMat, frameMat);
    }

    private static void CreateLaserPair(string suffix, LightFrequency freq, Material beamMat, Material frameMat)
    {
        Color c = Palette.GetBeamColor(freq);
        Material muzzleMat = CreateOrUpdateOpaqueMaterial($"EmitterCap_{suffix}", c, 0.2f, 0.8f, c * 2.4f);

        // Beam Prefab
        string beamPath = $"{ResourcesRoot}/Laser Beam - {suffix}.prefab";
        GameObject beamRoot = new GameObject($"Laser Beam - {suffix}");
        LineRenderer lr = beamRoot.AddComponent<LineRenderer>();
        lr.sharedMaterial = beamMat;
        lr.numCapVertices = 4;
        lr.useWorldSpace = true;
        lr.positionCount = 2;
        lr.startWidth = 0.06f;
        lr.endWidth = 0.06f;

        LaserBeam beamComp = beamRoot.AddComponent<LaserBeam>();
        beamComp.frequency = freq;
        beamComp.width = 0.06f;

        GameObject savedBeamAsset = PrefabUtility.SaveAsPrefabAsset(beamRoot, beamPath);
        Object.DestroyImmediate(beamRoot);

        // Wire self-reference Prefab on the saved beam asset.
        GameObject loadedBeam = PrefabUtility.LoadPrefabContents(beamPath);
        loadedBeam.GetComponent<LaserBeam>().Prefab = savedBeamAsset.GetComponent<LaserBeam>();
        PrefabUtility.SaveAsPrefabAsset(loadedBeam, beamPath);
        PrefabUtility.UnloadPrefabContents(loadedBeam);

        // Emitter Prefab
        string emitterPath = $"{ResourcesRoot}/Laser - {suffix}.prefab";
        GameObject emitterRoot = new GameObject($"Laser - {suffix}");

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "EmitterBody";
        body.transform.SetParent(emitterRoot.transform);
        body.transform.localPosition = Vector3.zero;
        body.transform.localScale = new Vector3(0.65f, 0.55f, 0.85f);
        body.GetComponent<MeshRenderer>().sharedMaterial = frameMat;

        GameObject muzzle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        muzzle.name = "EmitterMuzzle";
        muzzle.transform.SetParent(emitterRoot.transform);
        muzzle.transform.localPosition = new Vector3(0f, 0f, 0.46f);
        muzzle.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        muzzle.transform.localScale = new Vector3(0.28f, 0.12f, 0.28f);
        muzzle.GetComponent<MeshRenderer>().sharedMaterial = muzzleMat;
        Object.DestroyImmediate(muzzle.GetComponent<Collider>());

        GameObject sourcePoint = new GameObject("Source");
        sourcePoint.transform.SetParent(emitterRoot.transform);
        sourcePoint.transform.localPosition = new Vector3(0f, 0f, 0.62f);

        GameObject beamInstance = (GameObject)PrefabUtility.InstantiatePrefab(savedBeamAsset, emitterRoot.transform);
        beamInstance.transform.localPosition = Vector3.zero;
        LaserBeam beamInstanceComp = beamInstance.GetComponent<LaserBeam>();

        LaserSource source = emitterRoot.AddComponent<LaserSource>();
        source.sourceTransform = sourcePoint.transform;
        source.laserBeam = beamInstanceComp;
        source.beamFrequency = freq;

        PrefabUtility.SaveAsPrefabAsset(emitterRoot, emitterPath);
        Object.DestroyImmediate(emitterRoot);
    }

    private static void CreateOrUpdateAudioManagerPrefab()
    {
        string path = $"{ResourcesRoot}/GameAudioManager.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            return;

        GameObject go = new GameObject("GameAudioManager");
        go.AddComponent<GameAudioManager>();
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
    }

    private const string AnimFolderPath = "Assets/Character/Animations";
    private const string CharacterModelPath = "Assets/Character/Dreyar By M.Aure.fbx";

    private static Avatar FindCharacterAvatar()
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(CharacterModelPath);
        for (int i = 0; i < assets.Length; i++)
        {
            if (assets[i] is Avatar av)
                return av;
        }
        return null;
    }

    private static AnimationClip LoadAnimationClip(string fbxFileName)
    {
        string path = $"{AnimFolderPath}/{fbxFileName}";
        Object[] objs = AssetDatabase.LoadAllAssetsAtPath(path);
        for (int i = 0; i < objs.Length; i++)
        {
            if (objs[i] is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                return clip;
        }
        return null;
    }

    [MenuItem("Tools/Just Light It Away/Configure & Link Character Animations")]
    public static void ConfigureAndLinkCharacterAnimationsMenu()
    {
        ConfigureCharacterAnimationImports();
        CreateOrUpdateCharacterAnimator();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[ProjectAssetBuilder] Configured Humanoid rigs and linked all character animation clips!");
    }

    private static void ConfigureCharacterAnimationImports()
    {
        // Ensure base character is Humanoid with its own Avatar
        ModelImporter baseImporter = AssetImporter.GetAtPath(CharacterModelPath) as ModelImporter;
        if (baseImporter != null)
        {
            bool baseDirty = false;
            if (baseImporter.animationType != ModelImporterAnimationType.Human)
            {
                baseImporter.animationType = ModelImporterAnimationType.Human;
                baseDirty = true;
            }
            if (baseImporter.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                baseImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                baseDirty = true;
            }
            if (baseDirty)
                baseImporter.SaveAndReimport();
        }

        Avatar charAvatar = FindCharacterAvatar();
        if (charAvatar == null)
        {
            Debug.LogWarning("[ProjectAssetBuilder] Could not find Humanoid Avatar on Dreyar By M.Aure.fbx.");
            return;
        }

        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { AnimFolderPath });
        foreach (string guid in guids)
        {
            string fbxPath = AssetDatabase.GUIDToAssetPath(guid);
            ModelImporter mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (mi == null)
                continue;

            bool needsReimport = false;
            if (mi.animationType != ModelImporterAnimationType.Human)
            {
                mi.animationType = ModelImporterAnimationType.Human;
                needsReimport = true;
            }

            if (mi.avatarSetup != ModelImporterAvatarSetup.CopyFromOther)
            {
                mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                needsReimport = true;
            }

            if (mi.sourceAvatar != charAvatar)
            {
                mi.sourceAvatar = charAvatar;
                needsReimport = true;
            }

            bool shouldLoop =
                fbxPath.Contains("Idle") ||
                fbxPath.Contains("Walk") ||
                fbxPath.Contains("Run") ||
                fbxPath.Contains("Falling.fbx");

            bool useFeetBase = true;
            bool isLandingClip = fbxPath.Contains("Falling To Landing");

            ModelImporterClipAnimation[] clips = mi.clipAnimations;
            if (clips == null || clips.Length == 0)
                clips = mi.defaultClipAnimations;

            ModelImporterClipAnimation[] defClips = mi.defaultClipAnimations;

            if (clips != null && clips.Length > 0)
            {
                bool clipChanged = false;
                for (int i = 0; i < clips.Length; i++)
                {
                    if (isLandingClip && defClips != null && i < defClips.Length)
                    {
                        // Falling To Landing starts in mid-air and drops ~0.87m to ground; trim to post-touchdown frames
                        float defFirst = defClips[i].firstFrame;
                        float defLast = defClips[i].lastFrame;
                        float targetFirst = Mathf.Min(defFirst + 14f, Mathf.Max(defFirst, defLast - 4f));
                        if (!Mathf.Approximately(clips[i].firstFrame, targetFirst))
                        {
                            clips[i].firstFrame = targetFirst;
                            clipChanged = true;
                        }
                        if (!Mathf.Approximately(clips[i].lastFrame, defLast))
                        {
                            clips[i].lastFrame = defLast;
                            clipChanged = true;
                        }
                    }
                    if (clips[i].loopTime != shouldLoop)
                    {
                        clips[i].loopTime = shouldLoop;
                        clipChanged = true;
                    }
                    if (!clips[i].lockRootRotation)
                    {
                        clips[i].lockRootRotation = true;
                        clipChanged = true;
                    }
                    if (!clips[i].lockRootHeightY)
                    {
                        clips[i].lockRootHeightY = true;
                        clipChanged = true;
                    }
                    if (clips[i].keepOriginalPositionY)
                    {
                        clips[i].keepOriginalPositionY = false;
                        clipChanged = true;
                    }
                    if (clips[i].heightFromFeet != useFeetBase)
                    {
                        clips[i].heightFromFeet = useFeetBase;
                        clipChanged = true;
                    }
                    if (clips[i].lockRootPositionXZ)
                    {
                        // Keep Bake Into Pose XZ disabled so applyRootMotion=false discards forward Mixamo displacement cleanly (in-place)
                        clips[i].lockRootPositionXZ = false;
                        clipChanged = true;
                    }
                    if (clips[i].keepOriginalPositionXZ)
                    {
                        clips[i].keepOriginalPositionXZ = false;
                        clipChanged = true;
                    }
                }
                if (clipChanged)
                {
                    mi.clipAnimations = clips;
                    needsReimport = true;
                }
            }

            if (needsReimport)
                mi.SaveAndReimport();
        }
    }

    private static AnimationClip FindClipMatching(string keyword)
    {
        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { AnimFolderPath });
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (!path.ToLowerInvariant().Contains(keyword.ToLowerInvariant()))
                continue;
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (o is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    return clip;
            }
        }
        return null;
    }

    private static void CreateOrUpdateCharacterAnimator()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(AnimatorPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(AnimatorPath);
        }
        else
        {
            while (controller.parameters.Length > 0)
                controller.RemoveParameter(controller.parameters.Length - 1);

            if (controller.layers.Length == 0)
                controller.AddLayer("Base Layer");

            AnimatorStateMachine existingSm = controller.layers[0].stateMachine;
            if (existingSm != null)
            {
                ChildAnimatorState[] oldStates = existingSm.states;
                for (int i = 0; i < oldStates.Length; i++)
                    existingSm.RemoveState(oldStates[i].state);

                ChildAnimatorStateMachine[] oldSubMachines = existingSm.stateMachines;
                for (int i = 0; i < oldSubMachines.Length; i++)
                    existingSm.RemoveStateMachine(oldSubMachines[i].stateMachine);

                while (existingSm.anyStateTransitions.Length > 0)
                    existingSm.RemoveAnyStateTransition(existingSm.anyStateTransitions[existingSm.anyStateTransitions.Length - 1]);
            }
        }

        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("SpeedNormalized", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
        controller.AddParameter("IsSprinting", AnimatorControllerParameterType.Bool);
        controller.AddParameter("VerticalVelocity", AnimatorControllerParameterType.Float);
        controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

        AnimationClip idleClip = LoadAnimationClip("Dreyar By M.Aure@Breathing Idle.fbx");
        AnimationClip walkClip = LoadAnimationClip("Dreyar By M.Aure@Standard Walk.fbx");
        AnimationClip runClip = LoadAnimationClip("Dreyar By M.Aure@Standard Run.fbx");
        AnimationClip fallClip = LoadAnimationClip("Dreyar By M.Aure@Falling.fbx");
        AnimationClip landClip = LoadAnimationClip("Dreyar By M.Aure@Falling To Landing.fbx");
        AnimationClip dieClip = LoadAnimationClip("Dreyar By M.Aure@Dying.fbx");
        AnimationClip standUpClip = LoadAnimationClip("Dreyar By M.Aure@Standing Up.fbx");
        AnimationClip jumpClip = FindClipMatching("Jump");

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idle = sm.AddState("Idle");
        AnimatorState walk = sm.AddState("Walk");
        AnimatorState run = sm.AddState("Run");
        AnimatorState jump = sm.AddState("Jump");
        AnimatorState fall = sm.AddState("Fall");
        AnimatorState land = sm.AddState("Land");
        AnimatorState die = sm.AddState("Die");
        AnimatorState standUp = sm.AddState("StandUp");

        idle.motion = idleClip;
        walk.motion = walkClip;
        walk.speed = 1.25f;
        run.motion = runClip;
        run.speed = 1.15f;
        // Avoid showing flailing Falling clip during upward jump; use a dedicated Jump clip if present, else hold Idle until downward fall
        jump.motion = jumpClip != null ? jumpClip : idleClip;
        fall.motion = fallClip;
        land.motion = landClip;
        land.speed = 1.6f;
        die.motion = dieClip;
        standUp.motion = standUpClip;

        sm.defaultState = idle;

        var toWalk = idle.AddTransition(walk);
        toWalk.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed");
        toWalk.hasExitTime = false;
        toWalk.duration = 0.06f;

        var walkToIdle = walk.AddTransition(idle);
        walkToIdle.AddCondition(AnimatorConditionMode.Less, 0.25f, "Speed");
        walkToIdle.hasExitTime = false;
        walkToIdle.duration = 0.06f;

        var walkToRun = walk.AddTransition(run);
        walkToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsSprinting");
        walkToRun.AddCondition(AnimatorConditionMode.Greater, 4.2f, "Speed");
        walkToRun.hasExitTime = false;
        walkToRun.duration = 0.08f;

        var runToWalk = run.AddTransition(walk);
        runToWalk.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsSprinting");
        runToWalk.AddCondition(AnimatorConditionMode.Greater, 0.25f, "Speed");
        runToWalk.hasExitTime = false;
        runToWalk.duration = 0.08f;

        var runToIdle = run.AddTransition(idle);
        runToIdle.AddCondition(AnimatorConditionMode.Less, 0.25f, "Speed");
        runToIdle.hasExitTime = false;
        runToIdle.duration = 0.06f;

        var anyToJump = sm.AddAnyStateTransition(jump);
        anyToJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");
        anyToJump.hasExitTime = false;
        anyToJump.canTransitionToSelf = false;
        anyToJump.duration = 0.04f;

        var idleToFall = idle.AddTransition(fall);
        idleToFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
        idleToFall.AddCondition(AnimatorConditionMode.Less, -2.2f, "VerticalVelocity");
        idleToFall.hasExitTime = false;
        idleToFall.duration = 0.08f;

        var walkToFall = walk.AddTransition(fall);
        walkToFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
        walkToFall.AddCondition(AnimatorConditionMode.Less, -2.2f, "VerticalVelocity");
        walkToFall.hasExitTime = false;
        walkToFall.duration = 0.08f;

        var runToFall = run.AddTransition(fall);
        runToFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
        runToFall.AddCondition(AnimatorConditionMode.Less, -2.2f, "VerticalVelocity");
        runToFall.hasExitTime = false;
        runToFall.duration = 0.08f;

        var jumpToFall = jump.AddTransition(fall);
        jumpToFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
        jumpToFall.AddCondition(AnimatorConditionMode.Less, -2.2f, "VerticalVelocity");
        jumpToFall.hasExitTime = false;
        jumpToFall.duration = 0.10f;

        var jumpToRun = jump.AddTransition(run);
        jumpToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
        jumpToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsSprinting");
        jumpToRun.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed");
        jumpToRun.hasExitTime = false;
        jumpToRun.duration = 0.05f;

        var jumpToWalk = jump.AddTransition(walk);
        jumpToWalk.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
        jumpToWalk.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed");
        jumpToWalk.hasExitTime = false;
        jumpToWalk.duration = 0.05f;

        var jumpToLand = jump.AddTransition(idle);
        jumpToLand.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
        jumpToLand.hasExitTime = false;
        jumpToLand.duration = 0.06f;

        var fallToRun = fall.AddTransition(run);
        fallToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
        fallToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsSprinting");
        fallToRun.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed");
        fallToRun.hasExitTime = false;
        fallToRun.duration = 0.06f;

        var fallToWalk = fall.AddTransition(walk);
        fallToWalk.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
        fallToWalk.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed");
        fallToWalk.hasExitTime = false;
        fallToWalk.duration = 0.06f;

        var fallToLand = fall.AddTransition(land);
        fallToLand.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
        fallToLand.hasExitTime = false;
        fallToLand.duration = 0.05f;

        var landToRun = land.AddTransition(run);
        landToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsSprinting");
        landToRun.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed");
        landToRun.hasExitTime = false;
        landToRun.duration = 0.05f;

        var landToWalk = land.AddTransition(walk);
        landToWalk.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed");
        landToWalk.hasExitTime = false;
        landToWalk.duration = 0.05f;

        var landToIdle = land.AddTransition(idle);
        landToIdle.hasExitTime = true;
        landToIdle.exitTime = 0.55f;
        landToIdle.duration = 0.10f;

        var standUpToIdle = standUp.AddTransition(idle);
        standUpToIdle.hasExitTime = true;
        standUpToIdle.exitTime = 0.90f;
        standUpToIdle.duration = 0.15f;

        var anyToDie = sm.AddAnyStateTransition(die);
        anyToDie.AddCondition(AnimatorConditionMode.If, 0f, "Die");
        anyToDie.hasExitTime = false;
        anyToDie.canTransitionToSelf = false;
        anyToDie.duration = 0.08f;

        EditorUtility.SetDirty(controller);
    }

    private static void CreateOrUpdateVolumeProfile()
    {
        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);
        }

        profile.components.Clear();

        Tonemapping tonemap = profile.Add<Tonemapping>(true);
        tonemap.mode.Override(TonemappingMode.ACES);

        Bloom bloom = profile.Add<Bloom>(true);
        bloom.intensity.Override(0.4f);
        bloom.threshold.Override(1.0f);
        bloom.scatter.Override(0.65f);

        Vignette vignette = profile.Add<Vignette>(true);
        vignette.color.Override(Palette.ShadowAbyss);
        vignette.intensity.Override(0.22f);
        vignette.smoothness.Override(0.32f);

        ColorAdjustments colorAdj = profile.Add<ColorAdjustments>(true);
        colorAdj.saturation.Override(8f);
        colorAdj.contrast.Override(8f);

        EditorUtility.SetDirty(profile);
    }

    private static void CreateOrUpdateSkyboxMaterial()
    {
        Material sky = AssetDatabase.LoadAssetAtPath<Material>(SkyboxPath);
        Shader proc = Shader.Find("Skybox/Procedural");
        if (proc == null)
            return;

        if (sky == null)
        {
            sky = new Material(proc);
            AssetDatabase.CreateAsset(sky, SkyboxPath);
        }
        else
        {
            sky.shader = proc;
        }

        sky.SetFloat("_SunSize", 0f);
        sky.SetFloat("_SunSizeConvergence", 1f);
        sky.SetFloat("_AtmosphereThickness", 0.35f);
        sky.SetColor("_SkyTint", Palette.ShadowAbyss);
        sky.SetColor("_GroundColor", Palette.FloorGunmetal);
        sky.SetFloat("_Exposure", 0.55f);
        EditorUtility.SetDirty(sky);
    }

    private static void FixScifiOfficeMaterials()
    {
        string[] guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/ScifiOfficeLite" });
        foreach (string guid in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (mat == null) continue;

            bool changed = false;
            if (mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") == null &&
                mat.HasProperty("_BaseColorMap") && mat.GetTexture("_BaseColorMap") != null)
            {
                mat.SetTexture("_BaseMap", mat.GetTexture("_BaseColorMap"));
                changed = true;
            }
            if (mat.HasProperty("_BumpMap") && mat.GetTexture("_BumpMap") == null &&
                mat.HasProperty("_NormalMap") && mat.GetTexture("_NormalMap") != null)
            {
                mat.SetTexture("_BumpMap", mat.GetTexture("_NormalMap"));
                changed = true;
            }
            if (changed)
                EditorUtility.SetDirty(mat);
        }
    }
}
