using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class CombatManager : MonoBehaviour
{
    public static CombatManager Instance { get; private set; }

    [SerializeField] private float _tickDuration = 1f; //duração do tick em segundos
    [SerializeField] private List<int> _ismPool = new();
    [SerializeField] private List<int> _enemiesAtkPriority = new();
    [SerializeField] private List<EnemyProperties> _enemies = new();
    [SerializeField] private List<HeroProperties> _heroes = new();
    [SerializeField] private HeroCombatant _heroPrefab;
    [SerializeField] private Transform _heroesPosition;
    [SerializeField] private Transform _enemiesPosition;

    [Header("Enemy Formation")]
    [SerializeField] private float _enemyGap = 50f;

    [Header("Combat values")]
    [SerializeField] private float _critMultiplier = 2f;

    [Header("Floating Text")]
    [SerializeField] private Color _damageColor;
    [SerializeField] private Color _healColor;
    [SerializeField] private Color _criticalColor;
    [SerializeField] private float _floatingFontSize = 36f;
    [SerializeField] private float _floatingLifetime = 1f;
    [SerializeField] private float _floatingRiseSpeed = 60f;
    [SerializeField] private float _floatingRandomOffsetX = 20f;

    public Action OnTick;
    public Action OnCombatStarted;
    public Action OnCombatStopped;

    [HideInInspector] public Combatant SelectedCombatant;

    public bool InCombat => _inCombat;
    public IReadOnlyList<Combatant> Heroes => _heroesCombatants;
    public IReadOnlyList<Combatant> Enemies => _enemyCombatants;
    public IReadOnlyList<int> EnemiesAtkPriority => _enemiesAtkPriority;


    private readonly List<Combatant> _heroesCombatants = new();
    private readonly List<Combatant> _enemyCombatants = new();
    private readonly List<Combatant> _targets = new();

    private bool _inCombat;
    private Coroutine _tickRoutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        StartCombat();
    }

    private void OnDisable()
    {
        StopCombat();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void StartCombat()
    {
        if (_inCombat) return;

        int heroIndex = 0;

        foreach (HeroProperties hero in _heroes)
        {
            HeroCombatant combatant = Instantiate(_heroPrefab, _heroesPosition);
            combatant.Initialize(hero, heroIndex);
            _heroesCombatants.Add(combatant);

            heroIndex++;
        }

        foreach (EnemyProperties enemy in _enemies)
        {
            if (!TryGetFreeOffset(out int tickOffset))
            {
                break;
            }

            EnemyCombatant combatant = Instantiate(enemy.visualPrefab, _enemiesPosition);
            combatant.Initialize(enemy, heroIndex, tickOffset);
            _enemyCombatants.Add(combatant);
        }

        ArrangeEnemies();

        _inCombat = true;
        _tickRoutine = StartCoroutine(TickLoop());
        OnCombatStarted?.Invoke();
    }

    public void ArrangeEnemies()
    {
        if (_enemyCombatants.Count == 0) return;

        Canvas.ForceUpdateCanvases();

        List<Bounds> bounds = new();
        float totalWidth = _enemyGap * (_enemyCombatants.Count - 1);

        foreach (Combatant combatant in _enemyCombatants)
        {
            EnemyCombatant enemy = (EnemyCombatant)combatant;
            Bounds area = RectTransformUtility.CalculateRelativeRectTransformBounds(_enemiesPosition, enemy.HitArea);

            bounds.Add(area);
            totalWidth += area.size.x;
        }

        float center = _enemiesPosition is RectTransform container ? container.rect.center.x : 0f;
        float left = center - totalWidth / 2f;

        for (int i = 0; i < _enemyCombatants.Count; i++)
        {
            float offset = left + bounds[i].size.x / 2f - bounds[i].center.x;
            _enemyCombatants[i].transform.localPosition += Vector3.right * offset;

            left += bounds[i].size.x + _enemyGap;
        }
    }

    public void StopCombat()
    {
        if (!_inCombat && _tickRoutine == null) return;

        _inCombat = false;

        if (_tickRoutine != null)
        {
            StopCoroutine(_tickRoutine);
            _tickRoutine = null;
        }

        OnCombatStopped?.Invoke();
    }

    private IEnumerator TickLoop()
    {
        WaitForSeconds wait = new WaitForSeconds(_tickDuration);

        while (_inCombat)
        {
            yield return wait;

            if (!_inCombat) yield break;

            OnTick?.Invoke();
        }
    }

    public bool TryGetFreeOffset(out int offset)
    {
        List<int> freeOffset = new();

        foreach (int number in _ismPool)
        {
            if (!IsOffsetInUse(number)) freeOffset.Add(number);
        }

        if (freeOffset.Count == 0)
        {
            offset = 0;
            return false;
        }

        offset = freeOffset[UnityEngine.Random.Range(0, freeOffset.Count)];
        return true;
    }

    private bool IsOffsetInUse(int number)
    {
        foreach (Combatant combatant in _enemyCombatants)
        {
            if (combatant is EnemyCombatant enemy && enemy.IsAlive && enemy.TickOffset == number)
                return true;
        }

        return false;
    }

    /*private void HandleCombatantDied(Combatant dead)
    {
        if (!_inCombat) return;
        if (!AnyAlive(_enemyCombatants));
        else if (!AnyAlive(_heroes));
    }*/

    private static bool AnyAlive(List<Combatant> list)
    {
        foreach (Combatant combatant in list)
        {
            if (combatant.IsAlive) return true;
        }

        return false;
    }

    public bool TryExecuteAction(ActionProperties action, Combatant source, List<Combatant> targets)
    {
        if (!_inCombat) return false;
        
        if (action.damage > 0 && SelectedCombatant != null && source.GetComponent<HeroCombatant>())
        {
            if (action.damageTypes.Contains(DamageTypes.Healing) && SelectedCombatant.GetComponent<EnemyCombatant>())
                return false; //cant heal enemies
            if (!action.damageTypes.Contains(DamageTypes.Healing) && SelectedCombatant.GetComponent<HeroCombatant>())
                return false; //cant damage allies
        }

        /*if (action.combatTags.Contains(CombatTags.Serrated))
        {
            source.AddEffect(EffectType.Bleeding, 10); //TODO GET STATUS EFFECT DURATION
        }*/

        if (action.damage > 0)
        {
            if (targets.Count == 0) return false;
            Execute(action, source, targets);
        }
        
        foreach (CombatTag tag in action.combatTags)
        {
            tag.OnExecute(action, source, targets);
        }

        return true;
    }

    private void Execute(ActionProperties action, Combatant source, List<Combatant> targets)
    {
        //@Anderson Pensar onde exatamente pegar a posição do mouse nessa cena
        bool isHeal = action.damageTypes.Contains(DamageTypes.Healing);
        foreach (Combatant target in targets)
        {
            if (!target.IsAlive)
            {
                //Verificar se o ataque não é multihit
                //Adicionar VFX de ataque aqui
                continue;
            } 


            if (!isHeal && target.OnIncomingHit()) continue; // aparado: sem dano nem texto

            int hpBefore = target.CurrentHp;
            bool isCrit = false;

            if (isHeal)
            {
                target.Heal(action.damage);
            }
            else
            {
                isCrit = UnityEngine.Random.value * 100f < action.critChance;
                float damage = isCrit ? action.damage * _critMultiplier : action.damage;
                target.TakeDamage(damage, action.damageTypes, isCrit);
            }

            int amount = Mathf.Abs(target.CurrentHp - hpBefore);

            if (isHeal && amount == 0) continue;
            SpawnFloatingText(target, amount, isHeal, isCrit);
        }
    }

    //TEMPORARY DAMAGE FEEDBACK
    private void SpawnFloatingText(Combatant target, int amount, bool isHeal, bool isCrit)
    {
        string label = isHeal ? $"+{amount}" : amount.ToString();
        Color color = isHeal ? _healColor : isCrit ? _criticalColor : _damageColor;

        SpawnFloatingText(target, label, color);
    }

    public void SpawnFloatingText(Combatant target, string label, Color color)
    {
        Canvas canvas = target.GetComponentInParent<Canvas>();
        if (canvas == null) return;

        Canvas root = canvas.rootCanvas;
        GameObject go = new GameObject("FloatingText", typeof(RectTransform));
        go.transform.SetParent(root.transform, false);
        RectTransform rect = (RectTransform)go.transform;
        rect.sizeDelta = new Vector2(200f, 60f);
        rect.position = target.transform.position;
        rect.anchoredPosition += Vector2.right * UnityEngine.Random.Range(-_floatingRandomOffsetX, _floatingRandomOffsetX);
        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        text.text = label;
        text.fontSize = _floatingFontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = color;
        text.raycastTarget = false;
        Destroy(go, _floatingLifetime + 0.1f);

        StartCoroutine(AnimateFloatingText(rect, text));
    }
    private IEnumerator AnimateFloatingText(RectTransform rect, TextMeshProUGUI text)
    {
        Color baseColor = text.color;
        float elapsed = 0f;

        while (elapsed < _floatingLifetime)
        {
            if (rect == null) yield break;
            elapsed += Time.deltaTime;
            rect.anchoredPosition += Vector2.up * (_floatingRiseSpeed * Time.deltaTime);
            float t = elapsed / _floatingLifetime;
            float alpha = t < 0.5f ? 1f : 1f - (t - 0.5f) * 2f;
            text.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
            yield return null;
        }

        if (rect != null) Destroy(rect.gameObject);
    }
}