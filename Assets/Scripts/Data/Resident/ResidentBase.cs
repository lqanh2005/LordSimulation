using System.Collections.Generic;
using UnityEngine;

public class ResidentBase : MonoBehaviour
{
    public const string IsWalkingParam = "IsWalking";
    private static readonly int IsWalkingHash = Animator.StringToHash(IsWalkingParam);
    public const string IsBackParam = "IsBack";
    private static readonly int IsBackHash = Animator.StringToHash(IsBackParam);
    private const float FacingThreshold = 0.0005f;
    private const float WalkThreshold = 0.0005f;

    [Header("Visual")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Animation theo nhóm tuổi (Idle/Walk)")]
    [SerializeField] private Animator animator;
    [SerializeField] private RuntimeAnimatorController childController;
    [SerializeField] private RuntimeAnimatorController adultController;
    [Tooltip("Người lớn nữ (Marry); trống thì dùng adultController")]
    [SerializeField] private RuntimeAnimatorController adultFemaleController;
    [SerializeField] private RuntimeAnimatorController elderlyController;
    [Tooltip("Tư thế chết theo nhân vật")]
    [SerializeField] private ResidentArt art;
    [Tooltip("Art gốc quay mặt sang phải? (sprite hiện tại quay sang trái)")]
    [SerializeField] private bool spritesFaceRight;
    [Tooltip("Art quay lưng (clip *_Back) quay sang phải? Mặc định giả định quay lên-trái")]
    [SerializeField] private bool backSpritesFaceRight;
    [Tooltip("Tới nơi / đứng yên thì quay mặt về camera")]
    [SerializeField] private bool faceFrontWhenIdle = true;

    // Khung hình dùng chung (null = chạy Animator riêng)
    private ResidentSpriteClips _clips;
    private bool _animWalking;
    private bool _animBack;
    private float _frameClock;

    private bool _facingBack;
    private bool _facingRight;

    [Tooltip("Index theo ProfessionType: None, Farmer, Miner, Lumberjack, Craftsman, Doctor, Student, Teacher, Guard")]
    [SerializeField] private Sprite[] professionSprites;

    [Header("Màu theo trạng thái sức khỏe")]
    [SerializeField] private Color healthyColor = Color.white;
    [SerializeField] private Color incubatingColor = new Color(1f, 0.9f, 0.5f);
    [SerializeField] private Color infectedColor = new Color(1f, 0.4f, 0.4f);
    [SerializeField] private Color treatedColor = new Color(0.6f, 0.9f, 1f);

    [Header("Scale theo nhóm tuổi")]
    [SerializeField] private float childScale = 1f;
    [SerializeField] private float adultScale = 1f;
    [SerializeField] private float elderlyScale = 1f;

    [Header("Overlay")]
    [SerializeField] private Vector3 overlayOffset = new Vector3(0f, 0.68f, 0f);

    [Header("Icon trạng thái trên đầu (ưu tiên: Bệnh (Flu/Sick) > Cold > Homeless)")]
    [Tooltip("Đang phát bệnh (không sốt)")]
    [SerializeField] private Sprite sickIcon;
    [Tooltip("Đang phát bệnh có triệu chứng sốt")]
    [SerializeField] private Sprite fluIcon;
    [Tooltip("Đang bị lạnh (coldMonths > 0)")]
    [SerializeField] private Sprite coldIcon;
    [Tooltip("Chưa có nhà (assignedHouseID < 0)")]
    [SerializeField] private Sprite homelessIcon;
    [SerializeField] private float statusIconScale = 1f;

    public int DataIndex { get; private set; } = -1;

    public bool IsBound => DataIndex >= 0;

    /// <summary>Sprite thân nhân vật (dùng để click chọn cư dân).</summary>
    public SpriteRenderer BodyRenderer => spriteRenderer;

    private SpriteRenderer _statusIcon;

    // Layer gốc của prefab (nằm trên layer map) — dành cho overlay chữ để luôn đọc được
    private int _overlaySortingLayerId;
    private int _depthOrder = int.MinValue;

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
        if (spriteRenderer != null)
            _overlaySortingLayerId = spriteRenderer.sortingLayerID;
    }

    /// <summary>
    /// Đặt resident vào cùng sorting layer với building/cây và order theo độ sâu isometric,
    /// để vật phía trước che resident và ngược lại.
    /// </summary>
    public void SetDepthSorting(int sortingLayerId, int order)
    {
        if (spriteRenderer == null)
            return;
        if (spriteRenderer.sortingLayerID != sortingLayerId)
            spriteRenderer.sortingLayerID = sortingLayerId;
        if (_depthOrder != order)
        {
            _depthOrder = order;
            spriteRenderer.sortingOrder = order;
        }
        SyncStatusIconSorting();
    }

