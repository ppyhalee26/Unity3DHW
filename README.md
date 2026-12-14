# 最後訊號 Last Signal

Unity 6 俯視角生存遊戲。玩家在無限延伸的基地中移動，武器自動攻擊附近敵人；透過擊殺獲取 EXP、升級武器並回復生命，生存滿 180 秒完成撤離。

本說明更新日期：2026-12-14。遊戲直接更新既有戰鬥場景與 Prefab，戰鬥主場景仍是 `LastSignal_v02.unity`，並新增教材要求的獨立 `Title.unity` 開始場景。

GitHub：<https://github.com/ppyhalee26/Unity3DHW>、<https://github.com/Kasae107/unity3DHW>。下載後由 Unity Hub 開啟倉庫根目錄；Library、Temp 等快取會由 Unity 自動建立。

## 開啟專案

| 項目 | 設定 |
| --- | --- |
| 專案資料夾 | `hw1012`（本 README 所在位置） |
| Unity Editor | `6000.6.2f1`（Unity 6.6） |
| 模板／渲染 | Universal 3D／URP 17.6.0 |
| 輸入 | Input System 1.20.0 |
| UI | uGUI 2.6.0：Title、暫停、結果、升級與 HUD；傷害數字使用 TMP；直接開戰鬥場景的歡迎畫面保留 IMGUI |
| 主場景 | `Assets/CourseGame/Generated/LastSignal_v02.unity` |

1. 由 Unity Hub 開啟 `hw1012`，使用上述 Editor 版本。
2. 開啟主場景，或使用 **Course Game → Open Last Signal**。
3. 完整流程請開啟 `Assets/CourseGame/Generated/Title.unity`，按 Play，再按「開始遊戲」；會載入既有戰鬥場景並自動開始。直接從戰鬥場景 Play 時，仍保留原本的歡迎畫面，按 Enter／「開始演練」即可。

`Assets/Scenes/SampleScene.unity` 與早期 `LastSignal_v01.unity` 保留供參考；目前戰鬥玩法請使用 v02。Build Profiles 第一個場景是 Title，第二個是 v02；其他歷史場景保留。

## 操作與目標

| 操作 | 功能 |
| --- | --- |
| WASD | 沿世界座標 XZ 平面移動，斜向速度不加倍 |
| Enter／Space | 開始演練；暫停時可繼續 |
| ESC | 暫停／繼續 |
| R | 演練中或結算後重新開始 |
| M | 開啟／關閉音效 |

武器自動選擇射程內最近的敵人，不需要手動瞄準或開火。注意閃避敵人與固定障礙物；子彈撞到障礙物也會回收。玩家生命歸零失敗，生存時間達到 180 秒勝利。結算後可再度挑戰。

## 遊戲規則

### 玩家、武器與 EXP

- 玩家生命上限 100，移動速度 5。
- 兩個武器槽環繞玩家，初始攻擊間隔分別為 0.46／0.58 秒。
- 投射物傷害 15、速度 18、射程 9.5，存活 1.6 秒後回池。
- 真正擊殺一隻敵人取得 1 EXP；敵人超出範圍或主動回收不發放 EXP。
- 首次升級需要 5 EXP；後續需求為 `ceil(前一級需求 × 1.1)`，未用完的 EXP 保留。
- 每次升級暫停戰鬥，從有效獎勵池隨機抽出最多三項，選一項後繼續。已移除原本自動增加射速與回復 18 生命的規則。

### 12/14 新增：戰鬥打擊感與完整遊戲流程

`EnemyUnit.Damaged(amount, lethal)` 在死亡事件前發送，顯示實際扣血，包含剩餘生命上限。`EnemyHitFeedback` 讓敵人材質閃白後恢復；傷害數字使用世界座標 TextMeshPro，朝向鏡頭、上飄並淡出。致死時先生成獨立純視覺替身，再讓敵人正常回池；替身以 DOTween 縮小、透明淡出並銷毀，不含 AI、血量、Collider 或 Rigidbody。

