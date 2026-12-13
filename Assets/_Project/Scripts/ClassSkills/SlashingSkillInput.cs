using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

public class SlashingSkillInput : SkillInput
{
    private const float MinLength = 50f;
    private const float IdleTimeout = 0.2f;
    private const float IdleTolerance = 5f;

    private readonly List<Combatant> _targets = new();
    private readonly Vector3[] _corners = new Vector3[4];
    private SlashTrail _trail;
    private bool _slashing;
    private Vector2 _lastPosition;
    private float _length;
    private float _scale;
    private Vector2 _idleAnchor;
    private float _idleTime;

    private float MaxDistance => Hero.Hero.classAction.maxDistance;

    public override string Label => "LMB";

    public override void Update(float deltaTime)
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        Vector2 position = mouse.position.ReadValue();

        if (mouse.leftButton.wasPressedThisFrame) Begin(position);

        if (!_slashing) return;

        Extend(position);

        if (mouse.leftButton.wasReleasedThisFrame || _length >= MaxDistance || IsIdle(position, deltaTime)) Finish();
    }

    public override void Reset()
    {
        _slashing = false;
        _length = 0f;
        _targets.Clear();

        if (_trail) _trail.Release();
        _trail = null;
    }

    public override void Dispose() => Reset();

    private void Begin(Vector2 position)
    {
        Reset();
        _slashing = true;
        _lastPosition = position;
        _idleAnchor = position;
        _idleTime = 0f;

        _scale = 1f;

        Canvas canvas = Hero.GetComponentInParent<Canvas>();
        if (canvas == null) return;

        _scale = canvas.rootCanvas.scaleFactor;
        _trail = SlashTrail.Create(canvas.rootCanvas);
        _trail.AddPoint(position);
    }

    private bool IsIdle(Vector2 position, float deltaTime)
    {
        if (_length < MinLength) return false;

        if (Vector2.Distance(_idleAnchor, position) / _scale > IdleTolerance)
        {
            _idleAnchor = position;
            _idleTime = 0f;
            return false;
        }

        _idleTime += deltaTime;
        return _idleTime >= IdleTimeout;
    }

    private void Extend(Vector2 position)
    {
        float remaining = MaxDistance - _length;
        if (remaining <= 0f) return;

        float step = Vector2.Distance(_lastPosition, position) / _scale;

        if (step > remaining)
        {
            position = Vector2.Lerp(_lastPosition, position, remaining / step);
            _length = MaxDistance;
        }
        else
        {
            _length += step;
        }

        CollectTargets(_lastPosition, position);
        _lastPosition = position;
        if (_trail) _trail.AddPoint(position);
    }

    private void Finish()
    {
        _targets.RemoveAll(target => !target.IsAlive);

        if (_targets.Count > 0 && _length >= MinLength)
        {
            Complete(new List<Combatant>(_targets));
        }
        else
        {
            Reset();
        }
    }

    private void CollectTargets(Vector2 from, Vector2 to)
    {
        foreach (Combatant combatant in CombatManager.Instance.Enemies)
        {
            if (combatant is not EnemyCombatant enemy || !enemy.IsAlive) continue;
            if (_targets.Contains(enemy)) continue;
            if (!SegmentHitsRect(from, to, GetScreenRect(enemy.HitArea))) continue;

            _targets.Add(enemy);

            enemy.HitArea.DOComplete();
            enemy.HitArea.DOPunchScale(Vector3.one * 0.2f, 0.15f);
        }
    }

    private Rect GetScreenRect(RectTransform rect)
    {
        Canvas canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        rect.GetWorldCorners(_corners);
        Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, _corners[0]);
        Vector2 max = RectTransformUtility.WorldToScreenPoint(camera, _corners[2]);

        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private static bool SegmentHitsRect(Vector2 from, Vector2 to, Rect rect)
    {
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
}