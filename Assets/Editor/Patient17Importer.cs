using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor.AssetImporters;

// Read the compact Patient 17 export once at import time. Only a Mesh ships in builds.
[ScriptedImporter(2, "p17")]
public sealed class Patient17Importer : ScriptedImporter
{
    public override void OnImportAsset(AssetImportContext context)
    {
        using var reader = new BinaryReader(File.OpenRead(context.assetPath));
        if (reader.ReadUInt32() != 0x37315047) throw new InvalidDataException("Invalid Patient 17 mesh.");
        int vertices = reader.ReadInt32(), indices = reader.ReadInt32();
        if (vertices < 1 || indices < 3 || indices % 3 != 0 ||
            reader.BaseStream.Length != 12L + vertices * 56L + indices * 4L)
            throw new InvalidDataException("Incomplete Patient 17 mesh.");

        var positions = new Vector3[vertices];
        var normals = new Vector3[vertices];
        var colors = new Color32[vertices];
        var grip = new Vector4[vertices];
        var gripNormals = new Vector3[vertices];
        for (int i = 0; i < vertices; ++i)
        {
            positions[i] = ReadVector(reader);
            normals[i] = ReadVector(reader);
            colors[i] = new Color32(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
            grip[i] = new Vector4(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
            gripNormals[i] = ReadVector(reader);
        }
        var weights=new BoneWeight[vertices];
        for(int i=0;i<vertices;i++){
            var p=positions[i];
            // Each tapered hair ribbon has eight vertices. Keep it attached at the root.
            if(colors[i].a==74 && i+7<vertices && colors[i+7].a==74){
                var w=Weights((p+positions[i+1])*.5f,grip[i].w,74);
                for(int j=0;j<8;j++)weights[i+j]=w;
                i+=7;
            }else weights[i]=Weights(p,grip[i].w,colors[i].a);
        }
        var rest=new Matrix4x4[Patient17Rig.JointCount];
        for(int i=0;i<rest.Length;i++)rest[i]=Matrix4x4.identity;
        var triangles = new int[indices];
        Buffer.BlockCopy(reader.ReadBytes(indices * 4), 0, triangles, 0, indices * 4);
        var mesh = new Mesh { name = "Patient 17", indexFormat = IndexFormat.UInt32 };
        mesh.vertices = positions;
        mesh.normals = normals;
        mesh.colors32 = colors;
        mesh.SetUVs(0, grip);
        mesh.SetUVs(1, gripNormals);
        mesh.bindposes=rest;
        mesh.boneWeights=weights;
        mesh.triangles = triangles;
        mesh.bounds = new Bounds(new Vector3(0,1.24f,.12f), new Vector3(2.5f,3.15f,3.75f));
        context.AddObjectToAsset("Patient17", mesh);
        context.SetMainObject(mesh);
    }

    // Return descending influences. Unity can keep the largest influences on lower quality settings.
    static BoneWeight Blend(int a,int b,float t,int c=0,float share=0)
    {
        float x=(1-t)*(1-share), y=t*(1-share), z=share;
        if(x<y){ (x,y)=(y,x); (a,b)=(b,a); }
        if(y<z){ (y,z)=(z,y); (b,c)=(c,b); }
        if(x<y){ (x,y)=(y,x); (a,b)=(b,a); }
        return new BoneWeight {boneIndex0=a,weight0=x,boneIndex1=b,weight1=y,boneIndex2=c,weight2=z};
    }

    static float Ramp(float lo,float hi,float x) =>
        Mathf.SmoothStep(0,1,Mathf.InverseLerp(lo,hi,x));

    // Undo the tilt baked into the Blender head so the teeth follow their own jaw.
    static readonly Quaternion InverseSkull=Quaternion.Inverse(
        Quaternion.AngleAxis(-.08f*Mathf.Rad2Deg,Vector3.forward)*
        Quaternion.AngleAxis(-.074f*Mathf.Rad2Deg,Vector3.up)*
        Quaternion.AngleAxis(.235f*Mathf.Rad2Deg,Vector3.right));

    static BoneWeight Weights(Vector3 p,float arm,byte finish)
    {
        int k=p.x>0?Patient17Rig.SideCount:0;
        float x=Mathf.Abs(p.x),y=p.y,z=p.z;
        // The grip channel already distinguishes the arm from the torso, cuffs and sleeves.
        if(y<1.39f)arm*=Ramp(.36f,.413f,x);
        if(y<.50f)arm=0;
        if(arm>0 && y>.50f){
            float side=p.x>0?1:-1;
            float wrist=1.06f+.019f*side;
            if(y<wrist+.085f)
                return Blend(Patient17Rig.Hand+k,Patient17Rig.Forearm+k,
                    Ramp(wrist-.059f,wrist+.085f,y),Patient17Rig.Hip,1-arm);
            float elbow=1.545f+side*.018f;
            return Blend(Patient17Rig.Forearm+k,Patient17Rig.UpperArm+k,
                Ramp(elbow-.09f,elbow+.097f,y),Patient17Rig.Chest,1-arm);
        }

        float head=Ramp(.19f,.382f,z)*Ramp(1.69f,1.872f,y)*(1-Ramp(.184f,.304f,x));
        if(head>0){
            Vector3 local=InverseSkull*new Vector3(p.x-.0063f,.419f-z,y-2.1855f);
            float depth=.388f-local.y/1.09f;
            float height=2.188f+local.z;
            float split=2.029f-.54f*Mathf.Clamp(depth-.546f,0,.145f);
            float jaw=Ramp(.438f,.581f,depth)*(1-Ramp(split-.009f,split+.009f,height));
            return Blend(Patient17Rig.Skull,Patient17Rig.Jaw,jaw,Patient17Rig.Chest,1-head);
        }
        // Let the torn skirt trail from the pelvis rather than splitting the centre seam.
        if(y>=1.11f || finish==31 || x<.058f)
            return Blend(Patient17Rig.Hip,Patient17Rig.Chest,Ramp(1.123f,1.86f,y));
        float hip=Mathf.Max(Ramp(.879f,1.11f,y),1-Ramp(.058f,.144f,x));
        if(y>.495f)
            return Blend(Patient17Rig.Shin+k,Patient17Rig.Thigh+k,
                Ramp(.584f,.773f,y),Patient17Rig.Hip,hip);
        if(y>.209f)
            return Blend(Patient17Rig.Hock+k,Patient17Rig.Shin+k,Ramp(.279f,.433f,y));
        return Blend(Patient17Rig.Foot+k,Patient17Rig.Hock+k,Ramp(.071f,.157f,y));
    }


    static Vector3 ReadVector(BinaryReader reader) =>
        new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
}
