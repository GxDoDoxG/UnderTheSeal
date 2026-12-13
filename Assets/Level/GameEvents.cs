using System;

// 如果你的 repo 已經有事件介面，就用你原本的，只要事件名稱一致即可。
public enum ItemType { Empty, RoomKey, BlueDrink, GreenDrink, Mug }

public static class GameEvents
{
    public static event Action<int> OnDayStart;
    public static event Action OnPlayerCaught;
    public static event Action<Cabinet> OnCabinetOpened;
    public static event Action<string> OnDoorOpened;

    public static void DayStart(int day)        => OnDayStart?.Invoke(day);
    public static void PlayerCaught()           => OnPlayerCaught?.Invoke();
    public static void CabinetOpened(Cabinet c) => OnCabinetOpened?.Invoke(c);
    public static void DoorOpened(string keyId) => OnDoorOpened?.Invoke(keyId);
}
