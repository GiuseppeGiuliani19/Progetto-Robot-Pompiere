using UnityEngine;
using System.Collections.Generic;

public class GridManager : MonoBehaviour
{
    public float cellSize = 1f; // Dimensione di una singola cella
    private int width, height;
    private Cell[,] grid;

    void Start()
    {
        CalculateGridSize();  // Calcola la dimensione dell'ambiente
        CreateGrid();
    }

    void CalculateGridSize()
    {
        GameObject[] allObjects = FindObjectsOfType<GameObject>();
        Bounds environmentBounds = new Bounds(Vector3.zero, Vector3.zero);

        foreach (GameObject obj in allObjects)
        {
            Renderer renderer = obj.GetComponent<Renderer>();
            if (renderer != null)
            {
                environmentBounds.Encapsulate(renderer.bounds);
            }
        }

        width = Mathf.CeilToInt(environmentBounds.size.x / cellSize);
        height = Mathf.CeilToInt(environmentBounds.size.z / cellSize);
    }

    void CreateGrid()
    {
        grid = new Cell[width, height];
        Vector3 bottomLeft = transform.position;

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < height; z++)
            {
                Vector3 worldPos = bottomLeft + new Vector3(x * cellSize, 0, z * cellSize);

                // Crea un nuovo GameObject per la cella
                GameObject cellObject = new GameObject($"Cell_{x}_{z}");
                cellObject.transform.position = worldPos;
                cellObject.transform.parent = transform;

                // Aggiungi i componenti necessari alla cella
                Cell cell = cellObject.AddComponent<Cell>();
                cell.Initialize(worldPos, x, z, true);

                // Nascondi la cella
                cell.Hide();

                // Salva nella griglia
                grid[x, z] = cell;
            }
        }

        Debug.Log($"Griglia creata: {width}x{height}");
    }


    // Metodo per creare una mesh piatta (un piano) per la cella
    Mesh CreateQuadMesh()
    {
        Mesh mesh = new Mesh();

        Vector3[] vertices = new Vector3[4]
        {
            new Vector3(-0.5f, 0, -0.5f),
            new Vector3(-0.5f, 0, 0.5f),
            new Vector3(0.5f, 0, -0.5f),
            new Vector3(0.5f, 0, 0.5f)
        };

        int[] triangles = new int[6]
        {
            0, 1, 2,
            2, 1, 3
        };

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();

        return mesh;
    }

    // Funzione per ottenere una cella dalla posizione nel mondo
    public Cell GetCellFromWorldPosition(Vector3 worldPosition)
    {
        // La griglia parte da transform.position, non dall'origine del mondo
        Vector3 local = worldPosition - transform.position;
        int x = Mathf.FloorToInt(local.x / cellSize);
        int z = Mathf.FloorToInt(local.z / cellSize);

        if (x >= 0 && x < width && z >= 0 && z < height)
        {
            return grid[x, z];
        }
        return null;
    }
}
