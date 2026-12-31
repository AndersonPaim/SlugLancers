using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[Serializable]
public class RunData
{
    public int FloorsBeaten;
    public int EnemiesSlain;
    public int DamageDealt;
    public int DamageTaken;
}

[Serializable]
public class ClassColors
{
    public DamageTypes DamageTypes;
    public Color ClassColor;
    public Sprite ClassSprite;
}

public class CombatManager : MonoBehaviour
{
    public static CombatManager Instance { get; private set; }

    [SerializeField] private float _tickDuration = 1f;
    [SerializeField] private List<int> _ismPool = new();
    [SerializeField] private List<int> _enemiesAtkPriority = new();
    [SerializeField] private List<EnemiesGroup> _enemies = new();
    [SerializeField] private List<HeroProperties> _heroes = new();
    [SerializeField] private HeroCombatant _heroPrefab;
    [SerializeField] private Transform _heroesPosition;
    [SerializeField] private Transform _enemiesPosition;
    
    [Header("UI")]
    [SerializeField] private List<ClassColors> _classColors = new();

    [Header("Floors")]
    [SerializeField] private FloorTransitionUI _floorTransitionUI;
    [SerializeField] private float _victoryDelay = 1f;
    [SerializeField] private float _transitionDuration = 2f;
    [SerializeField, TextArea] private List<string> _floorDescriptions = new();

    [Header("Doors")]
    [SerializeField] private DoorSelection _doorSelection;
    [SerializeField] private List<DoorProperties> _doorPool = new();
    [SerializeField] private float _doorBreakDelay = 0.8f;
    [SerializeField, Range(0f, 100f)] private float _doorChance = 30f;

    [Header("Defeat")]
    [SerializeField] private ResultsUI _resultsScreen;
    [SerializeField] private GameObject _defeatScreen;
    [SerializeField] private float _defeatDuration = 2f;

    [Header("Enemy Formation")]
    [SerializeField] private float _enemyGap = 50f;

    [Header("Combat values")]
    [SerializeField] private float _critMultiplier = 2f;

    [Header("Floating Text")]
    [SerializeField] private Canvas _floatingCanvas;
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
    public Action<int> OnFloorCleared;

    [HideInInspector] public Combatant SelectedCombatant;

    public bool InCombat => _inCombat;
    public int CurrentFloor => _currentFloor;
    public DoorProperties CurrentDoor { get; private set; }

    // Modificadores da porta escolhida. Sem porta, ou com valor 0, vale o padrão.
    private CombatModifiers Modifiers => CurrentDoor != null ? CurrentDoor.combatModifiers : null;
    public float DamageMultiplier => Modifiers != null && Modifiers.DamageMultiplier > 0f ? Modifiers.DamageMultiplier : 1f;
    public float TickDuration => Modifiers != null && Modifiers.TickDuration > 0f ? Modifiers.TickDuration : _tickDuration;
    public bool RemoveSkillCooldowns => Modifiers != null && Modifiers.RemoveSkillCooldowns;
    public float CritMultiplier => _critMultiplier;
    public bool IsChoosingDoor => _doorSelection != null && _doorSelection.IsChoosing;
    public RunData RunData => _runData;
    public IReadOnlyList<Combatant> Heroes => _heroesCombatants;
    public IReadOnlyList<Combatant> Enemies => _enemyCombatants;
    public IReadOnlyList<int> EnemiesAtkPriority => _enemiesAtkPriority;

    private readonly List<Combatant> _heroesCombatants = new();
    private readonly List<Combatant> _enemyCombatants = new();
    private readonly List<Combatant> _targets = new();
    private readonly List<GameObject> _heroActionObjects = new();

    private bool _inCombat;
    private Coroutine _tickRoutine;
    private Coroutine _transitionRoutine;
    private int _currentFloor = 1;

