using System.Collections.Generic;
using UnityEngine;

public class CustomNavGraphAStarDemo : MonoBehaviour
{
    [SerializeField] private CustomNavGraphData graphData;
    [SerializeField] private Transform startNode;
    [SerializeField] private Transform endNode;
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private bool moveOnStart = true;
    [SerializeField] private float visibilitySampleStep = 0.1f;
    [SerializeField] private bool drawDebugGizmos = true;

    private readonly List<int> path = new List<int>();
    private readonly List<Vector3> pathPoints = new List<Vector3>();
    private readonly List<Portal> portals = new List<Portal>();
    private int moveTargetIndex;
    private bool moving;

    private struct Portal
    {
        public Vector3 Left;
        public Vector3 Right;
    }

    private sealed class VisibilityRecord
    {
        public int Index;
        public float GCost;
        public float HCost;
        public VisibilityRecord Parent;
        public float FCost => GCost + HCost;
    }

    private sealed class NodeRecord
    {
        public int Index;
        public float GCost;
        public float HCost;
        public NodeRecord Parent;
        public float FCost => GCost + HCost;
    }

    private void Start()
    {
        RebuildAndFindPath();
        if (moveOnStart)
            StartMoveAlongPath();
    }

    private void Update()
    {
        if (!moving || startNode == null || moveTargetIndex >= pathPoints.Count)
            return;

        Vector3 target = pathPoints[moveTargetIndex];
        startNode.position = Vector3.MoveTowards(startNode.position, target, moveSpeed * Time.deltaTime);
        if ((startNode.position - target).sqrMagnitude > 0.0004f)
            return;

        moveTargetIndex++;
        if (moveTargetIndex >= pathPoints.Count)
            moving = false;
    }

    [ContextMenu("Rebuild And Find Path")]
    public void RebuildAndFindPath()
    {
        ResolveReferences();
        path.Clear();
        pathPoints.Clear();

        int start = startNode != null ? FindContainingTriangle(startNode.position) : -1;
        int end = endNode != null ? FindContainingTriangle(endNode.position) : -1;
        if (graphData == null || start < 0 || end < 0)
        {
            Debug.LogWarning($"Custom graph path failed. graph={graphData != null}, start={start}, end={end}");
            return;
        }

        FindPath(start, end, path);
        FindVisibilityPath(startNode.position, endNode.position, pathPoints);
        Debug.Log(pathPoints.Count > 0 ? $"Custom NavGraph shortest path found, points: {pathPoints.Count}" : "Custom NavGraph found no path.");
    }

    [ContextMenu("Start Move Along Path")]
    public void StartMoveAlongPath()
    {
        if (pathPoints.Count == 0)
            RebuildAndFindPath();

        if (pathPoints.Count == 0 || startNode == null)
            return;

        moveTargetIndex = 0;
        moving = true;
    }

    [ContextMenu("Reset Start To Path Beginning")]
    public void ResetStartToPathBeginning()
    {
        if (pathPoints.Count == 0)
            RebuildAndFindPath();

        if (pathPoints.Count > 0 && startNode != null)
            startNode.position = pathPoints[0];
    }

    private void BuildPathPoints()
    {
        pathPoints.Clear();
        portals.Clear();
        if (path.Count == 0 || graphData == null)
            return;

        pathPoints.Add(startNode.position);
        if (path.Count > 1)
            BuildFunnelPath(startNode.position, endNode.position);
        pathPoints.Add(endNode.position);
    }

    private bool FindVisibilityPath(Vector3 start, Vector3 end, List<Vector3> result)
    {
        List<Vector3> points = new List<Vector3>(graphData.vertices.Length + 2);
        points.Add(start);
        points.Add(end);
        float pathY = start.y;
        for (int i = 0; i < graphData.vertices.Length; i++)
            points.Add(new Vector3(graphData.vertices[i].x, pathY, graphData.vertices[i].z));

        List<int>[] edges = new List<int>[points.Count];
        for (int i = 0; i < edges.Length; i++)
            edges[i] = new List<int>();

        for (int i = 0; i < points.Count; i++)
        {
            for (int j = i + 1; j < points.Count; j++)
            {
                if (!SegmentIsWalkable(points[i], points[j]))
                    continue;

                edges[i].Add(j);
                edges[j].Add(i);
            }
        }

        List<int> pointPath = new List<int>();
        if (!FindPointPath(points, edges, 0, 1, pointPath))
            return false;

        for (int i = 0; i < pointPath.Count; i++)
            result.Add(points[pointPath[i]]);
        return true;
    }

