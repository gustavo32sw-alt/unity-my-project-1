using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(-100)]
public class NavMeshLoader : MonoBehaviour
{
    public NavMeshData data;
    NavMeshDataInstance instance;

    void OnEnable() => instance = NavMesh.AddNavMeshData(data);
    void OnDisable() => instance.Remove();
}
