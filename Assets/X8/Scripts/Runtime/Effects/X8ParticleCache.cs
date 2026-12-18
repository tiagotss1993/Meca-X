using System.Collections;
using UnityEngine;

/// <summary>
/// Porte de ParticleCache.gd. Na Unity o "engasgo" vem da compilação de shaders: arraste uma ShaderVariantCollection
/// (Project Settings > Graphics > Save to asset) e/ou prefabs de partículas para aquecer no início. Evento Finished.
/// </summary>
public class X8ParticleCache : MonoBehaviour
{
    public ShaderVariantCollection variants;
    public GameObject[] warmupPrefabs;
    public bool Compiled { get; private set; }
    public event System.Action Finished;

    IEnumerator Start()
    {
        if (variants) variants.WarmUp();
        var created = new System.Collections.Generic.List<GameObject>();
        var cam = Camera.main; Vector3 at = cam ? cam.transform.position : Vector3.zero; at.z = 0f;
        foreach (var p in warmupPrefabs) if (p) created.Add(Instantiate(p, at, Quaternion.identity));
        yield return null; yield return null;
        foreach (var c in created) if (c) Destroy(c);
        Compiled = true;
        Debug.Log("Cache: Finished Caching. " + created.Count + " prefabs.");
        Finished?.Invoke();
    }
}
