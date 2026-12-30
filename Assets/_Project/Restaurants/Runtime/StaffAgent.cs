using UnityEngine;
using UnityEngine.AI;

namespace KitchenEmpire.Restaurants.Runtime
{
    /// <summary>
    /// Base class for all restaurant staff members.
    /// Handles character mesh spawning, positioning and facing.
    /// Extend this for Cashier, Barista, Manager etc.
    /// </summary>
    public abstract class StaffAgent : MonoBehaviour
    {
        [Header("Staff Identity")]
        [Tooltip("Must match StaffSlotState.StaffRoleId in save data.")]
        [SerializeField] protected string staffRoleId = "";

        [Header("Positioning")]
        [SerializeField] protected Transform standPoint;
        [SerializeField] protected Transform facingTarget;

        [Header("Character Prefab")]
        [SerializeField] protected GameObject characterPrefab;

        protected GameObject _spawnedMesh;
        protected Animator _animator;
        protected bool _isActive;

        // ?? Public API ???????????????????????????????????????????????

        public bool IsActive => _isActive;
        public string StaffRoleId => staffRoleId;

        /// <summary>
        /// Spawns the staff character at the stand point.
        /// Called when save data confirms this staff is hired.
        /// </summary>
        public virtual void Activate()
        {
            if (_isActive) return;
            _isActive = true;

            SpawnCharacter();
            OnActivated();
        }

        /// <summary>Removes the staff character from the scene.</summary>
        public virtual void Deactivate()
        {
            if (!_isActive) return;
            _isActive = false;

            if (_spawnedMesh != null)
            {
                Destroy(_spawnedMesh);
                _spawnedMesh = null;
                _animator = null;
            }

            OnDeactivated();
        }

        // ?? Overrideable ?????????????????????????????????????????????

        /// <summary>Called after character is spawned. Override for subclass setup.</summary>
        protected virtual void OnActivated() { }

        /// <summary>Called after character is removed. Override for subclass cleanup.</summary>
        protected virtual void OnDeactivated() { }

        // ?? Character Spawning ???????????????????????????????????????

        private void SpawnCharacter()
        {
            if (characterPrefab == null)
            {
                Debug.LogWarning($"[StaffAgent] No character prefab assigned " +
                                 $"for {staffRoleId}.");
                return;
            }

            if (standPoint == null)
            {
                Debug.LogWarning($"[StaffAgent] No stand point assigned " +
                                 $"for {staffRoleId}.");
                return;
            }

            _spawnedMesh = Instantiate(
                characterPrefab,
                standPoint.position,
                standPoint.rotation);

            _spawnedMesh.transform.SetParent(transform);

            // Face the facing target if assigned
            if (facingTarget != null)
            {
                Vector3 dir = facingTarget.position - standPoint.position;
                dir.y = 0f;
                if (dir != Vector3.zero)
                    _spawnedMesh.transform.rotation =
                        Quaternion.LookRotation(dir);
            }

            _animator = _spawnedMesh.GetComponentInChildren<Animator>();

            Debug.Log($"[StaffAgent] {staffRoleId} character spawned.");
        }

        protected void PlayAnimation(string triggerName)
        {
            if (_animator == null) return;
            _animator.SetTrigger(triggerName);
        }

        protected void SetAnimationFloat(string paramName, float value)
        {
            if (_animator == null) return;
            _animator.SetFloat(paramName, value);
        }
    }
}