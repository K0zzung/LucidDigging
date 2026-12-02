using System;
using UnityEngine;

public enum TutorialStage { HP, Movement, Combat, Dash, Shield, Shockwave, Inventory, CardGrowth, MonsterExperience, CardBonuses, ShopOpen, ShopMaterials, ShopUpgrade }
[Serializable]
public sealed class TutorialStep {
    public TutorialStage stage;
    public string title;
    [TextArea(2,5)] public string description;
    public RectTransform target;
    public bool pauseGameplay;
}
