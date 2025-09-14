using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class NavMeshPathVisualizer : MonoBehaviour
{
    public NavMeshAgent agent;
    private LineRenderer lineRenderer;

    void Start()
    {
        // Controllo o aggiunta del LineRenderer
        lineRenderer = GetComponent<LineRenderer>();
        if (lineRenderer == null)
        {
            lineRenderer = gameObject.AddComponent<LineRenderer>();
        }

        // Configurazione del LineRenderer
        lineRenderer.positionCount = 0;
        lineRenderer.startWidth = 0.1f;
        lineRenderer.endWidth = 0.1f;
        lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
        lineRenderer.startColor = Color.green;
        lineRenderer.endColor = Color.green;
    }

    void Update()
    {
        VisualizePath();
    }

    void VisualizePath()
    {
        NavMeshPath path = new NavMeshPath();
        if (!agent.CalculatePath(agent.destination, path))
            return;

        // Ottieni i punti del percorso
        Vector3[] worldPositions = path.corners;

        // Configura il LineRenderer
        lineRenderer.positionCount = worldPositions.Length;
        lineRenderer.SetPositions(worldPositions);
    }
}
