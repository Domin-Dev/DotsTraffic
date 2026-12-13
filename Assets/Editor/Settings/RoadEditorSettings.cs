using UnityEngine;


[CreateAssetMenu(fileName = "RoadEditorSettings", menuName = "Traffic/Road Editor Settings")]
public class RoadEditorSettings : ScriptableObject
{
    [Header("Road")]
    public Color MedianStripColor = Color.red;
    public Color LaneColor = Color.white;
    public Color IntersectionConnectionColor = Color.green;
    [Space]
    public Color ForwardLaneColor = Color.magenta;
    public Color SelectedForwardLaneColor =  Color.red;
    public Color BackwardLaneColor =  Color.cyan;
    public Color SelectedBackwardLaneColor =  Color.green;

    [Header("Road Point")]
    public Color RoadPointColor = Color.blue;
    public Color SelectedRoadPointColor = Color.cyan;
    [Range(0.15f,2f)] public float RoadPointSize = 0.4f;

    [Header("Direction Arrow")]
    [Range(0.15f,2f)] public float DirectionArrowSize = 0.4f;
    [Range(0f,15f)] public float DirectionArrowOffset = 2f;

    [Header("Connection Point")]
    public Color OverrideConnectionPointColor = new Color(0.4f,0,0);
    public Color ConnectionPointColor = Color.red;
    public Color SelectedConnectionPointColor = Color.magenta;
    [Range(0.1f,2f)] public float ConnectionPointSize = 0.2f;
    [Header("Handles")]
    public Color[] handleColors = GenerateColors(10,1f,0.8f);
    public Color HandleLineColor = Color.white;
    [Range(0.15f,2f)] public float handleSizeRelativeToRoadPoint = 0.75f;


    #if UNITY_EDITOR
        public static RoadEditorSettings Load() {
            string[] guids = UnityEditor.AssetDatabase.FindAssets("t:RoadEditorSettings");
            if (guids.Length == 0)
            {
                Debug.LogWarning("Road editor settings not found - default settings will be used");
                return ScriptableObject.CreateInstance<RoadEditorSettings>();
            }
            else
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
                return UnityEditor.AssetDatabase.LoadAssetAtPath<RoadEditorSettings>(path);
            }
        }
    #endif

    public static Color[] GenerateColors(int count,float saturation,float brightness)
    {
        Color[] colors = new Color[count];
        for (int i = 0; i < count; i++)
            colors[i] = Color.HSVToRGB((float)i/count,saturation,brightness);
        return colors;
    }
    public Color NextHandleColor(int index) => handleColors[index % handleColors.Length];
    public Color GetColor(CurveType curveType,bool IsSelected)
    {
        switch(curveType)
        {
            case CurveType.BackwardLane:
                return IsSelected ? SelectedBackwardLaneColor : BackwardLaneColor;
            case CurveType.ForwardLane:
                return IsSelected ? SelectedForwardLaneColor : ForwardLaneColor;
            case CurveType.MedianStrip:
                return MedianStripColor;
            case CurveType.IntersectionLane: 
                return IntersectionConnectionColor;
        }  
        return Color.white;
    }
}