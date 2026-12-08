using UnityEngine;

namespace SheepCircle
{
    /// <summary>
    /// A light, particle-free weather layer: copies of one sprite drift across the
    /// camera's view and wrap round its edges. Falling snow drifts down; fireflies
    /// wander and twinkle.
    /// </summary>
    public class DriftingSprites : MonoBehaviour
    {
        [SerializeField] Sprite sprite;
        [SerializeField] int count = 60;
        [SerializeField] Vector2 sizeRange = new Vector2(0.06f, 0.14f);
        [Tooltip("Base drift in world units per second.")]
        [SerializeField] Vector2 velocity = new Vector2(0.15f, -0.6f);
        [Tooltip("Random spread added to each flake's drift.")]
        [SerializeField] float jitter = 0.25f;
        [Tooltip("Side-to-side sway, world units.")]
        [SerializeField] float sway = 0.25f;
        [Tooltip("0 keeps alpha steady; 1 fades each copy fully in and out.")]
        [Range(0f, 1f)] [SerializeField] float twinkle;
        [SerializeField] Color colour = Color.white;
        [SerializeField] int sortingOrder = 40;

        Transform[] items;
        SpriteRenderer[] renderers;
        Vector2[] drift;
        float[] phase;
        Camera cam;

        void OnEnable()
        {
            cam = Camera.main;
            if (items == null) Spawn();
        }

        void Spawn()
        {
            items = new Transform[count];
            renderers = new SpriteRenderer[count];
            drift = new Vector2[count];
            phase = new float[count];
            Rect view = View();

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("p" + i);
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(
                    Random.Range(view.xMin, view.xMax), Random.Range(view.yMin, view.yMax), 0f);
                go.transform.localScale = Vector3.one * Random.Range(sizeRange.x, sizeRange.y);

                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = sprite;
                r.color = colour;
                r.sortingOrder = sortingOrder;

                items[i] = go.transform;
                renderers[i] = r;
                drift[i] = velocity + Random.insideUnitCircle * jitter;
                phase[i] = Random.value * Mathf.PI * 2f;
            }
        }

        Rect View()
        {
            if (cam == null) return new Rect(-5f, -9f, 10f, 18f);
            float h = cam.orthographicSize;
            float w = h * cam.aspect;
            Vector3 c = cam.transform.position;
            return new Rect(c.x - w - 0.5f, c.y - h - 0.5f, w * 2f + 1f, h * 2f + 1f);
        }

        void Update()
        {
            if (items == null) return;
            Rect view = View();
            float t = Time.time;
            float dt = Time.deltaTime;

            for (int i = 0; i < items.Length; i++)
            {
                Vector3 p = items[i].position;
                p.x += (drift[i].x + Mathf.Sin(t * 1.3f + phase[i]) * sway) * dt;
                p.y += drift[i].y * dt;

                if (p.y < view.yMin) p.y = view.yMax;
                else if (p.y > view.yMax) p.y = view.yMin;
                if (p.x < view.xMin) p.x = view.xMax;
                else if (p.x > view.xMax) p.x = view.xMin;
                items[i].position = p;

                if (twinkle > 0f)
                {
                    Color c = colour;
                    c.a *= 1f - twinkle * (0.5f + 0.5f * Mathf.Sin(t * 2.2f + phase[i] * 3f));
                    renderers[i].color = c;
                }
            }
        }
    }
}
