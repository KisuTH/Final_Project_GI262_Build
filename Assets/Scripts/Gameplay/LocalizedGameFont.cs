using UnityEngine;
using UnityEngine.Localization;

namespace ColorShiftKnight.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UnityEngine.UI.Text))]
    public sealed class LocalizedGameFont : MonoBehaviour
    {
        private UnityEngine.UI.Text label;
        private readonly LocalizedAsset<Font> font = new LocalizedAsset<Font>
        {
            TableReference = GameLocalization.AssetTable,
            TableEntryReference = "UIFont"
        };

        private void Awake()
        {
            label = GetComponent<UnityEngine.UI.Text>();
        }

        private void OnEnable() { font.AssetChanged += Apply; }
        private void OnDisable() { font.AssetChanged -= Apply; }

        private void Apply(Font value)
        {
            if (value == null) return;
            label.font = value;
            // Both localized fonts already contain their intended weight and slant.
            label.fontStyle = FontStyle.Normal;
        }
    }
}
