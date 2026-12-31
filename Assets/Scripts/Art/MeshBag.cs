using System.Collections.Generic;
using UnityEngine;

namespace RigRepair
{
    /// <summary>Üretilmiş modellerin mesh'lerini tek, ikili (küçük) dosyada tutar.</summary>
    [PreferBinarySerialization]
    public class MeshBag : ScriptableObject { public List<Mesh> meshes = new(); }
}
