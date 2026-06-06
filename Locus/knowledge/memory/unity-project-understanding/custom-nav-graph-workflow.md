---
id: kd_63122251-2bbc-4e01-b93e-cec7e5ba9953
type: memory
path: unity-project-understanding/custom-nav-graph-workflow.md
title: custom-nav-graph-workflow
inheritInjectMode: true
summaryEnabled: true
commandEnabled: false
readOnly: false
inheritAiConfig: true
createdAt: 1779552955042
updatedAt: 1779552955042
---

# custom-nav-graph-workflow

## Summary
Workflow for editor-time NavMesh bake to custom navigation graph data and runtime A* demo usage.

<!-- locus:body:start -->
# Custom navigation graph workflow

- Scene setup uses Unity's Navigation Static flags and NavMesh bake only as an editor-time mesh generation step.
- Use `Tools/Pathfinding/Bake NavMesh And Export Custom Graph` after changing walkable geometry or obstacles. It calls Unity's NavMesh bake, then exports the triangulation into `Assets/CustomNavGraphData.asset`.
- Runtime pathfinding uses `Assets/CustomNavGraphData.asset` through `CustomNavGraphAStarDemo`; it does not query `NavMesh.CalculateTriangulation`, `NavMesh.SamplePosition`, or NavMesh path APIs at runtime.
- `CustomNavGraphData` stores deduplicated vertices and triangle records with vertex indices, triangle center, and neighbor triangle indices.
- Current demo runner is `Assets/Scenes/SampleScene.unity/Custom NavGraph AStar Demo Runner`; it references `Start Node`, `End Node`, and `Assets/CustomNavGraphData.asset`.
- `CustomNavGraphAStarDemo` can rebuild the path and move `Start Node` along path points to `End Node` when Play Mode starts if `moveOnStart` is true.
<!-- locus:body:end -->
