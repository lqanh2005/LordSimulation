using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Setup sprite cư dân theo nhân vật (Jerry = trẻ em, Henrry = người lớn nam, Marry = người lớn nữ, Tom = người già):
/// animation Idle/Walk, 4 tư thế trạng thái (chân dung ở Cổng) và tư thế chết.
/// Chạy lại được bất cứ lúc nào: Tools > Resident > Setup Sprites & Animations.
///
/// Khung chuẩn (như art 248x320 cũ): tỉ lệ 248:320, cao 1 unit trên bản đồ, chân nhân vật ở đúng vạch của khung Idle.
/// Canvas Idle/Walk đã theo khung chuẩn -> chỉ đặt PPU = chiều cao ảnh và pivot ở chân.
/// Ảnh Status / Die xuất ở canvas khác (1920x1080, hoặc cắt sát) -> cắt sát hình (bỏ chấm bẩn), co giãn rồi ghi ra
/// Texture/Resident/Generated theo khung chuẩn để dùng chung cho bản đồ và popup (khung chân dung giả định khung chuẩn).
/// </summary>
public static class ResidentSpriteSetup
{
    private const string TextureRoot = "Assets/Texture/Resident";
    private const string GeneratedRoot = TextureRoot + "/Generated";
    private const string AnimRoot = "Assets/Animations/Resident";
    private const string PrefabPath = "Assets/Sprites/Resident_Normal.prefab";
    public const string ArtPath = "Assets/Data/ResidentArt.asset";

    private const float IdleFps = 8f;
    private const float WalkFps = 12f;
    private const int MaxTextureSize = 1024;
    private const int FrameHeight = 1024;
    private const float FrameAspect = 248f / 320f;
    // Ảnh chết vẽ nhỏ hơn ảnh đứng: đường chéo khung xác = tỉ lệ này x chiều cao người đứng
    private const float DieDiagonalToHeight = 0.85f;

    private struct CharacterSet
    {
        public string folder;
        public string prefix;
        public ResidentPose[] statusOrder;   // Tư thế theo thứ tự file trong thư mục Status (mỗi nhân vật xuất một kiểu)
    }

    private static readonly CharacterSet[] Characters =
    {
        new CharacterSet { folder = "Jerry- MaleChildren", prefix = "Kid",
            statusOrder = new[] { ResidentPose.Flu, ResidentPose.Cold, ResidentPose.Homeless, ResidentPose.Sick } },
        new CharacterSet { folder = "Henrry- MaleYoung", prefix = "Young",
            statusOrder = new[] { ResidentPose.Flu, ResidentPose.Homeless, ResidentPose.Sick, ResidentPose.Cold } },
        new CharacterSet { folder = "Marry - FemaleYoung", prefix = "YoungFemale",
            statusOrder = new[] { ResidentPose.Flu, ResidentPose.Cold, ResidentPose.Homeless, ResidentPose.Sick } },
        new CharacterSet { folder = "Tom- MaleOld", prefix = "Old",
            statusOrder = new[] { ResidentPose.Flu, ResidentPose.Cold, ResidentPose.Homeless, ResidentPose.Sick } },
    };

    private class Built
    {
        public AnimationClip idle, walk, idleBack, walkBack;
        public ResidentArt.Character art = new ResidentArt.Character();
    }

    [MenuItem("Tools/Resident/Setup Sprites & Animations")]
    public static void Run()
    {
        EnsureFolder(AnimRoot);
        EnsureFolder(GeneratedRoot);
        EnsureFolder(Path.GetDirectoryName(ArtPath).Replace('\\', '/'));

        var built = new Dictionary<string, Built>();
        foreach (CharacterSet set in Characters)
        {
            Built b = BuildCharacter(set);
            if (b == null)
                return;
            built[set.prefix] = b;
        }

        Built young = built["Young"];
        AnimatorController baseController = BuildBaseController(young.idle, young.walk, young.idleBack, young.walkBack);
        var controllers = new Dictionary<string, RuntimeAnimatorController>();
        foreach (var pair in built)
            controllers[pair.Key] = BuildOverride(pair.Key, baseController, young, pair.Value);

        ResidentArt art = SaveArt(built);
        SetupPrefab(controllers, art);
        SetupSkin(art);
        SetupStatusIcons();

        AssetDatabase.SaveAssets();
        Debug.Log("[ResidentSpriteSetup] Hoàn tất setup sprite + animation + tư thế cư dân.");
    }

