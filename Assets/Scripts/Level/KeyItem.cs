using UnityEngine;

// 掛在 RoomKey / ExitKey prefab 上，只記錄「這把鑰匙是哪一把」。
// keyId: "A" "B" "C" "D"（房門）或 "Exit"（出口）。由 ItemSystem / Cabinet 在生成時填入。
// 怎麼抓起來、怎麼插進鎖孔是陳愷宥的互動，他讀這個 keyId 後呼叫 Door.TryUnlock(keyId)。
public class KeyItem : MonoBehaviour
{
    public string keyId;
}
