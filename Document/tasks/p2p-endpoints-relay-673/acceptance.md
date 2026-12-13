# #673 / #298 组队直连与中继验收

**交付状态为候选。** 自动测试使用本地服务器和测试客户端，原版 A21 尚未参与本次验证。公网丢包、运营商差异和线上卡顿改善幅度未测。

## 开关和回退

[端点发布规则](../../../knowledge/domains/party-p2p/p2p-and-companions.md)和[帧头证据](../../../protocol/game/server-to-client/CMD-0x0001.md)分别维护。仅在隔离环境调整配置。下表中的配置项可在启动配置覆盖，环境变量用双下划线替换层级分隔符。

| 项目 | 配置与预期 |
|---|---|
| Game | 保持 `Networking:Enabled=true`，`Game:EndpointHost` 为两台客户端均能访问的 IPv4，按原部署设置 `Networking:TcpBindAddress`。 |
| 发现 | 保持 `Networking:UdpDiscoveryEnabled=true` 及 UDP 12311、12312。不要与在用进程争用这两个固定端口。 |
| 中继 | `Networking:PartyRelayEnabled` 默认 false。启用时监听 `GameLogin:EndpointPortA` 的 TCP，默认 17200。保持外部与内部端口一致。`EndpointPortB` 仍按原配置下发，默认也为 17200，未另开 UDP 转发。启动日志应有 `A21 party relay listening`。 |
| 特例 | `Networking:TrustedPeerRoutes` 默认空。只有确知同一用户的 TCP 来源、内外地址、UDP 端口归属时才配置完整组合。示例见下。UDP 端口或出口变动需要重新核对。普通同出口不需要配置。 |
| 停用 | 将 `Networking:PartyRelayEnabled` 设回 false，重启隔离 Game 宿主并重新登录。原 Game 会话关闭后，端点和授权一并失效。端口占用时记录警告并保留原登录字段，不保证中继可用。没有在线热切换或数据库操作。 |

以下保留地址仅作格式演示，不应直接部署。

```json
{
  "Networking": {
    "PartyRelayEnabled": true,
    "TrustedPeerRoutes": [
      { "Tcp": "203.0.113.9", "Inner": "192.168.1.9", "Outer": "198.51.100.7", "Port": 5064 }
    ]
  }
}
```

握手限时 5 秒，帧头等待限时 2 分钟，帧体与转发共用 5 秒限时。每个连接最多一帧在处理，总长 13–8192 字节，监听器最多接纳 1024 条并发连接（含未握手）。登录标识来自原生 4 字节字段，服务端使用随机正整数并校验 Game TCP 来源。中继 TCP 走另一公网出口时会拒绝。该字段不能提供加密信道的保证，勿记录或分享原始登录和中继帧。

## A21 双端顺序

每轮固定同一组客户端、两个不同测试账号、同一频道和普通地下城。选用两个独立测试网络栈，确保可以只限制双方之间的 UDP。复用同机多开先验收直连，不具备隔离手段时保留中继选路未测。测试窗口内使用独立端口、日志和玩家库的 SQLite 备份副本。不得直接使用在写的玩家库。

| 顺序 | 操作 | 所需证据 |
|---|---|---|
| 1 | 关闭中继，登录、选角、同区域组队、进图。两人交替走位、释放技能并过门，退图退队。 | 正常直连和动作同步。记录端点发布及变化，无中继监听。 |
| 2 | 启用中继后重登，保持双方 UDP 畅通，重复步骤 1。 | 稳态双方仍走直连。可有初始中继探测。对照双方 UDP、客户端已选路径以及中继活动，不能仅凭有无握手判定。 |
| 3 | 在测试网络中仅隔离两个客户端之间的 UDP，保留到服务端的发现、Game 与中继通路，重新建队进图。 | 两端选路 2，双向持续流量与走位、技能、过门对应。单有队伍 UI、TCP 连接、首帧日志或 0x01DF 汇总均不够。 |
| 4 | 退队、解散、断开一端再登录。 | 退队后旧成员不再转发，Game 会话端点保留到断开。重登有新会话和中继连接，旧授权不可用。 |
| 5 | 移除隔离规则，关闭中继，重启测试宿主。 | 重新登录后重复步骤 1。检查端口释放，确认证据按轮次分开。 |

## 关联字段

脱敏示例仅说明匹配方式。日志里的 session 对应 Game 的 OnlineUserId，connection 为每个中继连接独立生成的 GUID，party 为真实队伍 PartyKey.Value。仅在同一进程同一轮次内关联，双向各记目的连接首次成功写入，换队或重连可能再次记录。中继连接不等于 Game 连接。示例中 A 重连后不沿用 R1。

```text
SET_UDP_IP_PORT session=A accepted=True published=True changed=True nat=4 mtu=512 reportValid=True
Party relay bound session=A connection=R1
Party relay bound session=B connection=R2
Party relay forwarded party=17 from=R1 to=R2
Party relay forwarded party=17 from=R2 to=R1
Party relay closed session=A connection=R1
Party relay bound session=A connection=R3
```

accepted 表示会话接受报告，published 表示有可下发值。服务端无法仅凭这些事件认定客户端最终选路、对端实际收到帧或画面流畅。详细质量统计和持久化由遥测模块负责。

## 自动验证

在本工作区使用开发 PVF，网络测试自行分配测试端口和临时 SQLite。可独立运行以下命令。其余回归和基线差异见[端点结果](attempts/spec-001-session-endpoints/result.md)及[中继结果](attempts/spec-002-native-relay/result.md)。

```powershell
$env:PVF_ARCHIVE_PATH = 'E:\Project\DNF\ClientStore\mounts\dev\content\Script.pvf'
dotnet test Server/tests/Dfo.Server.Networking.Tests/Dfo.Server.Networking.Tests.csproj -c Release --filter "FullyQualifiedName~PartyRelay|FullyQualifiedName~Actual_udp_decoder|FullyQualifiedName~A21UdpDiscoveryServiceTests"
```