    // ==========================================
    // NHÂN VẬT
    // ==========================================

    private static Built BuildCharacter(CharacterSet set)
    {
        string dir = $"{TextureRoot}/{set.folder}";
        string idleDir = FindSubFolder(dir, "idle");
        string walkDir = FindSubFolder(dir, "walk");
        string statusDir = FindSubFolder(dir, "sta");   // "Status" (Tom: "Staus")
        string dieDir = FindSubFolder(dir, "die");
        if (idleDir == null || walkDir == null || statusDir == null || dieDir == null)
        {
            Debug.LogError($"[ResidentSpriteSetup] {dir} thiếu thư mục Idle / Walk / Status / Die");
            return null;
        }

        // Chân + chiều cao người trong khung chuẩn: đo trên khung Idle đầu tiên
        string[] idlePaths = Pngs(idleDir);
        RectInt body = SolidBounds(LoadPixels(idlePaths[0], out int idleW, out int idleH), idleW, idleH);
        float feet = (float)body.yMin / idleH;
        float heightFrac = (float)body.height / idleH;

        Sprite[] idleFrames = idlePaths.Select(p => ImportFrame(p, feet)).ToArray();
        Sprite[] walkFrames = Pngs(walkDir).Select(p => ImportFrame(p, feet)).ToArray();

        var b = new Built();
        b.idle = BuildClip($"{AnimRoot}/{set.prefix}_Idle.anim", idleFrames, IdleFps);
        b.walk = BuildClip($"{AnimRoot}/{set.prefix}_Walk.anim", walkFrames, WalkFps);
        // Chưa có art quay lưng: dùng lại khung mặt trước
        b.idleBack = BuildClip($"{AnimRoot}/{set.prefix}_Idle_Back.anim", idleFrames, IdleFps);
        b.walkBack = BuildClip($"{AnimRoot}/{set.prefix}_Walk_Back.anim", walkFrames, WalkFps);
        b.art.normal = idleFrames.Length > 0 ? idleFrames[0] : null;

        // Tư thế trạng thái: cùng tỉ lệ với nhau, người đứng thẳng (Lạnh / Vô gia cư) cao bằng người ở khung Idle
        string[] statusPaths = Pngs(statusDir);
        if (statusPaths.Length != set.statusOrder.Length)
            Debug.LogWarning($"[ResidentSpriteSetup] {statusDir}: {statusPaths.Length} ảnh, cần {set.statusOrder.Length}");
        var statusCuts = statusPaths.Select(CutOut).ToArray();
        int standing = 0;
        for (int i = 0; i < statusCuts.Length && i < set.statusOrder.Length; i++)
            if (set.statusOrder[i] == ResidentPose.Cold || set.statusOrder[i] == ResidentPose.Homeless)
                standing = Mathf.Max(standing, statusCuts[i].height);
        if (standing == 0)
            standing = statusCuts.Max(c => c.height);
        float statusScale = heightFrac * FrameHeight / standing;
        for (int i = 0; i < statusCuts.Length && i < set.statusOrder.Length; i++)
        {
            ResidentPose pose = set.statusOrder[i];
            string path = $"{GeneratedRoot}/{set.prefix}_{pose}.png";
            Sprite sprite = WriteFrame(statusCuts[i], statusScale, feet, path);
            switch (pose)
            {
                case ResidentPose.Flu: b.art.flu = sprite; break;
                case ResidentPose.Cold: b.art.cold = sprite; break;
                case ResidentPose.Homeless: b.art.homeless = sprite; break;
                case ResidentPose.Sick: b.art.sick = sprite; break;
            }
        }
        foreach (Cut c in statusCuts)
            c.Dispose();

        // Tư thế chết: xác nằm, đường chéo theo chiều cao người đứng; mỗi ảnh tự co giãn (xuất ở tỉ lệ khác ảnh đứng)
        var die = new List<Sprite>();
        string[] diePaths = Pngs(dieDir);
        for (int i = 0; i < diePaths.Length; i++)
        {
            Cut cut = CutOut(diePaths[i]);
            float diagonal = Mathf.Sqrt(cut.width * cut.width + cut.height * cut.height);
            float scale = DieDiagonalToHeight * heightFrac * FrameHeight / diagonal;
            die.Add(WriteFrame(cut, scale, feet, $"{GeneratedRoot}/{set.prefix}_Die{i + 1}.png"));
            cut.Dispose();
        }
        b.art.die = die.ToArray();
        return b;
    }

