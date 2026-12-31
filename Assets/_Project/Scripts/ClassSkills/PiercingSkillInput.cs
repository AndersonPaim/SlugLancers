using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

public class PiercingSkillInput : SkillInput
{
    private const float MinPull = 30f;
    private const float RangePerPull = 3f;
    private const float ArrowSpeed = 2500f;

    private enum State { Idle, Aiming, Flying }

    private readonly List<Combatant> _targets = new();
    private BowVisual _visual;
    private State _state;
    private Vector2 _anchor;
    private Vector2 _direction;
    private float _range;
    private float _travelled;
    private float _scale;
    private bool _doorHit;

    private float MaxDistance => Hero.Hero.classAction.maxDistance;

    public override string Label => "RMB";

    public override void Update(float deltaTime)
    {
        if (_state == State.Flying)
        {
            Fly(deltaTime);
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        Vector2 position = mouse.position.ReadValue();

        if (mouse.rightButton.wasPressedThisFrame) Begin(position);

        if (_state != State.Aiming) return;

        Aim(position);

        if (mouse.rightButton.wasReleasedThisFrame) Shoot();
    }

    public override void Reset()
    {
        _state = State.Idle;
        _doorHit = false;
        _range = 0f;
        _travelled = 0f;
        _targets.Clear();

        if (_visual) Object.Destroy(_visual.gameObject);
        _visual = null;
    }

    public override void Dispose() => Reset();

    private void Begin(Vector2 position)
    {
        Reset();
        Debug.Log("SFX HERE");

        Canvas canvas = Hero.GetComponentInParent<Canvas>();
        if (canvas == null) return;

        _scale = canvas.rootCanvas.scaleFactor;
        _visual = BowVisual.Create(canvas.rootCanvas);
        _anchor = position;
        _direction = Vector2.up;
        _state = State.Aiming;
    }

    private void Aim(Vector2 position)
    {

        Vector2 pull = _anchor - position;
        float length = pull.magnitude / _scale;

        if (pull.sqrMagnitude > 1f) _direction = pull.normalized;
        _range = length < MinPull ? 0f : Mathf.Min(length * RangePerPull, MaxDistance);

        _visual.DrawAim(_visual.ToLocal(_anchor), _direction, length, _range);
    }

    private void Shoot()
    {
        //Eventually might need to detect which weapon is being used and call appropriate SFX
        AudioManager.PlayAudio(SoundEffect.ATTACK_PIERCE_RELEASE);

        if (_range <= 0f)
        {
            Reset();
            return;
        }
        _travelled = 0f;
        _state = State.Flying;
    }

    private void Fly(float deltaTime)
    {
        Debug.Log("SFX HERE");
        float previous = _travelled;
        _travelled = Mathf.Min(_travelled + ArrowSpeed * deltaTime, _range);

        Vector2 from = _anchor + _direction * (previous * _scale);
        Vector2 to = _anchor + _direction * (_travelled * _scale);
        CollectTargets(from, to);

        // Cada flecha dá dano na porta uma única vez.
        if (!_doorHit) _doorHit = CombatManager.Instance.TryHitDoor(from, to, Hero.Hero.classAction);


        _visual.DrawFlight(_visual.ToLocal(to), _direction);

        if (_travelled >= _range) Finish();
    }

    private void Finish()
    {
        _targets.RemoveAll(target => !target.IsAlive);

        Debug.Log($"PIERCING: distância {_range:F0} / {MaxDistance:F0}, TARGETS: {_targets.Count}");
        Complete(new List<Combatant>(_targets));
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