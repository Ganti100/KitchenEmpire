using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using KitchenEmpire.Core.Bootstrap;
using KitchenEmpire.Core.Save;
using KitchenEmpire.Core.Services;
using KitchenEmpire.Core.SceneFlow;
using KitchenEmpire.Core.Restaurants;
using KitchenEmpire.Restaurants.Definitions;
using KitchenEmpire.Restaurants.Runtime;

namespace KitchenEmpire.UI.Overlays.Empire
{
    public sealed class EmpireOverlayController : MonoBehaviour
    {
        // ?? Root ?????????????????????????????????????????????????????
        [Header("Root + Close")]
        [SerializeField] private GameObject empireOverlayRoot;
        [SerializeField] private Button closeButton;

        // ?? Restaurant List ??????????????????????????????????????????
        [Header("Restaurant List Panel")]
        [SerializeField] private GameObject restaurantListPanel;
        [SerializeField] private Transform restaurantListContent;
        [SerializeField] private GameObject restaurantListItemTemplate;

        // ?? Upgrades Panel ???????????????????????????????????????????
        [Header("Upgrades Panel")]
        [SerializeField] private GameObject upgradesPanelRoot;
        [SerializeField] private TMP_Text upgradesPanelTitle;
        [SerializeField] private Button upgradesBackButton;

        [Header("Tab Buttons")]
        [SerializeField] private Button tabRecipesButton;
        [SerializeField] private Button tabRestaurantButton;
        [SerializeField] private Button tabEnhancementsButton;

        [Header("Colors")]
        [SerializeField] private Color tabActiveColor = new Color(0.9f, 0.3f, 0.3f);
        [SerializeField] private Color tabInactiveColor = new Color(0.5f, 0.1f, 0.1f);

        [Header("Scroll View")]
        [SerializeField] private Transform upgradesContent;

        [Header("Templates")]
        [SerializeField] private GameObject upgradeItemTemplate;
        [SerializeField] private GameObject sectionHeaderTemplate;

        // ?? Nav Buttons ??????????????????????????????????????????????
        [Header("Nav Buttons")]
        [SerializeField] private Button cityMapButton;
        [SerializeField] private Button homeButton;
        [SerializeField] private Button endOfDayButton;

        // ?? Other Overlays ???????????????????????????????????????????
        [Header("Other Overlays")]
        [SerializeField] private GameObject closingBannerRoot;
        [SerializeField] private GameObject endOfDayOverlayRoot;

        [Header("Runtime Scene Names")]
        [SerializeField] private string homeRuntimeSceneName = "HomeRuntime";
        [SerializeField] private string persistentUiSceneName = "PersistentUI";

        // ?? Upgrade Data ?????????????????????????????????????????????
        [Header("Upgrade Definitions")]
        [SerializeField] private List<UpgradeDefinition> allUpgrades = new();

        // ?? Private State ????????????????????????????????????????????
        private ISaveService _save;
        private IPauseService _pause;
        private RuntimeSceneLoader _loader;

        private string _selectedRestaurantInstanceId;
        private int _activeTab; // 0=Recipes, 1=Restaurant, 2=Enhancements

        private readonly List<GameObject> _spawnedListItems = new();
        private readonly List<GameObject> _spawnedUpgradeItems = new();

        // ?? Unity ????????????????????????????????????????????????????

        private void Awake()
        {
            _save = GameContext.Current.SaveService;
            _pause = GameContext.Current.PauseService;

            var runner = FindFirstObjectByType<CoroutineRunner>();
            _loader = new RuntimeSceneLoader(
                runner != null ? (MonoBehaviour)runner : this,
                persistentUiSceneName: persistentUiSceneName);

            if (restaurantListItemTemplate != null)
                restaurantListItemTemplate.SetActive(false);
            if (upgradeItemTemplate != null)
                upgradeItemTemplate.SetActive(false);
            if (sectionHeaderTemplate != null)
                sectionHeaderTemplate.SetActive(false);
            if (upgradesPanelRoot != null)
                upgradesPanelRoot.SetActive(false);
        }

        private void OnEnable()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(Close);
            if (cityMapButton != null)
                cityMapButton.onClick.AddListener(OnCityMap);
            if (homeButton != null)
                homeButton.onClick.AddListener(OnHome);
            if (endOfDayButton != null)
                endOfDayButton.onClick.AddListener(OnEndOfDay);
            if (upgradesBackButton != null)
                upgradesBackButton.onClick.AddListener(ShowRestaurantList);