    /// <summary>
    /// Icon trạng thái đi cùng lớp với thân người: người khuất sau công trình thì icon cũng bị che,
    /// không lơ lửng trên mái. Order cư dân luôn lẻ, công trình chẵn nên không trùng.
    /// </summary>
    private void SyncStatusIconSorting()
    {
        if (_statusIcon == null || spriteRenderer == null)
            return;
        if (_statusIcon.sortingLayerID != spriteRenderer.sortingLayerID)
            _statusIcon.sortingLayerID = spriteRenderer.sortingLayerID;
        if (_statusIcon.sortingOrder != spriteRenderer.sortingOrder)
            _statusIcon.sortingOrder = spriteRenderer.sortingOrder;
    }

    private void Reset()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        animator = GetComponentInChildren<Animator>();
    }

    public void Bind(int dataIndex, in ResidentData data, Vector3 worldPosition)
    {
        DataIndex = dataIndex;
        transform.position = worldPosition;
        ClearPath();
        SetWalking(false);
        _facingBack = false;
        _facingRight = spritesFaceRight;
        SetFacingBack(false);
        ApplyFlip();
        gameObject.SetActive(true);
        SetIndoors(false);   // Visual lấy từ pool có thể còn đang ẩn trong nhà
        if (spriteRenderer != null)
            spriteRenderer.enabled = true;
        SyncFromData(in data);
    }

    public void RebindIndex(int dataIndex)
    {
        DataIndex = dataIndex;
    }

    public void Unbind()
    {
        DataIndex = -1;
        ClearPath();
        gameObject.SetActive(false);
    }

    public void SyncFromManager(ResidentManager manager)
    {
        if (!IsBound || manager == null)
            return;

        SyncFromData(in manager.GetResidentRef(DataIndex));
    }

    public void SyncFromData(in ResidentData data)
    {
        if (!data.isAlive)
        {
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(true);
        ApplyProfessionSprite(data.professionType);
        ApplyHealthTint(data.healthStatus);
        AgeGroupType ageGroup = data.GetAgeGroup();
        _ageGroup = ageGroup;
        _gender = data.gender;
        ApplyAgeAnimation(ageGroup, data.gender);
        ApplyAgeScale(ageGroup);
        ApplyOverlay(in data);

        string fullName = NameDatabase.GetFullName(data.firstNameID, data.lastNameID);
        name = $"Resident_{data.residentID}_{fullName}";
    }

    // ===== Đi theo đường A* =====
    private const float GoalChangeThresholdSqr = 0.0001f;

    private readonly List<Vector3> _path = new List<Vector3>(32);
    private int _pathIndex;
    private Vector3 _pathGoal;
    private bool _hasPath;
    private int _pathGridVersion;
    private bool _pathBlocked;

    public bool HasPath => _hasPath;

    /// <summary>Không có lối (trên đường) tới đích: đứng chờ, tìm lại khi mạng đường đổi.</summary>
    public bool PathBlocked => _hasPath && _pathBlocked;
    public IReadOnlyList<Vector3> PathPoints => _path;
    public int PathIndex => _pathIndex;
    public bool IsMoving => _hasPath && _pathIndex < _path.Count;

    /// <summary>Cần tìm đường mới khi đích đổi, hoặc lưới đổi trong lúc đang đi.</summary>
    public bool NeedsPath(Vector3 goal, int gridVersion)
    {
        if (!_hasPath)
            return true;
        if ((goal - _pathGoal).sqrMagnitude > GoalChangeThresholdSqr)
            return true;
        return (IsMoving || _pathBlocked) && gridVersion != _pathGridVersion;
    }

    /// <summary>Gán đường đi mới (waypoint world, phần tử cuối là đích chính xác).</summary>
    public void SetPath(List<Vector3> waypoints, Vector3 goal, int gridVersion, bool blocked = false)
    {
        _pathBlocked = blocked;
        _path.Clear();
        _path.AddRange(waypoints);
        _pathIndex = 0;
        _pathGoal = goal;
        _pathGridVersion = gridVersion;
        _hasPath = true;

        // Bỏ waypoint đầu nếu đang đứng sát nó (ô xuất phát)
        if (_path.Count > 1)
        {
            Vector3 first = _path[0];
            first.z = 0f;
            Vector3 pos = transform.position;
            pos.z = 0f;
            if ((first - pos).sqrMagnitude < 0.04f)
                _pathIndex = 1;
        }
    }

    public void ClearPath()
    {
        _path.Clear();
        _pathIndex = 0;
        _hasPath = false;
        _pathBlocked = false;
    }

    /// <summary>Di chuyển dọc waypoint với quãng đường <paramref name="step"/> trong frame này.</summary>
    public void TickPath(float step)
    {
        Vector3 start = transform.position;
        Vector3 current = start;
        current.z = 0f;

        float remaining = step;
        while (remaining > 0f && _pathIndex < _path.Count)
        {
            Vector3 target = _path[_pathIndex];
            target.z = 0f;
            float dist = Vector3.Distance(current, target);
            if (dist <= remaining)
            {
                current = target;
                remaining -= dist;
                _pathIndex++;
            }
            else
            {
                current = Vector3.MoveTowards(current, target, remaining);
                remaining = 0f;
            }
        }

        transform.position = current;

        Vector3 delta = current - start;
        delta.z = 0f;
        bool walking = IsMoving || delta.sqrMagnitude > WalkThreshold * WalkThreshold;
        SetWalking(walking);

        // Hướng mặt: đi lên màn hình → quay lưng; đi xuống → mặt trước;
        // đi ngang thuần giữ hướng cũ để không nhấp nháy. Đứng yên → quay mặt trước (tuỳ chọn).
        if (walking)
        {
            if (delta.y > FacingThreshold)
                _facingBack = true;
            else if (delta.y < -FacingThreshold)
                _facingBack = false;
        }
        else if (faceFrontWhenIdle)
        {
            _facingBack = false;
        }
        SetFacingBack(_facingBack);
        TickAnimation(Time.deltaTime);

        if (delta.x > FacingThreshold)
            _facingRight = true;
        else if (delta.x < -FacingThreshold)
            _facingRight = false;

        if (spriteRenderer == null)
            return;

        ApplyFlip();
    }

    private void ApplyFlip()
    {
        if (spriteRenderer == null)
            return;

        bool artFacesRight = _facingBack ? backSpritesFaceRight : spritesFaceRight;
        spriteRenderer.flipX = _facingRight != artFacesRight;
    }

    private void TickAnimation(float dt)
    {
        if (_clips == null || spriteRenderer == null)
            return;

        ref readonly ResidentSpriteClips.Clip clip = ref _clips.Get(_animWalking, _animBack);
        if (!clip.IsValid)
            return;

        _frameClock += dt * clip.framesPerSecond;
        if (_frameClock >= 840f)     // chia hết cho mọi số khung thường dùng
            _frameClock -= 840f;
        Sprite sprite = clip.frames[(int)_frameClock % clip.frames.Length];
        if (spriteRenderer.sprite != sprite)
            spriteRenderer.sprite = sprite;
    }

    private void SetWalking(bool walking)
    {
        if (_clips != null)
        {
            if (_animWalking != walking)
            {
                _animWalking = walking;
                _frameClock = 0f;
            }
            return;
        }
        if (animator == null || animator.runtimeAnimatorController == null)
            return;

        if (animator.GetBool(IsWalkingHash) != walking)
            animator.SetBool(IsWalkingHash, walking);
    }

    private void SetFacingBack(bool back)
    {
        if (_clips != null)
        {
            _animBack = back;
            return;
        }
        if (animator == null || animator.runtimeAnimatorController == null)
            return;

        if (animator.GetBool(IsBackHash) != back)
            animator.SetBool(IsBackHash, back);
    }

    private void ApplyAgeAnimation(AgeGroupType ageGroup, GenderType gender)
    {
        if (animator == null)
            return;

        RuntimeAnimatorController controller = ageGroup switch
        {
            AgeGroupType.Child => childController,
            AgeGroupType.Elderly => elderlyController,
            _ => gender == GenderType.Female && adultFemaleController != null ? adultFemaleController : adultController
        };

        if (controller != null && animator.runtimeAnimatorController != controller)
            animator.runtimeAnimatorController = controller;

        _clips = ResidentSpriteClips.For(animator.runtimeAnimatorController);
        animator.enabled = _clips == null;
        TickAnimation(0f);
    }

    private void ApplyProfessionSprite(ProfessionType profession)
    {
        if (spriteRenderer == null || professionSprites == null || professionSprites.Length == 0)
            return;
        // Animator ghi đè sprite mỗi frame -> sprite nghề chỉ dùng khi không có animation
        if (animator != null && animator.runtimeAnimatorController != null)
            return;

        int index = (int)profession;
        if ((uint)index >= (uint)professionSprites.Length)
            return;

        Sprite sprite = professionSprites[index];
        if (sprite != null)
            spriteRenderer.sprite = sprite;
    }

    private void ApplyHealthTint(HealthStatus status)
    {
        if (spriteRenderer == null)
            return;

        spriteRenderer.color = status switch
        {
            HealthStatus.Incubating => incubatingColor,
            HealthStatus.ActiveInfected => infectedColor,
            HealthStatus.Treated => treatedColor,
            _ => healthyColor
        };
    }

    private void ApplyAgeScale(AgeGroupType ageGroup)
    {
        float scale = ageGroup switch
        {
            AgeGroupType.Child => childScale,
            AgeGroupType.Elderly => elderlyScale,
            _ => adultScale
        };

        transform.localScale = Vector3.one * scale;
    }

    // ===== Chết: nằm lại tại chỗ với một tư thế chết ngẫu nhiên =====
    private AgeGroupType _ageGroup;
    private GenderType _gender;

    /// <summary>
    /// Tách khỏi dữ liệu cư dân và nằm lại thành xác (tư thế chết ngẫu nhiên của nhân vật).
    /// False nếu nhân vật không có tư thế chết (khi đó gọi Unbind như cũ).
    /// </summary>
    public bool BecomeCorpse()
    {
        Sprite pose = art != null ? art.For(_ageGroup, _gender).RandomDie() : null;
        if (pose == null || spriteRenderer == null)
            return false;

        DataIndex = -1;
        gameObject.SetActive(true);
        ClearPath();
        _clips = null;
        if (animator != null)
            animator.enabled = false;
        SetIndoors(false);   // Chết trong nhà vẫn để lại xác ở cửa
        spriteRenderer.enabled = true;
        spriteRenderer.sprite = pose;
        spriteRenderer.flipX = Random.value < 0.5f;
        spriteRenderer.color = healthyColor;
        if (_statusIcon != null)
            _statusIcon.enabled = false;
        _hasStatusIcon = false;
        name = "Corpse_" + name;
        return true;
    }

    /// <summary>Mờ dần trước khi xác được dọn.</summary>
    public void SetCorpseAlpha(float alpha)
    {
        if (spriteRenderer == null)
            return;
        Color c = spriteRenderer.color;
        c.a = alpha;
        spriteRenderer.color = c;
    }

    // ===== Vào trong nhà (giờ ngủ) =====
    private bool _indoors;

    public bool IsIndoors => _indoors;

    /// <summary>Ẩn thân + icon khi cư dân đã về tới nhà vào giờ ngủ; hiện lại khi ra khỏi nhà.</summary>
    public void SetIndoors(bool indoors)
    {
        if (_indoors == indoors)
            return;

        _indoors = indoors;
        if (spriteRenderer != null)
            spriteRenderer.enabled = !indoors;
        if (_statusIcon != null)
            _statusIcon.enabled = !indoors && _hasStatusIcon;
    }

    private bool _hasStatusIcon;

    private void ApplyOverlay(in ResidentData data)
    {
        Sprite icon = GetStatusIcon(in data);
        _hasStatusIcon = icon != null;
        if (icon == null)
        {
            if (_statusIcon != null && _statusIcon.enabled)
                _statusIcon.enabled = false;
            return;
        }

        // Vẫn cập nhật sprite khi đang trong nhà để lúc ra ngoài hiện đúng trạng thái
        EnsureStatusIcon();
        if (_statusIcon.sprite != icon)
            _statusIcon.sprite = icon;
        bool show = !_indoors;
        if (_statusIcon.enabled != show)
            _statusIcon.enabled = show;
    }

    private Sprite GetStatusIcon(in ResidentData data)
    {
        if (data.healthStatus == HealthStatus.ActiveInfected)
            return data.HasSymptom(SymptomFlags.Fever) && fluIcon != null ? fluIcon : sickIcon;
        if (data.coldMonths > 0)
            return coldIcon;
        if (data.assignedHouseID < 0)
            return homelessIcon;
        return null;
    }

    private void EnsureStatusIcon()
    {
        if (_statusIcon != null)
            return;

        // Overlay chữ tên cũ (nếu còn sót trong prefab/pool) -> bỏ
        Transform oldOverlay = transform.Find("Overlay");
        if (oldOverlay != null)
            Destroy(oldOverlay.gameObject);

        Transform existing = transform.Find("StatusIcon");
        GameObject iconGo;
        if (existing != null)
        {
            iconGo = existing.gameObject;
        }
        else
        {
            iconGo = new GameObject("StatusIcon");
            iconGo.transform.SetParent(transform, false);
        }

        iconGo.transform.localPosition = overlayOffset;
        iconGo.transform.localRotation = Quaternion.identity;
        iconGo.transform.localScale = Vector3.one * statusIconScale;

        _statusIcon = iconGo.GetComponent<SpriteRenderer>();
        if (_statusIcon == null)
        {
            _statusIcon = iconGo.AddComponent<SpriteRenderer>();
            DayNightOverlay.MakeUnlit(_statusIcon);   // Icon không tối theo đêm
        }

        // Lớp vẽ theo thân người (SyncStatusIconSorting); trước lần sắp lớp đầu tiên tạm dùng layer gốc của prefab
        _statusIcon.sortingLayerID = _overlaySortingLayerId;
        _statusIcon.sortingOrder = 20;
        if (_depthOrder != int.MinValue)
            SyncStatusIconSorting();
    }
}
