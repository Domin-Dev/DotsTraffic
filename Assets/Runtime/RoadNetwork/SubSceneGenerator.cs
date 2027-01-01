using System.Collections.Generic;
using System.Linq;
using Unity.Entities.UniversalDelegates;
using Unity.Scenes;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SubSceneGenerator : MonoBehaviour
{
    [SerializeField] private string subscenePath = "Assets/Scenes/TrafficSubScene.unity";
    public SubScene Subscene;
    public LayerMask SurfaceLayer = 1 << 0;
    public RoadSpace RoadSpace;

    #if UNITY_EDITOR
    [SerializeReference][HideInInspector] private Dictionary<ConnectionBase,Lane[]> bakedRoadElements;
    [HideInInspector] public bool editMode = true;
    #endif

    [Header("Vehicle Spawner Settings")]
    [SerializeField] SpawnerSettings spawnerSettings;
    [SerializeField] VehiclesSettings vehiclesSettings;

    
    #if UNITY_EDITOR
    public void CreateRoadElement()
    {
        var gameObject = new GameObject("RoadElement",typeof(RoadElement));
       // gameObject.GetComponent<RoadElement>().settings = new RoadConnectionSettings();

        gameObject.transform.SetParent(transform);
        Selection.activeGameObject = gameObject;
        EditorGUIUtility.PingObject(gameObject);
        SceneView sceneView = SceneView.lastActiveSceneView;
        if (sceneView != null)
            sceneView.FrameSelected();  
    }
    public void GenerateSubScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
    
        if(EditorSceneManager.SaveScene(scene,subscenePath))
        {
            if(EditorSceneManager.CloseScene(scene,true))
            {
                if(Subscene != null)
                    DestroyImmediate(Subscene.gameObject);

                var subSceneGameObject = new GameObject("SubScene");
                Subscene = subSceneGameObject.AddComponent<SubScene>();
                Subscene.SceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(subscenePath);
            }
        }
        else
            EditorSceneManager.CloseScene(scene,true);
    }
    public void BakeRoadNetwork()
    {
        if (Subscene == null || Subscene.SceneAsset == null)
        {
            Debug.LogError("No subscene found. Generate a subscene before baking.");
            return;
        } 
        editMode = false;
    
        Scene scene = SceneManager.GetSceneByPath(AssetDatabase.GetAssetPath(Subscene.SceneAsset));

        if (!scene.isLoaded)
            scene = EditorSceneManager.OpenScene(AssetDatabase.GetAssetPath(Subscene.SceneAsset), OpenSceneMode.Additive);

        var entitiesReferences = new GameObject("EntitiesReferences",typeof(VehicleSettingsAuthoring));
        entitiesReferences.GetComponent<VehicleSettingsAuthoring>().settings = vehiclesSettings;
        SceneManager.MoveGameObjectToScene(entitiesReferences, scene);
        
        for(int i = transform.childCount -1; i >= 0; i--)
        {
            var child = transform.GetChild(i);
            child.SetParent(null);
            var roadElement = child.GetComponent<RoadElement>();
            
            bakedRoadElements = new ();
            roadElement.BuildGraph(bakedRoadElements,ConnectionDisplayMode.Outlines);

            child.AddComponent<RoadElementAuthoring>();
            child.AddComponent<SpawnerAuthoring>();
            child.GetComponent<SpawnerAuthoring>().settings = spawnerSettings;
            SceneManager.MoveGameObjectToScene(child.gameObject, scene);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorSceneManager.CloseScene(scene, true);
    }
    public void OpenEditMode()
    {
        if (Subscene == null || Subscene.SceneAsset == null) return;
        editMode = true;
    
        Scene scene = SceneManager.GetSceneByPath(AssetDatabase.GetAssetPath(Subscene.SceneAsset));

        if (!scene.isLoaded)
            scene = EditorSceneManager.OpenScene(AssetDatabase.GetAssetPath(Subscene.SceneAsset), OpenSceneMode.Additive);

        Scene targetScene = gameObject.scene;
        
        var roadElements = FindObjectsByType<RoadElement>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        
        foreach(var element in roadElements)
        {
            if (element.gameObject.scene != Subscene.EditingScene)
                continue;
            element.transform.SetParent(null);
            SceneManager.MoveGameObjectToScene(element.gameObject, targetScene);
            element.transform.SetParent(transform);

            if(element.TryGetComponent<RoadElementAuthoring>(out var component))
                DestroyImmediate(component);     

            if(element.TryGetComponent<SpawnerAuthoring>(out var component2))
                DestroyImmediate(component2);
        }

       foreach(var obj in  scene.GetRootGameObjects())
           DestroyImmediate(obj);

        bakedRoadElements?.Clear();

        EditorSceneManager.MarkSceneDirty(targetScene);
        EditorSceneManager.SaveScene(targetScene);      
        
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorSceneManager.CloseScene(scene, true);  
    }
    public void OnDrawGizmos()
    {
        if(bakedRoadElements == null) return;
        Handles.color = Color.white;
        foreach(var tab in bakedRoadElements.Values)
        {
            foreach(var lane in tab)
            {
                Handles.DrawAAPolyLine(lane.points);
            }
        }
    }
    #endif
}