預設 Flash Duration 0.12 秒、Number Offset Y=1.5、數字 Duration 0.65 秒／Rise=1、死亡演出 0.3 秒。兩個敵人 Prefab 都已接線；每個敵人使用自己的閃白材質，回池時取消 Tween 並恢復原色，不修改共享材質。暫停及升級暫停期間，這些演出也會停止。

Title 使用原生 uGUI「開始遊戲」按鈕；遊戲中的 ESC 暫停面板提供繼續、重新開始、返回標題。勝利或死亡的結算面板顯示存活時間、擊殺數與等級，可重玩或返回 Title。`CourseSession` 仍是唯一的階段／時間控制，`GameFlowController` 只連接教材面板與場景操作；結果時間沿用 SurvivalTimer，不另外累加第二份計時。升級時不得用暫停／繼續跳過選擇。GameManager.KillCount 是擊殺唯一來源，CourseSession 與結果畫面讀取同一數值；有效擊殺仍只給一次 EXP。

原生「重新開始」會載入乾淨的戰鬥場景並自動開局；直接按 R 的原有流程仍會重載回歡迎畫面。返回標題後再開始，血量、經驗、加成、能力、擊殺與新增槽位都重新初始化。

DOTween 1.3.045 使用工作區既有官方下載快取，驗證來源與 SHA-256 後加入 Core Runtime DLL 及隨附 Modules，由 GameFlow 啟動時初始化；未加入會自動刪除升級檔的 Editor Bootstrap。套件與文字資源來源見 `Documentation/DOTween1214-integrity.json` 及 `Assets/Plugins/DOTween/readme.txt`。TMP Essentials 由專案既有 uGUI 套件匯入。

### 12/07 新增：特殊能力架構、環繞彈幕與相對權重

在原有九種獎勵外，新增「環繞彈幕」能力卡。取得後，新發射的子彈改為環繞玩家移動，保留既有傷害、碰撞與回池流程。預設半徑 2.4、角速度每秒 180 度、基礎存活時間 3.2 秒、高度 0.85；彈速加成作用於環繞角速度，壽命加成仍會乘上基礎存活時間。這些設定可在 `Rewards/OrbitAbility.asset` 調整。同類能力本局只能取得一次。

每份實際加入 Rewards 的資產都有 `Weight`：0 不出現，正整數是相對抽選權重。首次整合設定一般九項各 10、環繞 1；重新執行整合工具會保留已調整的權重。抽選先篩選 CanApply、正權重與重複資產，再加權、不放回抽出最多三項。候選不足或全為 0 時仍沿用既有隱藏卡片／恢復時間的流程。

權重不是固定出現百分比：例如只有權重 6、3、1 三項符合資格時，第一次抽到它們的機率是 60%、30%、10%；但三張卡片會把這三項全部抽出。實際出現率會隨滿血、槽位上限與已取得能力等條件改變。

`PlayerAbilities` 管理能力 Runtime；`AbilityContext` 提供 Tick、IncomingDamage、ProjectileSpawned、DamageDealt 四種擴充點。傷害修正依訂閱順序套用；傷害事件只由已綁定玩家來源的投射物發布，包含實際傷害與擊殺結果。`IProjectileMovement` 提供 Begin／Step／End，可由能力替換原本 Linear 策略；回池時會 End 並清除策略、來源，避免重用污染。暫停與升級時能力停止更新，停用玩家能力、死亡、勝利及重開會解除訂閱並清理 Runtime。

單獨提供的 `SpecialAbilityData.cs` 比壓縮檔版本新：它直接繼承 `UpgradeReward`，本專案依此整合，環繞能力資產可直接加入 Rewards。舊 `SpecialAbilityReward` 包裝接口也保留供相容使用。若透過包裝資產加入候選池，調整的是包裝資產的 Weight；不要把同一能力的 Data 與包裝同時加入。新增能力只需繼承 SpecialAbilityData、建立 Runtime 並訂閱通用事件，不需要在管理器或 Projectile 加入能力名稱判斷。

來源：`2261207.zip` 的 Lesson01、`Lesson02_Weights.zip` 的 Lesson02、單獨的 `SpecialAbilityData.cs`。影片連結依使用者指示跳過，未據此新增或宣稱完成影片內容。

### 11/30 新增：可擴充獎勵池與圖示卡片

