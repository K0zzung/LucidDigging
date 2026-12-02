using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;

// Exercises real UI event handlers against the existing scene, without spending currency or changing saves.
public static class VerifyShopRefreshIsolation
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static int checks;
    static readonly Dictionary<TMP_Text,string> originals=new Dictionary<TMP_Text,string>();
    static object Field(object owner,string name)=>owner.GetType().GetField(name,Flags).GetValue(owner);
    static void Call(object owner,string name,params object[] args)=>owner.GetType().GetMethod(name,Flags).Invoke(owner,args);
    static void Mark(TMP_Text text){if(!originals.ContainsKey(text))originals.Add(text,text.text);text.text="__independent__";}
    static void Check(bool condition,string message){checks++;if(!condition)throw new Exception("Shop refresh isolation failed: "+message);}
    static void Restore(){foreach(var pair in originals)if(pair.Key)pair.Key.text=pair.Value;originals.Clear();}
    [MenuItem("Tools/Lucid Digging/Verify Isolated Shop Refresh")]
    public static void Verify(){
        if(!EditorApplication.isPlaying)throw new InvalidOperationException("Use Play Mode and open the shop first.");
        var shop=UnityEngine.Object.FindObjectOfType<ShopPanelController>(true);
        if(!shop.IsOpen)throw new InvalidOperationException("Open SHOP and wait for its slide to finish.");
        int tab=(int)Field(shop,"selectedTab");checks=0;
        try{
            shop.SelectTab(1);
            var panel=UnityEngine.Object.FindObjectOfType<ShopEquipmentPanel>(true);
            var weapon=(ShopEquipmentPanel.UpgradeRow)Field(panel,"weaponRow");
            var pickaxe=(ShopEquipmentPanel.UpgradeRow)Field(panel,"pickaxeRow");
            var sword=(WeaponData)Field(panel,"selectedWeapon");var tool=(WeaponData)Field(panel,"selectedPickaxe");
            Mark(weapon.Effect);Mark(pickaxe.Effect);Call(panel,"UpgradeChanged",sword);
            Check(weapon.Effect.text!="__independent__","weapon details refresh");
            Check(pickaxe.Effect.text=="__independent__","weapon purchase leaves pickaxe details untouched");Restore();
            Mark(weapon.Effect);Mark(pickaxe.Effect);Call(panel,"UpgradeChanged",tool);
            Check(pickaxe.Effect.text!="__independent__","pickaxe details refresh");
            Check(weapon.Effect.text=="__independent__","pickaxe purchase leaves weapon details untouched");Restore();
            Mark(weapon.Level);Mark(weapon.Effect);Mark(weapon.Cost);Mark(pickaxe.Level);Mark(pickaxe.Effect);Mark(pickaxe.Cost);
            Call(panel,"RefreshPurchaseStates");
            foreach(var text in originals.Keys)Check(text.text=="__independent__","wallet event must not rewrite equipment details");Restore();
            shop.SelectTab(2);
            var skills=UnityEngine.Object.FindObjectOfType<ShopSkillPanel>(true);
            var rows=(ShopSkillPanel.Row[])Field(skills,"rows");
            foreach(var changed in rows){
                foreach(var row in rows)Mark(row.Effect);
                Call(skills,"Changed",changed.Type,0);
                foreach(var row in rows)Check(row.Effect.text=="__independent__" ? row!=changed : row==changed,"only the upgraded skill refreshes");
                Restore();
            }
            foreach(var row in rows){Mark(row.Level);Mark(row.Effect);Mark(row.Cost);}
            Call(skills,"RefreshPurchaseStates");
            foreach(var text in originals.Keys)Check(text.text=="__independent__","wallet event must not rewrite skill details");Restore();
            shop.SelectTab(0);
            var hp=(TMP_Text)Field(shop,"hpLevelText");var defense=(TMP_Text)Field(shop,"defLevelText");
            Mark(hp);Mark(defense);Call(shop,"UpgradeChanged",PermanentUpgradeType.HP,0);
            Check(hp.text!="__independent__","HP badge refreshes");Check(defense.text=="__independent__","DEF badge stays untouched");Restore();
            Mark((TMP_Text)Field(shop,"currentLevelText"));Mark((TMP_Text)Field(shop,"currentValueText"));Mark(hp);Mark(defense);
            Call(shop,"CurrencyChanged");foreach(var text in originals.Keys)Check(text.text=="__independent__","wallet event must not rewrite stat details");
            Debug.Log("[ShopRefreshIsolation] PASS "+checks+" checks. Real scene UI handlers; no purchases or PlayerPrefs writes.");
        }finally{Restore();shop.SelectTab(tab);}
    }
}
