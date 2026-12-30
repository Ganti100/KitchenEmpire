using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace KitchenEmpire.Restaurants.Runtime
{
    /// <summary>
    /// Builds a NavMesh at runtime using Unity's NavMeshBuilder API.
    /// Does not require NavMeshSurface component.
    /// Attach to any GameObject in the restaurant scene.
    /// </summary>
    public sealed class RuntimeNavMeshBuilder : MonoBehaviour
    {
        [Header("NavMesh Settings")]
        [SerializeField] private float agentRadius = 0.25f;
        [SerializeField] private float agentHeight = 1.8f;
        [SerializeField] private float agentSlope = 45f;
        [SerializeField] private float agentStepHeight = 0.75f;
        [SerializeField] private float voxelSize = 0.1f;

        [Header("Bounds")]
        [Tooltip("Center of the area to bake NavMesh for.")]
        [SerializeField] private Vector3 buildCenter = Vector3.zero;
        [Tooltip("Size of the area to bake NavMesh for.")]
        [SerializeField] private Vector3 buildSize = new Vector3(50f, 10f, 50f);

        [Header("Obstacles (Not Walkable)")]
        [Tooltip("GameObjects that should block the NavMesh (counters, walls etc).")]
        [SerializeField] private List<GameObject> obstacles = new List<GameObject>();

        private NavMeshData _navMeshData;
        private NavMeshDataInstance _navMeshInstance;

        private IEnumerator Start()
        {
            // Remove any previously built NavMesh
            if (_navMeshInstance.valid)
                NavMesh.RemoveNavMeshData(_navMeshInstance);

            var buildSettings = new NavMeshBuildSettings
            {
                agentTypeID = 0,
                agentRadius = agentRadius,
                agentHeight = agentHeight,
                agentSlope = agentSlope,
                agentClimb = agentStepHeight,
                minRegionArea = 0.1f,
                voxelSize = voxelSize,
                overrideVoxelSize = true
            };

            var bounds = new Bounds(buildCenter, buildSize);

            // Collect sources from physics colliders in scene
            var sources = new List<NavMeshBuildSource>();
            CollectSources(sources);

            _navMeshData = new NavMeshData();
            var op = NavMeshBuilder.UpdateNavMeshDataAsync(
                _navMeshData, buildSettings, sources, bounds);

            // Wait for build to complete
            yield return op;

            // Add to NavMesh world
            _navMeshInstance = NavMesh.AddNavMeshData(_navMeshData);

            // Verify
            // Sample near buildCenter instead of transform.position
            Vector3 samplePoint = buildCenter;
            if (NavMesh.SamplePosition(samplePoint, out NavMeshHit hit, 30f, NavMesh.AllAreas))
                Debug.Log($"[RuntimeNavMeshBuilder] NavMesh ready. Sample: {hit.position}");
            else
                Debug.LogWarning("[RuntimeNavMeshBuilder] NavMesh built but sample failed. " +
                                 "Check buildCenter and buildSize.");
        }

        private void CollectSources(List<NavMeshBuildSource> sources)
        {
            // Collect all ACTIVE colliders in scene
            var colliders = FindObjectsByType<Collider>(FindObjectsSortMode.None);

            foreach (var col in colliders)
            {
                if (col.isTrigger) continue;
                if (col.GetComponent<CustomerAgent>() != null) continue;
                if (col.GetComponentInParent<CustomerAgent>() != null) continue;

                var source = new NavMeshBuildSource();
                source.transform = col.transform.localToWorldMatrix;
                source.area = 0; // Walkable by default

                if (IsObstacle(col.gameObject))
                    source.area = 1; // Not Walkable

                AddColliderSource(col, ref source, sources);
            }

            // Also collect obstacles even if inactive
            // This ensures table positions are always blocked
            foreach (var obs in obstacles)
            {
                if (obs == null) continue;
                if (obs.activeInHierarchy) continue; // already collected above

                // Get all colliders including inactive
                var obsColliders = obs.GetComponentsInChildren<Collider>(true);
                foreach (var col in obsColliders)
                {
                    if (col.isTrigger) continue;

                    var source = new NavMeshBuildSource();
                    source.area = 1; // Not Walkable
                    AddColliderSource(col, ref source, sources);
                }
            }
        }

        public void RebuildNavMesh()
        {
            StartCoroutine(RebuildRoutine());
        }

        private IEnumerator RebuildRoutine()
        {
            if (_navMeshInstance.valid)
                NavMesh.RemoveNavMeshData(_navMeshInstance);

            var buildSettings = new NavMeshBuildSettings
            {
                agentTypeID = 0,
                agentRadius = agentRadius,
                agentHeight = agentHeight,
                agentSlope = agentSlope,
                agentClimb = agentStepHeight,
                minRegionArea = 0.1f,
                voxelSize = voxelSize,
                overrideVoxelSize = true
            };

            var bounds = new Bounds(buildCenter, buildSize);
            var sources = new List<NavMeshBuildSource>();
            CollectSources(sources);

            _navMeshData = new NavMeshData();
            var op = NavMeshBuilder.UpdateNavMeshDataAsync(
                _navMeshData, buildSettings, sources, bounds);

            yield return op;

            _navMeshInstance = NavMesh.AddNavMeshData(_navMeshData);
            Debug.Log("[RuntimeNavMeshBuilder] NavMesh rebuilt.");
        }

        private void AddColliderSource(
            Collider col,
            ref NavMeshBuildSource source,
            List<NavMeshBuildSource> sources)
        {
            if (col is BoxCollider box)
            {
                source.shape = NavMeshBuildSourceShape.Box;
                source.size = Vector3.Scale(box.size, col.transform.lossyScale);
                source.transform = Matrix4x4.TRS(
                    col.transform.TransformPoint(box.center),
                    col.transform.rotation,
                    Vector3.one);
                sources.Add(source);
            }
            else if (col is MeshCollider mesh && mesh.sharedMesh != null)
            {
                source.shape = NavMeshBuildSourceShape.Mesh;
                source.sourceObject = mesh.sharedMesh;
                source.transform = col.transform.localToWorldMatrix;
                sources.Add(source);
            }
            else if (col is CapsuleCollider || col is SphereCollider)
            {
                source.shape = NavMeshBuildSourceShape.Box;
                var b = col.bounds;
                source.size = b.size;
                source.transform = Matrix4x4.TRS(
                    b.center, Quaternion.identity, Vector3.one);
                sources.Add(source);
            }
        }

        private bool IsObstacle(GameObject go)
        {
            foreach (var obs in obstacles)
            {
                if (obs == null) continue;
                if (go == obs || go.transform.IsChildOf(obs.transform))
                    return true;
            }
            return false;
        }

        private void OnDestroy()
        {
            if (_navMeshInstance.valid)
                NavMesh.RemoveNavMeshData(_navMeshInstance);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0f, 0.8f, 0.5f, 0.3f);
            Gizmos.DrawCube(buildCenter, buildSize);
        }
    }
}