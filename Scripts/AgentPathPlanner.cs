using UnityEngine;
using UnityEngine.AI;

public class AgentPathPlanner : MonoBehaviour
{
    public Vector3 destination;
    public NavMeshPath path;
    private NavMeshAgent agent;

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            Debug.LogError("Agente non trovato nell'oggetto.");
        }
    }

    public void PlanPath(Vector3 targetPosition)
    {
        destination = targetPosition;
        CalculatePath();
    }

    public void CalculatePath()
    {
        path = new NavMeshPath();
        if (agent.CalculatePath(destination, path))
        {
            Debug.Log($"Percorso trovato con {path.corners.Length} punti.");
            DrawPath();
        }
        else
        {
            Debug.LogError("Percorso non trovato.");
        }
    }

    public void DrawPath()
    {
        for (int i = 0; i < path.corners.Length - 1; i++)
        {
            Debug.DrawLine(path.corners[i], path.corners[i + 1], Color.green, 5.0f);
        }
    }

    public void OnDrawGizmos()
    {
        if (path != null)
        {
            Gizmos.color = Color.yellow;
            foreach (var corner in path.corners)
            {
                Gizmos.DrawWireSphere(corner, 0.2f);
            }
        }
    }
}