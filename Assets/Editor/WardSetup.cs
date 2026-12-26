using UnityEditor;
using UnityEngine;
using System.Linq;

// Validate the saved Show bindings without changing scene or prefab data.
public static class WardSetup
{
    [MenuItem("Tools/Validate Ward Progress")]
    static void Validate()
    {
        var manager=Object.FindFirstObjectByType<WardProgress>();
        if(!manager){Debug.LogWarning("Open Show to validate its puzzle doors.");return;}
        var rooms=manager.rooms;
        Debug.Assert(rooms.Select(r=>r.id).Distinct().Count()==rooms.Length,"Duplicate ward IDs");
        Debug.Assert(manager.player && manager.stainShader && manager.stains.Length>0 &&
            manager.stains.All(t=>t) && manager.pool && manager.slam && manager.bolt &&
            manager.handle && manager.release && manager.wet,"Missing ward asset",manager);
        foreach(var r in rooms){
            Debug.Assert(!string.IsNullOrWhiteSpace(r.id) && !string.IsNullOrWhiteSpace(r.floor) &&
                r.puzzle && r.exits.Length>0,"Incomplete room "+r.id,manager);
            foreach(var g in r.exits)
                Debug.Assert(g.threshold && g.frame && g.seal && g.hinges.Length>0 &&
                    g.hinges.All(h=>h) && g.width>0 && g.variation>=0,"Invalid exit "+r.id,manager);
        }
        Debug.Log("Checked "+rooms.Length+" puzzle rooms in "+manager.gameObject.scene.name,manager);
    }
}
