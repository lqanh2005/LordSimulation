using UnityEngine;

/// <summary>
/// Hiển thị mùa đông (chỉ hình ảnh, không đụng mô phỏng):
/// - Tuyết phủ đất: rải mảng tuyết (WinterArtSet.groundPatches) lên các ô lưới, dày dần khi vào đông và tan dần khi sang xuân.
///   Vẽ dưới Đường (order = RoadSortingOrder - 1) nên đường trông như đã được dọn tuyết; công trình / cây che lên tự nhiên.
/// - Tuyết rơi: 3 ParticleSystem (hạt nhỏ / bông vừa / bông lớn) bám theo camera, mùa đông rơi nhẹ, bão tuyết rơi dày + gió.
///   Hệ hạt đặt scale = orthographicSize nên tuyết trông như nhau ở mọi mức zoom. Dừng game (timeScale 0) thì tuyết đứng yên.
/// Tự dựng lúc chạy (PlacementManager.Start), art nạp từ Resources/WinterArt.
/// </summary>
public class WinterEffects : MonoBehaviour
{
    [Header("Tuyết phủ đất")]
    [SerializeField, Range(0f, 1f)] private float patchDensity = 0.45f;     // Tỉ lệ ô có mảng tuyết
    [SerializeField] private float patchPixelsPerUnit = 200f;               // Quy đổi cỡ: mảng lớn nhất (172px) ~ 0,86 ô
    [SerializeField, Min(1f)] private float coverSeconds = 30f;             // Thời gian phủ kín (giây thật ở x1)
    [SerializeField, Min(1f)] private float meltSeconds = 45f;              // Thời gian tan hết
    [SerializeField, Range(0f, 1f)] private float patchAlpha = 0.95f;

    [Header("Tuyết rơi (mức cho cả màn hình, mỗi giây)")]
    [SerializeField] private float smallFlakeRate = 70f;
    [SerializeField] private float mediumFlakeRate = 14f;
    [SerializeField] private float largeFlakeRate = 2.5f;
    [SerializeField] private float blizzardMultiplier = 2.6f;
    [SerializeField] private float calmWind = 0.04f;                        // Gió ngang (theo khung nhìn cao 2 đơn vị)
    [SerializeField] private float blizzardWind = 0.35f;
    [SerializeField] private int snowSortingOrder = 5000;                   // Trên mọi công trình / cảnh quan, dưới UI

    private static WinterEffects _instance;

    private WinterArtSet _art;
    private GlobalSystemManager _global;
    private GridController _grid;
    private Camera _camera;
    private float _nextResolve;

    // Mảng tuyết
    private Transform _patchRoot;
    private SpriteRenderer[] _patches;
    private float[] _patchThreshold;
    private float _cover = -1f;           // -1 = chưa biết (lần đầu thì đặt ngay theo mùa, không mờ dần)
    private float _appliedCover = -1f;

    // Tuyết rơi
    private Transform _snowRoot;
    private ParticleSystem[] _flakes;
    private float[] _flakeRates;
    private float _snowIntensity;
    private float _wind;

    public static void EnsureInstance()
    {
        if (_instance != null)
            return;

        WinterArtSet art = Resources.Load<WinterArtSet>(WinterArtSet.ResourcePath);
        if (art == null)
        {
            Debug.LogWarning("[WinterEffects] Thiếu Resources/WinterArt - chạy menu LordSim/Art/10. Create Winter Art Set.");
            return;
        }

        GameObject go = new GameObject("WinterEffects");
        _instance = go.AddComponent<WinterEffects>();
        _instance._art = art;
    }

    private void OnEnable()
    {
        GridController.MapGenerated += OnMapGenerated;
    }

    private void OnDisable()
    {
        GridController.MapGenerated -= OnMapGenerated;
    }

