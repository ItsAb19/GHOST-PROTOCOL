using UnityEngine;

// Keep the hospital's existing model and textures linked rather than copying their meshes.
public sealed class VisitCast : ScriptableObject {
    public GameObject actor;
    public Shader shader;
    public Texture2D pallor, lesions, normalA, normalB, cavity;
}
