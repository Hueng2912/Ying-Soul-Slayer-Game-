using UnityEngine;

[DefaultExecutionOrder(-1000)]
public class CityColliderSetup : MonoBehaviour
{
    void Awake()
    {
        SphereCollider[] sphereColliders = GetComponentsInChildren<SphereCollider>(true);
        foreach (SphereCollider sphereCollider in sphereColliders)
        {
            // A solid sphere on the whole City creates an invisible rounded
            // surface that can lift or block characters. Mesh colliders below
            // provide the actual city shape instead.
            if (!sphereCollider.isTrigger)
                sphereCollider.enabled = false;
        }

        MeshFilter[] meshFilters = GetComponentsInChildren<MeshFilter>(true);
        int assignedCount = 0;

        foreach (MeshFilter meshFilter in meshFilters)
        {
            if (meshFilter.sharedMesh == null)
                continue;

            MeshCollider meshCollider = meshFilter.GetComponent<MeshCollider>();
            if (meshCollider == null)
                meshCollider = meshFilter.gameObject.AddComponent<MeshCollider>();

            meshCollider.convex = false;
            meshCollider.isTrigger = false;

            if (meshCollider.sharedMesh != meshFilter.sharedMesh)
            {
                meshCollider.sharedMesh = null;
                meshCollider.sharedMesh = meshFilter.sharedMesh;
            }

            assignedCount++;
        }

        if (assignedCount == 0)
        {
            Debug.LogError(
                "CityColliderSetup: No child MeshFilters with meshes were found. Add a Box Collider to the walkable ground.",
                this
            );
        }
        else
        {
            Debug.Log($"CityColliderSetup: Set up {assignedCount} city mesh colliders.", this);
        }
    }
}
