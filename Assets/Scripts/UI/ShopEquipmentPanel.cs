using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Binds scene-authored UI only. All frames, slots and text exist in the Hierarchy.
public sealed class ShopEquipmentPanel : MonoBehaviour
{
    [Serializable] public sealed class UpgradeRow {
        public Image Icon;
        public TMP_Text Title, Level, Effect, Cost, BuyText;
        public Button Buy;
    }
    [Serializable] public sealed class EquipmentSlot {
        public WeaponData Item;
        public Button Button;
        public Image Icon, Selected;
        public TMP_Text State;
    }
    [SerializeField] private ShopPanelController shop;
    [SerializeField] private UpgradeRow weaponRow, pickaxeRow;
    [SerializeField] private EquipmentSlot[] slots;
    private WeaponData selectedWeapon, selectedPickaxe;
    private WeaponManager weapons;
    private PermanentUpgradeManager upgrades;
    private CurrencyManager currency;
    private bool wired, bound;
    private int selectionFrame = -1;

#if UNITY_EDITOR
    public void ConfigureEditor(ShopPanelController owner, UpgradeRow weapon, UpgradeRow pickaxe, EquipmentSlot[] equipment) {
        shop = owner; weaponRow = weapon; pickaxeRow = pickaxe; slots = equipment;
    }
#endif

    private void OnEnable() { Bind(); Refresh(); }
    private void Start() { Bind(); Refresh(); }
    private void OnDisable() { Unbind(); }

