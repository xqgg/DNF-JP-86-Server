# 契约插件重构实施记录

2026-12-13 · 任务分支 `task/premium-contract-plugins` · 全量对照基线 `c23ded25d` · PR 基线 `6f8d33427` · [开发指南](../../PremiumContracts.md) · [架构入口](../../Architecture.md)

## 实施边界

普通契约为霸王、达人、遗忘、成长和晶体。魔王八项独立服务继续使用原有八个期限键、五个显示用量槽。账号持有期限，角色持有用量。沿用 v106 引入的遗忘快照。PR 基线已由商城限购组升级至 v107，本次重构未改数据库结构、客户端协议、PVF、经济参数与版本号。隔离工作树中的测试使用临时数据库，未接触玩家库。没有启动正式服务或进行 A21 实机验收。

主执行者负责公共入口、事务、生命周期、协议投影和验证。并行执行者按互斥文件范围提交工作成果，由主执行者统一检查和分支提交。多仓项目超出工具的自动工作树数量上限，执行者共用本次独立任务工作树，项目主目录未参与编辑。

## 变更与回退点

| 阶段 | 分支提交 | 改动与检查 |
|---|---|---|
| B1、B2 | `d8f31ff2c` | 固定期限边界、跨角色用量、订单续购、开罐回放、三项同时清零、遗忘恢复失败和重试 |
| T1 | `399692ddf`、`cde0fa2a6` | 显式注册、身份与动作索引、商城和初始化。首轮 204 项通过，补强后另跑 74 项 |
| T2 | `c522178f5` | 共享续期规则、开包预演、预期旧值与回放。136 项通过。读库后再判到期，跨秒专项 25 项通过 |
| T3 | `63a173792` | 自动修理、免费金牌、解除虚弱、副本增益和双倍开罐统一按行为计次。专项 180 项通过 |
| T4 | `bae8f1a67`、`5bceb22f4` | 玩法权益与遗忘激活。530 项中 527 项通过，3 项失败均可在基线复现，涉及 PVF 成长倍率、任务助手内容和礼包普查。后续修正将经验和激活绑定到注册声明，校验来源身份和槽位 |
| T5 | `edca844d3`、`7f2c40180` | 入场、购买、扣次、定时、上报与开罐以同一时点读取各自快照，按值比较前态并顺序投影。首轮 373 项通过。选角时点与遗忘恢复补强后专项 44 项通过，商城等复测 133 项通过 |
| T5 回归修正 | `cafea2e09` | 首轮全量暴露 7 个不完整选角读模型构造错误和 1 个修理通知取时错误。将契约时间放入世界入场快照，恢复普通通知提交后取时，契约显示仍用读取时点。回归 138 项通过 |
| F1、F2 | `8010220ab` | [插件演练](../../../Server/tests/Dfo.Server.Application.Tests/PremiumContracts/PluginTrialTests.cs) 通过 5 项。独立额度为 255 和 2，覆盖耗尽、撤销、到期、回滚与重复提交。独立权益来源只登记一次，移除后旧期限不会生成该权益 |

同阶段的相关调用和契约按可构建的提交组合，测试筛选器之间有重叠，表中计数不相加。回退时按实际提交顺序逆序撤回对应提交，再跑上个稳定点的专项测试。没有需要逆迁移的数据或需要重放的购买记录。

## 独立审查处理

- 启动校验在组合时执行。缺槽、错误期限键、缺必需动作、错误显示计数、重复来源或激活参与者会失败。激活身份由所属契约提供。PVF 仍由规则服务读取。
- 即时资格在读库后判定。预演使用调用者的显式时点。早于已有计数行的扣次被拒绝。提交核对账号、角色、动作和计数旧值。续购仅接受已声明的计数变更，整单合并一次刷新。
- 同一角色的技能页恢复后，在现有待发提示表中保留结果，直到成功登记消息才消费。跨周期可重试投影。注册成功仍不能证明客户端已接收。
- 选角的普通期限与服务槽使用相同的契约时点，其他入场内容沿用原时点。开罐的提交后故障注入已随查询迁至 ReadAtAsync。

## 模块复扫

| 原信号 | 检查结果 |
|---|---|
| S1 每日限次映射分散 | 同类动作可在定义内新增。公共计次入口、账号服务、会话前态不再按契约扩展。固定 A21 布局在启动时检查，显示限制仍属协议 |
| S2 重复续期算法 | 账号和开包计划使用 ContractTermRuleService.Decide，账号服务唯一调用 UpsertExpiryAsync |
| S3 每次清零扩展前态 | 已删除逐契约 Active 字段和协议中的 580 差值推槽。清零顺序只在 PremiumRefreshState 的策略中定义 |
| S4 达人判据不一致 | 刻意保留两种范围。类型 28 的测试证明正值 over skill 能延后校正，却不能给角色提前学习资格 |
| E1 成长经验查询歧义 | 已删除无生产调用的 GetExperienceBonusRateAsync 和账号聚合掉落接口，实际经验通过声明的 Experience 贡献进入原结算 |
| 新观察 | 同一时点需要穿过多个玩法结果模型。今后添加新的消息生产者时应核对期限、次数、编码时间三者一致。新玩法触发点和新的客户端表达仍需独立接线 |

