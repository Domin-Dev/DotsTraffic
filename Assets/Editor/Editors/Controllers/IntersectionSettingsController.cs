using System;

public class IntersectionSettingsController
{   
    private RoadEditorController controller;
    private RoadElement road;
    private RoadIntersection[] intersections;
    public IntersectionSettingsController(RoadEditorController controller,RoadElement road,RoadIntersection[] intersections)
    {
        this.road = road;
        this.controller = controller;
        this.intersections = intersections;
    }

    public IntersectionType[] GetIntersectionType() => CustomEditorUtility.GetValues(intersections,(x) => x.intersectionType);
    public void SetIntersectionType(IntersectionType newValue) => CustomEditorUtility.SetValue(intersections,(x,y) => x.intersectionType = y,newValue);
    public void SetPriority() => CustomEditorUtility.SetValue(intersections,(x) => x.intersectionTypeBase = new PriorityIntersection());
}