    private void Bind() {
        if (!wired) {
            if (slots == null || weaponRow == null || pickaxeRow == null) return;
            foreach (var slot in slots) {
                var captured = slot;
                if (slot != null && slot.Button != null) slot.Button.onClick.AddListener(() => Select(captured));
            }
            if (weaponRow.Buy != null) weaponRow.Buy.onClick.AddListener(() => Buy(false));
            if (pickaxeRow.Buy != null) pickaxeRow.Buy.onClick.AddListener(() => Buy(true));
            wired = true;
        }
        if (bound) return;
        weapons = WeaponManager.Instance;
        upgrades = PermanentUpgradeManager.Instance;
        currency = CurrencyManager.Instance;
        if (weapons == null || upgrades == null || currency == null) return;
        if (selectedWeapon == null) selectedWeapon = weapons.CurrentWeapon;
        if (selectedPickaxe == null && weapons.IsPickaxeActive) selectedPickaxe = weapons.ActiveEquipment;
        foreach (var slot in slots) {
            if (slot == null || slot.Item == null || !weapons.IsOwned(slot.Item)) continue;
            if (slot.Item.IsPickaxe && selectedPickaxe == null) selectedPickaxe = slot.Item;
            if (!slot.Item.IsPickaxe && selectedWeapon == null) selectedWeapon = slot.Item;
        }
        currency.OnCurrencyChanged += RefreshPurchaseStates;
        upgrades.OnEquipmentUpgradeChanged += UpgradeChanged;
        weapons.OnWeaponUnlocked += EquipmentChanged;
        weapons.Changed += RefreshSlots;
        bound = true;
    }
    private void Unbind() {
        if (!bound) return;
        if (currency != null) currency.OnCurrencyChanged -= RefreshPurchaseStates;
        if (upgrades != null) upgrades.OnEquipmentUpgradeChanged -= UpgradeChanged;
        if (weapons != null) { weapons.OnWeaponUnlocked -= EquipmentChanged; weapons.Changed -= RefreshSlots; }
        bound = false;
    }
    private void EquipmentChanged(WeaponData item) { RefreshSlots(); RefreshPurchaseStates(); }
    private void UpgradeChanged(WeaponData item) {
        if(item==selectedWeapon)RefreshRow(weaponRow,selectedWeapon,false);
        if(item==selectedPickaxe)RefreshRow(pickaxeRow,selectedPickaxe,true);
    }
    private void RefreshPurchaseStates() {
        if(!bound)return;
        RefreshPurchaseState(weaponRow,selectedWeapon);
        RefreshPurchaseState(pickaxeRow,selectedPickaxe);
    }
    private void Select(EquipmentSlot slot) {
        if (!bound || shop == null || !shop.IsEquipmentTabOpen || slot.Item == null || !weapons.IsOwned(slot.Item)) return;
        if (!weapons.EquipFromShop(slot.Item, shop)) return;
        if (slot.Item.IsPickaxe) selectedPickaxe = slot.Item; else selectedWeapon = slot.Item;
        selectionFrame = Time.frameCount;
        // EquipFromShop reuses the real equipment events and saved selection.
        if(slot.Item.IsPickaxe)RefreshRow(pickaxeRow,selectedPickaxe,true);
        else RefreshRow(weaponRow,selectedWeapon,false);
        RefreshSlots();
    }
    private void Buy(bool pickaxe) {
        if (!bound || shop == null || !shop.IsEquipmentTabOpen || selectionFrame == Time.frameCount) return;
        if(!upgrades.TryUpgradeEquipment(pickaxe ? selectedPickaxe : selectedWeapon))RefreshPurchaseStates();
    }
    public void Refresh() {
        if (!bound) return;
        RefreshRow(weaponRow, selectedWeapon, false);
        RefreshRow(pickaxeRow, selectedPickaxe, true);
        RefreshSlots();
    }
    // Hidden tabs are disabled and therefore do not receive currency events.
    public void RefreshHidden() {
        if(isActiveAndEnabled)return;
        Bind();
        try { Refresh(); }
        finally { Unbind(); }
    }
    private void RefreshSlots() {
        if(!bound)return;
        foreach (var slot in slots) {
            if (slot == null || slot.Item == null) continue;
            bool owned = weapons.IsOwned(slot.Item);
            bool selected = slot.Item == (slot.Item.IsPickaxe ? selectedPickaxe : selectedWeapon);
            slot.Icon.sprite = slot.Item.InventoryIcon;
            slot.Icon.color = owned ? Color.white : new Color(.3f, .3f, .3f, .65f);
            slot.Button.interactable = owned;
            slot.Selected.enabled = owned && selected;
            Set(slot.State, !owned ? "잠김" : selected ? "선택" : "");
        }
    }
    private void RefreshRow(UpgradeRow row, WeaponData item, bool pickaxe) {
        if (row == null) return;
        int level = upgrades.GetEquipmentLevel(item);
        bool max = level == int.MaxValue;
        int cost = upgrades.GetEquipmentUpgradeCost(item);
        row.Icon.sprite = item != null ? item.InventoryIcon : null;
        Set(row.Title, item != null ? item.WeaponName : pickaxe ? "곡괭이 공격력" : "무기 공격력");
        Set(row.Level, max ? $"레벨 {level}  최대" : $"레벨 {level} → <color=#FFF270>레벨 {(long)level + 1}</color>");
        int baseAttack = upgrades.GetEquipmentBaseAttack(item);
        int bonus = upgrades.GetEquipmentAttackBonus(item);
        long total = Math.Min(int.MaxValue, (long)baseAttack + bonus);
        Set(row.Effect, (pickaxe ? "터렛 특화" : "몬스터·보스 특화") +
            $"\n공격력 : +{total} ({baseAttack} + <color=#FFF270>{bonus}</color>)");
        Set(row.Cost, max ? "최대" : $"x{cost}");
        RefreshPurchaseState(row,item);
    }
    private void RefreshPurchaseState(UpgradeRow row, WeaponData item) {
        if(row==null)return;
        bool max=upgrades.GetEquipmentLevel(item)==int.MaxValue;
        row.Buy.interactable=item!=null && upgrades.CanUpgradeEquipment(item);
        Set(row.BuyText,max ? "최대" : item==null ? "선택 필요" :
            currency.GetCurrency(CurrencyType.Dash)<upgrades.GetEquipmentUpgradeCost(item) ? "재화 부족" : "강화");
    }
    private static void Set(TMP_Text text,string value) {
        if(text!=null && text.text!=value)text.text=value;
    }
}
