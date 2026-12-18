using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BuildOptionView : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text txtName;
    [SerializeField] private TMP_Text txtCost;
    [SerializeField] private Image imgPreview;             // Ảnh công trình (sprite lớn nhất trong prefab)
    [SerializeField] private Color affordableCostColor = new Color32(0x6B, 0x6F, 0x73, 0xFF);
    [SerializeField] private Color missingCostColor = new Color32(0xE5, 0x48, 0x48, 0xFF);

    public BuildingType Type { get; private set; }

    public void Bind(BuildingConfig config, Action<BuildingType> onSelected)
    {
        Type = config.type;

        if (txtName != null)
            txtName.text = string.IsNullOrEmpty(config.displayName) ? config.type.ToString() : config.displayName;

        costLabel = FormatCost(config);
        if (imgPreview != null)
        {
            Sprite preview = GetPreviewSprite(config);
            imgPreview.sprite = preview;
            imgPreview.preserveAspect = true;
            imgPreview.enabled = preview != null;
        }
        if (txtCost != null)
            txtCost.text = costLabel;

        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onSelected?.Invoke(Type));
        }
    }

    private string costLabel;

    public void SetAffordable(bool affordable)
    {
        if (button != null)
            button.interactable = affordable;
        SetPreviewDimmed(!affordable);

        if (txtCost != null)
        {
            // Tutorial: xây miễn phí
            txtCost.text = TutorialState.FreeBuild ? "Miễn phí" : costLabel;
            txtCost.color = affordable ? affordableCostColor : missingCostColor;
        }
    }

    /// <summary>Chưa nghiên cứu: khóa nút và hiển thị công nghệ cần thiết thay cho giá.</summary>
    public void SetLocked(string requiredResearch)
    {
        if (button != null)
            button.interactable = false;
        SetPreviewDimmed(true);

        if (txtCost != null)
        {
            txtCost.text = $"Cần nghiên cứu: {requiredResearch}";
            txtCost.color = missingCostColor;
        }
    }

    private static string FormatCost(BuildingConfig config)
    {
        if (config.costWood <= 0 && config.costGold <= 0)
            return "Miễn phí";

        if (config.costGold <= 0)
            return $"{config.costWood} gỗ";

        if (config.costWood <= 0)
            return $"{config.costGold} vàng";

        return $"{config.costWood} gỗ · {config.costGold} vàng";
    }

    private void SetPreviewDimmed(bool dimmed)
    {
        if (imgPreview != null)
            imgPreview.color = dimmed ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
    }

    /// <summary>Sprite có diện tích lớn nhất trong prefab công trình (thân nhà, không phải ống khói / đèn).</summary>
    private static Sprite GetPreviewSprite(BuildingConfig config)
    {
        if (config == null || config.visualPrefab == null)
            return null;

        Sprite best = null;
        float bestArea = 0f;
        foreach (SpriteRenderer sr in config.visualPrefab.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.sprite == null)
                continue;
            Vector2 size = sr.sprite.rect.size;
            float area = size.x * size.y;
            if (area > bestArea)
            {
                bestArea = area;
                best = sr.sprite;
            }
        }
        return best;
    }
}