| 獎勵 | 預設效果 |
| --- | --- |
| 生命強化 | 最大生命與目前生命 +20 |
| 立即回血 | 回復目前生命 30，滿血不抽出 |
| 傷害強化 | 新發射子彈傷害 +2 |
| 移動強化 | 移速 +0.5 |
| 攻速強化 | 攻擊間隔乘 0.9 |
| 射程強化 | 索敵射程 +1 |
| 彈速強化 | 新發射子彈速度乘 1.2 |
| 子彈存活時間 | 新發射子彈壽命乘 1.2 |
| 武器槽位 | 新增一個自動攻擊槽位，包含開場兩個在內最多八個 |

獎勵定義存放在 `Assets/CourseGame/Generated/Rewards`，由 `UpgradeReward` ScriptableObject 及其子類別提供 Title、Icon、Description、CanApply、TryApply。八個 `StatUpgradeReward` 的 Stat／Delta 和槽位獎勵可在 Inspector 編輯；百分比填 10 或 20。每張卡片包含 Button、Img_Icon、Text_Effort，藍／橘圖示由專案產生。

同一輪不重複抽到同一資產；不同資產可使用相同 Stat。有效選項只有一或兩個時隱藏多餘卡片；沒有可用獎勵時清空剩餘待選並恢復原時間倍率。多級升級每次選完後重新抽選，成功套用才扣次數。滿血不抽回血，槽位上限或無效 Prefab 不抽槽位。

攻擊間隔與攻速倍率最低 0.01。加成保存在玩家本局元件中，獎勵資產不保存累積數值。`WeaponSlot` 每次發射都從模板重算傷害、壽命、彈速，既有與新增槽位共同讀取加成；新增槽位自動環形排列並納入 HUD 射擊數統計。重新開始會清除本局加成與新增槽位。

要擴充現有屬性，建立另一個 Stat Upgrade 資產並加入 GameManager 上 LevelUpRewardController 的 Rewards 即可。複合獎勵範例 `ExampleCombinedReward` 已提供，但不加入預設九種獎勵；新增機制可繼承 UpgradeReward，不需改 UI 抽選控制器。教材提到的穿透射擊是延伸範例，本次未把它當成已提供的功能。

### 11/23 新增：升級三選一

| 選項 | 預設效果 |
| --- | --- |
| 生命強化 | 最大生命 +20，目前生命 +20；保留原本受傷量 |
| 傷害強化 | 之後新發射的每發子彈傷害 +2 |
| 移動強化 | 玩家移速 +0.5 |

11/30 起，正式遊戲的 Delta 位於各獎勵資產；玩家上的舊三個 Delta 僅保留上一課的相容接口。不同次升級仍可重複取得同一獎勵。

- `PlayerUnit.LevelChanged` 對每個真正增加的等級各發送一次事件。
- 一次連升多級會累積待選次數，選完所有獎勵才恢復戰鬥。
- 視窗打開時 `Time.timeScale = 0`，敵人、子彈、物理與生存時間都停止；uGUI 按鈕仍可互動。
- 選完恢復打開視窗前的時間倍率，不一律寫死為 1。ESC／繼續操作不能跳過升級選擇。
- 手動暫停期間取得的獎勵會等到繼續戰鬥後再顯示。
- 死亡或撤離成功會清空待選、關閉浮層，並維持結果畫面的暫停。
- `WeaponSlot` 每次從池取得子彈後，設定「模板基礎傷害＋玩家 DamageBonus」。不修改 Prefab，不追溯修改已發射子彈，也不在回池重用時累加舊傷害。
- 沿用 `CourseSession` 作為戰鬥／暫停／結果控制，不額外重建教材中的 GamePhaseController。升級浮層開啟時仍處於 Playing 階段。

| 玩家等級 | 升下一級所需 EXP | 到達此級的累積 EXP |
| --- | ---: | ---: |
| 1 | 5 | 0 |
| 2 | 6 | 5 |
| 3 | 7 | 11 |
| 4 | 8 | 18 |
| 5 | 9 | 26 |
| 6 | 10 | 35 |
| 7 | 11 | 45 |
| 8 | 13 | 56 |

### 11/09 新增：敵人等級強化

