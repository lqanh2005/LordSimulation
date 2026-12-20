#if UNITY_INCLUDE_TESTS && UNITY_EDITOR
using System.Linq;
using NUnit.Framework;
using UnityEditor;

// ===== Popup phải nằm trong danh sách nạp trước: WebGL không nạp đồng bộ được, sót một popup là bản web lỗi khi mở nó =====
public class PopupPreloadTests
{
    [Test]
    public void MoiPopup_CoTrongDanhSachNapTruoc()
    {
        var all = TypeCache.GetTypesDerivedFrom<BasePopup>().Where(t => !t.IsAbstract).ToList();
        CollectionAssert.IsNotEmpty(all);
        CollectionAssert.AreEquivalent(all, PopupManager.AllTypes);
    }
}
#endif
