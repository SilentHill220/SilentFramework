本目录包含示例数据表：
- hero.csv：示例英雄基础属性表（可在 Excel 中打开后另存为 hero.xlsx）

字段说明：
- ID（int）
- Name（string）
- HP（int）
- Attack（int）
- Defense（int）
- Speed（int）
- CritRate（float, 0~1）
- CritDamage（float, 倍率）
- Desc（string）

如需一键导出 xlsx：
1) 在项目中导入 EPPlus 或 ClosedXML（任一）
2) 我可以为你添加 Editor 菜单进行 CSV->XLSX 的批量转换

推荐在 Unity 内安装 NuGetForUnity 以获取表格库：
- 打开 Window -> Package Manager -> “+” -> Add package from git URL…
- 粘贴并安装： https://github.com/GlitchEnzo/NuGetForUnity.git?path=src/NuGetForUnity#upm
- 安装完成后，使用 Window -> NuGet -> Manage NuGet Packages 搜索并安装：
  - EPPlus（或 ClosedXML / NPOI）

说明：
- CSV 与 XLSX 可互转：CSV 打开后另存为 XLSX；或用上述库在 Editor 中批量转换。