`EnemyGrowthModule` 直接讀取玩家等級，依「血量 → 傷害 → 移速」輪流強化，每次升級只輪到其中一項。兩個敵人 Prefab 都掛有此元件；敵人物件池目前使用 `Enemy_v01.prefab`。

沿用本專案的基礎值：最大生命 30、接觸傷害 9、移速 2.55。教材示例中的傷害 10／速度 3 不是強制設定，本專案保留既有數值。

| 玩家等級 | 敵人最大生命 | 接觸傷害 | 移速 | 本次新增強化 |
| --- | ---: | ---: | ---: | --- |
| 1 | 30 | 9 | 2.55 | 初始 |
| 2 | 35 | 9 | 2.55 | 生命 |
| 3 | 35 | 10 | 2.55 | 傷害 |
| 4 | 35 | 10 | 2.75 | 移速 |
| 5 | 40 | 10 | 2.75 | 生命 |
| 7 | 40 | 11 | 2.95 | 移速 |
| 10 | 45 | 12 | 3.15 | 移速 |

計算方式：

```text
upgrades = max(0, 玩家等級 - 1)
cycles = upgrades / 3（整數除法）
remainder = upgrades % 3
healthCount = cycles + (remainder >= 1 ? 1 : 0)
damageCount = cycles + (remainder >= 2 ? 1 : 0)
speedCount = cycles

目前能力 = 基礎能力 + 對應次數 × 對應 Delta
```

Inspector 預設 `Health Delta = 5`、`Damage Delta = 1`、`Move Speed Delta = 0.2`，可各自設為 0。Play Mode 修改 Delta 會重新套用目前等級。

基礎值在敵人的 Awake 快取；修改 Prefab 基礎能力後，請重新進入 Play Mode 以建立新基準。Delta 則可在 Play Mode 即時調整。

已在場上的敵人升級時，更新最大生命、傷害及速度，**不回復現有生命**。敵人重新出池時，先依目前等級計算，再由既有 `EnemyPoolMember.Activate()` 回滿新的最大生命。能力從首次快取的基礎值重新計算，因此不會因同一物件反覆回收而疊加。

### 11/09 新增：生存計時器

- `SurvivalTimer` 保存本局經過的遊戲秒數，使用 `Time.deltaTime` 累積。
- 本場景設 `Auto Start = false`，由 `CourseSession.StartRun()` 呼叫 `Begin()`；開始畫面固定為 00:00。
- 暫停時 `Time.timeScale = 0`，時間不增加；繼續時接著原時間累積。
- 玩家死亡或成功撤離會停止計時、保留結果，並只發送一次 `TimerStopped` 事件。
- `SurvivalTimerUI` 只負責讀取秒數，以 Legacy Text 顯示 `MM:SS`；整數秒未變更時不重寫文字。例如 205 秒顯示 03:25。
- 上方的「存活時間」與「撤離倒數」共用同一個 `SurvivalTimer`。`CourseSession.Elapsed` 讀取此計時器，不再另行累積第二份時間。
- 重新開始會重新載入場景，生命、EXP、等級、敵人池及計時器一併重置。

這是受暫停與時間倍率影響的遊戲時間，不是電腦時鐘或真實經過時間。

### 生成、地板與障礙物

- 每 30 秒提升生成頻率與場上上限。演練開始時每 0.9 秒生成 2 隻；90 秒後改為每批 3 隻。生成間隔最低 0.28 秒，場上上限最高 30 隻。
- 敵人池預建 30、容量上限 40；投射物池依模板區分，各預建 24、各最多 80。
- 地板邊長 12，內圈半徑 2（5×5）供鏡頭與敵人生成使用，額外預載 1 圈（總共 7×7、49 塊）。
- 內圈以外的預載地板不擴大敵人的戰鬥區域。
- 障礙物有補給箱 `SupplyCrate`、路障 `Barricade`、訊號柱 `SignalPillar` 三種。
- 每個地板節點同時顯示一種障礙物，依世界格子、清單順序及固定種子決定種類、位置與旋轉。保留重疊格子，回到已離開的格子時仍能重建一致配置。
- 每個節點按種類快取最多三個實例，不隨旅行距離持續新增地板；敵人出生點避開障礙物。
- 敵人沿用 Rigidbody 直接追蹤，不包含繞障礙物尋路。

