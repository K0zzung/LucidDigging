using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Only binds scene objects; creation is performed once by the explicit Editor command.
public sealed class ShopSkillPanel : MonoBehaviour
{
    [Serializable] public sealed class Row {
        public PermanentUpgradeType Type;
        public TMP_Text Level, Effect, Cost, BuyText;
        public Button Buy;
    }
    [SerializeField] private ShopPanelController shop;
    [SerializeField] private PlayerSkillController skills;
    [SerializeField] private Row[] rows;
    private PermanentUpgradeManager upgrades;
    private CurrencyManager currency;
    private bool wired, bound;
    private void OnEnable() { Bind(); Refresh(); }
    private void Start() { Bind(); Refresh(); }
    private void OnDisable() {
        Unbind();
    }
    private void Unbind() {
        if (!bound) return;
        if (upgrades != null) upgrades.OnUpgradeLevelChanged -= Changed;
        if (currency != null) currency.OnCurrencyChanged -= RefreshPurchaseStates;
        bound = false;
    }
    private void Bind() {
        if (!wired && rows != null) {
            foreach (var row in rows) { var target = row; row.Buy.onClick.AddListener(() => Buy(target)); }
            wired = true;
        }
        if (bound || rows == null) return;
        upgrades = PermanentUpgradeManager.Instance; currency = CurrencyManager.Instance;
        if (upgrades == null || currency == null) return;
        upgrades.OnUpgradeLevelChanged += Changed;
        currency.OnCurrencyChanged += RefreshPurchaseStates;
        bound = true;
    }
    private void Changed(PermanentUpgradeType type, int level) {
        if(!bound)return;
        foreach(var row in rows)if(row.Type==type){RefreshRow(row);break;}
    }
    private void RefreshPurchaseStates() {
        if(!bound)return;
        foreach(var row in rows)RefreshPurchaseState(row);
    }
    private void Buy(Row row) {
        if (!bound || shop == null || !shop.IsSkillTabOpen) return;
        if(!upgrades.TryUpgrade(row.Type, upgrades.GetCurrencyType(row.Type)))RefreshPurchaseState(row);
    }
    public void Refresh() {
        if (!bound) return;
        foreach(var row in rows)RefreshRow(row);
    }
    public void RefreshHidden() {
        if(isActiveAndEnabled)return;
        Bind();
        try { Refresh(); }
        finally { Unbind(); }
    }
    private void RefreshRow(Row row) {
        int level=upgrades.GetLevel(row.Type),cost=upgrades.GetUpgradeCost(row.Type);
        bool max=level==int.MaxValue;
        Set(row.Level,max ? $"레벨 {level}  최대" : $"레벨 {level} → <color=#FFF270>레벨 {(long)level+1}</color>");
        Set(row.Effect,Preview(skills,row.Type));
        Set(row.Cost,max ? "최대" : $"x{cost}");
        RefreshPurchaseState(row);
    }
    private void RefreshPurchaseState(Row row) {
        bool max=upgrades.GetLevel(row.Type)==int.MaxValue;
        row.Buy.interactable=shop!=null && shop.IsSkillTabOpen && upgrades.CanUpgrade(row.Type,upgrades.GetCurrencyType(row.Type));
        Set(row.BuyText,max ? "최대" : currency.GetCurrency(upgrades.GetCurrencyType(row.Type))<upgrades.GetUpgradeCost(row.Type) ? "재화 부족" : "강화");
    }
    private static void Set(TMP_Text text,string value) {
        if(text!=null && text.text!=value)text.text=value;
    }
    public static string Preview(PlayerSkillController source, PermanentUpgradeType type) {
        if (source == null) return "";
        float step = source.GetPermanentUpgradeStep(type);
        if (type == PermanentUpgradeType.Shield) {
            int current = source.GetCurrentShieldDefenseBonus();
            return $"일정 시간 방어력 증가\n방어력 +{current} → +{current + step:0}";
        }
        float value = type == PermanentUpgradeType.Dash ? source.GetCurrentDashAttackPercent() : source.GetCurrentShockwaveAttackPercent();
        string description = type == PermanentUpgradeType.Dash ? "진행 방향으로 돌진 공격" : "주변 범위에 충격파 공격";
        return $"{description}\n공격력 {value:0}% → {value + step:0}%";
    }
#if UNITY_EDITOR
    public void ConfigureEditor(ShopPanelController owner, PlayerSkillController source, Row[] offers) {
        shop = owner; skills = source; rows = offers;
    }
#endif
}
