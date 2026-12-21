

using UnityEditor;

public static class HandleTypeExtensions
{
    public static Handles.CapFunction GetCapFunction(this HandleType type)
    {
        switch(type)
        {
            case HandleType.Sphere: return Handles.SphereHandleCap;
            case HandleType.Cube: return Handles.CubeHandleCap;
            case HandleType.Cone: return Handles.ConeHandleCap;
            case HandleType.Cylinder: return Handles.CylinderHandleCap;
        }
        return Handles.SphereHandleCap;
    }    
}