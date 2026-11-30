using UnityEngine;
using UnityEngine.UI;

namespace ColorShiftKnight.Gameplay
{
    // One layer of fog: a full-screen picture made of thin vertical strips. The fog fades out towards the middle
    // of the screen, so the board stays clear and only the background gets fog.
    // The noise picture is drawn by code (it is not saved in the scene), so the layer also shows in the Scene view
    // without pressing Play. The layer only drifts while the game is playing.
    public class FogGraphic : MaskableGraphic
    {
        private const int Columns = 48;
        private const int TextureSize = 256;
        private const float ClearUntil = 0.35f;   // 0 = screen middle, 1 = screen edge: no fog before this
        private const float FullFogAt = 0.80f;    // full fog from here to the edge

        public int Seed = 1;
        public float Tiling = 1.4f;               // how many times the picture repeats across the screen
        public Vector2 Speed = new Vector2(0.03f, 0.006f);

        [System.NonSerialized] private Texture2D _texture;
        [System.NonSerialized] private Vector2 _offset;

        public override Texture mainTexture
        {
            get
            {
                if (_texture == null)
                {
                    _texture = MakeFogTexture(Seed);
                }
                return _texture;
            }
        }

        private void Update()
        {
            if (Application.isPlaying == false)
            {
                return;
            }
            _offset.x = Mathf.Repeat(_offset.x + Speed.x * Time.deltaTime, 1f);
            _offset.y = Mathf.Repeat(_offset.y + Speed.y * Time.deltaTime, 1f);
            SetVerticesDirty();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (_texture != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_texture);
                }
                else
                {
                    DestroyImmediate(_texture);
                }
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            float uvHeight = Tiling * 0.5625f;

            for (int i = 0; i <= Columns; i++)
            {
                float t = (float)i / Columns;
                float x = Mathf.Lerp(r.xMin, r.xMax, t);
                float fromMiddle = Mathf.Abs(t * 2f - 1f);
                float fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ClearUntil, FullFogAt, fromMiddle));

                Color32 c = color;
                c.a = (byte)(c.a * fade);
                float u = _offset.x + Tiling * t;
                vh.AddVert(new Vector3(x, r.yMin), c, new Vector2(u, _offset.y));
                vh.AddVert(new Vector3(x, r.yMax), c, new Vector2(u, _offset.y + uvHeight));
            }

            for (int i = 0; i < Columns; i++)
            {
                int a = i * 2;
                vh.AddTriangle(a, a + 1, a + 3);
                vh.AddTriangle(a, a + 3, a + 2);
            }
        }

        // A white picture whose alpha is soft cloud noise. The picture repeats without a visible seam.
        // Noise = 3 layers of random values (4x4, 8x8 and 16x16 points) smoothly blended together.
        private static Texture2D MakeFogTexture(int seed)
        {
            float[] sum = new float[TextureSize * TextureSize];
            System.Random rng = new System.Random(seed);
            int cells = 4;
            float weight = 1f;
            float total = 0f;

            for (int octave = 0; octave < 3; octave++)
            {
                float[] lattice = new float[cells * cells];
                for (int k = 0; k < lattice.Length; k++)
                {
                    lattice[k] = (float)rng.NextDouble();
                }

                for (int y = 0; y < TextureSize; y++)
                {
                    for (int x = 0; x < TextureSize; x++)
                    {
                        float fx = (float)x * cells / TextureSize;
                        float fy = (float)y * cells / TextureSize;
                        int ix = (int)fx;
                        int iy = (int)fy;
                        float tx = Mathf.SmoothStep(0f, 1f, fx - ix);
                        float ty = Mathf.SmoothStep(0f, 1f, fy - iy);
                        int ix2 = (ix + 1) % cells;
                        int iy2 = (iy + 1) % cells;

                        float a = Mathf.Lerp(lattice[iy * cells + ix], lattice[iy * cells + ix2], tx);
                        float b = Mathf.Lerp(lattice[iy2 * cells + ix], lattice[iy2 * cells + ix2], tx);
                        sum[y * TextureSize + x] += Mathf.Lerp(a, b, ty) * weight;
                    }
                }

                total += weight;
                weight *= 0.5f;
                cells *= 2;
            }

            Color32[] pixels = new Color32[TextureSize * TextureSize];
            for (int k = 0; k < pixels.Length; k++)
            {
                float v = sum[k] / total;
                float alpha = Mathf.Clamp01((v - 0.30f) * 2.6f);
                pixels[k] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }

            Texture2D texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Repeat;
            texture.filterMode = FilterMode.Bilinear;
            texture.hideFlags = HideFlags.DontSave;
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }
    }
}
