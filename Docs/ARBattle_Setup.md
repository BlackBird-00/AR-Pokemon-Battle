# AR 宝可梦式卡片对战项目配置说明

本文档说明当前 Unity + Vuforia AR 卡片对战原型的代码结构、Unity 场景配置方式、目前已完成的功能，以及后续建议优化路线。

## 一、当前阶段已完成的功能

当前代码已经完成一个可运行的基础玩法框架，目标是先把“识别卡片 -> 登记己方 -> 双卡触发战斗 -> 回合制出招 -> 胜利后处理”的主流程跑通。

### 1. AR 卡片识别接入

已完成脚本：

- `Assets/Scripts/CardController.cs`

功能：

- 挂在 Vuforia 的 `Image Target` 上。
- 监听 Vuforia 识别状态。
- 识别到卡片时通知 `GameManager`。
- 丢失卡片时通知 `GameManager`。
- 自动根据角色配置生成对应模型。
- 非战斗状态下，模型跟随卡片显示。
- 战斗开始后，模型可从卡片下切换到固定战斗位置。

### 2. 角色数据配置

已完成脚本：

- `Assets/Scripts/CharacterData.cs`

功能：

- 使用 Unity `ScriptableObject` 配置角色。
- 支持角色 ID、名称、模型、初始等级、最大等级、血量、蓝量、攻击、防御、描述。
- 支持配置技能列表。
- 支持根据等级计算最大血量和最大蓝量。

### 3. 技能数据配置

已完成脚本：

- `Assets/Scripts/SkillData.cs`

功能：

- 使用 Unity `ScriptableObject` 配置技能。
- 支持技能名称、目标类型、蓝量消耗、威力、是否治疗。
- 支持攻击敌人或治疗自己。

### 4. 己方角色登记

已完成脚本：

- `Assets/Scripts/PlayerRoster.cs`

功能：

- 玩家可以把当前识别到的单张卡登记为己方角色。
- 已登记角色会写入 `PlayerPrefs`。
- 再次打开游戏后，可以继续识别为己方角色。

### 5. 单卡详情模式

已完成脚本：

- `Assets/Scripts/GameManager.cs`
- `Assets/Scripts/UIManager.cs`

功能：

- 场景中只有一张卡片时，显示角色详情 UI。
- 详情 UI 可显示角色名称、等级、血量、蓝量、描述。
- 未登记的角色会显示“登记为己方”的按钮。

### 6. 双卡对战触发

已完成脚本：

- `Assets/Scripts/GameManager.cs`

功能：

- 当场景中识别到两张或更多卡片时，会尝试寻找一张己方卡和一张敌方卡。
- 如果找到“己方 + 敌方”的组合，会显示对战确认弹窗。
- 如果没有己方角色，会提示先登记一张己方卡。

### 7. 回合制战斗

已完成脚本：

- `Assets/Scripts/BattleManager.cs`
- `Assets/Scripts/RuntimeCharacter.cs`

功能：

- 玩家先手。
- 玩家点击技能按钮释放技能。
- 技能会消耗 MP。
- 攻击技能会扣除敌方 HP。
- 治疗技能可以回复目标 HP。
- 敌方由电脑自动选择可用技能。
- 如果角色没有配置技能，会自动使用普通攻击。
- 玩家胜利后进入结果处理。
- 玩家失败后显示失败结果。

### 8. 战斗中模型锁定

已完成脚本：

- `Assets/Scripts/CardController.cs`
- `Assets/Scripts/BattleManager.cs`

功能：

- 进入战斗后，角色模型不再继续跟随卡片。
- 模型会被移动到 `BattleManager` 中配置的固定位置。
- 这样玩家手抖、卡片短暂丢失识别时，不会中断战斗。
- 战斗结束后，模型会回到卡片跟随模式。

### 9. 胜利后的处理

已完成脚本：

- `Assets/Scripts/BattleManager.cs`
- `Assets/Scripts/UIManager.cs`

功能：

- 胜利后可以选择招揽敌方角色。
- 招揽后敌方角色会加入己方卡组。
- 胜利后也可以选择击杀并让己方角色升级。

目前升级只作用于本次运行时角色数据，还没有做完整的等级存档系统。

## 二、Unity 场景配置步骤

### 1. 创建管理器对象

在场景中创建一个空物体，命名为：

```text
ARBattleManagers
```

给它添加以下组件：

```text
PlayerRoster
GameManager
BattleManager
UIManager
```

### 2. 配置 BattleManager

在场景中创建两个空物体，用作战斗时角色固定位置。

建议命名：

```text
PlayerBattleSlot
EnemyBattleSlot
```

推荐做法：

- 可以作为 AR Camera 的子物体，放在手机画面前方。
- 也可以放在环境平面锚点上，让模型站在现实桌面或地面上。

然后在 `ARBattleManagers` 的 `BattleManager` 组件中赋值：

```text
Player Battle Slot -> PlayerBattleSlot
Enemy Battle Slot  -> EnemyBattleSlot
```