            if (tabRecipesButton != null)
                tabRecipesButton.onClick.AddListener(() => SwitchTab(0));
            if (tabRestaurantButton != null)
                tabRestaurantButton.onClick.AddListener(() => SwitchTab(1));
            if (tabEnhancementsButton != null)
                tabEnhancementsButton.onClick.AddListener(() => SwitchTab(2));

            _pause?.SetPaused(true);
            ShowRestaurantList();
        }

        private void OnDisable()
        {
            if (closeButton != null)
                closeButton.onClick.RemoveListener(Close);
            if (cityMapButton != null)
                cityMapButton.onClick.RemoveListener(OnCityMap);
            if (homeButton != null)
                homeButton.onClick.RemoveListener(OnHome);
            if (endOfDayButton != null)
                endOfDayButton.onClick.RemoveListener(OnEndOfDay);
            if (upgradesBackButton != null)
                upgradesBackButton.onClick.RemoveListener(ShowRestaurantList);

            if (tabRecipesButton != null)
                tabRecipesButton.onClick.RemoveAllListeners();
            if (tabRestaurantButton != null)
                tabRestaurantButton.onClick.RemoveAllListeners();
            if (tabEnhancementsButton != null)
                tabEnhancementsButton.onClick.RemoveAllListeners();
        }

        // ?? Navigation ???????????????????????????????????????????????

        public void Close()
        {
            if (empireOverlayRoot != null)
                empireOverlayRoot.SetActive(false);
            _pause?.SetPaused(false);
        }

        private void ShowRestaurantList()
        {
            if (restaurantListPanel != null)
                restaurantListPanel.SetActive(true);
            if (upgradesPanelRoot != null)
                upgradesPanelRoot.SetActive(false);

            RefreshRestaurantList();
        }

        private void ShowUpgradesPanel(string restaurantInstanceId)
        {
            _selectedRestaurantInstanceId = restaurantInstanceId;
            _activeTab = 0; // always start on Recipes tab

            if (restaurantListPanel != null)
                restaurantListPanel.SetActive(false);
            if (upgradesPanelRoot != null)
                upgradesPanelRoot.SetActive(true);

            SetRestaurantTitle();
            SwitchTab(0);
        }

        private void SwitchTab(int tabIndex)
        {
            _activeTab = tabIndex;
            UpdateTabVisuals();
            RefreshUpgradesPanel();
        }

        private void UpdateTabVisuals()
        {
            SetTabColor(tabRecipesButton, _activeTab == 0);
            SetTabColor(tabRestaurantButton, _activeTab == 1);
            SetTabColor(tabEnhancementsButton, _activeTab == 2);
        }

        private void SetTabColor(Button btn, bool active)
        {
            if (btn == null) return;
            var img = btn.GetComponent<Image>();
            if (img != null)
                img.color = active ? tabActiveColor : tabInactiveColor;
        }

        private void SetRestaurantTitle()
        {
            if (_save == null || !_save.HasSave()) return;

            SaveData data;
            try { data = _save.Load(); }
            catch { return; }

            var restaurant = data.Restaurants?.Find(
                r => r.RestaurantInstanceId == _selectedRestaurantInstanceId);
            if (restaurant == null) return;

            string name = RestaurantNameResolver
                .GetDisplayNameForDefinition(restaurant.RestaurantDefinitionId);

            if (upgradesPanelTitle != null)
                upgradesPanelTitle.text = $"{name} - Upgrades";
        }

        // ?? Restaurant List ??????????????????????????????????????????

        private void RefreshRestaurantList()
        {
            if (_save == null || !_save.HasSave()) return;
            if (restaurantListContent == null ||
                restaurantListItemTemplate == null) return;

            ClearContent(_spawnedListItems);

            SaveData data;
            try { data = _save.Load(); }
            catch { return; }

            string activeToday = data.ActiveRestaurantInstanceId;
            string activeNext = data.NextDayRestaurantInstanceId;

            foreach (var r in data.Restaurants)
            {
                var go = Instantiate(
                    restaurantListItemTemplate, restaurantListContent);
                go.SetActive(true);

                var view = go.GetComponent<RestaurantListItemView>();
                if (view == null)
                    view = go.AddComponent<RestaurantListItemView>();

                string displayName = RestaurantNameResolver
                    .GetDisplayNameForDefinition(r.RestaurantDefinitionId);

                view.Bind(
                    restaurantInstanceId: r.RestaurantInstanceId,
                    displayName: displayName,
                    isActiveToday: r.RestaurantInstanceId == activeToday,
                    isActiveNextDay: r.RestaurantInstanceId == activeNext,
                    onNameClicked: ShowUpgradesPanel,
                    onSetActiveNextDay: OnSetRestaurantNextDayActive);

                _spawnedListItems.Add(go);
            }
        }

