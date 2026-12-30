using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KitchenEmpire.UI.Overlays.Empire
{
    public sealed class RestaurantListItemView : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private TMP_Text restaurantNameText;
        [SerializeField] private Button setActiveNextDayButton;

        // Name button — we add this component at runtime
        private Button _nameButton;

        private string _restaurantInstanceId;
        private Action<string> _onNameClicked;
        private Action<string> _onSetActiveNextDay;

        private void Awake()
        {
            // Make the name text clickable by adding a Button
            // to the same GameObject as the text
            if (restaurantNameText != null)
            {
                _nameButton = restaurantNameText.gameObject
                    .GetComponent<Button>();
                if (_nameButton == null)
                    _nameButton = restaurantNameText.gameObject
                        .AddComponent<Button>();

                // Style as a link — no transition needed
                _nameButton.transition = Selectable.Transition.None;
            }
        }

        public void Bind(
            string restaurantInstanceId,
            string displayName,
            bool isActiveToday,
            bool isActiveNextDay,
            Action<string> onNameClicked,
            Action<string> onSetActiveNextDay)
        {
            _restaurantInstanceId = restaurantInstanceId;
            _onNameClicked = onNameClicked;
            _onSetActiveNextDay = onSetActiveNextDay;

            // Build display text with status badges
            if (restaurantNameText != null)
            {
                string badges = "";
                if (isActiveToday) badges += " [ACTIVE]";
                if (isActiveNextDay) badges += " [NEXT DAY]";

                // Style as clickable link — underline + color
                restaurantNameText.text = displayName + badges;
                restaurantNameText.fontStyle = TMPro.FontStyles.Underline;
                restaurantNameText.color = new Color(0.2f, 0.6f, 1f); // blue link color
            }

            // Wire name button
            if (_nameButton != null)
            {
                _nameButton.onClick.RemoveAllListeners();
                _nameButton.onClick.AddListener(
                    () => _onNameClicked?.Invoke(_restaurantInstanceId));
            }

            // Wire set active button
            if (setActiveNextDayButton != null)
            {
                setActiveNextDayButton.onClick.RemoveAllListeners();
                setActiveNextDayButton.onClick.AddListener(
                    () => _onSetActiveNextDay?.Invoke(_restaurantInstanceId));
            }
        }
    }
}