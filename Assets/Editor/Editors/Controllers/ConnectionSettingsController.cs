using System;

public class ConnectionSettingsController
{   
    public bool AreOverride {private set; get;}
    public bool IsEmpty {private set; get;}

    private RoadConnectionSettings[] settings;
    private bool SettingsIsNotEmpty => settings != null && settings.Length > 0;
    private RoadElement road;    
    private RoadEditorController controller;

    public ConnectionSettingsController(RoadEditorController controller,RoadElement road,bool areOverride,params RoadConnectionSettings[] settings)
    {
        this.controller = controller;
        this.road = road;
        this.AreOverride = areOverride;
        IsEmpty = settings == null || settings.Length == 0;
        this.settings = IsEmpty ? new []{road.settings} : settings;  
    }
    public void ChangeToOneWayRoad()
    {
        if(SettingsIsNotEmpty)
            controller.RecordAction(road,"One-way",() => { foreach (var item in settings) item.ChangeToOneWayRoad();});
    }
    public void ChangeDirection()
    {
        if(SettingsIsNotEmpty)
            controller.RecordAction(road,"Change Direction",() => { foreach (var item in settings)item.ChangeDirection();});       
    }
    public void Reset()
    {
        if(SettingsIsNotEmpty)
            controller.RecordAction(road,"Reset",() => { foreach (var item in settings) item.Reset();});     
    }
    
    public int[] GetForwardLaneCount() => CustomEditorUtility.GetValues(settings,(x) => x.ForwardLaneCount);
    public void SetForwardLaneCount(int newValue) => CustomEditorUtility.SetValue(settings,(x,y) => x.ForwardLaneCount = y,newValue);
    public int[] GetBackwardLaneCount() => CustomEditorUtility.GetValues(settings,(x) => x.BackwardLaneCount);
    public void SetBackwardLaneCount(int newValue) => CustomEditorUtility.SetValue(settings,(x,y) => x.BackwardLaneCount = y,newValue);
    public float[] GetLaneWidth() => CustomEditorUtility.GetValues(settings,(x) => x.LaneWidth);
    public void SetLaneWidth(float newValue) => CustomEditorUtility.SetValue(settings,(x,y) => x.LaneWidth = y,newValue);
    public float[] GetMedianStripWidth() => CustomEditorUtility.GetValues(settings,(x) => x.MedianStripWidth);
    public void SetMedianStripWidth(float newValue) => CustomEditorUtility.SetValue(settings,(x,y) => x.MedianStripWidth = y,newValue);
    public float[] GetOffset() => CustomEditorUtility.GetValues(settings,(x) => x.Offset);
    public void SetOffset(float newValue) => CustomEditorUtility.SetValue(settings,(x,y) => x.Offset = y,newValue);
}