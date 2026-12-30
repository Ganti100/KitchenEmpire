using TMPro;
using UnityEngine;

namespace KitchenEmpire.Restaurants.Runtime
{
    /// <summary>
    /// World space icon that floats above a customer's head
    /// showing their current order.
    /// </summary>
    public sealed class CustomerOrderIcon : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TMP_Text orderText;

        [Header("Settings")]
        [SerializeField] private Vector3 offset = new Vector3(0f, 2.2f, 0f);
        [SerializeField] private bool faceCamera = true;

        private Transform _target;
        private Camera _gameCamera;

        private void Awake()
        {
            _gameCamera = Camera.main;
            gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (_target == null)
            {
                Hide();
                return;
            }

            // Follow target
            transform.position = _target.position + offset;

            // Billboard — match camera rotation exactly
            if (faceCamera && _gameCamera != null)
                transform.rotation = _gameCamera.transform.rotation;
        }

        public void Show(Transform target, string itemName)
        {
            _target = target;

            if (orderText != null)
                orderText.text = itemName;

            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            _target = null;
        }
    }
}