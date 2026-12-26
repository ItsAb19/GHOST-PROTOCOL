using UnityEngine;
public sealed class KeyTrial:MonoBehaviour {
    public Transform[] fragments;
    public Vector3 watchPoint;
    public int index;

    public int Collected {get;private set;}
    public void ResetPieces(bool cleared){
        Collected=cleared?fragments.Length:0;
        foreach(var f in fragments)f.gameObject.SetActive(!cleared);
    }
    public bool Take(Transform piece){
        if(!piece.gameObject.activeSelf || System.Array.IndexOf(fragments,piece)<0)return false;
        piece.gameObject.SetActive(false);
        return ++Collected==fragments.Length;
    }
}