    private RunData _runData = new();
    private readonly Dictionary<Combatant, int> _lastHp = new();
    private readonly HashSet<Combatant> _slainEnemies = new();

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
        if (_floorTransitionUI != null) _floorTransitionUI.Hide();
        if (_defeatScreen != null) _defeatScreen.SetActive(false);
        if (_resultsScreen != null) _resultsScreen.Hide();
        StartCombat();
    }

    private void LateUpdate()
    {
        UpdateRunData();

        if (!_inCombat) return;

        if (!AnyAlive(_heroesCombatants)) HandleDefeat();
        else if (!AnyAlive(_enemyCombatants)) HandleVictory();
    }

    private void OnDisable()
    {
        if (_transitionRoutine != null)
        {
            StopCoroutine(_transitionRoutine);
            _transitionRoutine = null;
        }

        if (_doorSelection != null) _doorSelection.Hide();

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
        if (_inCombat || _transitionRoutine != null) return;

        if (_heroesCombatants.Count == 0) SpawnHeroes();
        _transitionRoutine = StartCoroutine(FloorRoutine(false));
    }

    public void Restart()
    {
        if (_transitionRoutine != null)
        {
            StopCoroutine(_transitionRoutine);
            _transitionRoutine = null;
        }

        StopCombat();

        if (_floorTransitionUI != null) _floorTransitionUI.Hide();
        if (_defeatScreen != null) _defeatScreen.SetActive(false);
        if (_resultsScreen != null) _resultsScreen.Hide();
        if (_doorSelection != null) _doorSelection.Hide();

        CurrentDoor = null;
        ClearEnemies();
        ClearHeroes();

        _currentFloor = 1;
        _runData = new RunData();

        StartCombat();
    }

    private void ClearHeroes()
    {
        foreach (GameObject actionObject in _heroActionObjects)
        {
            if (actionObject == null) continue;

            actionObject.SetActive(false);
            Destroy(actionObject);
        }

        foreach (Combatant hero in _heroesCombatants)
        {
            if (hero == null) continue;

            hero.gameObject.SetActive(false);
            Destroy(hero.gameObject);
        }

        _heroActionObjects.Clear();
        _heroesCombatants.Clear();
        _lastHp.Clear();
        SelectedCombatant = null;
    }

    private void SpawnHeroes()
    {
        int heroIndex = 0;

        foreach (HeroProperties hero in _heroes)
        {
            HeroCombatant combatant = Instantiate(_heroPrefab, _heroesPosition);
            combatant.Initialize(hero, heroIndex, GetClassColors(hero));
            _heroesCombatants.Add(combatant);
            heroIndex++;
        }
    }

    // As cores vêm sempre do damage type da classAction. Retorna null se não houver na lista.
    private ClassColors GetClassColors(HeroProperties hero)
    {
        if (hero.classAction != null)
        {
            foreach (DamageTypes type in hero.classAction.damageTypes)
            {
                ClassColors match = _classColors.Find(x => x.DamageTypes == type);
                if (match != null) return match;
            }
        }

        Debug.LogWarning($"Sem cor de classe para {hero.name}: nenhum damageType da classAction está em Class Colors.", hero);
        return null;
    }

    private void SpawnEnemies()
    {
        List<EnemyProperties> enemies = _enemies[UnityEngine.Random.Range(0, _enemies.Count)].enemies;
        int enemyIndex = _heroesCombatants.Count;

        foreach (EnemyProperties enemy in enemies)
        {
            if (!TryGetFreeOffset(out int tickOffset))
            {
                break;
            }

            EnemyCombatant combatant = Instantiate(enemy.visualPrefab, _enemiesPosition);
            combatant.Initialize(enemy, enemyIndex, tickOffset);
            _enemyCombatants.Add(combatant);
        }

        ArrangeEnemies();
    }

    private void ClearEnemies()
    {
        if (SelectedCombatant is EnemyCombatant) SelectedCombatant = null;

        foreach (Combatant combatant in _enemyCombatants)
        {
            if (combatant != null) Destroy(combatant.gameObject);
        }

        foreach (Combatant combatant in _enemyCombatants)
        {
            _lastHp.Remove(combatant);
        }

        _slainEnemies.Clear();
        _enemyCombatants.Clear();
        _targets.Clear();
    }

    private void UpdateRunData()
    {
        foreach (Combatant hero in _heroesCombatants)
        {
            _runData.DamageTaken += ConsumeHpLoss(hero);
        }

        foreach (Combatant enemy in _enemyCombatants)
        {
            _runData.DamageDealt += ConsumeHpLoss(enemy);

            if (enemy != null && !enemy.IsAlive && _slainEnemies.Add(enemy))
                _runData.EnemiesSlain++;
        }
    }

    private int ConsumeHpLoss(Combatant combatant)
    {
        if (combatant == null) return 0;

        int hp = Mathf.Max(combatant.CurrentHp, 0);
        int loss = _lastHp.TryGetValue(combatant, out int last) ? Mathf.Max(last - hp, 0) : 0;
        _lastHp[combatant] = hp;

        return loss;
    }

    private void BeginCombat()
    {
        if (_enemyCombatants.Count == 0)
        {
            return;
        }

        UpdateRunData();

        // Zera o que sobrou de cooldown do andar anterior.
        if (RemoveSkillCooldowns) ResetHeroCooldowns();

        _inCombat = true;
        _tickRoutine = StartCoroutine(TickLoop());
        OnCombatStarted?.Invoke();
    }

    private void ResetHeroCooldowns()
    {
        foreach (Combatant combatant in _heroesCombatants)
        {
            if (combatant is not HeroCombatant hero) continue;

            foreach (ActionSlot slot in hero.Slots) slot.ResetCooldown();
        }
    }

    private void HandleVictory()
    {
        StopCombat();
        _runData.FloorsBeaten++;
        OnFloorCleared?.Invoke(_currentFloor);
        _transitionRoutine = StartCoroutine(FloorRoutine(true));
    }

    private void HandleDefeat()
    {
        StopCombat();
        _transitionRoutine = StartCoroutine(DefeatRoutine());
    }

    private IEnumerator DefeatRoutine()
    {
        yield return new WaitForSeconds(_victoryDelay);

        if (_defeatScreen != null)
        {
            _defeatScreen.transform.SetAsLastSibling();
            _defeatScreen.SetActive(true);
        }

        ClearEnemies();

        yield return new WaitForSeconds(_defeatDuration);

        if (_defeatScreen != null) _defeatScreen.SetActive(false);
        if (_resultsScreen != null) _resultsScreen.Show(_runData);
    }

    private IEnumerator FloorRoutine(bool advanceFloor)
    {
        if (advanceFloor)
        {
            yield return new WaitForSeconds(_victoryDelay);
            _currentFloor++;
        }

        if (_floorTransitionUI != null)
        {
            _floorTransitionUI.Show(_currentFloor, GetFloorDescription(_currentFloor));
        }

        if (advanceFloor) ClearEnemies();

        yield return new WaitForSeconds(_transitionDuration);

        if (_floorTransitionUI != null) _floorTransitionUI.Hide();

        // CurrentDoor não é limpo aqui: os modificadores valem até escolher outra porta.
        if (ShouldShowDoors())
        {
            _doorSelection.Show(_doorPool);
            yield return new WaitUntil(() => _doorSelection.HasChosen);

            CurrentDoor = _doorSelection.Chosen;
            yield return new WaitForSeconds(_doorBreakDelay);
            _doorSelection.Hide();
        }

        SpawnEnemies();

        _transitionRoutine = null;
        BeginCombat();
    }

    private bool ShouldShowDoors()
    {
        if (_doorSelection == null || _doorPool.Count == 0) return false;

        return _currentFloor == 1 || UnityEngine.Random.value * 100f < _doorChance;
    }

    private string GetFloorDescription(int floor)
    {
        if (_floorDescriptions.Count == 0) return string.Empty;

        return _floorDescriptions[(floor - 1) % _floorDescriptions.Count];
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
        WaitForSeconds wait = new WaitForSeconds(TickDuration);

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

    private static bool AnyAlive(List<Combatant> list)
    {
        foreach (Combatant combatant in list)
        {
            if (combatant != null && combatant.IsAlive) return true;
        }

        return false;
    }

    public bool TryHitDoor(Vector2 from, Vector2 to, ActionProperties action)
    {
        return _doorSelection != null && _doorSelection.TryHit(from, to, action);
    }

    public bool TryExecuteAction(ActionProperties action, Combatant source, List<Combatant> targets)
    {
        if (!_inCombat) return false;

        if (action.damage > 0 && SelectedCombatant != null && source.GetComponent<HeroCombatant>())
        {
            if (action.damageTypes.Contains(DamageTypes.Healing) && SelectedCombatant.GetComponent<EnemyCombatant>())
                return false;
            if (!action.damageTypes.Contains(DamageTypes.Healing) && SelectedCombatant.GetComponent<HeroCombatant>())
                return false;
        }

        if (action.damage > 0)
        {
            if (targets.Count == 0) return false;
            Execute(action, source, targets);
        }

        Debug.Log("TRY EXECUTE ACTION: " + action.combatTags.Count);

        foreach (CombatTag tag in action.combatTags)
        {
            tag.OnExecute(action, source, targets);
        }

        return true;
    }

    private void Execute(ActionProperties action, Combatant source, List<Combatant> targets)
    {
        bool isHeal = action.damageTypes.Contains(DamageTypes.Healing);

        Breaching breaching = null;
        foreach (CombatTag tag in action.combatTags)
        {
            if (tag is Breaching b) { breaching = b; break; }
        }

        float blockMultiplier = 1f;

        if (!isHeal)
        {
            BlockResult block = source.OnOutgoingHit(breaching != null, out blockMultiplier);

            if (block == BlockResult.PerfectBlock)
            {
                AudioManager.PlayAudio(SoundEffect.PLAYER_DEFENCE);
                SpawnFloatingText(source, "PERFECT BLOCK", Color.darkRed);
                return;
            }

            if (block == BlockResult.Blocked)
            {
                AudioManager.PlayAudio(SoundEffect.PLAYER_DEFENCE);
                SpawnFloatingText(source, "PARTIAL BLOCK", Color.crimson);
            }
        }

        foreach (Combatant target in targets)
        {
            if (!target.IsAlive) continue;

            int hpBefore = target.CurrentHp;
            bool isCrit = false;

            if (isHeal)
            {
                target.Heal(action.damage);
            }
            else
            {
                bool perfect = breaching != null && breaching.IsPerfectBreach(target);
                bool breached = breaching != null && breaching.IsBreaching(target);

                if (perfect) SpawnFloatingText(target, "PERFECT BREACH!", Color.orange);
                else if (breached) SpawnFloatingText(target, "BREACH", Color.yellow);

                isCrit = perfect || UnityEngine.Random.value * 100f < action.critChance;
                float damage = isCrit ? action.damage * _critMultiplier : action.damage;
                damage *= blockMultiplier;
                target.TakeDamage(damage, action.damageTypes, isCrit, breached);
            }

            int amount = Mathf.Abs(target.CurrentHp - hpBefore);

            if (isHeal && amount == 0) continue;
            SpawnFloatingText(target, amount, isHeal, isCrit);
        }
    }

    public void SpawnFloatingText(Component target, int amount, bool isHeal, bool isCrit)
    {
        string label = isHeal ? $"+{amount}" : amount.ToString();
        Color color = isHeal ? _healColor : isCrit ? _criticalColor : _damageColor;

        SpawnFloatingText(target, label, color);
    }

    public void SpawnFloatingText(Component target, string label, Color color)
    {
        Canvas root = ResolveCanvas(target);
        if (root == null) return;

        GameObject go = new GameObject("FloatingText", typeof(RectTransform));
        go.transform.SetParent(root.transform, false);
        RectTransform rect = (RectTransform)go.transform;
        rect.sizeDelta = new Vector2(200f, 60f);
        rect.position = GetFeedbackPosition(target, root);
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

    private Canvas ResolveCanvas(Component target)
    {
        if (_floatingCanvas != null) return _floatingCanvas.rootCanvas;

        Canvas canvas = target.GetComponentInParent<Canvas>();
        if (canvas == null) canvas = target.GetComponentInChildren<Canvas>(true);

        return canvas != null ? canvas.rootCanvas : null;
    }

    private Vector3 GetFeedbackPosition(Component target, Canvas root)
    {
        if (_floatingCanvas == null || target.GetComponentInParent<Canvas>() == _floatingCanvas.rootCanvas)
            return target.transform.position;
        Camera cam = Camera.main;
        Vector3 screen = cam != null ? cam.WorldToScreenPoint(target.transform.position) : target.transform.position;

        if (root.renderMode == RenderMode.ScreenSpaceOverlay) return screen;

        RectTransformUtility.ScreenPointToWorldPointInRectangle(
            (RectTransform)root.transform, screen, root.worldCamera, out Vector3 world);
        return world;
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