    private bool SegmentIsWalkable(Vector3 start, Vector3 end)
    {
        float distance = Vector2.Distance(new Vector2(start.x, start.z), new Vector2(end.x, end.z));
        int steps = Mathf.Max(2, Mathf.CeilToInt(distance / visibilitySampleStep));
        for (int i = 0; i <= steps; i++)
        {
            Vector3 point = Vector3.Lerp(start, end, i / (float)steps);
            if (!PointInsideGraph(point))
                return false;
        }

        return true;
    }

    private bool PointInsideGraph(Vector3 point)
    {
        for (int i = 0; i < graphData.triangles.Length; i++)
        {
            CustomNavTriangle triangle = graphData.triangles[i];
            if (PointInTriangleXZ(point, graphData.vertices[triangle.vertexA], graphData.vertices[triangle.vertexB], graphData.vertices[triangle.vertexC]))
                return true;
        }

        return false;
    }

    private bool FindPointPath(List<Vector3> points, List<int>[] edges, int start, int end, List<int> result)
    {
        List<VisibilityRecord> open = new List<VisibilityRecord>();
        bool[] closed = new bool[points.Count];
        VisibilityRecord[] records = new VisibilityRecord[points.Count];
        VisibilityRecord startRecord = new VisibilityRecord
        {
            Index = start,
            GCost = 0f,
            HCost = Vector3.Distance(points[start], points[end])
        };
        open.Add(startRecord);
        records[start] = startRecord;

        while (open.Count > 0)
        {
            int bestIndex = GetBestVisibilityOpenIndex(open);
            VisibilityRecord current = open[bestIndex];
            open.RemoveAt(bestIndex);

            if (current.Index == end)
            {
                BuildVisibilityPath(current, result);
                return true;
            }

            closed[current.Index] = true;
            List<int> neighbors = edges[current.Index];
            for (int i = 0; i < neighbors.Count; i++)
            {
                int nextIndex = neighbors[i];
                if (closed[nextIndex])
                    continue;

                float newGCost = current.GCost + Vector3.Distance(points[current.Index], points[nextIndex]);
                VisibilityRecord next = records[nextIndex];
                if (next == null)
                {
                    next = new VisibilityRecord
                    {
                        Index = nextIndex,
                        HCost = Vector3.Distance(points[nextIndex], points[end])
                    };
                    records[nextIndex] = next;
                    open.Add(next);
                }
                else if (newGCost >= next.GCost)
                {
                    continue;
                }

                next.GCost = newGCost;
                next.Parent = current;
            }
        }

        return false;
    }

    private int GetBestVisibilityOpenIndex(List<VisibilityRecord> open)
    {
        int bestIndex = 0;
        VisibilityRecord best = open[0];
        for (int i = 1; i < open.Count; i++)
        {
            VisibilityRecord current = open[i];
            if (current.FCost < best.FCost || current.FCost == best.FCost && current.HCost < best.HCost)
            {
                best = current;
                bestIndex = i;
            }
        }

        return bestIndex;
    }

    private void BuildVisibilityPath(VisibilityRecord endRecord, List<int> result)
    {
        VisibilityRecord current = endRecord;
        while (current != null)
        {
            result.Add(current.Index);
            current = current.Parent;
        }

        result.Reverse();
    }

    private void BuildFunnelPath(Vector3 start, Vector3 end)
    {
        if (!BuildPortals(start, end) || portals.Count < 2)
            return;

        Vector3 portalApex = portals[0].Left;
        Vector3 portalLeft = portals[0].Left;
        Vector3 portalRight = portals[0].Right;
        int apexIndex = 0;
        int leftIndex = 0;
        int rightIndex = 0;

        for (int i = 1; i < portals.Count; i++)
        {
            Vector3 left = portals[i].Left;
            Vector3 right = portals[i].Right;

            if (TriangleArea2(portalApex, portalRight, right) <= 0f)
            {
                if (SamePoint(portalApex, portalRight) || TriangleArea2(portalApex, portalLeft, right) > 0f)
                {
                    portalRight = right;
                    rightIndex = i;
                }
                else
                {
                    AddPathCorner(portalLeft);
                    portalApex = portalLeft;
                    apexIndex = leftIndex;
                    portalLeft = portalApex;
                    portalRight = portalApex;
                    leftIndex = apexIndex;
                    rightIndex = apexIndex;
                    i = apexIndex;
                    continue;
                }
            }

            if (TriangleArea2(portalApex, portalLeft, left) >= 0f)
            {
                if (SamePoint(portalApex, portalLeft) || TriangleArea2(portalApex, portalRight, left) < 0f)
                {
                    portalLeft = left;
                    leftIndex = i;
                }
                else
                {
                    AddPathCorner(portalRight);
                    portalApex = portalRight;
                    apexIndex = rightIndex;
                    portalLeft = portalApex;
                    portalRight = portalApex;
                    leftIndex = apexIndex;
                    rightIndex = apexIndex;
                    i = apexIndex;
                }
            }
        }
    }

