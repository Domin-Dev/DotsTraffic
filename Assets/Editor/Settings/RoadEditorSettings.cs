using UnityEngine;
using UnityEngine.XR;


[CreateAssetMenu(fileName = "RoadEditorSettings", menuName = "Traffic/Road Editor Settings")]
public class RoadEditorSettings : ScriptableObject
{
    [Header("Road")]
    public Color SelectedMedianStripColor =  Color.white;
    public Color MedianStripColor = Color.red;
    public Color LaneColor = Color.white;
    [Space]
    public Color ForwardLaneColor = new Color(1,0,1,0.5f);
    public Color SelectedForwardLaneColor =  Color.yellow;
    [Space]
    public Color BackwardLaneColor = new Color(0,0,1,0.5f);
    public Color SelectedBackwardLaneColor =  Color.cyan;
    [Header("Intersection")]
    public HandleStyle IntersectionPointStyle = new HandleStyle(new Color(1,0.92f,0,0.6f),Color.cyan,0.35f);
    [Space]
    public Color IntersectionConnectionColor = new Color(0,1,0,0.5f);
    public Color SelectedIntersectionConnectionColor = Color.cyan;

    [Header("Road Node")]
    public HandleStyle roadNodeStyle = new HandleStyle(Color.blue,Color.cyan,0.4f);
    [Space]
    public Color RoadPointColor = Color.blue;
    public Color SelectedRoadPointColor = Color.cyan;
    [Range(0.15f,2f)] public float RoadPointSize = 0.4f;

    [Header("Handles")]
    public Color[] handleColors = GenerateColors(10,1f,0.8f);
    [Range(0.15f,2f)] public float handleSizeRelativeToRoadPoint = 0.75f;


    [Header("Direction Arrow")]
    [Range(0.15f,2f)] public float DirectionArrowSize = 0.4f;
    [Range(0f,15f)] public float DirectionArrowOffset = 2f;

    [Header("Connection Point")] 
    public HandleStyle ConnectionPointStyle = new HandleStyle(Color.red,Color.cyan,0.2f,HandleType.Cube);
    public HandleStyle OverrideConnectionPointStyle = new HandleStyle(new Color(0.4f,0,0),Color.cyan,0.2f,HandleType.Cube);
    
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
                return IsSelected ? SelectedMedianStripColor : MedianStripColor;
            case CurveType.IntersectionLaneA: 
            case CurveType.IntersectionLaneB: 
                return IsSelected ? SelectedIntersectionConnectionColor : IntersectionConnectionColor;
        }  
        return Color.white;
    }
}