using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SlashTrail : MaskableGraphic
{
    private const float Width = 22f;
    private const float FadeTime = 0.25f;
    private const float PointSpacing = 8f;

    private readonly List<Vector2> _points = new();
    private Camera _camera;
    private float _fadeElapsed = -1f;

    public static SlashTrail Create(Canvas canvas)
    {
        GameObject go = new GameObject("SlashTrail", typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(canvas.transform, false);

        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        UiOnTop.Apply(go);

        SlashTrail trail = go.AddComponent<SlashTrail>();
        if (ColorUtility.TryParseHtmlString("#FF5CC0", out Color color)) trail.color = color;
        trail._camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        trail.raycastTarget = false;
        return trail;
    }

    public void AddPoint(Vector2 screenPosition)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPosition, _camera, out Vector2 local)) return;
        if (_points.Count > 0 && Vector2.Distance(_points[^1], local) < PointSpacing) return;

        _points.Add(local);
        SetVerticesDirty();
    }

    public void Release()
    {
        if (_fadeElapsed < 0f) _fadeElapsed = 0f;
        
    }

    private void Update()
    {
        if (_fadeElapsed < 0f) return;

        _fadeElapsed += Time.deltaTime;

        Color faded = color;
        faded.a = 1f - Mathf.Clamp01(_fadeElapsed / FadeTime);
        color = faded;

        if (_fadeElapsed >= FadeTime) Destroy(gameObject);
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (_points.Count < 2) return;

        for (int i = 0; i < _points.Count; i++)
        {
            Vector2 previous = _points[Mathf.Max(i - 1, 0)];
            Vector2 next = _points[Mathf.Min(i + 1, _points.Count - 1)];
            Vector2 direction = (next - previous).normalized;
            Vector2 normal = new Vector2(-direction.y, direction.x);

            float t = i / (float)(_points.Count - 1);
            float halfWidth = Width * 0.5f * Mathf.Sin(Mathf.Lerp(0.05f, 0.95f, t) * Mathf.PI);

            vh.AddVert(_points[i] + normal * halfWidth, color, Vector2.zero);
            vh.AddVert(_points[i] - normal * halfWidth, color, Vector2.zero);

            if (i == 0) continue;

            int v = i * 2;
            vh.AddTriangle(v - 2, v, v - 1);
            vh.AddTriangle(v - 1, v, v + 1);
        }
    }
}