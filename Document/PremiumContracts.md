# 契约插件开发

从 [PremiumContractsRegistration](../Server/src/Dfo.Server.Application/PremiumContracts/PremiumContractsRegistration.cs) 的声明列表找到契约。每个目录持有业务身份、旧期限键、动作、专属规则与可选贡献。注册表是进程内只读索引，玩家的期限在账号表，用量在角色配额表。插件随服务端编译，在组合根显式接入。

## 增加一个同类契约

1. 在 [Features](../Server/src/Dfo.Server.Application/PremiumContracts/Features) 新建功能目录，参考 [自动修理](../Server/src/Dfo.Server.Application/PremiumContracts/Features/AutoRepair/AutoRepairContract.cs)。给定稳定的 ContractId 和旧期限键，动作的身份由契约和动作名共同确定。计数键按全库唯一命名。下例的 120 仅用于隔离测试。生产插件通过规则服务读取额度和计算续购结果。声明负责选择规则并将结果映射到已声明的计数键。
2. 将定义加入 PremiumContractsRegistration.BuiltIn 的列表一次。已有触发点需要新的权益来源时，在定义的 Contributions 中放入 `ContractContribution.Benefit<TContext, TSource>(source)`。同一上下文的来源名必须唯一，声明和返回结果共用同一常量。来源从上下文取得主体，返回玩法已认识的权益和正确作用域，参考 [组队掉落](../Server/src/Dfo.Server.Application/PremiumContracts/Features/Growth/GrowthBossDropBenefits.cs)。无需再到玩法模块登记同一个来源。
3. 在测试里创建包含内置定义和试验定义的新 ContractRegistry，交给空 IServiceCollection 的 AddPremiumContracts(registry) 检查实际登记。用 ShopFixture 做落账测试时，可在其配置回调里用 AddSingleton(registry) 替换默认索引。涉及来源登记时，按 [PluginTrialTests](../Server/tests/Dfo.Server.Application.Tests/PremiumContracts/PluginTrialTests.cs) 的 CreateShopWithPlugins 移除夹具默认索引及其已登记贡献，再调用一次 AddPremiumContracts(registry)。每个用例使用独立容器和临时数据库，不修改 BuiltIn。验证移除后的新容器、冲突、到期、回滚和重放。

```csharp
internal static readonly ContractId Id = new("sample");
internal static readonly ContractActionKey Repair = new(Id, new("repair"));
internal static readonly ContractActionKey Draw = new(Id, new("draw"));
internal static readonly ContractDefinition Definition = new(Id, (PremiumServiceType)120,
    Actions: [new(Repair.Action, [new("sample_repair", r => r.AutoRepairDailyLimit)]),
              new(Draw.Action, [new("sample_draw", r => r.FreeGoldCardDailyLimit)])]);
```

已有加成类型可以直接复用。权益来源按照查询传入的 `at` 读取期限，试验插件中的 TrialQuestDropBenefits 展示了完整例子。使用即时扣次测试到期时，需要推进夹具时钟。经验与黑钻共用原有经验来源和一次账号读取，使用定义的 Experience 回调给这个来源贡献有序条目。

不需要计数的契约可省略 Actions。动作使用空计数集合表示不设次数上限。规则函数只读规则服务或常量，日上限为 1 至 255。新内容语法由内容层提供，PVF 读取限于规则服务。仅当现有玩法确实需要旧 PremiumBenefit 身份时才绑定它。

## 接入玩法

- [期限](../Server/src/Dfo.Server.Application/PremiumContracts/Terms/ContractTermRuleService.cs) 使用 Unix 秒，恰好到期即失效。购买和初始化通过账号 ExtendAsync 续期。开包预演逐项传递上次结果，写入前核对旧值。商城单卖使用 SoldDirectly，初始化列表使用 InitializationName，各自独立。
- [行为用量](../Server/src/Dfo.Server.Application/Accounts/PremiumServiceUsageDomainService.cs) 使用 ContractSubject 和 ContractActionKey。ReadActionAsync 返回每个计数的已用和上限，Remaining 取最少剩余次数，null 表示无限次。Denial 区分失效、耗尽与可用。TryUseAsync 在当前写事务立即扣次。需要预演的玩法先 DecideAsync，在同一操作中用原主体和动作 ApplyAsync。不得跨请求保存决定。回放只查询现状。
- [双倍开罐](../Server/src/Dfo.Server.Application/PremiumContracts/Features/DoublePot/DoublePotContract.cs) 示范一项动作使用本轮和每日总计。总计行不存在时取本轮值。每日总上限和续购后的本轮已用次数由 [PremiumServiceRuleService](../Server/src/Dfo.Server.Application/Accounts/PremiumServiceRuleService.cs) 提供。OnPurchase 仅返回本动作声明的更新，商城按订单去重并仅给购买角色结算。所有更新经 PremiumUsageRecorded 校验、写入和刷新。任务助手在契约定义的 `ReservedCounterKeys` 中声明人偶发放的幂等键，与写入方共用同一个常量。注册表只为已登记的插件校验保留键和动作计数键是否冲突。保留键不产生额度或显示槽。
- [遗忘](../Server/src/Dfo.Server.Application/PremiumContracts/Features/Lethe/LetheContract.cs) 通过 `ContractContribution.Activation<T>()` 登记开包激活参与者。组合时使用所属定义的期限键，每个契约至多一个激活参与者。角色服务保管技能页备份，在激活、入场、退点和到期时读写。协议负责页号转换、技能状态与提示的次序。新增一种领域副作用需要对应玩法提供明确的接口。
- [成长](../Server/src/Dfo.Server.Application/PremiumContracts/Features/Growth/GrowthContract.cs) 声明经验适用场景与掉落来源。经验结算经过 ExperienceRuleService.PremiumBenefits，黑钻仍由配置控制。达人学习看类型 27，入场校正检查所有具有正值 `[over skill]` 的旧类型。

## A21 显示边界

魔王八项保持旧存储键 580–587，服务槽 0–7 一一对应。槽 0、1、3、5、6 显示用量。登记新插件不会增加客户端槽位。普通期限列表仅包含仍有效的非槽位记录。定时清零顺序由 [PremiumRefreshState](../Server/src/Dfo.Server.Protocol/Game/StateSynchronization/PremiumRefreshState.cs) 声明。恢复遗忘页后，技能状态和提示先于 0x036F。在线恢复在原事务写入 v106 的待发提示，登记成功后再消费。中途跨过刷新周期可重新投影，不会再次写入技能页。登记成功只表示服务端接受投递。新增客户端表达需单独核实协议和字节测试。

测试入口见 [PremiumContracts](../Server/tests/Dfo.Server.Application.Tests/PremiumContracts) 和 [构建与测试指南](BuildAndTest.md)。
