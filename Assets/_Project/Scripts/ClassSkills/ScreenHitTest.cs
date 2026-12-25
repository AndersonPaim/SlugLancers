using UnityEngine;

public static class ScreenHitTest
{
    public static bool SegmentHits(Combatant target, Vector2 from, Vector2 to)
    {
        Camera camera = Camera.main;
        SpriteRenderer[] renderers = target.GetComponentsInChildren<SpriteRenderer>();

        if (renderers.Length == 0)
        {
            Debug.LogWarning($"{target.name} não tem SpriteRenderer nos filhos", target);
            return false;
        }

        foreach (SpriteRenderer renderer in renderers)
        {
            if (!renderer.enabled || renderer.sprite == null) continue;

            Bounds bounds = renderer.bounds;
            Vector2 a = camera.WorldToScreenPoint(bounds.min);
            Vector2 b = camera.WorldToScreenPoint(bounds.max);
            Rect rect = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));

            if (SegmentHitsRect(from, to, rect, out _)) return true;
        }

        return false;
    }

    // enter: em que ponto do segmento (0 a 1) o retângulo é tocado.
    public static bool SegmentHitsRect(Vector2 from, Vector2 to, Rect rect, out float enter)
    {
        Vector2 delta = to - from;
        enter = 0f;
        float exit = 1f;

        for (int axis = 0; axis < 2; axis++)
        {
            if (Mathf.Approximately(delta[axis], 0f))
            {
                if (from[axis] < rect.min[axis] || from[axis] > rect.max[axis]) return false;
                continue;
            }

            float a = (rect.min[axis] - from[axis]) / delta[axis];
            float b = (rect.max[axis] - from[axis]) / delta[axis];
            enter = Mathf.Max(enter, Mathf.Min(a, b));
            exit = Mathf.Min(exit, Mathf.Max(a, b));
        }

        return enter <= exit;
    }
}