    /// <summary>Khung Idle / Walk: giữ nguyên canvas (đã theo khung chuẩn), PPU = chiều cao để khung cao 1 unit.</summary>
    private static Sprite ImportFrame(string path, float feet)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.GetSourceTextureWidthAndHeight(out _, out int height);
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.textureType = TextureImporterType.Sprite;
        settings.spriteMode = (int)SpriteImportMode.Single;
        settings.spritePixelsPerUnit = height;
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = new Vector2(0.5f, feet);
        settings.spriteMeshType = SpriteMeshType.Tight;
        settings.alphaIsTransparency = true;
        settings.mipmapEnabled = false;
        settings.filterMode = FilterMode.Bilinear;
        settings.wrapMode = TextureWrapMode.Clamp;
        settings.npotScale = TextureImporterNPOTScale.None;   // Khung không phải luỹ thừa 2
        importer.SetTextureSettings(settings);
        importer.maxTextureSize = MaxTextureSize;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ==========================================
    // CẮT SÁT HÌNH + GHI KHUNG CHUẨN
    // ==========================================

    /// <summary>Phần hình nhân vật đã cắt sát (bỏ chấm bẩn), viền trong suốt đủ rộng để mipmap ở mép không kéo vệt ra ngoài khung.</summary>
    private sealed class Cut : System.IDisposable
    {
        public Texture2D texture;
        public const int Pad = 64;   // viền trong suốt mỗi phía
        public int width, height;   // kích thước hình (không tính viền)

        public void Dispose()
        {
            if (texture != null)
                Object.DestroyImmediate(texture);
        }
    }

    private static Cut CutOut(string path)
    {
        Color32[] px = LoadPixels(path, out int w, out int h);
        RectInt r = SolidBounds(px, w, h);
        // linear = true: ghi ra đúng giá trị màu gốc, không đổi sRGB khi blit
        var tex = new Texture2D(r.width + 2 * Cut.Pad, r.height + 2 * Cut.Pad, TextureFormat.RGBA32, true, true);
        var outPx = new Color32[tex.width * tex.height];
        for (int y = 0; y < r.height; y++)
            for (int x = 0; x < r.width; x++)
                outPx[(y + Cut.Pad) * tex.width + x + Cut.Pad] = px[(r.yMin + y) * w + r.xMin + x];
        tex.SetPixels32(outPx);
        tex.Apply(true);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Trilinear;
        return new Cut { texture = tex, width = r.width, height = r.height };
    }

