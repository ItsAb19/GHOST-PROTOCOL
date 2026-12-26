using UnityEditor;
using UnityEngine;
using System.Linq;

static class MapKeys {
    [MenuItem("Tools/Validate Key Rooms")]
    static void Validate(){
        var h=Object.FindFirstObjectByType<SeveredHunt>();
        if(!h){Debug.LogWarning("Open Show to validate the key rooms.");return;}
        var rooms=h.GetComponent<WardProgress>().rooms;
        var parts=h.trials.SelectMany(r=>r.fragments).ToArray();
        Debug.Assert(parts.All(t=>t&&t.GetComponent<MeshRenderer>())&&
            parts.Select(t=>t.name).Distinct().Count()==parts.Length,"Check fragment names or meshes",h);
        foreach(var t in h.trials)Debug.Assert(t.fragments.Length>0&&rooms.Count(r=>r.puzzle==t)==1,"Check assignment "+t.name,t);
        foreach(var d in h.broken)Debug.Assert(d.frame&&d.frame.GetComponent<BoxCollider>().enabled&&d.source,"Broken doorway missing a seal or source",h);
        Debug.Assert(h.seconds>0&&h.face&&h.face.blendShapeCount>0&&h.skin&&h.flesh&&h.laugh&&h.scream&&h.burst,"Check head, timer and sound assignments",h);
        Debug.Log($"Checked {parts.Length} fragments, {h.trials.Length} key rooms and {h.broken.Length} broken doors.",h);
    }
}
