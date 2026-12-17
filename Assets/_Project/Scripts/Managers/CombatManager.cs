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

public class CombatManager : MonoBehaviour
{
    public static CombatManager Instance { get; private set; }

    [SerializeField] private float _tickDuration = 1f; //duração do tick em segundos
    [SerializeField] private List<int> _ismPool = new();
    [SerializeField] private List<int> _enemiesAtkPriority = new();
    [SerializeField] private List<EnemiesGroup> _enemies = new();
    [SerializeField] private List<HeroProperties> _heroes = new();
    [SerializeField] private List<Transform> _classActionsPos = new();
    [SerializeField] private HeroCombatant _heroPrefab;
    [SerializeField] private Transform _heroesPosition;
    [SerializeField] private Transform _enemiesPosition;

    [Header("Floors")]
    [SerializeField] private FloorTransitionUI _floorTransitionUI;
    [SerializeField] private float _victoryDelay = 1f; //tempo para ver o último golpe
    [SerializeField] private float _transitionDuration = 2f;
    [SerializeField, TextArea] private List<string> _floorDescriptions = new();

    [Header("Defeat")]
    [SerializeField] private ResultsUI _resultsScreen;
    [SerializeField] private GameObject _defeatScreen;
    [SerializeField] private float _defeatDuration = 2f;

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
    public Action<int> OnFloorCleared;

    [HideInInspector] public Combatant SelectedCombatant;

    public bool InCombat => _inCombat;
    public int CurrentFloor => _currentFloor;
    public RunData RunData => _runData;
    public IReadOnlyList<Combatant> Heroes => _heroesCombatants;
    public IReadOnlyList<Combatant> Enemies => _enemyCombatants;
    public IReadOnlyList<int> EnemiesAtkPriority => _enemiesAtkPriority;


    private readonly List<Combatant> _heroesCombatants = new();
    private readonly List<Combatant> _enemyCombatants = new();
    private readonly List<Combatant> _targets = new();
    private readonly List<GameObject> _heroActionObjects = new(); //criados pelos heróis em _classActionsPos

    private bool _inCombat;
    private Coroutine _tickRoutine;
    private Coroutine _transitionRoutine;
    private int _currentFloor = 1;

    private RunData _runData = new();
    private readonly Dictionary<Combatant, int> _lastHp = new(); //HP no último frame
    private readonly HashSet<Combatant> _slainEnemies = new(); //evita contar a mesma morte duas vezes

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

    //LateUpdate pega a morte por qualquer fonte (ataque, tag, efeito) sem alterar a lista durante o OnTick
    private void LateUpdate()
    {
        UpdateRunData(); //antes da vitória, para contar o último golpe

        if (!_inCombat) return;

        //derrota primeiro: se os dois lados morrerem juntos, o jogador perde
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

    //volta pro floor 1 sem recarregar a cena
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

        ClearEnemies();
        ClearHeroes(); //heróis novos = HP, efeitos e cooldowns zerados

        _currentFloor = 1;
        _runData = new RunData();

        StartCombat();
    }

    private void ClearHeroes()
    {
        foreach (GameObject actionObject in _heroActionObjects)
        {
            if (actionObject == null) continue;

            actionObject.SetActive(false); //sai do layout já, o Destroy só acontece no fim do frame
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
            Transform actionsPos = _classActionsPos[heroIndex];
            int childCount = actionsPos.childCount;

            combatant.Initialize(hero, heroIndex, actionsPos);

            //guarda só o que o herói criou, para remover no Restart
            for (int i = childCount; i < actionsPos.childCount; i++)
            {
                _heroActionObjects.Add(actionsPos.GetChild(i).gameObject);
            }

            _heroesCombatants.Add(combatant);

            heroIndex++;
        }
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

    //compara o HP entre frames, assim conta dano de qualquer fonte (ataque, tag, efeito)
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

        int hp = Mathf.Max(combatant.CurrentHp, 0); //overkill não conta
        int loss = _lastHp.TryGetValue(combatant, out int last) ? Mathf.Max(last - hp, 0) : 0;
        _lastHp[combatant] = hp;

        return loss;
    }

    private void BeginCombat()
    {
        //sem inimigos o LateUpdate daria vitória em loop
        if (_enemyCombatants.Count == 0)
        {
            Debug.LogError("Nenhum inimigo criado. Verifique _enemies e _ismPool.", this);
            return;
        }

        UpdateRunData(); //registra o HP inicial de todos

        _inCombat = true;
        _tickRoutine = StartCoroutine(TickLoop());
        OnCombatStarted?.Invoke();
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
        yield return new WaitForSeconds(_victoryDelay); //mesmo tempo para ver o último golpe

        if (_defeatScreen != null)
        {
            _defeatScreen.transform.SetAsLastSibling();
            _defeatScreen.SetActive(true);
        }

        ClearEnemies();

        yield return new WaitForSeconds(_defeatDuration);

        if (_defeatScreen != null) _defeatScreen.SetActive(false);
        if (_resultsScreen != null) _resultsScreen.Show(_runData);

        //_transitionRoutine continua preenchida para StartCombat não reiniciar por trás da tela
    }

    //advanceFloor = false no início do jogo, true após uma vitória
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

        SpawnEnemies(); //só depois que a transição some

        _transitionRoutine = null;
        BeginCombat();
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

    private static bool AnyAlive(List<Combatant> list)
    {
        foreach (Combatant combatant in list)
        {
            if (combatant != null && combatant.IsAlive) return true;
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
                //@Anderson TO-DO: Verificar se o ataque não é multihit
                //Adicionar VFX de ataque do player aqui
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