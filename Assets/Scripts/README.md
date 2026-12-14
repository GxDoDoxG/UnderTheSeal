# Scripts

## 遊戲流程
開始 → 第 1 天 → 用 Exit 鑰匙開出口門 → 第 2 天 → 第 3 天 → 開出口門 → 傳送到長廊，追逐戰 → 跑到底 →「你逃脫了!!!」→ 按互動鍵從第 1 天重來
被抓：Jumpscare → 黑幕 → 回重生點，同一天繼續（追逐戰中被抓 → 回長廊起點重來）

## 檔案
| 資料夾 | 檔案 | 做什麼 |
|---|---|---|
| Core | `GameCore.cs` | `ItemType`、所有介面（`IInteractable`、`IStunnable`、`IMonsterState`）、`GameEvents` |
| | `GameManager.cs` | 遊戲流程：天數、換天、重生、追逐戰、逃脫畫面 |
| Player | `PlayerControllerAndStamina.cs` | 移動、轉視角、衝刺、體力 |
| | `PlayerInteractor.cs` | 相機往前射線，對 `IInteractable` 按互動鍵 |
| | `PlayerInventory.cs` | 道具 4 格（飲料、馬克杯）＋鑰匙（A~D、Exit，不佔格子） |
| Level | `ItemSystem.cs` | 新的一天／被抓時，隨機刷新櫃子、內容、逃生鑰匙 |
| | `Cabinet.cs`、`Door.cs` | 櫃子、門（門有填鑰匙就上鎖） |
| | `ItemPickup.cs` | 可以撿的道具和鑰匙 |
| | `ThrownMug.cs` | 丟出去的馬克杯，砸到怪物暈 5 秒 |
| | `CabinetSlot.cs`、`KeyPoint.cs` | 場景標記：櫃子位置、逃生鑰匙位置 |
| | `PlayerTrigger.cs` | 玩家走進範圍就觸發（落石、長廊盡頭） |
| | `FallingRocks.cs` | 子物件的 cubes 掉下來 |
| UI | `PlayerHUD.cs`、`HeldItemVisual.cs` | 體力條、提示、道具與鑰匙、手上的模型 |
| Monster | `MonsterBrain.cs` | 巡邏怪：視覺、聽覺、徘徊／追緝／停留／暈眩／抓到玩家 |
| | `PathNode.cs` | 轉角點＋算路徑 |
| | `SafeZone.cs` | 安全區 |
| | `MonsterFootsteps.cs` | 怪物腳步聲 |
| | `ChaseMonster.cs` | 追逐戰怪物 |

## GameEvents
| 事件 | 誰發 | 誰聽 |
|---|---|---|
| `DayStart(day)` | GameManager | 道具刷新、門重置、清鑰匙、怪物出現／回起點、落石和觸發區重置 |
| `PlayerCaught()` | 巡邏怪 Jumpscare 演完、追逐戰怪物碰到玩家 | GameManager 重生、道具刷新、門重置、清鑰匙、怪物原地回去徘徊、落石重置 |
| `DoorOpened(keyId)` | 用鑰匙開鎖 | GameManager（Exit → 下一天／追逐戰） |
| `Noise(position)` | 每次開門、開櫃子 | 巡邏怪 |
