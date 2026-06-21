using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class WaterRuntime : MonoBehaviour
{

    public GameObject player;   // ������ ������ ��� ������������ ���������
    public Camera playerCamera;
    public float disableAngle = 90.0f;
    public float checkInterval = 0.5f;

    public int gridSize = 10;   // ������ ����� ��� �����
    public float planeWidth = 100f;   // ����� ������ ���������
    public float planeHeight = 100f;  // ����� ������ ���������
    public int chunkSize = 10;  // ������ ����� (�� ���������� ������)
    public float lodRadius = 20f;  // ������, � �������� �������� ������������ ������� LOD

    [Header("Lod levels")]
    public int lodLevelHigh = 2;
    public int lodLevelMedium = 4;
    public int lodLevelLow = 8;

    [Header("Debug")]
    public bool showGrid;
    public bool showChunks;
    public bool showBlockedChunks;
    public int heightsSize = 2;

    [Serializable]
    public struct BlockedChunk {
        public float x, y;
    }
    [Header("Blocked Chunks")]
    public BlockedChunk[] blockedChunks;

    private int numChunksX;  // ���������� ������ �� X
    private int numChunksZ;  // ���������� ������ �� Z


    private Transform[] chunks;
    private Plane[] frustumPlanes;
    private Chunk[][] allChunks;
    private Bounds[] chunkBounds;

    public struct Chunk {
        public GameObject chunk;
        public bool hasBlocked;
    }

    public Chunk[][] getAllChunks()
    {
        return allChunks;
    }

    public Material material;

    void Start()
    {
        numChunksX = Mathf.CeilToInt(planeWidth / chunkSize);
        numChunksZ = Mathf.CeilToInt(planeHeight / chunkSize);
        CreateChunks();
        //StartCoroutine(CheckChunksVisibility());
        //StartCoroutine(LodSystem());


        chunkBounds = new Bounds[chunks.Length];

        for (int i = 1; i < chunks.Length; i++)
        {
            Transform chunk = chunks[i];
            // ������������� ������ ��� ������� �����
            chunkBounds[i] = new Bounds(chunk.position, new Vector3(chunkSize * 2, 3, chunkSize * 2));
            chunkBounds[i].center = chunk.position;
        }
    }

    IEnumerator LodSystem()
    {
        while (true)
        {
            // ���������������� ����� � ������� LOD � �������� ������� �� ���� ����������� ������ (��� �������������)
            for (int z = 0; z < numChunksZ; z++)
            {
                for (int x = 0; x < numChunksX; x++)
                {
                    if (!allChunks[z][x].hasBlocked)
                    {
                        // �������� ������� LOD ��� �����
                        int newLOD = GetLODForChunk(x, z);

                        // ������� ���� �� ����� (��� ����� ������� ������ �� �����)
                        GameObject chunk = allChunks[z][x].chunk;
                        if (chunk != null)
                        {
                            // ��������� ������� LOD �����
                            MeshFilter meshFilter = chunk.GetComponent<MeshFilter>();
                            Mesh currentMesh = meshFilter.mesh;

                            // ���� LOD ���������, �������������� �����
                            if (newLOD != currentMesh.vertexCount / ((gridSize / newLOD + 1) * (gridSize / newLOD + 1)))
                            {
                                // ����������� ����� ��� ����� ����� � ����� LOD
                                meshFilter.mesh = CreateGridMesh2(x, z, newLOD);
                            }
                        }
                    }
                }
            }
            yield return new WaitForSeconds(checkInterval);
        }
    }

    void CreateChunks()
    {
        allChunks = new Chunk[numChunksZ][];
        for (int i = 0; i < numChunksZ; i++)
        {
            allChunks[i] = new Chunk[numChunksX];
        }

        for (int z = 0; z < numChunksZ; z++)
        {
            for (int x = 0; x < numChunksX; x++)
            {
                CreateChunk(x, z);
            }
        }

        chunks = GetComponentsInChildren<Transform>();
    }

    bool CheckChunkBlock(int X, int Z)
    {
        int chunkX = X * chunkSize;
        int chunkZ = Z * chunkSize;
        foreach (var blockedChunk in blockedChunks)
        {
            if (blockedChunk.x >= chunkX && blockedChunk.x < chunkX + chunkSize &&
                blockedChunk.y >= chunkZ && blockedChunk.y < chunkZ + chunkSize)
            {
                return true;
            }
        }

        return false;
    }

    void CreateChunk(int chunkX, int chunkZ)
    {
        Chunk chunk = new Chunk();

        if (CheckChunkBlock(chunkX, chunkZ))
        {
            chunk.hasBlocked = true;
        } else
        {
            //Debug.Log(chunkX + " " + chunkZ);
            chunk.chunk = new GameObject("Chunk_" + chunkX + "_" + chunkZ);

            chunk.chunk.transform.parent = transform;

            float worldX = (chunkX * chunkSize);
            float worldZ = (chunkZ * chunkSize);
            chunk.chunk.transform.position = new Vector3(worldX, 1, worldZ);

            MeshFilter meshFilter = chunk.chunk.AddComponent<MeshFilter>();
            MeshRenderer meshRenderer = chunk.chunk.AddComponent<MeshRenderer>();

            // ������ ������� ����������� �� ������ ���������� �� ������
            int lod = GetLODForChunk(chunkX, chunkZ);

            Mesh mesh = CreateGridMesh(chunkX, chunkZ, lod);
            meshFilter.mesh = mesh;

            // ��������� ��������, ���� ����������
            meshRenderer.material = material;
            //meshRenderer.material = new Material(Shader.Find("Standard"));
            chunk.chunk.isStatic = true;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        allChunks[chunkZ][chunkX] = chunk;

    }

    Mesh CreateGridMesh(int chunkX, int chunkZ, int lod)
    {
        Mesh mesh = new Mesh();

        // ��� ����� ��������� ������� �� ������ LOD (������ ��� � ������ �����������)
        float stepX = chunkSize / (gridSize / lod);
        float stepZ = chunkSize / (gridSize / lod);

        Vector3[] vertices = new Vector3[(gridSize / lod + 1) * (gridSize / lod + 1)];
        int[] triangles = new int[(gridSize / lod) * (gridSize / lod) * 6];
        Vector2[] uv = new Vector2[vertices.Length];

        int vertIndex = 0;
        int triIndex = 0;

        for (int y = 0; y <= gridSize / lod; y++)
        {
            for (int x = 0; x <= gridSize / lod; x++)
            {
                float worldX = (x * stepX); 
                float worldZ = (y * stepZ);
                vertices[vertIndex] = new Vector3(worldX, 1, worldZ);
                uv[vertIndex] = new Vector2((float)x / (gridSize / lod), (float)y / (gridSize / lod));

                if (x < gridSize / lod && y < gridSize / lod)
                {
                    int a = vertIndex;
                    int b = vertIndex + gridSize / lod + 1;
                    int c = vertIndex + 1;
                    int d = vertIndex + gridSize / lod + 2;

                    triangles[triIndex++] = a;
                    triangles[triIndex++] = b;
                    triangles[triIndex++] = c;

                    triangles[triIndex++] = b;
                    triangles[triIndex++] = d;
                    triangles[triIndex++] = c;
                }

                vertIndex++;
            }
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uv;
        mesh.RecalculateNormals();

        return mesh;
    }
    
    Mesh CreateGridMesh2(int chunkX, int chunkZ, int lod)
    {
        Mesh mesh = allChunks[chunkZ][chunkX].chunk.GetComponent<MeshFilter>().mesh;
        mesh.Clear();

        float stepX = Mathf.Ceil(chunkSize / (float)(gridSize / lod));
        float stepZ = Mathf.Ceil(chunkSize / (float)(gridSize / lod));


        int gridSizeLOD = gridSize / lod;
        Vector3[] vertices = new Vector3[(gridSizeLOD + 1) * (gridSizeLOD + 1)];
        int[] triangles = new int[gridSizeLOD * gridSizeLOD * 6];
        Vector2[] uv = new Vector2[vertices.Length]; // ������ ���� ���� �� �������, ��� � vertices


        int vertIndex = 0;
        int triIndex = 0;

        for (int y = 0; y <= gridSize / lod; y++)
        {
            for (int x = 0; x <= gridSize / lod; x++)
            {
                float worldX = (x * stepX); 
                float worldZ = (y * stepZ);
                vertices[vertIndex] = new Vector3(worldX, 1, worldZ);
                uv[vertIndex] = new Vector2((float)x / (gridSize / lod), (float)y / (gridSize / lod));

                if (x < gridSize / lod && y < gridSize / lod)
                {
                    int a = vertIndex;
                    int b = vertIndex + gridSize / lod + 1;
                    int c = vertIndex + 1;
                    int d = vertIndex + gridSize / lod + 2;

                    triangles[triIndex++] = a;
                    triangles[triIndex++] = b;
                    triangles[triIndex++] = c;

                    triangles[triIndex++] = b;
                    triangles[triIndex++] = d;
                    triangles[triIndex++] = c;
                }

                vertIndex++;
            }
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uv;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }

    int GetLODForChunk(int chunkX, int chunkZ)
    {
        // ����� �����
        float chunkCenterX = (chunkX * chunkSize) + (chunkSize / 2f);
        float chunkCenterZ = (chunkZ * chunkSize) + (chunkSize / 2f);

        // ��������� ���������� �� ������ �� ������ �����
        float distanceToPlayer = Vector3.Distance(new Vector3(chunkCenterX, 0, chunkCenterZ), new Vector3(player.transform.position.x, 0, player.transform.position.z));

        // ������������� LOD � ����������� �� ����������
        if (distanceToPlayer < lodRadius)
        {
            return lodLevelHigh; // ������� ������� �����������
        }
        else if (distanceToPlayer < lodRadius * 2)
        {
            return lodLevelMedium; // ������� ������� �����������
        }
        else
        {
            return lodLevelLow; // ������ ������� �����������
        }
    }

    void Update()
    {
        /*frustumPlanes = GeometryUtility.CalculateFrustumPlanes(playerCamera);

        for (int i = 1; i < chunks.Length; i++)
        {
            Transform chunk = chunks[i];

            // ���������, ���������� �� Bounding Box ����� ������� ������
            if (GeometryUtility.TestPlanesAABB(frustumPlanes, chunkBounds[i]))
            {
                // ���� �����, �������� ���
                if (!chunk.gameObject.active)
                    chunk.gameObject.SetActive(true);
            }
            else
            {
                // ���� ��� ���� ������, ��������� ���
                if (chunk.gameObject.active)
                    chunk.gameObject.SetActive(false);
            }
        }*/
    }

    
    private void OnDrawGizmos()
    {
        if (gridSize < 1 || chunkSize < 1 || planeWidth < 1 || planeHeight < 1)
            return;
        if (showGrid)
        {
            Gizmos.color = Color.green;

            // ������ ������������ ����� �� ������ ������� ����
            for (float x = 0; x <= planeWidth; x += gridSize)
            {
                Vector3 start = new Vector3(x, heightsSize, 0) + transform.position;
                Vector3 end = new Vector3(x, heightsSize, planeHeight) + transform.position;
                Gizmos.DrawLine(start, end);
            }

            // ������ �������������� ����� �� ������ ������� ����
            for (float z = 0; z <= planeHeight; z += gridSize)
            {
                Vector3 start = new Vector3(0, heightsSize, z) + transform.position;
                Vector3 end = new Vector3(planeWidth, heightsSize, z) + transform.position;
                Gizmos.DrawLine(start, end);
            }
        }
        


        if (showChunks || showBlockedChunks)
        {
            for (float x = 0; x < planeWidth; x += chunkSize)
            {
                for (float z = 0; z < planeHeight; z += chunkSize)
                {
                    
                    if (showBlockedChunks)
                    {
                        bool isBlocked = false;

                        foreach (var blockedChunk in blockedChunks)
                        {
                            if (blockedChunk.x >= x && blockedChunk.x < x + chunkSize &&
                                blockedChunk.y >= z && blockedChunk.y < z + chunkSize)
                            {
                                isBlocked = true;
                                break;
                            }
                        }

                        if (isBlocked)
                        {
                            Gizmos.color = new Color(1, 0, 0, 0.5f); 
                            Vector3 center = new Vector3(x + chunkSize / 2, heightsSize, z + chunkSize / 2) + transform.position;
                            Vector3 size = new Vector3(chunkSize, 0.01f, chunkSize); 
                            Gizmos.DrawCube(center, size);
                        }
                    }

                    if (showChunks)
                    {
                        Gizmos.color = Color.red;
                        Vector3 startVertical = new Vector3(x, heightsSize, 0) + transform.position;
                        Vector3 endVertical = new Vector3(x, heightsSize, planeHeight) + transform.position;
                        Gizmos.DrawLine(startVertical, endVertical);

                        Vector3 startHorizontal = new Vector3(0, heightsSize, z) + transform.position;
                        Vector3 endHorizontal = new Vector3(planeWidth, heightsSize, z) + transform.position;
                        Gizmos.DrawLine(startHorizontal, endHorizontal);
                    }
                    
                }
            }
        }
    }


}