## 验证

使用 ClientStore dev 只读归档，SHA-256 为 `CEDE9FB09D57CD616235A96233E86DF3B7653A469F109CDE513535C3F28FE61A`。无 PVF 时清除进程内 PVF_ARCHIVE_PATH。完整测试在基线和重构后使用同一归档。

```powershell
dotnet build Server/86JP.Server.slnx -c Release -m:3
$env:PVF_ARCHIVE_PATH = $null
dotnet test Server/86JP.Server.slnx -c Release --no-build -m:2 --filter 'Category=Unit'
$env:PVF_ARCHIVE_PATH = 'E:/Project/DNF/ClientStore/mounts/dev/content/Script.pvf'
dotnet test Server/86JP.Server.slnx -c Release --no-build -m:2 --logger 'trx;LogFilePrefix=contracts'
```

| 检查 | 基线 | 实施后 |
|---|---|---|
| Release 构建 | 0 警告、0 错误 | 0 警告、0 错误 |
| 无 PVF Unit | 3,300 通过、0 失败、3 跳过 | 3,322 通过、0 失败、3 跳过，原有用例全部保留 |
| 同 PVF 全量 | 14,375 通过、88 失败、17 跳过 | 14,413 通过、88 失败、19 跳过，共 14,520 项 |

两次完整回归都以退出码 1 结束。按项目、用例名与参数逐项比较，86 个失败相同。基线独有的失败是 Host 的双组件都关闭组合和 PvpDuelWireTests 的完整对战结算。实施后独有的是 Host 仅开启游戏组件的组合，以及 ExplicitEffectCommandTests 的异步回滚收尾断言。前者在原始基线单独复现，后者复测通过。两个额外跳过项已在标准输出目录验证。完整套件仍有未解决失败。

专项结果反映各阶段检查，最终结论依据修正后的完整回归。应用专项 471 项全部通过。Host 注册、内容分层及 GM 初始化专项 16 项全部通过。协议专项 63 项中 62 项通过，SelectCharacterProductionStateTests.ApplicationProducedResult_EncodesTheCompleteStaticStream 在两个版本均为预期 73、实际 74。

使用 `git merge-tree --write-tree` 试合并本地记录的 `origin/main`（`2aa0330ad`）。调整商城通知取时变量的位置后文本冲突消除。将试合并结果单独导出，商城、宠物封印商品、开罐、入场和契约 162 项通过。此检查在最后一次选角及修理取时修正前执行，修正后再试合并仍无文本冲突。

最终 Release 使用 `-p:OutputPath=bin/ContractsFinal` 隔离输出。首次无 PVF Unit 中 ManagedEventTypeManifestTests 在 CharacterDatabaseSchema.KeepWritersAndReadersApart 发生 SQLitePCL.sqlite3 的 ObjectDisposedException，符合构建指南列出的栈根。单项复跑与全套 Unit 复跑均通过。另将基线单独导出，与任务分支分别复测 Host 的 ComponentsOpenOnlyTheirConfiguredPortsAndReleaseThemOnStop，四种配置中相同三种在清理临时 test.db 时抛出 IOException。两种异常分别记录。

隔离输出少一级目录，导致按固定相对路径读取 experience.json、channel_info.etc 的两项测试跳过。标准目录重新跑完整 Application 和 Infrastructure 项目，两个用例均通过。前者 8,711 项中通过 8,667、失败 33、跳过 11，后者 1,165 项中通过 1,144、失败 18、跳过 3。两个项目的失败和跳过身份均与原始基线一致。隔离全量里另有一次 ExplicitEffectCommandTests 的 InFlight.IsCompleted 断言失败，单独复跑与标准目录全项目复跑均通过，未据此推定根因。

首轮全量另有一次 CeraShopRecipientWireTests 因观察到两个匹配帧而失败，单独复测及最终全量通过。首次发现的 8 项选角与修理回归在最终全量均通过。

### 合入商城限购组后的复测

变基到 `6f8d33427` 后，商城报价和测试工装同时注入限购组参与者与契约注册表。购买完成时仍先发送限购组历史，再发送契约通知。Release 构建零警告、零错误。Unit 共 3,344 项，通过 3,341 项，跳过 3 项，失败 0 项。商城及契约专项 359 项全部通过。本轮未重跑全量套件。

### 验证结论

```yaml
kind: rks-verification
decision: pass
```

完整回归在同步主干前完成，使用 `c23ded25d` 作为对照。表中提交号按同步主干后的顺序列出。验证范围为契约行为守恒、结构守护和插件接入演练。没有发现由本次重构引入、修正后仍可复现的失败。完整套件未全绿。A21 客户端显示与线上投递没有实机验证。

本地诊断位置为工作树下的 `artifacts/contracts/` 和各测试项目的 `TestResults/`。完整输出为 b0-full.log 和 fullfinal.log，对应 TRX 前缀 fullbaseline 和 fullfinal。按标准目录复跑使用 depthapp 和 depthinfra，组件组合对照使用 hostbaseline 和 hostretry。日志与 TRX 仅供本地复查，不随源码提交。
