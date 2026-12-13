using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Arco, mira e flecha desenhados direto no Canvas. Criado por código, não precisa de prefab.</summary>
public class BowVisual : MaskableGraphic
{
    private const float BowHalfHeight = 45f;
    private const float MaxStringPull = 90f;
    private const float ArrowLength = 110f;
    private const float Thickness = 4f;
    private const float CrossSize = 14f;
    private const float DashLength = 12f;

    private readonly List<(Vector2 from, Vector2 to)> _lines = new();
    private Camera _camera;

    public static BowVisual Create(Canvas canvas)
    {
        GameObject go = new GameObject("BowVisual", typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(canvas.transform, false);

        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        BowVisual visual = go.AddComponent<BowVisual>();
        visual._camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        visual.raycastTarget = false;
        return visual;
    }

    public Vector2 ToLocal(Vector2 screenPosition)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPosition, _camera, out Vector2 local);
        return local;
    }

    /// <summary>Arco com a corda puxada, linha tracejada e o alvo.</summary>
    public void DrawAim(Vector2 anchor, Vector2 direction, float pull, float range)
    {
        _lines.Clear();

        Vector2 side = new Vector2(-direction.y, direction.x);
        Vector2 tipA = anchor - direction * 15f + side * BowHalfHeight;
        Vector2 tipB = anchor - direction * 15f - side * BowHalfHeight;
        Vector2 control = anchor + direction * 55f;

        // curva do arco
        const int Steps = 12;
        Vector2 previous = tipA;

        for (int i = 1; i <= Steps; i++)
        {
            float t = i / (float)Steps;
            Vector2 point = Vector2.Lerp(Vector2.Lerp(tipA, control, t), Vector2.Lerp(control, tipB, t), t);
            AddLine(previous, point);
            previous = point;
        }

        // corda e flecha
        Vector2 nock = anchor - direction * (15f + Mathf.Min(pull, MaxStringPull));
        AddLine(tipA, nock);
        AddLine(nock, tipB);
        AddArrow(nock + direction * ArrowLength, direction);

        // tracejado da ponta da flecha até o alvo
        Vector2 target = anchor + direction * range;
        float start = Vector2.Dot(nock + direction * ArrowLength - anchor, direction) + DashLength;

        for (float d = start; d < range - CrossSize; d += DashLength * 3f)
        {
            AddLine(anchor + direction * d, anchor + direction * Mathf.Min(d + DashLength, range));
        }

        AddLine(target + Vector2.left * CrossSize, target + Vector2.right * CrossSize);
        AddLine(target + Vector2.down * CrossSize, target + Vector2.up * CrossSize);

        SetVerticesDirty();
    }

    /// <summary>Só a flecha voando.</summary>
    public void DrawFlight(Vector2 tip, Vector2 direction)
    {
        _lines.Clear();
        AddArrow(tip, direction);
        SetVerticesDirty();
    }

    private void AddArrow(Vector2 tip, Vector2 direction)
    {
        Vector2 side = new Vector2(-direction.y, direction.x);

        AddLine(tip - direction * ArrowLength, tip);
        AddLine(tip, tip - direction * 18f + side * 10f);
        AddLine(tip, tip - direction * 18f - side * 10f);
    }

    private void AddLine(Vector2 from, Vector2 to) => _lines.Add((from, to));

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        foreach ((Vector2 from, Vector2 to) in _lines)
        {
            Vector2 direction = (to - from).normalized;
            Vector2 offset = new Vector2(-direction.y, direction.x) * (Thickness * 0.5f);
            int v = vh.currentVertCount;

            vh.AddVert(from + offset, color, Vector2.zero);
            vh.AddVert(to + offset, color, Vector2.zero);
            vh.AddVert(to - offset, color, Vector2.zero);
            vh.AddVert(from - offset, color, Vector2.zero);

            vh.AddTriangle(v, v + 1, v + 2);
            vh.AddTriangle(v, v + 2, v + 3);
        }
    }
}