    private bool BuildPortals(Vector3 start, Vector3 end)
    {
        portals.Add(new Portal { Left = start, Right = start });
        for (int i = 0; i < path.Count - 1; i++)
        {
            if (!TryGetSharedEdge(path[i], path[i + 1], out Vector3 a, out Vector3 b))
                return false;

            Vector3 currentCenter = graphData.triangles[path[i]].center;
            Vector3 nextCenter = graphData.triangles[path[i + 1]].center;
            Vector3 mid = (a + b) * 0.5f;
            Vector3 direction = nextCenter - currentCenter;
            if (TriangleArea2(mid, mid + direction, a) > 0f)
                portals.Add(new Portal { Left = a, Right = b });
            else
                portals.Add(new Portal { Left = b, Right = a });
        }
        portals.Add(new Portal { Left = end, Right = end });
        return true;
    }

    private bool TryGetSharedEdge(int leftTriangleIndex, int rightTriangleIndex, out Vector3 a, out Vector3 b)
    {
        CustomNavTriangle leftTriangle = graphData.triangles[leftTriangleIndex];
        CustomNavTriangle rightTriangle = graphData.triangles[rightTriangleIndex];
        int first = -1;
        int second = -1;
        TryCollectSharedVertex(leftTriangle.vertexA, rightTriangle, ref first, ref second);
        TryCollectSharedVertex(leftTriangle.vertexB, rightTriangle, ref first, ref second);
        TryCollectSharedVertex(leftTriangle.vertexC, rightTriangle, ref first, ref second);

        if (first < 0 || second < 0)
        {
            a = Vector3.zero;
            b = Vector3.zero;
            return false;
        }

        a = graphData.vertices[first];
        b = graphData.vertices[second];
        return true;
    }

    private void TryCollectSharedVertex(int vertex, CustomNavTriangle triangle, ref int first, ref int second)
    {
        if (vertex != triangle.vertexA && vertex != triangle.vertexB && vertex != triangle.vertexC)
            return;

        if (first < 0)
            first = vertex;
        else if (second < 0 && vertex != first)
            second = vertex;
    }

    private void AddPathCorner(Vector3 point)
    {
        Vector3 last = pathPoints[pathPoints.Count - 1];
        if ((last - point).sqrMagnitude > 0.0004f)
            pathPoints.Add(point + Vector3.up * 0.08f);
    }

    private float TriangleArea2(Vector3 a, Vector3 b, Vector3 c)
    {
        return (b.x - a.x) * (c.z - a.z) - (b.z - a.z) * (c.x - a.x);
    }

    private bool SamePoint(Vector3 a, Vector3 b)
    {
        return (a - b).sqrMagnitude < 0.0004f;
    }

    private void ResolveReferences()
    {
        if (startNode == null)
        {
            GameObject startObject = GameObject.Find("Start Node");
            if (startObject != null) startNode = startObject.transform;
        }

        if (endNode == null)
        {
            GameObject endObject = GameObject.Find("End Node");
            if (endObject != null) endNode = endObject.transform;
        }
    }

    private int FindContainingTriangle(Vector3 worldPosition)
    {
        if (graphData == null || graphData.triangles == null)
            return -1;

        for (int i = 0; i < graphData.triangles.Length; i++)
        {
            CustomNavTriangle triangle = graphData.triangles[i];
            Vector3 a = graphData.vertices[triangle.vertexA];
            Vector3 b = graphData.vertices[triangle.vertexB];
            Vector3 c = graphData.vertices[triangle.vertexC];
            if (PointInTriangleXZ(worldPosition, a, b, c))
                return i;
        }

        return FindClosestTriangle(worldPosition, 1.5f);
    }

    private int FindClosestTriangle(Vector3 worldPosition, float maxDistance)
    {
        int best = -1;
        float bestSqrDistance = maxDistance * maxDistance;
        for (int i = 0; i < graphData.triangles.Length; i++)
        {
            Vector3 center = graphData.triangles[i].center;
            float sqrDistance = new Vector2(center.x - worldPosition.x, center.z - worldPosition.z).sqrMagnitude;
            if (sqrDistance < bestSqrDistance)
            {
                best = i;
                bestSqrDistance = sqrDistance;
            }
        }

        return best;
    }

