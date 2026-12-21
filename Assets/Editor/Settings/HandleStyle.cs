using UnityEngine;

[System.Serializable]
public struct HandleStyle
{
    public HandleType HandleType;
    
    [Header("Normal")]
    public Color NormalColor;
    [Range(0.15f,2f)] public float NormalSize;
    
    [Header("Selected")]
    public Color SelectedColor;
    [Range(0.15f,2f)] public float SelectedSize;

    public HandleStyle(Color normalColor,Color selectedColor,float size = 0.4f,HandleType handleType = HandleType.Sphere)
    {
        this.HandleType = handleType;
        this.NormalSize = size;
        this.SelectedSize = size;

        this.NormalColor = normalColor;
        this.SelectedColor = selectedColor;
    }

    public HandleStyle(Color normalColor,Color selectedColor,float normalSize,float selectedSize,HandleType handleType = HandleType.Sphere)
    {
        this.HandleType = handleType;
        this.NormalSize = normalSize;
        this.SelectedSize = selectedSize;

        this.NormalColor = normalColor;
        this.SelectedColor = selectedColor;
    }
}
