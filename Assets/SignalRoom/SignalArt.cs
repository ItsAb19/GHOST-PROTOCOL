using System.Collections.Generic;
using UnityEngine;

namespace GhostSignal
{
    // Geometry is visual only. No physics bodies, behaviours or puzzle triggers are cloned.
    internal sealed class SignalArt
    {
        readonly Shader surface;
        readonly List<Object> owned = new();
        readonly Dictionary<PrimitiveType,Mesh> shapes = new();
        public SignalArt(Shader shader) { surface = shader; }

        public T Own<T>(T asset) where T:Object { owned.Add(asset); return asset; }
        public void Release() { foreach (var a in owned) if (a) Object.Destroy(a); owned.Clear(); }

        public Material Paint(Color color, bool flat=false)
        {
            var mat = Own(new Material(surface));
            mat.color = color;
            mat.SetFloat("_Flat", flat ? 1 : 0);
            return mat;
        }

        public static Transform Node(Transform parent, string name, Vector3 position)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent,false);
            t.localPosition = position;
            return t;
        }

        public Transform Part(Transform parent, string name, Mesh mesh, Material mat, Vector3 position, Vector3 size)
        {
            var t = Node(parent,name,position);
            t.localScale = size;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }

        public Transform Shape(Transform parent, string name, PrimitiveType type, Material mat, Vector3 position, Vector3 size)
        {
            if (!shapes.TryGetValue(type,out var mesh))
            {
                var sample = GameObject.CreatePrimitive(type);
                sample.SetActive(false);
                shapes[type] = mesh = sample.GetComponent<MeshFilter>().sharedMesh;
                Object.Destroy(sample);
            }
            return Part(parent,name,mesh,mat,position,size);
        }

        public Mesh Splinter()
        {
            var mesh=Own(new Mesh {name="Silvered glass"});
            mesh.vertices=new[]{new Vector3(-.5f,0,0),new Vector3(.5f,0,0),new Vector3(.21f,1,.09f),
                new Vector3(0,.28f,.24f)};
            mesh.triangles=new[]{0,1,3,1,2,3,2,0,3,0,2,1};
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
