using UnityEngine;
using TMPro;
using KitchenEmpire.Core.Bootstrap;
using KitchenEmpire.Core.Save;

namespace KitchenEmpire.UI.HUD
{
    public sealed class HomeTopBarController : MonoBehaviour
    {
        [Header("Text (TMP)")]
        [SerializeField] private TMP_Text cashText;

        private ISaveService _save;

        private void Awake()
        {
            _save = GameContext.Current.SaveService;
        }

        private void OnEnable()
        {
            Refresh();
        }

        public void Refresh()
        {
            if (_save == null || !_save.HasSave()) return;

            SaveData data;
            try { data = _save.Load(); }
            catch { return; }

            if (cashText != null)
                cashText.text = $"${data.CashDollars}";
        }
    }
}
