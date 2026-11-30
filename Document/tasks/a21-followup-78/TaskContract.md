# #78 普通征伐进度与觉醒安徒恩专用奖励

## 范围与交付

核对 [Issue 正文与协议补充](https://github.com/Gloria-GK-406/DNF-JP-86-Server/issues/78#issuecomment-7240508471)，基线为开始核对时的远端 `main` `d51f0f5b367f137ff3db275be73098bd74918fa8`。核对普通频道的征伐进度、觉醒专用奖励，以及两者的入场、次数和归属边界。能从现行资源、A21 或同地区发布规则确定的内容直接记录，接线须有足够证据支撑端到端行为。实机由用户另行安排。本轮在独立任务分支做取证、自动检查和本地提交。

## 证据与当前行为

| 来源 | 可复核结论 |
| --- | --- |
| ContentStatic，ClientStore dev `content:0.3.3-dev.1`，PVF SHA-256 `A97132DDA0970B3E0CE7C3DE8052ACF0BE2664F52E26C819B1D8CB6D427CFCD2` | `town/town.lst` 的 20 号对应 `BattleShip_Normal.twn`，area 2 的 `[dungeon gate]` 是 28，最低 85 级。19 号是攻坚城镇。 |
| 同一 PVF 的 `etc/sequential_dungeon_info.etc`、`dungeon/dungeon.lst` | 普通 key **28** 的顺序是 **225 → 226 → 228 → 229 → 231**。227、233 同属普通资源，未列在这条序列。觉醒 key **41** 的顺序是 **243 → 244 → 245 → 246 → 247**，并且声明了 `[show individual process]`。剧情图 234–238 与攻坚图 210–216、218–224 分别有各自的资源目录。key 26 只有怪物表和掉落类型，105/106/108/109 对应 CHN 活动路径。 |
| 同一 PVF 的觉醒 `.dgn`、任务表与 `.stk` | 243–247 均声明 `[required item] 3341 5 1` 与开局疲劳 8。物品 3341 是魔刹石。觉醒解锁任务 2682 要求先完成 2531。觉醒每日任务 2683 与普通每日任务 12831、12832 各有自己的目标和发奖记录，任务的每日类型只证明任务周期。序列 41 将 247 同时列为例外入场、总是可见和可发专用奖励，三项标记的运行关系需实机核查。奖励配置四组依次为 `915/10157831/0`、`10/10157832/1`、`5/10157833/2`、`70/10157834/1`。对应 `[upgradable legacy]` 的魔能石、灵魂碎片、源助力装备和史诗池。 |
| ClientStatic / WireCaptured | [CMD 0x035D](../../../protocol/game/client-to-server/0x035D.md) 和 [NOTI 0x025B](../../../protocol/game/server-to-client/NOTI-0x025B.md#a21-静态复核与主线投影) 共用客户端序列缓存。现存 A21 线证覆盖选角的 9 字节 0x025B。[NOTI 0x0319](../../../protocol/game/server-to-client/NOTI-0x0319.md) 原生接收按成员标识分发觉醒奖励行。 |
| 日服同期公告 | 普通模式支持 1–4 人及顺序推进。觉醒由苍穹贵族号选图右下切换，日服发布规则给出任务前置、单次 5 魔刹石、五图顺序、精英与领主掉落每日一次、每日 06:00 重置、247 最终奖励每日一次。公告明确以入场日处理跨 06:00 的觉醒黑色火山最终奖励。普通上线公告对 233 的描述与现行序列 28 条目存在范围差异，须按 A21 实际入口确认。 [普通上线公告](https://arad.nexon.co.jp/news/update_view.aspx?no=5909) · [觉醒上线公告](https://arad.nexon.co.jp/news/notice_view.aspx?no=7779) |
| S4A21Reference / 70Reference | 对照 `1870c8586` 与本机参照头 `5ea893b6` 的 `DungeonEntryHandler`、`AntonNormalConquestNotificationSender`、`AntonAwakeningRewardCoordinator`，取得权限、序列快照和觉醒奖励的候选发送关系。2013-07-04 台服 70 PVF（版本 48984）文件索引无 `etc/sequential_dungeon_info.etc` 或 `dungeon/anton` 路径，本轮业务规则由 86 日服证据与现行 PVF 支撑。 |

地区和年代校验采用列表归属及公告日期。PVF 另有团队神经细胞日常任务 `anton_limit_01.qst`、`dungeon/Event/chn_*` 和 `event/raidbuffevent.evt` 等资源。2019 年日服将多种模式整合为「アントン討伐戦」，其六图、全队最低进度与终奖规则属于更晚的版本。 [2019 整合公告](https://arad.nexon.co.jp/update/season7_act2/2_1/)

**CurrentImplementation。** 基线已含攻坚合并提交 `cada01a0e`（#386）。[入场路由](../../../Server/src/Dfo.Server.Application/World/DungeonEntryRoutingDomainService.cs) 识别攻坚频道、入场意图和攻坚地图，主线没有普通与觉醒的专用路由或进度所有者。通用 [PVF 拆解](../../../Server/src/Dfo.Server.Infrastructure/Content/PvfDungeonDefinitionSource.cs#L310)、[准入及扣费](../../../Server/src/Dfo.Server.Application/World/DungeonAdmissionDomainService.cs)、[物品交付](../../../Server/src/Dfo.Server.Application/Inventory/ItemDeliveryDomainService.cs) 是后续复用点。入场材料检查属于通用能力，序列准入、日结与奖励资格由各玩法持有。选角已能发 0x025B，当前字段来自角色序列快照以外的既有存储。通用入场、队伍和结算覆盖不了本 Issue 的专用状态与奖励，详见协议页。

## 实现阻塞与实机顺序

生产接线暂缓，当前已确认两条功能缺口。普通的例外地图、全队准入与每日重置语义仍缺 A21 玩法证据。觉醒的奖池和官方日结边界已经明确，仍需确认 247 的例外开放条件、合格成员的包形及动画与入账线序。接线时使用同一玩法执行器的入场和结算事务，把资格消费与实际入账同事务提交，按角色归属投影已提交结果。觉醒日结资格与普通、攻坚各自独立。具体保存键和清理策略由实机证据确定。

1. 普通频道使用 85 级或以上角色到苍穹贵族号 area 2。记录首开选图、重开、入场及 `225` 首通回城的 `CMD 0x035D` key 与 `NOTI 0x0005/0x025B` 的顺序、值和选图状态。尝试跳过下一阶段，然后通完整序列并重登，记录 227、233 的可见和可进条件，以及同日重进和日切后的首次状态。
2. 用两个普通序列进度不同的角色组队，交换队长，记录下一图准入、掉队或掉线后的进度与状态推送。用镇魂区域的查询作区分，确认查询缓存的 key 作用域。
3. 使用 2682 已完成与未完成角色在同一入口切换觉醒。以不足 5 个和恰有 5 个魔刹石分别入场，观察单人、组队逐成员扣费和资格。记录首次选 243、提前点 247、完成前四图再选 247 的界面与双向帧。
4. 单人首次通关 247，记录标准结算、0x0319、0x00FF、背包或邮件更新的实际顺序及物品数量。以同日已领重通、两人混合资格、满包和跨 06:00 结算分别核对奖励归属、重复发放和归属日。抓包覆盖领主死亡前至所有入账通知后，保留方向、族、包号、完整正文和库存差分。

## 自动验证

使用本工作树的 `artifacts/a21-followup-78` 保存构建、日志和临时库。只读扫描 dev PVF、登记的 A21 b1 和已归档线证。PVF 与 A21 静态断言通过，覆盖两条序列、入场材料、奖励组和协议读写指令。通用入场扣费、选图接线、选角编码和攻坚边界的基线回归通过 **88/88**。普通征伐、觉醒领卡和跨日路径待原生线证。

协议对账脚本自检通过。全量对账在原基线与本次 catalog 上输出逐字节一致，均有 786 项失败，其中解析器扫描 Protocol 工程，未读到 Data 工程中的消息枚举。新增文档的本地链接可解析，catalog 的已登记身份集合一致。
