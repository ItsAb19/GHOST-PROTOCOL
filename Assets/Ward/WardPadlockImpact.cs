using UnityEngine;

// A glancing hit on the door is not a landing.
public sealed class WardPadlockImpact : MonoBehaviour
{
    AudioSource source;
    public float LandedAt { get; private set; } = -1;

    public void PrepareImpact(AudioClip clip,float volume,float pitch)
    {
        source=gameObject.AddComponent<AudioSource>();
        source.playOnAwake=false;
        source.clip=clip;
        source.spatialBlend=.92f;
        source.dopplerLevel=0;
        source.minDistance=1.6f;
        source.volume=Mathf.Clamp01(volume);
        source.pitch=pitch;
    }

    public void Release(CharacterController player, AudioClip clip, float volume, int index)
    {
        PrepareImpact(clip,volume*1.3f,.84f+.025f*((index*5)%9));

        // Two simple shapes keep the shackle and the painted body off the tiles.
        var body=gameObject.AddComponent<BoxCollider>();
        body.center=new Vector3(0,0,-.012f);
        body.size=new Vector3(.21f,.158f,.122f);
        var hoop=gameObject.AddComponent<BoxCollider>();
        hoop.center=new Vector3(-.034f,.14f,-.05f);
        hoop.size=new Vector3(.074f,.15f,.113f);
        var rb=gameObject.AddComponent<Rigidbody>();
        rb.mass=.48f;
        rb.interpolation=RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        Physics.IgnoreCollision(body,player);
        Physics.IgnoreCollision(hoop,player);
        float sign=index%2==0?1:-1;
        rb.linearVelocity=transform.TransformDirection(new Vector3(sign*.18f,.04f,index<4?-.84f:-.56f));
        rb.angularVelocity=transform.TransformDirection(new Vector3(-3.9f,sign*1.7f,sign*2.1f));
    }

    void OnCollisionEnter(Collision collision)
    {
        if(LandedAt>=0 || collision.collider.GetComponentInParent<WardPadlockImpact>())return;
        for(int i=0;i<collision.contactCount;i++){
            if(collision.GetContact(i).normal.y<.55f)continue;
            LandedAt=Time.time;
            if(source.clip)source.Play();
            break;
        }
    }
}
