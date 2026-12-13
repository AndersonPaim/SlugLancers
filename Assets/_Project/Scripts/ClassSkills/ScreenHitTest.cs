using UnityEngine;

public static class ScreenHitTest
{
    private static readonly Vector3[] Corners = new Vector3[4];

    public static bool SegmentHits(RectTransform target, Vector2 from, Vector2 to)
    {
        Rect rect = GetScreenRect(target);
        Vector2 delta = to - from;
        float enter = 0f;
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

    private static Rect GetScreenRect(RectTransform rect)
    {
        Canvas canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        rect.GetWorldCorners(Corners);
        Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, Corners[0]);
        Vector2 max = RectTransformUtility.WorldToScreenPoint(camera, Corners[2]);

        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
}