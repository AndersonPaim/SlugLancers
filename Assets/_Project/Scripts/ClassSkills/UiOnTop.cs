using UnityEngine;
 
public static class UiOnTop
{
    private const int Order = 1000;
 
    public static void Apply(GameObject go)
    {
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingLayerID = SortingLayer.layers[^1].id;
        canvas.sortingOrder = Order;
    }
}
 