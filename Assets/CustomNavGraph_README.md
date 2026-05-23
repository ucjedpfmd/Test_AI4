# Custom NavGraph A* 使用说明

## 当前保留的文件

- `Assets/CustomNavGraphData.cs`
  - 自定义寻路数据结构。
  - `CustomNavGraphData` 保存顶点数组和三角面数组。
  - 每个三角面保存 3 个顶点索引、中心点、相邻三角面索引。

- `Assets/CustomNavGraphAStarDemo.cs`
  - 运行时寻路与测试移动脚本。
  - 只读取 `CustomNavGraphData.asset`，不在运行时读取 Unity NavMesh。
  - 使用自定义图数据做 A*，再生成更自然的最短可见路径点。
  - Play 后可让 `Start Node` 沿路径移动到 `End Node`。

- `Assets/Editor/CustomNavGraphExporter.cs`
  - 编辑器工具。
  - 用 Unity NavMesh 烘焙结果作为“生成源”，导出为自定义资产。
  - 导出完成后，运行时不依赖 NavMesh 数据。

- `Assets/CustomNavGraphData.asset`
  - 当前场景导出的自定义不规则寻路网格数据。
  - 这是运行时真正使用的数据。

- `Assets/Scenes/SampleScene.unity`
  - 当前测试场景。
  - 保留了 `Custom NavGraph AStar Demo Runner`。

## 已删除的旧文件

以下旧方案已删除：

- 方格 A*：`GridAStarDemo.cs`、`AStarGridData.json`
- 手写规则三角网格：`NavMeshLikeAStarDemo.cs`、`NavMeshLikeAStarData.json`
- 运行时直接读 NavMesh：`BakedNavMeshAStarDemo.cs`、`BakedNavMeshAStarData.json`

## 场景对象说明

当前主要对象：

- `Assets/Scenes/SampleScene.unity/AStar Demo Scene/10x10 Grid Ground`
  - 可走地面。
  - 需要保持 Navigation Static。

- `Assets/Scenes/SampleScene.unity/AStar Demo Scene/Obstacle Cube A`
- `Assets/Scenes/SampleScene.unity/AStar Demo Scene/Obstacle Tall Wall`
- `Assets/Scenes/SampleScene.unity/AStar Demo Scene/Obstacle Cylinder`
- `Assets/Scenes/SampleScene.unity/AStar Demo Scene/Obstacle Sphere`
- `Assets/Scenes/SampleScene.unity/AStar Demo Scene/Obstacle Low Block`
  - 障碍物。
  - 需要保持 Navigation Static。
  - NavMesh Area 应为 Not Walkable。

- `Assets/Scenes/SampleScene.unity/AStar Demo Scene/Start Node`
  - 测试起点。
  - Play 后会沿路径移动。

- `Assets/Scenes/SampleScene.unity/AStar Demo Scene/End Node`
  - 测试终点。

- `Assets/Scenes/SampleScene.unity/Custom NavGraph AStar Demo Runner`
  - 挂载 `CustomNavGraphAStarDemo`。
  - 引用 `Assets/CustomNavGraphData.asset`、Start Node、End Node。

## 标准工作流

### 1. 调整场景

移动、缩放或新增地面和障碍物。

要求：

- 可走地面设置为 Navigation Static。
- 障碍物设置为 Navigation Static。
- 障碍物 NavMesh Area 设置为 Not Walkable。

### 2. 烘焙并导出自定义数据

点击菜单：

`Tools/Pathfinding/Bake NavMesh And Export Custom Graph`

这个菜单会执行：

1. 清空旧 NavMesh。
2. 使用当前场景重新 Bake Unity NavMesh。
3. 读取烘焙后的三角面。
4. 去重顶点。
5. 生成三角面邻接关系。
6. 写入 `Assets/CustomNavGraphData.asset`。

注意：Unity NavMesh 只作为编辑器生成工具使用，运行时寻路不依赖 NavMesh。

### 3. 测试寻路

进入 Play Mode。

`Start Node` 会自动根据 `CustomNavGraphData.asset` 计算路径，并移动到 `End Node`。

Scene 视图开启 Gizmos 后可以看到：

- 蓝色线：自定义不规则三角网格。
- 黄色线 / 黄点：最终移动路径。

### 4. 手动重新测试

选中：

`Assets/Scenes/SampleScene.unity/Custom NavGraph AStar Demo Runner`

组件右键菜单：

- `Rebuild And Find Path`
  - 重新计算路径。
- `Start Move Along Path`
  - 让 Start Node 沿当前路径移动。
- `Reset Start To Path Beginning`
  - 把 Start Node 放回路径起点。

## Demo 参数

`CustomNavGraphAStarDemo` 参数：

- `Graph Data`
  - 指向 `Assets/CustomNavGraphData.asset`。

- `Start Node`
  - 起点 Transform。

- `End Node`
  - 终点 Transform。

- `Move Speed`
  - Start Node 移动速度。

- `Move On Start`
  - Play 后是否自动开始移动。

- `Visibility Sample Step`
  - 路径可见性检测采样间隔。
  - 越小越精确，但计算更多。
  - 当前为 `0.1`。

- `Draw Debug Gizmos`
  - 是否绘制调试网格和路径。

## 重要注意事项

- 修改场景后，必须重新执行 `Tools/Pathfinding/Bake NavMesh And Export Custom Graph`。
- 如果只移动 `Start Node` 或 `End Node`，不需要重新导出数据，只需要重新运行或执行 `Rebuild And Find Path`。
- 如果新增障碍物但没有设置 Navigation Static / Not Walkable，导出的自定义数据不会正确避开它。
- `CustomNavGraphData.asset` 是运行时数据源，可以随项目一起打包。
