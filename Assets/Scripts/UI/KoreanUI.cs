using System.Collections.Generic;
using System.Text.RegularExpressions;

// Display strings only: equipment IDs, resource names and save keys remain untouched.
public static class KoreanUI
{
    static readonly Dictionary<string,string> words=new Dictionary<string,string>(System.StringComparer.OrdinalIgnoreCase){
        {"PLAY","시작하기"},{"SHOP","상점"},{"PAUSE","일시정지"},{"RESUME","계속하기"},{"SETTINGS","설정"},{"EXIT","종료"},
        {"DREAM ENDED","탐사 종료"},{"Press any key to sleep again","아무 키나 눌러 다시 시작"},{"Press any key to sleep again...","아무 키나 눌러 다시 시작"},{"Wake Up!","꿈에서 깨어났습니다"},{"Best Dream","최고 탐사 기록"},{"BEST","최고 기록"},{"NEW RECORD!","최고 기록 경신!"},
        {"LUCID FRAGMENTS","꿈의 파편"},{"INVENTORY","장비 보관함"},{"DASH","돌진"},{"SHIELD","보호막"},{"SHOCKWAVE","충격파"},
        {"StoneSword","돌 검"},{"Arondight","아론다이트"},{"DragonSword","드래곤 소드"},{"WolfSword","늑대 검"},
        {"StoneAxe","[곡괭이]돌"},{"StonePickaxe","[곡괭이]돌"},{"ArondightPickAxe","[곡괭이]아론다이트"},{"ArondightAxe","[곡괭이]아론다이트"},
        {"DragonPickaxe","[곡괭이]드래곤"},{"DragonAxe","[곡괭이]드래곤"},{"HADES","하데스"},{"DRAGON","드래곤"},
        {"Common","일반"},{"Rare","희귀"},{"Heroic","영웅"},{"Epic","영웅"},{"Legendary","전설"},{"Nightmare","악몽"},
        {"EQUIPPED","사용 중"},{"LOCKED","잠김"},{"Upgrade","강화"},{"Level","레벨"},{"MAX","최대"},{"HP","체력"},{"ATK","공격력"},{"DEF","방어력"}
    };
    static readonly Regex tokens=new Regex(@"(?<![A-Za-z])(?:ArondightPickaxe|ArondightAxe|DragonPickaxe|StonePickaxe|DragonSword|StoneSword|DragonAxe|StoneAxe|Arondight|WolfSword|SHOCKWAVE|SHIELD|DASH|HADES|DRAGON|Nightmare|Legendary|Heroic|Common|Rare|Epic|MAX|ATK|DEF|HP)(?![A-Za-z])",RegexOptions.IgnoreCase);
    public static string Display(string value){
        if(string.IsNullOrEmpty(value))return value;
        if(words.TryGetValue(value.Trim(),out string translated))return translated;
        string result=tokens.Replace(value,m=>words[m.Value]);
        return result.Replace("Lv.","레벨 ").Replace("Lv", "레벨");
    }
}