    private void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
        if (_patchRoot != null)
            Destroy(_patchRoot.gameObject);
    }

    private void OnMapGenerated(GridController grid)
    {
        _grid = grid;
        BuildPatches();
    }

    private void LateUpdate()
    {
        if (!Resolve())
            return;

        ref GlobalSystemData data = ref _global.GetGlobalDataRef();
        bool winter = data.CurrentSeason == SeasonType.Winter;
        bool blizzard = winter && data.currentWeather == WeatherEvent.Blizzard;
        float dt = Time.deltaTime * Mathf.Max(1f, _global.SpeedMultiplier);   // timeScale 0 khi dừng -> dt 0

        UpdateCover(winter, dt);
        UpdateSnowfall(winter, blizzard, dt);
    }

    private bool Resolve()
    {
        if (_global != null && _grid != null && _camera != null)
            return true;
        if (Time.unscaledTime < _nextResolve)
            return false;
        _nextResolve = Time.unscaledTime + 1f;

        if (_global == null)
            _global = HUDLocator.ResolveGlobalSystem(null);
        if (_grid == null)
        {
            _grid = FindFirstObjectByType<GridController>();
            if (_grid != null && _grid.IsGenerated)
                BuildPatches();
        }
        if (_camera == null)
            _camera = Camera.main;
        if (_camera != null && _flakes == null)
            BuildSnowfall();

        return _global != null && _grid != null && _camera != null;
    }

    // ===== Tuyết phủ đất =====

    private void BuildPatches()
    {
        if (_grid == null || _art == null || _art.groundPatches == null || _art.groundPatches.Length == 0)
            return;

        if (_patchRoot != null)
            Destroy(_patchRoot.gameObject);

        _patchRoot = new GameObject("SnowPatches").transform;
        _patchRoot.SetParent(_grid.transform, false);

        int width = _grid.Width;
        int height = _grid.Height;
        Vector2 tile = _grid.TileSize;
        string layer = _grid.SortingLayerName;
        int order = _grid.RoadSortingOrder - 1;
        Material lit = GetLitSpriteMaterial();

        var renderers = new System.Collections.Generic.List<SpriteRenderer>(width * height / 2);
        var thresholds = new System.Collections.Generic.List<float>(width * height / 2);
        var rng = new System.Random(_grid.Data != null ? _grid.Data.name.GetHashCode() ^ 0x5A0F : 0x5A0F);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (rng.NextDouble() > patchDensity)
                    continue;

                Sprite sprite = _art.groundPatches[rng.Next(_art.groundPatches.Length)];
                if (sprite == null)
                    continue;

                // Lệch trong hình thoi của ô (toạ độ ô ±0,3) để không xếp thẳng hàng
                float u = (float)(rng.NextDouble() - 0.5) * 0.6f;
                float v = (float)(rng.NextDouble() - 0.5) * 0.6f;
                Vector3 local = _grid.GridToLocal(x, y)
                    + new Vector3((u - v) * tile.x * 0.5f, (u + v) * tile.y * 0.5f, 0f);

                GameObject go = new GameObject("Snow");
                go.transform.SetParent(_patchRoot, false);
                go.transform.localPosition = local;
                float scale = sprite.pixelsPerUnit / patchPixelsPerUnit * Mathf.Lerp(0.85f, 1.2f, (float)rng.NextDouble());
                go.transform.localScale = new Vector3(scale, scale, 1f);

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.flipX = rng.NextDouble() < 0.5;
                sr.sortingLayerName = layer;
                sr.sortingOrder = order;
                if (lit != null)
                    sr.sharedMaterial = lit;
                sr.enabled = false;

                renderers.Add(sr);
                thresholds.Add((float)rng.NextDouble() * 0.75f);   // Mảng nào phủ trước / tan sau
            }
        }

        _patches = renderers.ToArray();
        _patchThreshold = thresholds.ToArray();
        _appliedCover = -1f;
    }

    private void UpdateCover(bool winter, float dt)
    {
        float target = winter ? 1f : 0f;
        if (_cover < 0f)
            _cover = target;   // Vừa vào màn / nạp bản lưu: đúng mùa ngay
        else
            _cover = Mathf.MoveTowards(_cover, target, dt / (winter ? coverSeconds : meltSeconds));

        if (_patches == null || Mathf.Abs(_cover - _appliedCover) < 0.004f)
            return;
        _appliedCover = _cover;

        for (int i = 0; i < _patches.Length; i++)
        {
            SpriteRenderer sr = _patches[i];
            if (sr == null)
                continue;
            float a = Mathf.Clamp01((_cover - _patchThreshold[i]) / 0.25f);
            bool show = a > 0.001f;
            if (sr.enabled != show)
                sr.enabled = show;
            if (show)
            {
                Color c = sr.color;
                c.a = a * patchAlpha;
                sr.color = c;
            }
        }
    }

    // ===== Tuyết rơi =====

    private void BuildSnowfall()
    {
        _snowRoot = new GameObject("Snowfall").transform;
        _snowRoot.SetParent(transform, false);

        string layer = _grid != null ? _grid.SortingLayerName : "Default";
        Material mat = GetLitSpriteMaterial();

        _flakes = new[]
        {
            CreateFlakeSystem("SmallFlakes", _art.smallFlake, mat, layer, snowSortingOrder,
                new Vector2(0.010f, 0.020f), new Vector2(0.22f, 0.34f), new Vector2(5f, 8f), 0f),
            CreateFlakeSystem("MediumFlakes", _art.mediumFlake, mat, layer, snowSortingOrder + 1,
                new Vector2(0.024f, 0.040f), new Vector2(0.28f, 0.42f), new Vector2(4.5f, 7f), 40f),
            CreateFlakeSystem("LargeFlakes", _art.largeFlake, mat, layer, snowSortingOrder + 2,
                new Vector2(0.045f, 0.070f), new Vector2(0.35f, 0.50f), new Vector2(4f, 6f), 60f),
        };
        _flakeRates = new[] { smallFlakeRate, mediumFlakeRate, largeFlakeRate };
    }

    private ParticleSystem CreateFlakeSystem(string name, Sprite sprite, Material mat, string layer, int order,
        Vector2 size, Vector2 fallSpeed, Vector2 lifetime, float spinDegrees)
    {
        if (sprite == null)
            return null;

        GameObject go = new GameObject(name);
        go.transform.SetParent(_snowRoot, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // Mọi số liệu theo khung nhìn orthographicSize = 1 (cao 2 đơn vị); root được scale theo zoom
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.duration = 5f;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.75f), Color.white);
        main.maxParticles = 3000;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;

        // Sinh rải khắp khung nhìn (không chỉ mép trên) và mờ vào / mờ ra -> đổi zoom không bị hở
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(4f, 2.6f, 0.01f);

        ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.03f, 0.03f);
        velocity.y = new ParticleSystem.MinMaxCurve(-fallSpeed.y, -fallSpeed.x);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        ParticleSystem.ColorOverLifetimeModule color = ps.colorOverLifetime;
        color.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f),
                    new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
        color.color = fade;

        if (spinDegrees > 0f)
        {
            ParticleSystem.RotationOverLifetimeModule rot = ps.rotationOverLifetime;
            rot.enabled = true;
            float r = spinDegrees * Mathf.Deg2Rad;
            rot.z = new ParticleSystem.MinMaxCurve(-r, r);
        }

        // Dùng sprite qua Texture Sheet (Sprites) để đúng UV kể cả khi sprite nằm trong atlas
        ParticleSystem.TextureSheetAnimationModule sheet = ps.textureSheetAnimation;
        sheet.enabled = true;
        sheet.mode = ParticleSystemAnimationMode.Sprites;
        sheet.AddSprite(sprite);

        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        psr.renderMode = ParticleSystemRenderMode.Billboard;
        psr.alignment = ParticleSystemRenderSpace.View;
        if (mat != null)
            psr.sharedMaterial = mat;
        psr.sortingLayerName = layer;
        psr.sortingOrder = order;

        ps.Play();
        return ps;
    }

    private void UpdateSnowfall(bool winter, bool blizzard, float dt)
    {
        if (_flakes == null || _camera == null)
            return;

        // Bám theo camera, scale theo zoom (hệ hạt mô phỏng Local + scalingMode Hierarchy)
        Vector3 camPos = _camera.transform.position;
        float ortho = Mathf.Max(0.01f, _camera.orthographicSize);
        _snowRoot.position = new Vector3(camPos.x, camPos.y, 0f);
        _snowRoot.localScale = new Vector3(ortho, ortho, 1f);

        float targetIntensity = winter ? (blizzard ? blizzardMultiplier : 1f) : 0f;
        float targetWind = blizzard ? blizzardWind : calmWind;
        float step = Time.unscaledDeltaTime * 0.5f;
        _snowIntensity = Mathf.MoveTowards(_snowIntensity, targetIntensity, step * Mathf.Max(1f, blizzardMultiplier));
        _wind = Mathf.MoveTowards(_wind, targetWind, step * 0.5f);

        float aspect = Mathf.Max(0.5f, _camera.aspect);
        for (int i = 0; i < _flakes.Length; i++)
        {
            ParticleSystem ps = _flakes[i];
            if (ps == null)
                continue;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.scale = new Vector3(2f * aspect + 0.6f, 2.6f, 0.01f);

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = _flakeRates[i] * _snowIntensity;

            ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
            velocity.x = new ParticleSystem.MinMaxCurve(_wind - 0.03f, _wind + 0.05f);
        }
    }

    // ===== Material =====

    private static Material _litSprite;

    /// <summary>Material sprite nhận ánh sáng 2D (đêm thì tuyết tối theo), thiếu shader thì null = mặc định.</summary>
    private static Material GetLitSpriteMaterial()
    {
        if (_litSprite == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
            if (shader != null)
                _litSprite = new Material(shader) { name = "Snow Sprite-Lit (runtime)" };
        }
        return _litSprite;
    }
}