## 程式架構

```mermaid
flowchart LR
    Shot[WeaponSlot / Projectile] --> Damage[EnemyUnit / EnemyStatus]
    Damage --> Death[Died 事件]
    Death --> GM[GameManager 發放 EXP]
    GM --> XP[PlayerUnit / PlayerExperience]
    XP --> Growth[EnemyGrowthModule]
    XP --> Choices[LevelChanged / LevelUpRewardController]
    Choices --> Rewards[UpgradeReward 資產 / PlayerUpgradeStats]
    Death --> Recycle[DeadModule / EnemyPoolMember]
    Timer[SurvivalTimer] --> Session[CourseSession 撤離與結算]
    Timer --> UI[SurvivalTimerUI]
```

| 模組 | 主要職責 |
| --- | --- |
| `PlayerMovement` | Input System、CharacterController、重力與接地 |
| `PlayerStatus`／`PlayerUnit` | 玩家生命、對外數值入口、死亡事件 |
| `PlayerExperience` | EXP、等級、每級門檻 |
| `PlayerUpgradeStats` | 本局傷害／射程加成、攻擊間隔／彈速／壽命倍率及玩家屬性接口 |
| `UpgradeReward` / `StatUpgradeReward` / `WeaponSlotUpgradeReward` | 可編輯獎勵資產、條件篩選與多型套用 |
| `UpgradeRewardCard` | 圖示、標題、效果說明與按鈕綁定 |
| `RewardWeightedPicker` | 累加相對權重、亂數落點與不放回抽選 |
| `PlayerAbilities`／`AbilityContext`／`AbilityRuntime` | 本局能力取得、通用事件、傷害修正與生命週期 |
| `SpecialAbilityData`／`SpecialAbilityReward` | 新版直接能力獎勵，以及舊版包裝接口 |
| `IProjectileMovement`／`LinearProjectileMovement`／`OrbitProjectileMovement` | 可替換的投射物物理移動策略 |
| `OrbitAbilityData` | 可調式環繞能力定義及獨立 Runtime |
| `EnemyHitFeedback`／`DamageNumber`／`DeathVisual` | 實扣血事件、閃白、TMP 浮字與獨立死亡演出 |
| `TitleMenu`／`GameFlowController` | 原生 UI 與 Title／戰鬥場景切換；沿用 CourseSession 控制時間與階段 |
| `LevelUpRewardController` | 待選佇列、有效資產隨機抽選、卡片、暫停恢復及 Game Over 優先處理 |
| `EnemyStatus`／`EnemyUnit` | 敵人生命、傷害入口、死亡事件 |
| `EnemyMovement`／`EnemyAttackModule` | Rigidbody 追蹤、接觸傷害與冷卻，提供速度／傷害設定接口 |
| `EnemyGrowthModule` | 基礎能力快取、輪流成長、依等級重新計算 |
| `WeaponSlotController`／`WeaponSlot` | 武器槽排列、最近目標搜尋、透過子彈池發射 |
| `Projectile`／`ProjectilePool` | 碰撞傷害、障礙物阻擋、壽命與多模板池 |
| `EnemyPool`／`EnemyPoolMember`／`EnemySpawner` | 敵人預建、借出、回收、重設與生成位置 |
| `DeadModule`／`GameManager` | 死亡處理、敵人登記、真正擊殺才發 EXP、GameOverStarted 事件 |
| `InfiniteGroundController`／`GroundObstacleNode` | 世界格子、預載、地板重用與障礙物快取 |
| `PlayerMovementAnimation`／`EnemyMovementAnimation` | 依實際速度切換 Idle／Run、轉向 |
| `PlayerHUD`／`EnemyHealthUI` | 玩家 HP／EXP、敵人 World Space 血條 |
| `SurvivalTimer`／`SurvivalTimerUI` | 生存時間、停止事件與 MM:SS 文字 |
| `CourseSession`／`CourseHUD` | 選單、狀態、三分鐘勝敗、獎勵選擇回饋、聲音及其他 HUD |
| `CourseEnemyFeedback` | 擊殺統計與回饋，不另外發放 EXP |
| `CourseBuilder` | Editor 場景工具、既有場景整合、驗證指令橋接 |

