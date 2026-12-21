using UnityEngine;
namespace GabianStyle {
// Native, prebuilt terrain. Meshes, compressed GPU textures and collision data are
// prepared in the Editor instead of decoding photos/reconstructing buildings in play.
public sealed class NativeTerrainSector:ScriptableObject {
 public Sector sector;public GameObject prefab;public int size,waterSize;public bool detailed;
 public float[] ground,surface;public byte[] waterPixels;public TreePoint[] trees;
}
}
