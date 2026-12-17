using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ResultsUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _floorsBeatenText;
    [SerializeField] private TextMeshProUGUI _enemiesSlainText;
    [SerializeField] private TextMeshProUGUI _damageDealtText;
    [SerializeField] private TextMeshProUGUI _damageTakenText;
    [SerializeField] private Button _continueButton;

    private void Awake()
    {
        _continueButton.onClick.AddListener(Restart);
    }

    private void OnDestroy()
    {
        if (_continueButton != null) _continueButton.onClick.RemoveListener(Restart);
    }

    public void Show(RunData data)
    {
        _floorsBeatenText.text = data.FloorsBeaten.ToString();
        _enemiesSlainText.text = data.EnemiesSlain.ToString();
        _damageDealtText.text = data.DamageDealt.ToString();
        _damageTakenText.text = data.DamageTaken.ToString();

        _continueButton.interactable = true;
        transform.SetAsLastSibling();
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void Restart()
    {
        _continueButton.interactable = false;
        CombatManager.Instance.Restart();
    }
}