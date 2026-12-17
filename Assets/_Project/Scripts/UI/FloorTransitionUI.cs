using TMPro;
using UnityEngine;

public class FloorTransitionUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _floorText;
    [SerializeField] private TextMeshProUGUI _descriptionText;

    public void Show(int floor, string description)
    {
        _floorText.text = "Floor " + floor;
        _descriptionText.text = description;
        transform.SetAsLastSibling();
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}