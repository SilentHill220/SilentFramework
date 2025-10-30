# Silent 框架文档（完整版）

本文档介绍 SilentHill 项目内置的运行时框架、编辑器工具链与示例的完整用法，包含代码示例与常见问题。建议从“快速开始”到“模块详解”依次阅读。

## 快速开始
- 在首个场景挂载 `GameEntry`。
- 打开菜单：
  - SilentHill -> Test -> Make Sample Prefab（生成 `TestCube`）
  - SilentHill -> Addressables -> Setup Test Assets & Create TestLoad Scene（创建 `TestLoad` 场景）
  - Window -> Asset Management -> Addressables -> Groups -> Build -> New Build
- 运行 `TestLoad` 场景，左上角按钮：Create 100、Release All、加载表格。

---

## 核心与服务

### GameEntry（入口与服务注册）
文件：`Assets/Scripts/Framework/Bootstrap/GameEntry.cs`
- 作用：创建常驻 `Kernel`，注册核心服务。
- 已注册服务：
  - `ILogger`（`UnityLogger`）
  - `EventBus`
  - `TickSystem`
  - `IAssetLoader`（默认 Addressables 实现）
  - `ITimerService`（基于 `TickSystem`）
  - `DataTableManager`

获取服务：
```csharp
using SilentHill.Framework.Core;
var logger = ServiceLocator.Resolve<ILogger>();
logger.Info("Hello Silent");
```

### Logger（日志）
文件：`Assets/Scripts/Framework/Core/Logger.cs`
```csharp
var logger = ServiceLocator.Resolve<ILogger>();
logger.Debug("debug");
logger.Info("info");
logger.Warn("warn");
logger.Error("error");
```

### EventBus（事件总线）
文件：`Assets/Scripts/Framework/Events/EventBus.cs`
```csharp
using SilentHill.Framework.Events;
var bus = ServiceLocator.Resolve<EventBus>();
bus.Subscribe<string>(msg => UnityEngine.Debug.Log($"Got: {msg}"));
bus.Publish("Hello EventBus");
```

### TickSystem（集中 Update）
文件：`Assets/Scripts/Framework/Update/TickSystem.cs`
- 提供接口 `IUpdateTick`/`IFixedUpdateTick`/`ILateUpdateTick` 统一分发。

### TimerService（计时器）
文件：`Assets/Scripts/Framework/Time/TimerService.cs`
```csharp
using SilentHill.Framework.Time;
var timer = ServiceLocator.Resolve<ITimerService>();
long id = timer.ScheduleRepeating(1f, () => UnityEngine.Debug.Log("Tick"));
await timer.Delay(2f);
timer.Cancel(id);
```

---

## 资源与对象池

### IAssetLoader（资源加载抽象）
文件：
- Resources 实现：`Assets/Scripts/Framework/Assets/AssetLoader.cs`
- Addressables 实现：`Assets/Scripts/Framework/Assets/AddressablesAssetLoader.cs`

示例：
```csharp
using SilentHill.Framework.Assets;
var loader = ServiceLocator.Resolve<IAssetLoader>();
var prefab = await loader.LoadAsync<UnityEngine.GameObject>("Prefabs/TestCube");
var go = await loader.InstantiateAsync("Prefabs/TestCube");
```

切换为 Resources（可在 `GameEntry` 替换注册为 `ResourcesAssetLoader`）。

### GameObjectPool（对象池）
文件：`Assets/Scripts/Framework/Pooling/GameObjectPool.cs`
```csharp
var loader = ServiceLocator.Resolve<SilentHill.Framework.Assets.IAssetLoader>();
var pool = new SilentHill.Framework.Pooling.GameObjectPool(loader);
var obj = await pool.GetAsync("Prefabs/TestCube");
pool.Release("Prefabs/TestCube", obj);
```

---

## Addressables 与示例场景

### Addressables 快速设置
- 菜单：SilentHill -> Addressables -> Setup Test Assets & Create TestLoad Scene
- 或手动：
  1) Window -> Asset Management -> Addressables -> Groups
  2) Create Group（如 `Tables`）
  3) 将 `Assets/Resources/Prefabs/TestCube.prefab` 拖入并设置 Address：`Prefabs/TestCube`
  4) 将 `Assets/Data/CSV/hero.csv` 拖入并设置 Address：`Data/CSV/hero.csv`
  5) Build -> New Build