    private bool PointInTriangleXZ(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector2 p2 = new Vector2(p.x, p.z);
        Vector2 a2 = new Vector2(a.x, a.z);
        Vector2 b2 = new Vector2(b.x, b.z);
        Vector2 c2 = new Vector2(c.x, c.z);
        float d1 = Sign(p2, a2, b2);
        float d2 = Sign(p2, b2, c2);
        float d3 = Sign(p2, c2, a2);
        bool hasNegative = d1 < 0f || d2 < 0f || d3 < 0f;
        bool hasPositive = d1 > 0f || d2 > 0f || d3 > 0f;
        return !(hasNegative && hasPositive);
    }

    private float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
    {
        return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
    }

    private bool FindPath(int start, int end, List<int> result)
    {
        List<NodeRecord> open = new List<NodeRecord>();
        bool[] closed = new bool[graphData.triangles.Length];
        NodeRecord[] records = new NodeRecord[graphData.triangles.Length];
        NodeRecord startRecord = new NodeRecord
        {
            Index = start,
            GCost = 0f,
            HCost = Vector3.Distance(graphData.triangles[start].center, graphData.triangles[end].center)
        };
        open.Add(startRecord);
        records[start] = startRecord;

        while (open.Count > 0)
        {
            int bestIndex = GetBestOpenIndex(open);
            NodeRecord current = open[bestIndex];
            open.RemoveAt(bestIndex);

            if (current.Index == end)
            {
                BuildPath(current, result);
                return true;
            }

            closed[current.Index] = true;
            int[] neighbors = graphData.triangles[current.Index].neighbors;
            for (int i = 0; i < neighbors.Length; i++)
            {
                int nextIndex = neighbors[i];
                if (closed[nextIndex])
                    continue;

                float newGCost = current.GCost + Vector3.Distance(graphData.triangles[current.Index].center, graphData.triangles[nextIndex].center);
                NodeRecord next = records[nextIndex];
                if (next == null)
                {
                    next = new NodeRecord
                    {
                        Index = nextIndex,
                        HCost = Vector3.Distance(graphData.triangles[nextIndex].center, graphData.triangles[end].center)
                    };
                    records[nextIndex] = next;
                    open.Add(next);
                }
                else if (newGCost >= next.GCost)
                {
                    continue;
                }

                next.GCost = newGCost;
                next.Parent = current;
            }
        }

        return false;
    }

    private int GetBestOpenIndex(List<NodeRecord> open)
    {
        int bestIndex = 0;
        NodeRecord best = open[0];
        for (int i = 1; i < open.Count; i++)
        {
            NodeRecord current = open[i];
            if (current.FCost < best.FCost || current.FCost == best.FCost && current.HCost < best.HCost)
            {
                best = current;
                bestIndex = i;
            }
        }

        return bestIndex;
    }

    private void BuildPath(NodeRecord endRecord, List<int> result)
    {
        NodeRecord current = endRecord;
        while (current != null)
        {
            result.Add(current.Index);
            current = current.Parent;
        }

        result.Reverse();
    }

    private void OnDrawGizmos()
    {
        if (!drawDebugGizmos || graphData == null || graphData.triangles == null || graphData.vertices == null)
            return;

        Gizmos.color = new Color(0.2f, 0.75f, 1f, 0.9f);
        for (int i = 0; i < graphData.triangles.Length; i++)
        {
            CustomNavTriangle triangle = graphData.triangles[i];
            Vector3 a = graphData.vertices[triangle.vertexA];
            Vector3 b = graphData.vertices[triangle.vertexB];
            Vector3 c = graphData.vertices[triangle.vertexC];
            Gizmos.DrawLine(a + Vector3.up * 0.08f, b + Vector3.up * 0.08f);
            Gizmos.DrawLine(b + Vector3.up * 0.08f, c + Vector3.up * 0.08f);
            Gizmos.DrawLine(c + Vector3.up * 0.08f, a + Vector3.up * 0.08f);
        }

        Gizmos.color = Color.yellow;
        for (int i = 0; i < pathPoints.Count; i++)
            Gizmos.DrawSphere(pathPoints[i] + Vector3.up * 0.25f, 0.13f);

        for (int i = 0; i < pathPoints.Count - 1; i++)
            Gizmos.DrawLine(pathPoints[i] + Vector3.up * 0.25f, pathPoints[i + 1] + Vector3.up * 0.25f);
    }
}
