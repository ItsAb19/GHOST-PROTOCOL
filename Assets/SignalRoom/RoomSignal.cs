using UnityEngine;
using System.Collections.Generic;
using V = UnityEngine.Vector3;
using static GhostSignal.SignalArt;

namespace GhostSignal
{
    internal sealed class RoomSignal
    {
        internal enum Change { Mug, Armchair, Paper, Drawer, Shelf, Door, Handle, Antenna, Face }
        readonly Transform stage, drawer, handle, face, witness;
        readonly Dictionary<string,Transform> props = new();
        readonly Dictionary<Transform,Pose> original = new();
        readonly Material aerial;
        readonly Camera camera;
        public readonly RenderTexture picture;
        public readonly V offset = new(0,0,3000);
        readonly SignalArt art;
        readonly Material ink, oldWood, brass;

        public RoomSignal(Transform office, SignalArt art)
        {
            this.art=art;
            stage=Node(null,"Office A • CCTV only",offset);
            stage.gameObject.SetActive(false);
            ink=art.Paint(new Color(.024f,.016f,.019f));
            oldWood=art.Paint(new Color(.25f,.155f,.089f));
            brass=art.Paint(new Color(.78f,.61f,.31f));
            foreach (var src in office.GetComponentsInChildren<MeshRenderer>())
            {
                if (!src.enabled || !src.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh) continue;
                var t=Node(stage,src.name,src.transform.position);
                t.rotation=src.transform.rotation;
                t.localScale=src.transform.lossyScale;
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=f.sharedMesh;
                var copy=t.gameObject.AddComponent<MeshRenderer>();
                var mats=src.sharedMaterials;
                for (int i=0;i<mats.Length;i++)
                {
                    var source=mats[i];
                    var mat=art.Paint(Color.white*(src.name=="OfficeA_floor"?.48f:.83f));
                    if (source && source.HasProperty("_MainTex"))
                    {
                        mat.mainTexture=source.mainTexture;
                        mat.mainTextureScale=source.mainTextureScale;
                        mat.mainTextureOffset=source.mainTextureOffset;
                    }
                    mats[i]=mat;
                }
                copy.sharedMaterials=mats;
                props[src.name]=t;
                original[t]=new Pose(t.localPosition,t.localRotation);
            }
            aerial=props["TV_Retro"].GetComponent<Renderer>().sharedMaterial;
            drawer=Node(stage,"Extended drawer",new V(-10.88f,.628f,-7.62f));
            Box(drawer,oldWood,V.zero,new V(.44f,.16f,.43f));
            Box(drawer,ink,new V(0,.081f,0),new V(.39f,.006f,.36f));
            Box(drawer,brass,new V(0,0,-.227f),new V(.20f,.03f,.033f));
            handle=Node(stage,"Extra pull",new V(-12.79f,.48f,-7.545f));
            Box(handle,brass,V.zero,new V(.27f,.052f,.05f));
            for(int i=-1;i<=1;i+=2) Box(handle,brass,new V(i*.115f,0,.024f),new V(.04f,.064f,.05f));
            face=Node(stage,"Stain",new V(-13.15f,2.03f,-6.94f));
            var stain=art.Paint(new Color(.22f,.20f,.18f));
            Oval(face,stain,V.zero,new V(.45f,.64f,.016f));
            for(int s=-1;s<=1;s+=2)
                Oval(face,ink,new V(.106f*s,.056f,-.014f),new V(.104f,.078f,.021f));
            Oval(face,ink,new V(0,-.144f,-.016f),new V(.121f,.198f,.026f));
            witness=Node(stage,"Viewer",V.zero);
            Oval(witness,ink,new V(0,1.59f,0),new V(.235f,.306f,.248f));
            Oval(witness,ink,new V(0,1.13f,0),new V(.52f,.76f,.30f));
            for(int s=-1;s<=1;s+=2)
                Oval(witness,ink,new V(.117f*s,.47f,0),new V(.205f,1.04f,.23f));

            picture=art.Own(new RenderTexture(1024,768,24){name="Office A • signal",antiAliasing=2});
            camera=Node(stage,"CCTV",new V(-9.16f,3.44f,-13.45f)).gameObject.AddComponent<Camera>();
            camera.enabled=false;
            camera.targetTexture=picture;
            camera.aspect=4f/3;
            camera.fieldOfView=68;
            camera.nearClipPlane=.05f;
            camera.farClipPlane=15;
            camera.useOcclusionCulling=false;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=Color.black;
            camera.transform.LookAt(offset+new V(-11.89f,.9f,-9.55f));
        }

        void Box(Transform p,Material m,V pos,V dim)=>art.Shape(p,"Woodwork",PrimitiveType.Cube,m,pos,dim);
        void Oval(Transform p,Material m,V pos,V dim)=>art.Shape(p,"Silhouette",PrimitiveType.Sphere,m,pos,dim);
        public void Capture(List<Change> changes=null, Transform viewer=null)
        {
            foreach (var pair in original)
            {
                pair.Key.SetLocalPositionAndRotation(pair.Value.position,pair.Value.rotation);
                pair.Key.gameObject.SetActive(true);
            }
            bool Has(Change c)=>changes!=null && changes.Contains(c);
            props["Mug (4)"].gameObject.SetActive(!Has(Change.Mug));
            if(Has(Change.Armchair)) props["Sofa_Chair (3)"].Rotate(0,126,0);
            if(Has(Change.Paper)) props["Paper (7)"].localPosition+=new V(-.32f,0,-.14f);
            if(Has(Change.Shelf)) props["CupboardLight (2)"].Rotate(0,0,14);
            if(Has(Change.Door)) props["Door"].Rotate(0,-29,0);
            aerial.SetFloat("_Cut",Has(Change.Antenna)?1.112f:100);
            drawer.gameObject.SetActive(Has(Change.Drawer));
            handle.gameObject.SetActive(Has(Change.Handle));
            face.gameObject.SetActive(Has(Change.Face));
            witness.gameObject.SetActive(viewer);
            if(viewer)witness.localPosition=new V(viewer.position.x,0,viewer.position.z);
            stage.gameObject.SetActive(true);
            try { camera.Render(); }
            finally { stage.gameObject.SetActive(false); }
        }

        public void Dispose()
        {
            // Scene unload can destroy the stage before the TV controller.
            if(picture)picture.Release();
            if(stage)Object.Destroy(stage.gameObject);
        }
    }
}

