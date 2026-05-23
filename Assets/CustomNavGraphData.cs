using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Pathfinding/Custom Nav Graph", fileName = "CustomNavGraphData")]
public class CustomNavGraphData : ScriptableObject
{
    public Vector3[] vertices;
    public CustomNavTriangle[] triangles;
}

[System.Serializable]
public struct CustomNavTriangle
{
    public int vertexA;
    public int vertexB;
    public int vertexC;
    public Vector3 center;
    public int[] neighbors;
}