这两个位置就是进入战斗后，双方模型锁定显示的位置。

### 3. 创建角色数据

在 Unity Project 面板中右键：

```text
Create > AR Battle > Character
```

为每个卡片角色创建一个 `CharacterData`。

需要配置：

```text
Character ID      唯一角色 ID
Character Name    角色名称
Model Prefab      角色模型预制体
Start Level       初始等级
Max Level         最大等级
Base Max HP       基础生命值
Base Max MP       基础蓝量
Attack            攻击
Defense           防御
Skills            技能列表
Description       角色描述
```

注意：

- `Character ID` 必须唯一。
- `Model Prefab` 必须是可以实例化的模型预制体。
- 如果暂时没有技能，也可以先不填，战斗时会使用普通攻击。

### 4. 创建技能数据

在 Unity Project 面板中右键：

```text
Create > AR Battle > Skill
```

为角色创建技能。

需要配置：

```text
Skill Name    技能名称
Target        Enemy 或 Self
MP Cost       蓝量消耗
Power         技能威力
Heals         是否为治疗技能
Description   技能描述
```

配置好后，把技能拖进角色 `CharacterData` 的 `Skills` 列表中。

### 5. 配置 Vuforia Image Target

每张可识别卡片都需要一个 Vuforia `Image Target`。

在每个 `Image Target` 上添加：

```text
CardController
```

然后配置：

```text
Data                    对应的 CharacterData
Model Root              模型挂载点，可不填
Model Local Position    模型在卡片上的本地位置
Model Local EulerAngles 模型在卡片上的本地旋转
Model Local Scale       模型在卡片上的本地缩放
```

推荐做法：

- 在 `Image Target` 下创建一个子物体 `ModelRoot`。
- 把 `ModelRoot` 拖到 `CardController` 的 `Model Root`。
- 通过调整 `ModelRoot` 或 `Model Local Position/Rotation/Scale` 来校正模型位置。

### 6. 配置 UI Canvas

创建一个 Canvas，建议使用 `Screen Space - Overlay`。

需要准备以下 UI 面板：

```text
DetailPanel
BattlePromptPanel
BattlePanel
ResultPanel
MessagePanel
```

然后把它们拖到 `UIManager` 对应字段。

### 7. DetailPanel 配置

详情面板用于单卡识别时显示角色信息。

建议包含：

```text
Name Text
HP Text
MP Text
Description Text
Register Button
```

在 `UIManager` 中赋值：

```text
Detail Panel
Detail Name Text
Detail Hp Text
Detail Mp Text
Detail Desc Text
Register Button
```

按钮绑定：

```text
Register Button -> UIManager.OnRegisterButtonClick
```

### 8. BattlePromptPanel 配置

对战确认面板用于检测到己方和敌方卡片时弹出。

建议包含：

```text
Prompt Text
Confirm Button
Cancel Button
```

按钮绑定：

```text
Confirm Button -> UIManager.OnBattleConfirmClick
Cancel Button  -> UIManager.OnBattleCancelClick
```

### 9. BattlePanel 配置

战斗面板用于回合制对战。

建议包含：

```text
Player Name Text
Player HP Text
Player MP Text
Enemy Name Text
Enemy HP Text
Enemy MP Text
Turn Text
Battle Log Text
Skill Button 0
Skill Button 1
Skill Button 2
Skill Button 3
```

在 `UIManager` 的 `Skill Buttons` 数组中依次放入 4 个技能按钮。

按钮绑定：

```text
Skill Button 0 -> UIManager.OnSkillButton0
Skill Button 1 -> UIManager.OnSkillButton1
Skill Button 2 -> UIManager.OnSkillButton2
Skill Button 3 -> UIManager.OnSkillButton3
```

### 10. ResultPanel 配置

结果面板用于显示胜负结果。

建议包含：

```text
Result Text
Kill Button
Recruit Button
Close Button
```

按钮绑定：

```text
Kill Button    -> UIManager.OnKillButtonClick
Recruit Button -> UIManager.OnRecruitButtonClick
Close Button   -> UIManager.OnCloseResultButtonClick
```

说明：

- 胜利时会显示击杀和招揽按钮。
- 失败时可以只显示关闭按钮。

### 11. MessagePanel 配置

消息面板用于显示简单提示。

建议包含：

```text
Message Text
Close Button
```

当前脚本没有单独写关闭消息按钮，可以直接让关闭按钮调用：

```text
UIManager.HideAllPanels
```

## 三、推荐首次测试流程

按以下顺序测试最稳：

```text
1. 打开场景
2. 扫描第一张卡
3. 查看角色详情面板是否出现
4. 点击登记为己方
5. 扫描第二张卡
6. 检查是否弹出对战确认面板
7. 点击确认进入战斗
8. 点击技能按钮出招
9. 等待敌方自动出招
10. 打赢后测试招揽
11. 再测试击杀升级
```

如果还没有做技能，也可以直接进入战斗，系统会显示并使用 `Basic Attack`。

## 四、后续优化和完善路线

下面是建议的开发顺序，优先把基础体验打磨稳定，再扩展玩法深度。