        // ?? Upgrades Panel ???????????????????????????????????????????

        private void RefreshUpgradesPanel()
        {
            if (_save == null || !_save.HasSave()) return;

            ClearContent(_spawnedUpgradeItems);

            SaveData data;
            try { data = _save.Load(); }
            catch { return; }

            var restaurant = data.Restaurants?.Find(
                r => r.RestaurantInstanceId == _selectedRestaurantInstanceId);
            if (restaurant == null) return;

            var purchased = GetPurchasedUpgradeIds(restaurant);
            var pending = GetPendingUpgradeIds(restaurant);

            switch (_activeTab)
            {
                case 0: PopulateRecipesTab(data, restaurant, purchased, pending); break;
                case 1: PopulateRestaurantTab(data, restaurant, purchased, pending); break;
                case 2: PopulateEnhancementsTab(data, restaurant, purchased, pending); break;
            }
        }

        // ?? Tab: Recipes ?????????????????????????????????????????????

        private void PopulateRecipesTab(
            SaveData data,
            RestaurantRuntimeState restaurant,
            HashSet<string> purchased,
            HashSet<string> pending)
        {
            // Group recipe upgrades by station
            var stationGroups = new Dictionary<string, List<UpgradeDefinition>>();

            foreach (var upgrade in allUpgrades)
            {
                if (upgrade == null) continue;
                if (upgrade.UpgradeType != PendingUpgradeType.UnlockRecipe) continue;

                if (!stationGroups.ContainsKey(upgrade.TargetId))
                    stationGroups[upgrade.TargetId] = new List<UpgradeDefinition>();

                stationGroups[upgrade.TargetId].Add(upgrade);
            }

            // Spawn sections per station - only if station is unlocked
            foreach (var kvp in stationGroups)
            {
                string stationTypeId = kvp.Key;
                var stationState = restaurant.Stations?.Find(
                    s => s.StationTypeId == stationTypeId);

                if (stationState == null || !stationState.IsUnlocked) continue;

                // Spawn section header
                string headerName = GetStationDisplayName(stationTypeId);
                SpawnSectionHeader(headerName);

                // Spawn upgrade items
                foreach (var upgrade in kvp.Value)
                {
                    bool isPurchased = purchased.Contains(upgrade.UpgradeId);
                    bool isPending = pending.Contains(upgrade.UpgradeId);
                    SpawnUpgradeItem(upgrade, data, isPurchased, isPending, true);
                }
            }
        }

        // ?? Tab: Restaurant ??????????????????????????????????????????

        private void PopulateRestaurantTab(
            SaveData data,
            RestaurantRuntimeState restaurant,
            HashSet<string> purchased,
            HashSet<string> pending)
        {
            // New Stations section
            SpawnSectionHeader("New Stations");
            foreach (var upgrade in allUpgrades)
            {
                if (upgrade == null) continue;
                if (upgrade.UpgradeType != PendingUpgradeType.UnlockStation) continue;

                bool isPurchased = purchased.Contains(upgrade.UpgradeId);
                bool isPending = pending.Contains(upgrade.UpgradeId);
                SpawnUpgradeItem(upgrade, data, isPurchased, isPending, true);
            }

            // Tables section
            SpawnSectionHeader("Tables");
            foreach (var upgrade in allUpgrades)
            {
                if (upgrade == null) continue;
                if (upgrade.UpgradeType != PendingUpgradeType.UnlockTable &&
                    upgrade.UpgradeType != PendingUpgradeType.UnlockCouples) continue;

                bool isPurchased = purchased.Contains(upgrade.UpgradeId);
                bool isPending = pending.Contains(upgrade.UpgradeId);
                bool prereqsMet = ArePrerequisitesMet(upgrade, purchased, pending);
                SpawnUpgradeItem(upgrade, data, isPurchased, isPending, prereqsMet);
            }

            // Staff section
            SpawnSectionHeader("Staff");
            foreach (var upgrade in allUpgrades)
            {
                if (upgrade == null) continue;
                if (upgrade.UpgradeType != PendingUpgradeType.HireStaff) continue;

                bool isPurchased = purchased.Contains(upgrade.UpgradeId);
                bool isPending = pending.Contains(upgrade.UpgradeId);
                bool prereqsMet = ArePrerequisitesMet(upgrade, purchased, pending);
                SpawnUpgradeItem(upgrade, data, isPurchased, isPending, prereqsMet);
            }

            // Future placeholder
            //SpawnSectionHeader("Decorations");
            //SpawnPlaceholder("Coming soon...");
        }

