---
kind: rks-multi-spec-map
contract:
  path: ./TaskContract.md
  revision: 1
workspace:
  repository_root: E:/Project/DNF/DNF-JP-86-Server
  task_root: Document/tasks/p2p-endpoints-relay-673
  code_root: E:/Project/DNF/DNF-JP-86-Server/.worktrees/p2p-673
  branch: feature/p2p-endpoints-relay-673
  baseline: df75d8d65ef62423eb25f058382df36fe9ffa110
  baseline_evidence: ./routing-decision.md
---

# 组队端点与原生中继

## Multi-Spec Boundary
会话端点可独立验证。原生中继另有登录、授权、转发和生命周期，需要双端验收。

## Success Condition Progress
| SC | Requirement | Progress | Evidence | Remaining gap | Constraint |
|---|---|---|---|---|---|
| SC-1 至 SC-3 | 会话与发布 | in_progress | 单元与协议测试 | 隔离验收 | aligned |
| SC-4 至 SC-6 | 中继 | not_started | 静态调查 | 实现与双端验收 | aligned |
| SC-7、SC-8 | 关联和验收 | in_progress | 任务契约 | 验收说明及结果 | aligned |

## Spec Attempts
| # | Attempt | TaskContract | Outcome | Affects | Result | Git result |
|---:|---|---|---|---|---|---|
| 1 | session-endpoints | [端点](attempts/spec-001-session-endpoints/TaskContract.md) | active | SC-1 至 SC-3、SC-7、SC-8 | | |
