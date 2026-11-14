using System;
using FacilityEscape;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class PolishExpandedChase
{
    public static string Run()
    {
        if(Application.isPlaying)throw new Exception("Edit Mode required");
        var c=UnityEngine.Object.FindAnyObjectByType<MultiEscapeCampaign>();
        if(c==null||c.gameObject.scene.path!="Assets/Scene/MultiScene1.unity")throw new Exception("Multi scene required");
        foreach(Transform prop in c.transform.Find("03_Pursuit"))
            if((prop.name=="AbandonedCrate"||prop.name=="CrateBand")&&Mathf.Abs(prop.position.z-47)<.1f)
            {Undo.RecordObject(prop,"Widen service aisle");var p=prop.position;p.x=-4.1f;prop.position=p;}
        EditorSceneManager.MarkSceneDirty(c.gameObject.scene);EditorSceneManager.SaveScene(c.gameObject.scene);
        PrefabUtility.SaveAsPrefabAsset(c.transform.root.gameObject,"Assets/MultiplayerPrototype/Prefabs/FacilityEscapePrototype.prefab");
        AssetDatabase.SaveAssets();
        return "Service aisle widened around the marked alternate route; scene and prefab saved.";
    }
}