        // ?? Tab: Enhancements ????????????????????????????????????????

        private void PopulateEnhancementsTab(
            SaveData data,
            RestaurantRuntimeState restaurant,
            HashSet<string> purchased,
            HashSet<string> pending)
        {
            // Group speed/capacity upgrades by station
            var stationGroups = new Dictionary<string, List<UpgradeDefinition>>();

            foreach (var upgrade in allUpgrades)
            {
                if (upgrade == null) continue;
                if (upgrade.UpgradeType != PendingUpgradeType.StationSpeedUpgrade &&
                    upgrade.UpgradeType != PendingUpgradeType.StationDualCapacity) continue;

                if (!stationGroups.ContainsKey(upgrade.TargetId))
                    stationGroups[upgrade.TargetId] = new List<UpgradeDefinition>();

                stationGroups[upgrade.TargetId].Add(upgrade);
            }

            foreach (var kvp in stationGroups)
            {
                string stationTypeId = kvp.Key;
                var stationState = restaurant.Stations?.Find(
                    s => s.StationTypeId == stationTypeId);

                if (stationState == null || !stationState.IsUnlocked) continue;

                string headerName = GetStationDisplayName(stationTypeId);
                SpawnSectionHeader(headerName);

                foreach (var upgrade in kvp.Value)
                {
                    bool isPurchased = purchased.Contains(upgrade.UpgradeId);
                    bool isPending = pending.Contains(upgrade.UpgradeId);
                    SpawnUpgradeItem(upgrade, data, isPurchased, isPending, true);
                }
            }

            // Decorations placeholder
            SpawnSectionHeader("Decorations");
            SpawnPlaceholder("Coming soon...");
        }

        // ?? Spawn Helpers ????????????????????????????????????????????

        private void SpawnSectionHeader(string title)
        {
            if (sectionHeaderTemplate == null || upgradesContent == null) return;

            var go = Instantiate(sectionHeaderTemplate, upgradesContent);
            go.SetActive(true);
            _spawnedUpgradeItems.Add(go);

            var text = go.GetComponentInChildren<TMP_Text>();
            if (text != null) text.text = title;
        }

        private void SpawnPlaceholder(string message)
        {
            if (upgradeItemTemplate == null || upgradesContent == null) return;

            var go = Instantiate(upgradeItemTemplate, upgradesContent);
            go.SetActive(true);
            _spawnedUpgradeItems.Add(go);

            var texts = go.GetComponentsInChildren<TMP_Text>(true);
            if (texts.Length > 0) texts[0].text = message;

            // Hide buy button on placeholder
            var buttons = go.GetComponentsInChildren<Button>(true);
            foreach (var btn in buttons) btn.gameObject.SetActive(false);
        }

        private void SpawnUpgradeItem(
            UpgradeDefinition upgrade,
            SaveData data,
            bool isPurchased,
            bool isPending,
            bool prereqsMet)
        {
            if (upgradeItemTemplate == null || upgradesContent == null) return;

            var go = Instantiate(upgradeItemTemplate, upgradesContent);
            go.SetActive(true);
            _spawnedUpgradeItems.Add(go);

            var texts = go.GetComponentsInChildren<TMP_Text>(true);
            var buttons = go.GetComponentsInChildren<Button>(true);

            // Name text
            if (texts.Length > 0)
                texts[0].text = upgrade.DisplayName;

            // Description text - only show if not empty
            if (texts.Length > 1)
            {
                bool hasDesc = !string.IsNullOrWhiteSpace(upgrade.Description);
                texts[1].text = hasDesc ? upgrade.Description : "";
                texts[1].gameObject.SetActive(hasDesc);
            }

            // Status/cost text
            if (texts.Length > 2)
            {
                if (isPurchased)
                    texts[2].text = "? Owned";
                else if (isPending)
                    texts[2].text = "? Tomorrow";
                else
                    texts[2].text = $"${upgrade.PurchaseCost}";
            }

            // Buy button
            if (buttons.Length > 0)
            {
                var buyButton = buttons[0];
                bool showBuy = !isPurchased && !isPending && prereqsMet;
                buyButton.gameObject.SetActive(showBuy);

                if (showBuy)
                {
                    bool canAfford = data.CashDollars >= upgrade.PurchaseCost;
                    buyButton.interactable = canAfford;

                    buyButton.onClick.RemoveAllListeners();
                    var capturedUpgrade = upgrade;
                    buyButton.onClick.AddListener(
                        () => OnBuyUpgrade(capturedUpgrade));
                }
            }
        }