    /// <summary>Đặt hình vào khung chuẩn: <paramref name="scale"/> px khung / px gốc, đáy hình ở vạch chân, giữa theo chiều ngang.</summary>
    private static Sprite WriteFrame(Cut cut, float scale, float feet, string path)
    {
        int frameW = Mathf.RoundToInt(FrameHeight * FrameAspect);
        int frameH = FrameHeight;
        var rt = RenderTexture.GetTemporary(frameW, frameH, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        var prev = RenderTexture.active;
        try
        {
            // uv nguồn = uv khung * scale + offset (toạ độ nguồn tính cả viền)
            float srcW = cut.texture.width, srcH = cut.texture.height;
            float centerX = Cut.Pad + cut.width * 0.5f;
            float bottomY = Cut.Pad;
            var uvScale = new Vector2(frameW / (scale * srcW), frameH / (scale * srcH));
            var uvOffset = new Vector2((centerX - frameW * 0.5f / scale) / srcW, (bottomY - feet * frameH / scale) / srcH);
            RenderTexture.active = rt;
            GL.Clear(true, true, Color.clear);
            Graphics.Blit(cut.texture, rt, uvScale, uvOffset);

            var output = new Texture2D(frameW, frameH, TextureFormat.RGBA32, false, true);
            output.ReadPixels(new Rect(0, 0, frameW, frameH), 0, 0);
            output.Apply();
            File.WriteAllBytes(path, output.EncodeToPNG());
            Object.DestroyImmediate(output);
        }
        finally
        {
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
        }

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return ImportFrame(path, feet);
    }

    private static Color32[] LoadPixels(string path, out int width, out int height)
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            tex.LoadImage(File.ReadAllBytes(path));
            width = tex.width;
            height = tex.height;
            return tex.GetPixels32();
        }
        finally
        {
            Object.DestroyImmediate(tex);
        }
    }

    /// <summary>
    /// Khung bao nhân vật, bỏ chấm bẩn rời: dải cột liền nhau (có pixel đục) chứa cột dày nhất, rồi dải hàng liền nhau
    /// trong các cột đó chứa hàng dày nhất. Chấm bẩn tách khỏi hình bởi cột / hàng trống nên bị loại.
    /// </summary>
    private static RectInt SolidBounds(Color32[] px, int w, int h)
    {
        const byte Opaque = 128;
        var cols = new int[w];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (px[y * w + x].a > Opaque)
                    cols[x]++;
        (int x0, int x1) = RunAroundPeak(cols);
        if (x1 < x0)
            return new RectInt(0, 0, w, h);

        var rows = new int[h];
        for (int y = 0; y < h; y++)
            for (int x = x0; x <= x1; x++)
                if (px[y * w + x].a > Opaque)
                    rows[y]++;
        (int y0, int y1) = RunAroundPeak(rows);
        return new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
    }

    private static (int from, int to) RunAroundPeak(int[] counts)
    {
        int peak = 0;
        for (int i = 1; i < counts.Length; i++)
            if (counts[i] > counts[peak])
                peak = i;
        if (counts[peak] == 0)
            return (0, -1);
        int from = peak, to = peak;
        while (from > 0 && counts[from - 1] > 0)
            from--;
        while (to < counts.Length - 1 && counts[to + 1] > 0)
            to++;
        return (from, to);
    }

    // ==========================================
    // ANIMATION
    // ==========================================

    private static AnimationClip BuildClip(string path, Sprite[] frames, float fps)
    {
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, path);
        }

        clip.frameRate = fps;
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var keys = new ObjectReferenceKeyframe[frames.Length + 1];
        for (int i = 0; i < frames.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
        // Giữ frame cuối đủ 1 nhịp trước khi loop
        keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / fps, value = frames[frames.Length - 1] };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        AnimationClipSettings clipSettings = AnimationUtility.GetAnimationClipSettings(clip);
        clipSettings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, clipSettings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    /// <summary>4 trạng thái Idle / Walk / Idle_Back / Walk_Back theo IsWalking + IsBack (ResidentSpriteClips rút khung từ đây).</summary>
    private static AnimatorController BuildBaseController(AnimationClip idle, AnimationClip walk, AnimationClip idleBack, AnimationClip walkBack)
    {
        string path = $"{AnimRoot}/Resident.controller";
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
            AssetDatabase.DeleteAsset(path);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter(ResidentBase.IsWalkingParam, AnimatorControllerParameterType.Bool);
        controller.AddParameter(ResidentBase.IsBackParam, AnimatorControllerParameterType.Bool);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idleState = AddState(sm, "Idle", idle, false, false);
        AddState(sm, "Walk", walk, true, false);
        AddState(sm, "Idle_Back", idleBack, false, true);
        AddState(sm, "Walk_Back", walkBack, true, true);
        sm.defaultState = idleState;
        return controller;
    }

    private static AnimatorState AddState(AnimatorStateMachine sm, string name, AnimationClip clip, bool walking, bool back)
    {
        AnimatorState state = sm.AddState(name);
        state.motion = clip;
        AnimatorStateTransition t = sm.AddAnyStateTransition(state);
        t.hasExitTime = false;
        t.duration = 0f;
        t.canTransitionToSelf = false;
        t.AddCondition(walking ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, ResidentBase.IsWalkingParam);
        t.AddCondition(back ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, ResidentBase.IsBackParam);
        return state;
    }

    private static AnimatorOverrideController BuildOverride(string prefix, AnimatorController baseController, Built baseClips, Built clips)
    {
        string path = $"{AnimRoot}/Resident_{prefix}.overrideController";
        var aoc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
        if (aoc == null)
        {
            aoc = new AnimatorOverrideController(baseController);
            AssetDatabase.CreateAsset(aoc, path);
        }

        aoc.runtimeAnimatorController = baseController;
        aoc[baseClips.idle] = clips.idle;
        aoc[baseClips.walk] = clips.walk;
        aoc[baseClips.idleBack] = clips.idleBack;
        aoc[baseClips.walkBack] = clips.walkBack;
        EditorUtility.SetDirty(aoc);
        return aoc;
    }

    // ==========================================
    // ASSET / PREFAB / SKIN
    // ==========================================

    private static ResidentArt SaveArt(Dictionary<string, Built> built)
    {
        ResidentArt art = AssetDatabase.LoadAssetAtPath<ResidentArt>(ArtPath);
        if (art == null)
        {
            art = ScriptableObject.CreateInstance<ResidentArt>();
            AssetDatabase.CreateAsset(art, ArtPath);
        }
        art.kid = built["Kid"].art;
        art.adultMale = built["Young"].art;
        art.adultFemale = built["YoungFemale"].art;
        art.elderly = built["Old"].art;
        EditorUtility.SetDirty(art);
        return art;
    }

    private static void SetupPrefab(Dictionary<string, RuntimeAnimatorController> controllers, ResidentArt art)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            SpriteRenderer sr = root.GetComponentInChildren<SpriteRenderer>();
            sr.sprite = art.adultMale.normal;
            sr.drawMode = SpriteDrawMode.Simple;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;

            Animator animator = sr.GetComponent<Animator>();
            if (animator == null)
                animator = sr.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = controllers["Young"];
            animator.cullingMode = AnimatorCullingMode.CullCompletely;

            ResidentBase view = root.GetComponent<ResidentBase>();
            var so = new SerializedObject(view);
            so.FindProperty("animator").objectReferenceValue = animator;
            so.FindProperty("childController").objectReferenceValue = controllers["Kid"];
            so.FindProperty("adultController").objectReferenceValue = controllers["Young"];
            so.FindProperty("adultFemaleController").objectReferenceValue = controllers["YoungFemale"];
            so.FindProperty("elderlyController").objectReferenceValue = controllers["Old"];
            so.FindProperty("art").objectReferenceValue = art;
            // Kích thước từng nhóm tuổi đã có sẵn trong art -> không scale thêm
            so.FindProperty("childScale").floatValue = 1f;
            so.FindProperty("adultScale").floatValue = 1f;
            so.FindProperty("elderlyScale").floatValue = 1f;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void SetupSkin(ResidentArt art)
    {
        UISkin skin = UISkin.Instance;
        if (skin == null)
            return;
        skin.residentArt = art;
        skin.portraitAdult = art.adultMale.normal;
        skin.portraitKid = art.kid.normal;
        EditorUtility.SetDirty(skin);
    }

    // ===== Icon trạng thái trên đầu (Cold / Flu / Homeless / Sick) =====
    // Art 1920x1080 có nhiều khoảng trống -> cắt sát icon, pivot ở mũi nhọn bong bóng.
    // Icon rộng ~600px -> ~0.3 unit trên map.
    private const float StatusIconPixelsPerUnit = 2000f;

    private static readonly (string file, string field)[] StatusIcons =
    {
        ("Sick", "sickIcon"),
        ("Flu", "fluIcon"),
        ("Cold", "coldIcon"),
        ("Homeless", "homelessIcon"),
    };

    [MenuItem("Tools/Resident/Setup Status Icons")]
    public static void SetupStatusIcons()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            ResidentBase view = root.GetComponent<ResidentBase>();
            var so = new SerializedObject(view);
            foreach (var (file, field) in StatusIcons)
            {
                Sprite sprite = ImportStatusIcon($"{TextureRoot}/{file}.png");
                if (sprite == null)
                    Debug.LogError($"[ResidentSpriteSetup] Không import được icon {file}.png");
                so.FindProperty(field).objectReferenceValue = sprite;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            // Bỏ overlay chữ tên cũ nếu đã lưu trong prefab
            Transform oldOverlay = root.transform.Find("Overlay");
            if (oldOverlay != null)
                Object.DestroyImmediate(oldOverlay.gameObject);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[ResidentSpriteSetup] Đã gán icon trạng thái cho cư dân.");
    }

    private static Sprite ImportStatusIcon(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
            return null;

        Rect rect = FindIconRect(path);

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = StatusIconPixelsPerUnit;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;

        var factory = new UnityEditor.U2D.Sprites.SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();

        // Giữ spriteID cũ để không mất reference khi chạy lại
        var existing = provider.GetSpriteRects();
        var spriteRect = existing.Length > 0 ? existing[0] : new SpriteRect { spriteID = GUID.Generate() };
        spriteRect.name = Path.GetFileNameWithoutExtension(path);
        spriteRect.rect = rect;
        spriteRect.alignment = SpriteAlignment.Custom;
        spriteRect.pivot = new Vector2(0.5f, 0f);
        provider.SetSpriteRects(new[] { spriteRect });

        var nameIdProvider = provider.GetDataProvider<UnityEditor.U2D.Sprites.ISpriteNameFileIdDataProvider>();
        nameIdProvider?.SetNameFileIdPairs(new[]
        {
            new SpriteNameFileIdPair(spriteRect.name, spriteRect.spriteID)
        });

        provider.Apply();
        importer.SaveAndReimport();

        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
    }

    /// <summary>
    /// Tìm khung icon trong canvas lớn, bỏ qua chấm lẻ (vd. vết bẩn trong Flu.png).
    /// Cột/hàng "đặc" (>= 40px đục) cho biên trái/phải/trên; đáy lấy tới mũi nhọn mảnh của bong bóng.
    /// </summary>
    private static Rect FindIconRect(string path)
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            tex.LoadImage(File.ReadAllBytes(path));
            int w = tex.width, h = tex.height;
            Color32[] px = tex.GetPixels32();

            var colCount = new int[w];
            var rowCount = new int[h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (px[y * w + x].a > 128)
                {
                    colCount[x]++;
                    rowCount[y]++;
                }
            }

            const int Solid = 40;
            int minX = System.Array.FindIndex(colCount, c => c >= Solid);
            int maxX = System.Array.FindLastIndex(colCount, c => c >= Solid);
            int maxY = System.Array.FindLastIndex(rowCount, c => c >= Solid); // đỉnh (Texture2D: y=0 ở đáy)
            if (minX < 0 || maxY < 0)
                return new Rect(0, 0, w, h);

            // Đáy: hàng thấp nhất còn pixel đục trong khoảng cột icon (mũi nhọn)
            int minY = maxY;
            for (int y = 0; y < maxY; y++)
            {
                bool any = false;
                for (int x = minX; x <= maxX && !any; x++)
                    any = px[y * w + x].a > 10;
                if (any)
                {
                    minY = y;
                    break;
                }
            }

            const int Pad = 4;
            minX = Mathf.Max(0, minX - Pad);
            minY = Mathf.Max(0, minY - Pad);
            maxX = Mathf.Min(w - 1, maxX + Pad);
            maxY = Mathf.Min(h - 1, maxY + Pad);
            return new Rect(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }
        finally
        {
            Object.DestroyImmediate(tex);
        }
    }

    // ==========================================
    // TIỆN ÍCH
    // ==========================================

    // Thư mục đặt tên không đồng nhất (Idle/IDLE, Walk/WALK, Status/Staus) -> dò theo tiền tố, không phân biệt hoa thường
    private static string FindSubFolder(string parent, string prefixLower)
    {
        return AssetDatabase.GetSubFolders(parent)
            .FirstOrDefault(p => Path.GetFileName(p).ToLowerInvariant().StartsWith(prefixLower));
    }

    private static string[] Pngs(string folder) =>
        Directory.GetFiles(folder, "*.png")
            .Select(p => p.Replace('\\', '/'))
            .OrderBy(FrameNumber)
            .ToArray();

    // "10.png" phải đứng sau "9.png"; "trạng thái tom-02" -> 2
    private static int FrameNumber(string path)
    {
        string digits = new string(Path.GetFileNameWithoutExtension(path).Where(char.IsDigit).ToArray());
        return int.TryParse(digits, out int n) ? n : 0;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
