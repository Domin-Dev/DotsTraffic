using UnityEngine;


public class RoadConnection : ConnectionBase
{   
    [SerializeReference] public RoadConnectionSettings settings;
    public bool DefaultSettings => settings == null;
    public RoadConnectionSettings GetSettings(RoadElement parent)
    {
        return DefaultSettings ? parent.Settings : settings;
    }
    public bool CompareSettings(RoadConnectionSettings defaultSettings,RoadConnection roadConnection)
    {
        bool isNull = DefaultSettings;
        bool isNull2 = roadConnection.DefaultSettings;

        if(isNull == isNull2)
        {
            if(isNull)
                return true;
            else
                return settings.Equals(roadConnection.settings);
        }
        else
        {
            if(isNull)
                return defaultSettings.Equals(roadConnection.DefaultSettings);
            else
                return defaultSettings.Equals(settings);
        }
    }
    public RoadConnection(RoadNode nodeA,RoadNode nodeB) : base(nodeA,nodeB){}
    public RoadConnection(RoadNode nodeA, RoadNode nodeB, Vector3 handleA, Vector3 handleB) : base(nodeA,nodeB,handleA,handleB){}
}
