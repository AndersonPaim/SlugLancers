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
    private SlashTrail _trail;
    private bool _slashing;
    private bool _doorHit;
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
        _doorHit = false;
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

        // Um corte de verdade (não um clique parado) dá dano na porta uma única vez.
        if (!_doorHit && _length >= MinLength)
            _doorHit = CombatManager.Instance.TryHitDoor(_lastPosition, position, Hero.Hero.classAction);

        _lastPosition = position;
        if (_trail) _trail.AddPoint(position);
    }

    private void Finish()
    {
        AudioManager.PlayAudio(SoundEffect.ATTACK_SLASH);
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
            if (!ScreenHitTest.SegmentHits(enemy, from, to)) continue;

            _targets.Add(enemy);

            enemy.transform.DOComplete();
            enemy.transform.DOPunchScale(Vector3.one * 0.2f, 0.15f);
        }
    }
}