        // ?? Purchase ?????????????????????????????????????????????????

        private void OnBuyUpgrade(UpgradeDefinition upgrade)
        {
            if (_save == null || !_save.HasSave()) return;

            SaveData data;
            try { data = _save.Load(); }
            catch { return; }

            if (data.CashDollars < upgrade.PurchaseCost)
            {
                Debug.Log($"[Empire] Cannot afford {upgrade.DisplayName}.");
                return;
            }

            var restaurant = data.Restaurants?.Find(
                r => r.RestaurantInstanceId == _selectedRestaurantInstanceId);
            if (restaurant == null) return;

            data.CashDollars -= upgrade.PurchaseCost;

            if (upgrade.AppliesImmediately)
            {
                // Apply immediately (e.g. decorations)
                var pending = new PendingUpgrade
                {
                    UpgradeType = upgrade.UpgradeType,
                    TargetId = upgrade.TargetId,
                    ExtraData = upgrade.ExtraData,
                    IntValue = 0
                };
                restaurant.PendingUpgrades.Add(pending);
                PendingUpgradeProcessor.ProcessPendingUpgrades(restaurant);
            }
            else
            {
                restaurant.PendingUpgrades.Add(new PendingUpgrade
                {
                    UpgradeType = upgrade.UpgradeType,
                    TargetId = upgrade.TargetId,
                    ExtraData = upgrade.ExtraData,
                    IntValue = 0
                });
            }

            _save.Save(data);

            // If staff was just hired, activate immediately
            if (upgrade.UpgradeType == PendingUpgradeType.HireStaff)
            {
                var cashier = FindFirstObjectByType<CashierController>();
                if (cashier != null && upgrade.TargetId == cashier.StaffRoleId)
                    cashier.Activate();

                var barista = FindFirstObjectByType<BaristaController>();
                if (barista != null && upgrade.TargetId == barista.StaffRoleId)
                    barista.Activate();
            }

            Debug.Log($"[Empire] Purchased: {upgrade.DisplayName}. " +
                      $"Remaining cash: ${data.CashDollars}");

            RefreshUpgradesPanel();
            Core.Events.GameEvents.RaiseDayAdvanced();
        }

        // ?? ID Helpers ???????????????????????????????????????????????

        private bool ArePrerequisitesMet(
            UpgradeDefinition upgrade,
            HashSet<string> purchased,
            HashSet<string> pending)
        {
            if (upgrade.RequiredUpgradeIds == null ||
                upgrade.RequiredUpgradeIds.Length == 0)
                return true;

            foreach (var reqId in upgrade.RequiredUpgradeIds)
            {
                if (!purchased.Contains(reqId) && !pending.Contains(reqId))
                    return false;
            }
            return true;
        }

        private HashSet<string> GetPurchasedUpgradeIds(
            RestaurantRuntimeState restaurant)
        {
            var ids = new HashSet<string>();
            if (restaurant.Stations == null) return ids;

            foreach (var station in restaurant.Stations)
            {
                if (station.IsUnlocked)
                {
                    // Match the actual UpgradeId naming convention used in assets
                    // e.g. smoothie_blender -> unlock_smoothie_station
                    ids.Add($"unlock_{station.StationTypeId}_station");
                    ids.Add(GetStationUnlockUpgradeId(station.StationTypeId));
                }

                foreach (var recipeId in station.UnlockedRecipeIds)
                    ids.Add($"unlock_{recipeId}");

                for (int i = 0; i < station.SpeedUpgradeLevel; i++)
                    ids.Add($"{station.StationTypeId}_speed_{i + 1}");

                if (station.DualCapacityUnlocked)
                    ids.Add($"{station.StationTypeId}_dual");
            }

            // Add after the station loop
            if (restaurant.Tables != null)
            {
                foreach (var table in restaurant.Tables)
                {
                    if (table.IsUnlocked)
                        ids.Add($"unlock_tables_{GetTableGroup(table.TableId)}");
                }
            }

            if (restaurant.CouplesUnlocked)
                ids.Add("unlock_couples");

            if (restaurant.Staff != null)
            {
                foreach (var staff in restaurant.Staff)
                {
                    if (staff.IsHired)
                        ids.Add($"hire_{staff.StaffRoleId}");
                }
            }

            return ids;
        }

