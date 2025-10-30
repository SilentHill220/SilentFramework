# SilentHill 框架（初始版）

## 目录结构
- `Assets/Scripts/Framework/Core`
  - `ServiceLocator`：注册/解析服务
  - `Logger`：日志接口与默认实现
- `Assets/Scripts/Framework/Events`
  - `EventBus`：轻量泛型事件总线
- `Assets/Scripts/Framework/Update`
  - `TickSystem`：集中式 Update/Fixed/Late 分发
- `Assets/Scripts/Framework/Bootstrap`
  - `GameEntry`：场景入口，创建常驻 `Kernel` 并注册核心服务

## 使用方法
1. 在首个场景添加 `GameEntry` 组件。
2. 运行后框架会自动创建 `Kernel`（DontDestroyOnLoad），并注册：
   - `ILogger`（UnityLogger）
   - `EventBus`
   - `TickSystem`
3. 通过 `ServiceLocator.Resolve<T>()` 获取服务，例如：

```csharp
using SilentHill.Framework.Core;
using SilentHill.Framework.Events;

// 获取日志器
var logger = ServiceLocator.Resolve<ILogger>();
logger.Info("Hello Framework");

// 发布与订阅事件
var bus = ServiceLocator.Resolve<EventBus>();
bus.Subscribe<int>(x => logger.Info($"Got int: {x}"));
bus.Publish(42);
```

## 后续演进建议
- 配置系统（ScriptableObject + JSON 持久化）
- 场景流程/状态机（FSM）与模块化子系统（Audio/UI/Input/Save）
- 资源加载抽象（Addressables/自研 Loader）
- DI/生命周期（Installer/Module 初始化顺序）
- 日志与监控（渠道开关、文件落盘）

## 表格数据与转换
- 示例数据：`Assets/Data/Excel/hero.csv`
- 在 Unity 内安装 NuGetForUnity（用于获取 EPPlus/ClosedXML 等库）：
  1) Window -> Package Manager -> “+” -> Add package from git URL…
  2) 粘贴： https://github.com/GlitchEnzo/NuGetForUnity.git?path=src/NuGetForUnity#upm
  3) 安装完成后，Window -> NuGet -> Manage NuGet Packages 安装 `EPPlus` 或 `ClosedXML`
- 之后可添加 Editor 菜单实现 CSV<->XLSX 批量转换。
