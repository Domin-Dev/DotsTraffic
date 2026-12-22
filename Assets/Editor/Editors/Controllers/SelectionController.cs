
using System.Collections.Generic;
using System.Linq;
using UnityEngine;


public class SelectionController
{
    public int Count => selectedObjects.Count;
    private RoadEditorController controller;
    private List<ISelectable> selectedObjects;
    public SelectionController(RoadEditorController controller,List<ISelectable> selectedObjects)
    {
        this.controller = controller;
        this.selectedObjects = selectedObjects;
    }
    public bool TypeIsSelected<T>() => controller.TypeIsSelected<T>();
    public Vector3 GetNodeVectors(out Vector3[] handles)
    {
        if(Count == 1 && TypeIsSelected<RoadNode>())
        {
            var node = selectedObjects[0] as RoadNode;
            handles = node.links.Select(x => x.GetLocalHandle(node)).ToArray();
            return node.Position;
        }
        handles = null;
        return Vector3.zero;
    }
}