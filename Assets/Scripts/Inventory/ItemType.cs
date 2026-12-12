public enum ItemType
{
    BlueDrink,   // 藍色飲料：短時間加速
    GreenDrink,  // 綠色飲料：瞬間回滿體力
    Mug,         // 馬克杯：丟出暈眩怪物
    Key          // 鑰匙：開啟上鎖的門
}

public static class ItemHelper
{
    public static string GetDisplayName(ItemType type)
    {
        return type switch
        {
            ItemType.BlueDrink => "Blue Drink(Speed)",
            ItemType.GreenDrink => "Green Drink(Stamina)",
            ItemType.Mug => "Mug",
            ItemType.Key => "Key",
            _ => type.ToString()
        };
    }
}