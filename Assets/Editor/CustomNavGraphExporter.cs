using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

public static class CustomNavGraphExporter
{
    private const string DefaultAssetPath = "Assets/CustomNavGraphData.asset";

    [MenuItem("Tools/Pathfinding/Bake NavMesh And Export Custom Graph")]
    public static void BakeNavMeshAndExportCustomGraph()
    {
        UnityEditor.AI.NavMeshBuilder.ClearAllNavMeshes();
        UnityEditor.AI.NavMeshBuilder.BuildNavMesh();
        ExportCustomGraph();
    }

    [MenuItem("Tools/Pathfinding/Export Custom Graph From Current NavMesh")]
    public static void ExportCustomGraph()
    {
        CustomNavGraphData graph = AssetDatabase.LoadAssetAtPath<CustomNavGraphData>(DefaultAssetPath);
        if (graph == null)
        {
            graph = ScriptableObject.CreateInstance<CustomNavGraphData>();
            AssetDatabase.CreateAsset(graph, DefaultAssetPath);
        }

        NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();
        List<Vector3> vertices = new List<Vector3>();
        List<CustomNavTriangle> triangles = new List<CustomNavTriangle>();
        Dictionary<Vector3Int, int> vertexMap = new Dictionary<Vector3Int, int>();

        for (int i = 0; i < triangulation.indices.Length; i += 3)
        {
            int a = GetVertexIndex(triangulation.vertices[triangulation.indices[i]], vertices, vertexMap);
            int b = GetVertexIndex(triangulation.vertices[triangulation.indices[i + 1]], vertices, vertexMap);
            int c = GetVertexIndex(triangulation.vertices[triangulation.indices[i + 2]], vertices, vertexMap);
            triangles.Add(new CustomNavTriangle
            {
                vertexA = a,
                vertexB = b,
                vertexC = c,
                center = (vertices[a] + vertices[b] + vertices[c]) / 3f,
                neighbors = System.Array.Empty<int>()
            });
        }

        AssignNeighbors(triangles);
        graph.vertices = vertices.ToArray();
        graph.triangles = triangles.ToArray();
        EditorUtility.SetDirty(graph);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"Exported custom nav graph: {DefaultAssetPath}, vertices={graph.vertices.Length}, triangles={graph.triangles.Length}");
    }

    private static int GetVertexIndex(Vector3 vertex, List<Vector3> vertices, Dictionary<Vector3Int, int> vertexMap)
    {
        Vector3Int key = new Vector3Int(
            Mathf.RoundToInt(vertex.x * 1000f),
            Mathf.RoundToInt(vertex.y * 1000f),
            Mathf.RoundToInt(vertex.z * 1000f));
        if (vertexMap.TryGetValue(key, out int existing))
            return existing;

        int index = vertices.Count;
        vertices.Add(new Vector3(key.x / 1000f, key.y / 1000f, key.z / 1000f));
        vertexMap.Add(key, index);
        return index;
    }

    private static void AssignNeighbors(List<CustomNavTriangle> triangles)
    {
        List<int>[] neighborLists = new List<int>[triangles.Count];
        for (int i = 0; i < neighborLists.Length; i++)
            neighborLists[i] = new List<int>(3);

        for (int i = 0; i < triangles.Count; i++)
        {
            for (int j = i + 1; j < triangles.Count; j++)
            {
                if (!ShareEdge(triangles[i], triangles[j]))
                    continue;

                neighborLists[i].Add(j);
                neighborLists[j].Add(i);
            }
        }

        for (int i = 0; i < triangles.Count; i++)
        {
            CustomNavTriangle triangle = triangles[i];
            triangle.neighbors = neighborLists[i].ToArray();
            triangles[i] = triangle;
        }
    }

    private static bool ShareEdge(CustomNavTriangle left, CustomNavTriangle right)
    {
        int shared = 0;
        if (left.vertexA == right.vertexA || left.vertexA == right.vertexB || left.vertexA == right.vertexC) shared++;
        if (left.vertexB == right.vertexA || left.vertexB == right.vertexB || left.vertexB == right.vertexC) shared++;
        if (left.vertexC == right.vertexA || left.vertexC == right.vertexB || left.vertexC == right.vertexC) shared++;
        return shared >= 2;
    }
}
