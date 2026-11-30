using UnityEngine;

namespace ColorShiftKnight.Gameplay
{
    // Slow drifting fog on the sides of the screen (the middle, where the board is, stays clear).
    // It is 3 FogGraphic layers that move at different speeds, so the fog looks deep.
    public class AmbientFog : MonoBehaviour
    {
        public void Build()
        {
            Stretch((RectTransform)transform);

            float[] alphas = { 0.07f, 0.05f, 0.035f };
            float[] tiling = { 0.07f, 0.05f, 0.035f };
            Vector2[] speeds =
            {
                new Vector2(0.030f, 0.006f),
                new Vector2(-0.050f, 0.010f),
                new Vector2(0.070f, -0.008f)
            };

            for (int i = 0; i < 3; i++)
            {
                GameObject go = new GameObject("FogLayer" + i, typeof(RectTransform), typeof(CanvasRenderer));
                RectTransform rt = (RectTransform)go.transform;
                rt.SetParent(transform, false);
                Stretch(rt);

                FogGraphic layer = go.AddComponent<FogGraphic>();
                layer.Seed = i + 1;
                layer.Tiling = tiling[i];
                layer.Speed = speeds[i];
                layer.color = new Color(0.62f, 0.66f, 0.72f, alphas[i]);
                layer.raycastTarget = false;
            }
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
