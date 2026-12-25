using System.Collections.Generic;
using UnityEngine;

public class DoorSelection : MonoBehaviour
{
    [SerializeField] private GameObject _panel;
    [SerializeField] private Door[] _doors = new Door[3];
    [SerializeField] private float _armDelay = 0.4f;
    [SerializeField] private float _hitInterval = 0.35f;
    [SerializeField] private bool _debugLog;

    private Door _target;
    private bool _open;
    private float _nextHitTime;
    private float _nextLogTime;

    public bool HasChosen => _target != null && _target.IsBroken;
    public DoorProperties Chosen => HasChosen ? _target.Properties : null;
    public bool IsChoosing => _open && !HasChosen;

    public void Show(IReadOnlyList<DoorProperties> pool)
    {
        _target = null;
        _nextHitTime = Time.time + _armDelay;
        _panel.SetActive(true);

        // Sorteia sem repetir; só repete se o pool tiver menos opções que portas.
        List<DoorProperties> bag = new();

        foreach (Door door in _doors)
        {
            if (bag.Count == 0) bag.AddRange(pool);

            int index = Random.Range(0, bag.Count);
            door.Setup(bag[index]);
            bag.RemoveAt(index);
        }

        _open = true;

        if (_debugLog) Debug.Log("[Portas] fase de escolha aberta");
    }

    public void Hide()
    {
        _open = false;
        _target = null;
        if (_panel != null) _panel.SetActive(false);
    }

    public bool TryHit(Vector2 from, Vector2 to, ActionProperties action)
    {
        if (!IsChoosing || Time.time < _nextHitTime) return false;

        Door hit = FindHit(from, to);
        if (hit == null)
        {
            LogMiss(from, to);
            return false;
        }

        // O primeiro golpe trava a escolha: as outras portas não recebem mais dano.
        if (_target == null) _target = hit;

        _nextHitTime = Time.time + _hitInterval;

        CombatManager combat = CombatManager.Instance;
        bool crit = Random.value * 100f < action.critChance;
        float damage = crit ? action.damage * combat.CritMultiplier : action.damage;

        int dealt = hit.TakeDamage(damage);
        combat.SpawnFloatingText(hit, dealt, false, crit);

        if (_debugLog) Debug.Log($"[Portas] {hit.name} tomou {dealt}, HP {hit.CurrentHp}", hit);

        return true;
    }

    private void LogMiss(Vector2 from, Vector2 to)
    {
        if (!_debugLog || Time.time < _nextLogTime) return;
        _nextLogTime = Time.time + 0.5f;

        string rects = string.Empty;
        foreach (Door door in _doors) rects += $"\n{door.name}: {door.ScreenRect}";

        Debug.Log($"[Portas] errou. Golpe de {from} até {to}. Áreas na tela:{rects}");
    }

    // A primeira porta no caminho do trecho; depois da trava, só a escolhida.
    private Door FindHit(Vector2 from, Vector2 to)
    {
        Door first = null;
        float firstEnter = float.MaxValue;

        foreach (Door door in _doors)
        {
            if (_target != null && door != _target) continue;
            if (!ScreenHitTest.SegmentHitsRect(from, to, door.ScreenRect, out float enter)) continue;
            if (enter >= firstEnter) continue;

            first = door;
            firstEnter = enter;
        }

        return first;
    }
}