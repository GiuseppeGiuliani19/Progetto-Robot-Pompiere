using UnityEngine;

public class Cell : MonoBehaviour
{
    private Vector3 worldPosition;
    private Vector2Int gridPosition;
    private bool walkable;
    private float gCost;
    private float hCost;
    private Cell parent;

    public void Initialize(Vector3 worldPosition, int x, int z, bool walkable)
    {
        this.worldPosition = worldPosition;
        this.gridPosition = new Vector2Int(x, z);
        this.walkable = walkable;
    }

    public bool IsWalkable() => walkable;

    public Vector3 GetWorldPosition() => worldPosition;
    public Vector2Int GetGridPosition() => gridPosition;

    public float GetGCost() => gCost;
    public void SetGCost(float value) => gCost = value;

    public float GetHCost() => hCost;
    public void CalculateHCost(Cell target)
    {
        // Stessa unità di gCost (coordinate mondo), valida per qualsiasi cellSize
        hCost = Mathf.Abs(worldPosition.x - target.worldPosition.x) +
                Mathf.Abs(worldPosition.z - target.worldPosition.z);
    }

    public float GetFCost() => gCost + hCost;

    public Cell GetParent() => parent;
    public void SetParent(Cell newParent) => parent = newParent;

    public void Hide()
    {
        gameObject.SetActive(false); // Funziona perché ora Cell è un MonoBehaviour
    }

    public void SetHighlightColor(Color color)
    {
        Renderer renderer = GetComponent<Renderer>();
        if (renderer != null)
        {
            Material mat = renderer.material;
            mat.color = color;
        }
    }

}
