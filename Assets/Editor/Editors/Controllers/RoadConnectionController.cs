

using System.Collections.Generic;
using System.Linq;
using UnityEditor;

public class RoadConnectionController
{
    public bool HaveMixedValue {private set; get;}
    public bool AreOverride{private set; get;}
    private RoadElement road;    
    private RoadEditorController controller;
    private IEnumerable<RoadConnection> connections;

    public RoadConnectionController(RoadEditorController controller,RoadElement road,IEnumerable<RoadConnection> connections,bool areOverride)
    {
        this.controller = controller;
        this.road = road;
        this.connections = connections;
        this.AreOverride = areOverride;
        if(connections != null)
           HaveMixedValue = connections.Any(x => (x.settings == null) == areOverride);
    }
    public void ToggleOverride(bool toggle)
    {
        if(toggle && !HaveMixedValue)
        {
            foreach(var item in connections)
                if(item.settings == null) item.settings = new RoadConnectionSettings(road.settings);
        }
        else
            foreach(var item in connections)
                item.settings = null;
        AreOverride = toggle;
        EditorUtility.SetDirty(road);
    }
    public ConnectionSettingsController GetConnectionSettingsController()
    {
        return new ConnectionSettingsController(controller,road,AreOverride,
        connections.Where(x => x.settings != null).Select(x => x.settings).ToArray());
    }
}
