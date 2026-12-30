using TMPro;
using UnityEngine;

namespace KitchenEmpire.Restaurants.Runtime
{
    /// <summary>
    /// Visual indicator on the delivery counter showing
    /// where the player should click to deliver orders.
    /// Pulses when an order is ready.
    /// </summary>
    public sealed class DeliveryPointVisual : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MeshRenderer indicatorQuad;
        [SerializeField] private TMP_Text labelText;

        [Header("Colors")]
        [SerializeField] private Color idleColor = new Color(1f, 1f, 1f, 0.3f);
        [SerializeField] private Color readyColor = new Color(0f, 1f, 0.3f, 0.8f);

        [Header("Pulse")]
        [SerializeField] private float pulseSpeed = 2f;

        private bool _isReady;
        private Material _mat;
        private Camera _gameCamera;

        private void Awake()
        {
            _gameCamera = Camera.main;

            if (indicatorQuad != null)
            {
                // Create instance material so we don't modify shared asset
                _mat = new Material(indicatorQuad.sharedMaterial);
                indicatorQuad.material = _mat;
            }

            SetIdle();
        }

        private void Update()
        {
            // Check if any order is ready
            bool hasReady = OrderManager.Current != null &&
                            OrderManager.Current.GetReadyTickets().Count > 0;

            if (hasReady != _isReady)
            {
                _isReady = hasReady;
                if (_isReady) SetReady();
                else SetIdle();
            }

            // Pulse when ready
            if (_isReady && _mat != null)
            {
                float alpha = Mathf.Lerp(0.4f, 1f,
                    (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f);

                var col = readyColor;
                col.a = alpha;
                _mat.color = col;
            }

            // Face camera
            if (_gameCamera != null)
                transform.rotation = _gameCamera.transform.rotation;
        }

        private void SetIdle()
        {
            if (_mat != null) _mat.color = idleColor;
            if (labelText != null)
            {
                labelText.text = "";
                labelText.color = Color.white;
            }
        }

        private void SetReady()
        {
            if (_mat != null) _mat.color = readyColor;
            if (labelText != null)
            {
                labelText.text = "Order Up!";
                labelText.color = Color.white;
            }
        }

        private void OnDestroy()
        {
            if (_mat != null) Destroy(_mat);
        }
    }
}