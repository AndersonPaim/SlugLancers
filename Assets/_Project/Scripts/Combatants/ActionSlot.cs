using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ActionSlot : MonoBehaviour
{
    [SerializeField] private Image _cooldownProgress;
    [SerializeField] private Image _actionIcon;
    [SerializeField] private TextMeshProUGUI _inputText;

    public ActionProperties Action;
    public float RemainingTicks { get; private set; }
    public bool IsReady => RemainingTicks <= 0;

    private float _targetFill;
    private float _fillSpeed;
    private Image _background;

    public void Initialize(ActionProperties action, string key, Color actionColor, ActionBg actionBg)
    {
        Action = action;
        _inputText.text = key;
        //_cooldownProgress.color = actionColor; 
        // SET COOLDOWN TO BLACK TO IMPROVE CONTRAST AND CLARITY
        _background = actionBg.Background;

        if (action.icon != null)
        {
            _actionIcon.sprite = action.icon;
        }

        ResetCooldown();
    }

    public void StartCooldown()
    {
        if (CombatManager.Instance.RemoveSkillCooldowns || Action.cooldown <= 0)
        {
            ResetCooldown();
            return;
        }
        
        _background.DOFade(0.3f, 0.1f);
        RemainingTicks = Action.cooldown;
        _cooldownProgress.fillAmount = 1f;
        AnimateTo(RemainingTicks - 1f);
    }

    public void ResetCooldown()
    {
        RemainingTicks = 0f;
        _targetFill = 0f;
        _cooldownProgress.fillAmount = 0f;
        _background.DOFade(1, 0.1f);
    }

    public void Tick(float speed = 1f)
    {
        if (RemainingTicks <= 0) return;

        RemainingTicks -= speed;

        if (RemainingTicks <= 0) ResetCooldown();
        else AnimateTo(RemainingTicks - speed);
    }

    private void Update()
    {
        _cooldownProgress.fillAmount = Mathf.MoveTowards(
            _cooldownProgress.fillAmount, _targetFill, _fillSpeed * Time.deltaTime);
    }

    // Leva a barra até o valor do próximo tick, no tempo de um tick.
    private void AnimateTo(float ticks)
    {
        _targetFill = Mathf.Clamp01(ticks / Action.cooldown);
        _fillSpeed = Mathf.Abs(_cooldownProgress.fillAmount - _targetFill) / CombatManager.Instance.TickDuration;
    }
}