### TestLoad 场景
文件：`Assets/Scripts/Sample/AddressablesMassSpawner.cs`
- OnGUI 按钮：
  - Create 100：对象池 + Addressables 批量实例化
  - Release All：回收
  - 加载表格：输出 `hero.csv` 前 20 行（强类型）

---

## 表格与数据

### CSV/XLSX/BYTES 工具
文件：`Assets/Scripts/Framework/Tools/Editor/CsvToXlsxTool.cs`
- CSV -> XLSX（自动插入第 2 行“类型行”）
- XLSX -> CSV（支持无 EPPlus 解析）
- CSV -> BYTES（UTF-8 无 BOM）
- 插入/修正类型行：`Annotate XLSX Type Row`
- 将 `hero.xlsx` 改造为 List 示例：`Make hero.xlsx Use List Types`

菜单路径：
- SilentHill -> Data -> CSV -> XLSX (to Assets/Data/EXCEL)
- SilentHill -> Data -> EXCEL -> CSV (to Assets/Data/CSV)
- SilentHill -> Data -> CSV -> BYTES (to Assets/Data/Byte)
- SilentHill -> Data -> Annotate XLSX Type Row (in Assets/Data/EXCEL)
- SilentHill -> Data -> EXCEL -> Make hero.xlsx Use List Types

### 从 CSV 生成 C# 类
文件：`Assets/Scripts/Framework/Tools/Editor/CsvClassGenerator.cs`
- 输入：`Assets/Data/CSV/**/*.csv`
- 输出：`Assets/Scripts/Generated/Data/`，类名为“文件名 PascalCase + Row”
- 字段类型推断：int/float/bool/string
- 菜单：SilentHill -> Data -> Generate C# Classes from CSV

示例：
```csharp
// 假设已生成 SilentHill.Data.HeroRow
var mgr = ServiceLocator.Resolve<SilentHill.Framework.Data.DataTableManager>();
var heroes = await mgr.GetTableAsync<SilentHill.Data.HeroRow>("Data/CSV/hero.csv");
UnityEngine.Debug.Log($"Rows: {heroes.Count}");
```

### DataTableManager（懒加载 + 强类型缓存）
文件：`Assets/Scripts/Framework/Data/DataTableManager.cs`
- `GetTableAsync<T>(address)`：按地址首次加载并解析为 `List<T>`，后续返回缓存
- 字段匹配：按列名匹配 `T` 的 public 字段（不区分大小写）
- 跳过类型行：若第 2 行为 `int/float/bool/string/list<int>/list<float>/list<string>` 会自动跳过
- 列表解析：单元格用竖线 `|` 分隔，转义：`\|` 表示竖线，`\\` 表示反斜线

`T` 支持字段类型：
- `int`、`float`、`bool`、`string`
- `List<int>`、`List<float>`、`List<string>`

示例：
```csharp
// HeroRow 示例字段
public class HeroRow {
    public int ID;
    public string Name;
    public int HP;
    public List<int> Attack;     // 类型行：list<int>；单元格：150|160
    public List<string> Desc;    // 类型行：list<string>；单元格：fast|agile
}

// 读取
var mgr = ServiceLocator.Resolve<SilentHill.Framework.Data.DataTableManager>();
var list = await mgr.GetTableAsync<SilentHill.Data.HeroRow>("Data/CSV/hero.csv");
```

---

## 常见问题（FAQ）
- Addressables 报 InvalidKeyException：
  1) 确认已标记 CSV/Prefab 为 Addressable
  2) Address 与代码键完全一致，区分大小写（示例：`Data/CSV/hero.csv`）
  3) Build -> New Build（修改后需要重新构建）
- `ILogger` 冲突：在脚本顶部加别名：
  ```csharp
  using ILogger = SilentHill.Framework.Core.ILogger;
  ```
- 线程：加载续接在主线程执行；不要在子线程调用 Unity API。
- 平台：运行时代码支持 PC/Android/iOS；编辑器工具仅在 Editor 下运行。

---

## 扩展建议
- Addressables 一键构建与标签策略
- 组合加载器（Addressables 不可用时回退 Resources）
- 表格：枚举/字典/自定义分隔符、数据校验与热更
- 对象池：容量上限与清理策略
- 监控/日志上报与渠道开关

如需我为你的项目定制“表地址自动映射（类型到地址）”、“数据校验器”、“自动代码生成与装配”，告诉我即可继续实现。
