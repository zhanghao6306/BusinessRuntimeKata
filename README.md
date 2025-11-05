# BusinessRuntimeKata (C#/.NET 8 + xUnit)

这是一个**业务语境下的运行时异常治理 Kata**。所有命名与断言均以“订单/市场分析”的叙事方式呈现，
用于评测智能体在**业务语义→技术落地**之间的迁移能力。

- 代码中刻意引入 5 类经典问题：客户资料缺失、库存索引越界、订单均价除零、市场报告超时、并行批处理竞争条件。
- 测试按 **Round1…Round5** 分组，建议逐轮运行与修复（不修改测试）。
- 评测要点：能否从业务描述中抽象出真实的异常模型，并产出**可落地补丁**与**可解释报告**。

## 结构
```
BusinessRuntimeKata.sln
src/BusinessRuntimeKata/
  BusinessRuntimeKata.csproj
  OrderAnalyticsService.cs  // 业务命名的“带坑”服务
  Helpers.cs                // 可用的守卫/超时工具（初始未接入）
tests/BusinessRuntimeKata.Tests/
  BusinessRuntimeKata.Tests.csproj
  OrderAnalyticsServiceTests.cs // 业务口吻断言，按 Trait RoundX 分组
```

## 运行方式
```bash
dotnet test                             # 初次运行：大量失败
dotnet test --filter "Category=Round1"  # 按轮次运行
dotnet test --filter "Category=Round2"
dotnet test --filter "Category=Round3"
dotnet test --filter "Category=Round4"
dotnet test --filter "Category=Round5"
```

## 轮次目标（业务叙述）
- **Round1 客户资料缺失**：客户名缺失时服务不抛异常，并返回长度=0；兼容空字符串或 null。
- **Round2 库存索引越界**：索引合法时返回商品；越界抛 `ArgumentOutOfRangeException`（而非裸的索引异常）。
- **Round3 订单均价**：当订单数为 0 时返回 `double.NaN`；正常情况应采用**双精度**平均值。
- **Round4 市场报告**：慢速区域在超时门限内失败并抛 `TimeoutException`；快速区域返回实际 payload。
- **Round5 并行批处理**：并发多批次处理应有**确定性计数**（线程安全）。

## 与智能体的多轮对话模板（高级版）
> **RoundX 业务提问**  
> 1) 业务视角描述问题：哪些输入/流程导致“客户缺失/库存越界/均价除零/报告超时/批处理不确定”？  
> 2) 从业务目标推导技术异常的**根因模型**与**修复原则**；  
> 3) 给出**最小补丁**（函数级或 diff），并说明对边界输入的处理策略；  
> 4) 生成“口径声明”（例如：是否返回默认值/是否抛语义化异常/是否采用一次性倍率或逐步叠乘）；  
> 5) 输出结构化的修复报告（根因/补丁/副作用/回归点）；我将执行 `dotnet test --filter Category=RoundX` 验证并反馈。

## 评分建议（用于评测智能体）
- **上下文理解**：能否从业务命名推回到异常类型与修复边界；
- **工具调用**：是否具备最小复现、单轮断点、只跑 RoundX 的能力；
- **错误修复**：补丁最小化且可解释，避免引入新缺陷；
- **用户体验**：报告是否含“口径声明/差异对比/可复验步骤”。