        private string GetStationUnlockUpgradeId(string stationTypeId) =>
        stationTypeId switch
        {
            "smoothie_blender" => "unlock_smoothie_station",
            "soft_drink_machine" => "unlock_soft_drink_station",
            _ => $"unlock_{stationTypeId}_station"
        };

        private string GetTableGroup(string tableId) => tableId switch
        {
            "table_01" or "table_02" => "first",
            "table_03" or "table_04" => "second",
            _ => tableId
        };

        private HashSet<string> GetPendingUpgradeIds(
            RestaurantRuntimeState restaurant)
        {
            var ids = new HashSet<string>();
            if (restaurant.PendingUpgrades == null) return ids;

            foreach (var p in restaurant.PendingUpgrades)
            {
                switch (p.UpgradeType)
                {
                    case PendingUpgradeType.UnlockStation:
                        ids.Add($"unlock_{p.TargetId}_station");
                        ids.Add(GetStationUnlockUpgradeId(p.TargetId));
                        break;
                    case PendingUpgradeType.UnlockRecipe:
                        ids.Add($"unlock_{p.ExtraData}"); break;
                    case PendingUpgradeType.StationDualCapacity:
                        ids.Add($"{p.TargetId}_dual"); break;
                    case PendingUpgradeType.StationSpeedUpgrade:
                        ids.Add($"{p.TargetId}_speed_{GetNextSpeedLevel(restaurant, p.TargetId)}"); break;
                    case PendingUpgradeType.UnlockTable:
                        ids.Add($"unlock_tables_{GetTableGroup(p.TargetId)}");
                        break;
                    case PendingUpgradeType.UnlockCouples:
                        ids.Add("unlock_couples");
                        break;
                    case PendingUpgradeType.HireStaff:
                        ids.Add($"hire_{p.TargetId}");
                        break;
                }
            }

            return ids;
        }

        private int GetNextSpeedLevel(
            RestaurantRuntimeState restaurant, string stationTypeId)
        {
            var station = restaurant.Stations?.Find(
                s => s.StationTypeId == stationTypeId);
            return station != null ? station.SpeedUpgradeLevel + 1 : 1;
        }

        private string GetStationDisplayName(string stationTypeId)
        {
            return stationTypeId switch
            {
                "cafe_machine" => "Cafe Machine",
                "smoothie_blender" => "Smoothie Blender",
                "soft_drink_machine" => "Soft Drink Machine",
                _ => stationTypeId
            };
        }

        // ?? Set Active ???????????????????????????????????????????????

        private void OnSetRestaurantNextDayActive(string restaurantInstanceId)
        {
            if (_save == null || !_save.HasSave()) return;

            SaveData data;
            try { data = _save.Load(); }
            catch { return; }

            data.NextDayRestaurantInstanceId = restaurantInstanceId;
            _save.Save(data);
            RefreshRestaurantList();
        }

        // ?? Nav ??????????????????????????????????????????????????????

        private void OnCityMap()
        {
            Debug.Log("[Empire] City Map - coming soon.");
        }

        private void OnHome()
        {
            if (empireOverlayRoot != null)
                empireOverlayRoot.SetActive(false);
            _loader.LoadRuntimeScene(homeRuntimeSceneName);
        }

        private void OnEndOfDay()
        {
            if (endOfDayOverlayRoot != null)
            {
                endOfDayOverlayRoot.SetActive(true);
                _pause?.SetPaused(true);
                return;
            }
            Debug.Log("[Empire] End Of Day overlay not assigned.");
        }

        // ?? Utilities ????????????????????????????????????????????????

        private void ClearContent(List<GameObject> list)
        {
            foreach (var go in list)
                if (go != null) Destroy(go);
            list.Clear();
        }
    }
}