## 主要檔案

```text
hw1012/
├─ README.md                         本專案說明
├─ Assets/
│  ├─ Art/                           原始教材模型、貼圖、動畫
│  ├─ Scripts/                       教材系統與 11/09 新元件
│  ├─ PlayerMovement.cs              玩家移動
│  ├─ WeaponSlot.cs                  自動索敵與發射
│  ├─ WeaponSlotController.cs        武器槽排列
│  ├─ Projectile.cs                  投射物傷害與回池
│  └─ CourseGame/
│     ├─ Scripts/                    遊戲狀態、HUD、回饋與驗證
│     ├─ Editor/CourseBuilder.cs     Editor 整合工具
│     ├─ SourceAnimations/           設定循環的教材動畫副本
│     └─ Generated/
│        ├─ LastSignal_v02.unity      目前主場景
│        ├─ Prefabs/                 Ground、Enemy、Projectile、障礙物
│        ├─ Materials/               專案材質
│        └─ Mesh_v01.controller      Idle／Run，無 Parameter／Transition
├─ Packages/manifest.json            套件版本
├─ ProjectSettings/                  專案與 Build Settings
├─ Documentation/                    原有操作說明、素材清單與歷史備份
└─ CourseGameVerification/           Play Mode 結果、狀態與畫面證據
```

根目錄 `Assets/` 與 `Assets/Scripts/` 中的腳本位置沿用既有配置，請勿重複匯入同名類別。角色 Animator 位於模型的骨架 `Root`，視覺縮放位於 Animator 外層，以避免動畫重寫模型比例。

## 教材來源與整合範圍

原始教材位於 `E:\嶺東作業\3D遊戲專案實務\上課教材`，本次沒有修改教材來源。

| 日期／教材 | 整合內容 |
| --- | --- |
| 20260907 ArtPack、20260914 | 原始角色／場景模型、3D 專案、WASD 移動與接地 |
| 20260917、20260921 | 武器槽、索敵、投射物、傷害、死亡 |
| 20261005 | 模型與 Idle／Run 動畫 |
| 20261012 | 敵人／投射物池、持續生成、跟隨鏡頭、無限地板 |
| 20261019、MultiPrefab_Obstacle_Lesson、Unity3D_HP_EXP | 障礙物預載、固定世界格子、HP／EXP／等級 UI |
| Unity6_3D_20261109.pptx／zip | 敵人輪流強化、Delta 參數、傷害／移速設定接口 |
| Unity6_3D_20261109Time.pptx／zip | 生存計時器、死亡停表、MM:SS 顯示、事件解耦 |
| Unity6_3D_20261123.pptx | 升級三選一、連升佇列、時間倍率恢復、傷害加成與結算優先 |
| Unity6_3D_ExpandableRewards_Lesson.pptx / Code.zip / Part2.zip | 九種獎勵資產、隨機不重複三選一、武器槽位擴充、圖示卡片與擴充範例 |
| 2261207.zip / SpecialAbilityData.cs | 通用能力 Runtime／事件與投射物策略、新版直接能力獎勵接口、環繞能力練習 |
| Lesson02_Weights.zip | Reward Weight、正權重候選篩選、加權不放回與邊界流程 |
| 20261214 L1.7z / Lesson03.pptx | Damaged 事件、DOTween 閃白、TMP 傷害數字與獨立死亡替身 |
| 20261214 L2.7z / Lesson05.pptx | Title、原生暫停／結果面板、唯一擊殺計數、重玩與返回標題 |

## 驗證與限制

12/14 四組 Editor 檢查合計 **232 項通過、0 項失敗**。新增回饋與完整流程共 39 項，涵蓋實際扣血事件順序、連續閃白、60 次敵人回池復原、TMP 浮字、獨立死亡演出、暫停時間與 Tween、原生按鈕、跨場景重玩、Title 返回與重新開局。原有玩法 107 項、獎勵 39 項、能力／權重 47 項亦重新通過；最終範圍與限制見 `CourseGameVerification/Validation1214-summary.json`。實際滑鼠另確認標題開始、選擇升級及暫停返回標題。