### 第一阶段：完善基础可玩性

目标：让当前原型稳定、顺手、可演示。

建议优化：

```text
1. 给 UI 换成中文显示
2. 补充血条和蓝条 Slider
3. 增加技能冷却或技能类型
4. 增加战斗开始、攻击、受击、胜利、失败动画
5. 增加音效和简单特效
6. 增加战斗中返回按钮
7. 增加战斗中防止重复点击技能的保护
```

当前脚本中内置提示暂时使用英文，是为了避免当前工程编码导致中文字符串乱码。推荐后续用 Text 组件或本地化表统一配置中文。

### 第二阶段：完善养成系统

目标：让“登记、升级、招揽、卡组”成为完整循环。

建议新增：

```text
1. 角色等级存档
2. 当前经验值
3. 升级所需经验
4. 技能解锁等级
5. 技能替换和搭配界面
6. 己方卡组列表
7. 角色详情中的升级按钮
8. 角色属性成长曲线
```

目前 `PlayerRoster` 只保存“是否拥有该角色”，还没有保存等级、经验、技能搭配。

### 第三阶段：完善战斗系统

目标：让回合制对战更像宝可梦式策略玩法。

建议新增：

```text
1. 属性克制，比如火、水、草、电
2. 暴击、闪避、命中率
3. 防御、蓄力、回复、状态技能
4. 中毒、灼烧、眩晕、护盾等状态
5. 速度属性，决定先后手
6. 敌方 AI 策略
7. 战斗奖励结算
8. 战斗失败惩罚或恢复机制
```

当前敌方 AI 只是选择第一个可用技能，后续可以改成根据血量、蓝量、克制关系做决策。

### 第四阶段：优化 AR 体验

目标：让 AR 识别和交互更稳定。

建议优化：

```text
1. 战斗开始后模型锁定到 AR 平面
2. 支持手动点击地面放置战斗场地
3. 增加识别丢失后的短暂容错时间
4. 单卡浏览时支持旋转、缩放模型
5. 战斗中固定镜头 UI，不依赖卡片持续识别
6. 增加卡片识别质量提示
```

当前已经实现“进入战斗后模型从卡片切换到固定 Battle Slot”，这是解决手抖丢失识别的第一步。后续更推荐接入平面检测或自定义 Anchor，把角色真正放到桌面上。

### 第五阶段：内容和表现升级

目标：让游戏从原型变成完整小游戏。

建议新增：

```text
1. 多个角色和稀有度
2. 多套卡片图
3. 角色 3D 动画控制器
4. 技能粒子特效
5. 战斗 UI 动效
6. 图鉴系统
7. 新手引导
8. 胜利结算页面
9. 主菜单和设置页面
```

### 第六阶段：数据结构工程化

目标：让后续扩展不会越来越乱。

建议优化：

```text
1. 把角色运行时数据和配置数据彻底分离
2. 建立 SaveData 存档结构
3. 用 JSON 保存玩家卡组、等级、经验、技能
4. 增加 DataManager
5. 增加 BattleState 状态机
6. 增加事件系统，减少 Manager 之间直接调用
7. 增加可配置的伤害公式
```

当前代码适合原型阶段，结构清晰但还比较直接。等功能变多后，建议逐步拆成更完整的数据层、战斗层、UI 层。

## 五、当前代码的注意事项

### 1. 中文显示问题

当前脚本中的默认提示大多使用英文，是为了避免工程编码导致中文字符串在脚本中乱码。

推荐做法：

```text
1. UI 上的按钮文字直接在 Unity Text 组件里写中文
2. 后续建立 Localization 表
3. 脚本只传 Key，不直接写大量中文
```

### 2. 等级升级还没有持久化

当前“击杀升级”只会让本次战斗中的运行时角色升级。

后续需要增加：

```text
OwnedCharacterSaveData
level
exp
equippedSkillIds
```

### 3. 招揽只保存拥有状态

当前招揽敌人后，只会保存该角色已拥有。

后续可以补充：

```text
招揽成功率
招揽消耗道具
重复角色转化为碎片
角色加入卡组后的默认等级
```

### 4. UI 需要手动绑定

当前代码不会自动生成 UI，需要在 Unity Inspector 中手动把 Panel、Text、Button 绑定到 `UIManager`。

### 5. 未在命令行完成 Unity 编译

当前电脑环境没有可用的 .NET SDK 或 Unity 命令行编译入口，所以没有在命令行跑完整编译。

建议你下一步在 Unity Editor 中打开工程，查看 Console 是否有编译错误。如果有报错，可以把 Console 的错误内容发给我，我再继续修。

## 六、建议下一步

优先按这个顺序继续：

```text
1. 在 Unity 中绑定 Manager、UI、Image Target
2. 创建两个 CharacterData
3. 创建两个 SkillData
4. 用两张 Vuforia 图片卡测试识别
5. 先跑通单卡详情和登记
6. 再跑通双卡对战
7. 最后补中文 UI、血条、动画和技能特效
```
