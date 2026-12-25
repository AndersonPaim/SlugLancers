using DG.Tweening;
using UnityEngine;

public class Door : MonoBehaviour
{
    [SerializeField] private SpriteRenderer _renderer;
    [SerializeField] private BoxCollider2D _collider;

    private Vector3 _baseScale;
    private Sprite _defaultSprite;

    public DoorProperties Properties { get; private set; }
    public int CurrentHp { get; private set; }
    public bool IsBroken => CurrentHp <= 0;

    public Rect ScreenRect
    {
        get
        {
            Camera camera = Camera.main;
            Bounds bounds = _collider.bounds;
            Vector2 a = camera.WorldToScreenPoint(bounds.min);
            Vector2 b = camera.WorldToScreenPoint(bounds.max);

            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }
    }

    private void Awake()
    {
        _baseScale = transform.localScale;
        _defaultSprite = _renderer.sprite;
    }

    public void Setup(DoorProperties properties)
    {
        Properties = properties;
        CurrentHp = properties.hp;

        transform.DOKill();
        transform.localScale = _baseScale;

        _renderer.DOKill();
        _renderer.color = Color.white;
        _renderer.sprite = properties.image != null ? properties.image : _defaultSprite;
        _renderer.enabled = true;
        _collider.enabled = true;
    }

    // Retorna o dano realmente aplicado.
    public int TakeDamage(float amount)
    {
        if (IsBroken) return 0;

        int dealt = Mathf.Clamp(Mathf.RoundToInt(amount), 1, CurrentHp);
        CurrentHp -= dealt;

        transform.DOComplete();

        if (IsBroken)
        {
            _renderer.DOKill();
            _renderer.enabled = false;
            _collider.enabled = false;
        }
        else
        {
            transform.DOPunchScale(_baseScale * 0.1f, 0.2f);
            _renderer.DOKill();
            _renderer.color = Color.red;
            _renderer.DOColor(Color.white, 0.25f);
        }

        return dealt;
    }
}