能力／權重的固定種子抽樣只驗證趨勢，不等於每局遊戲或三張卡片的精確出現率。流程的勝利路徑使用既有短計時／直接結果路徑驗收，不代表重新完成三分鐘難度驗收。

測試證據：

- `CourseGameVerification/PlayMode-results-v02.txt`：既有玩法回歸檢查。
- `CourseGameVerification/Rewards1130-results.txt`：11/30 九種獎勵、圖示卡片、隨機抽選、槽位與武器加成檢查。
- `CourseGameVerification/Abilities1207-results.txt`：12/7 能力、環繞、權重與生命週期檢查。
- `CourseGameVerification/FeedbackFlow1214-results.txt`：12/14 戰鬥回饋與跨場景完整流程檢查。
- `CourseGameVerification/Runtime-errors-1214.txt`：12/14 最終 Play Mode 與回歸測試的錯誤擷取。
- `CourseGameVerification/Title-preview-1214.png`、`Result-preview-1214.png`、`Feedback-preview-1214.png`：實際 Editor 畫面證據。
- `CourseGameVerification/Verification-summary-v02.md`：驗證範圍與限制。
- `CourseGameVerification/Game-preview-v01.png`：12/7 含環繞能力的卡片畫面。
- `CourseGameVerification/Orbit-preview-1207.png`：實際環繞彈幕遊戲畫面。視覺驗收透過 Editor 示範指令先提供一次 EXP 與包含環繞的三張卡片，使用滑鼠選取能力後觀察真實遊戲，不代表自然抽中率；示範不寫入最高擊殺紀錄，結束後已重開。

驗證在目前 Windows 電腦上的 Unity Editor Play Mode 進行。成長測試透過實際 `PlayerExperience` 加入 EXP 升級；勝利路徑採縮短目標時間測試，不能當成完整 180 秒的難度平衡驗收。`Endurance-v01.txt`／`Endurance-v02.txt` 是 10/12 的歷史三分鐘測試，不能代表本次擴充版已完成三分鐘耐久測試。

目前沒有在本次要求中輸出或驗證獨立執行檔、手機、手把或其他裝置。教材沒有配樂、專用攻擊／死亡動畫；目前使用簡短合成音效與 Idle／Run 動畫。

## 後續調整

- 敵人強化：修改敵人 Prefab 的 `EnemyGrowthModule` 三個 Delta；修改基礎值時調整 EnemyStatus、EnemyAttackModule、EnemyMovement 的原始欄位。
- 演練長度：修改場景 `CourseSession.Duration`；生存時間與撤離倒數會沿用同一計時來源。
- EXP 門檻：修改玩家 `PlayerExperience.First Level Requirement`。後續成長比例由 PlayerExperience 控制。
- 生成難度：調整 `EnemySpawner.SetDifficulty()`，與 EnemyGrowthModule 的能力成長分開。
- 升級選項：編輯 Rewards 內的資產及控制器的 Rewards 清單；場景接線由 **Course Game → Apply November 30 expandable rewards** 直接更新既有場景。已存在的獎勵資產自訂數值會保留。
- 12/7 能力與權重：使用 **Course Game → Apply December 7 abilities and weights** 更新現有場景。環繞資產位於 Rewards/OrbitAbility；其他獎勵的 Weight 直接在原資產編輯。再次套用不覆蓋自訂權重。
- 12/14 戰鬥回饋與流程：使用 **Course Game → Apply December 14 feedback and game flow** 接線。TMP 傷害數字與兩種死亡替身在 Generated/Prefabs；EnemyHitFeedback 參數位於原敵人 Prefab。流程控制器位於永遠啟用的 GameFlow，面板位於 GameFlowCanvas。
- 障礙物：修改 Ground Prefab 的 ObstacleNode 候選清單、種子與邊界距離。
- 重新接線：**Course Game → Apply November 9 lessons to current scene** 會直接更新目前主場景與敵人 Prefab，不另存新版本。**Build Last Signal v02** 會重新產生整個場景；一般場景美術調整後不要隨意執行重建。
