using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ObstacleAnimation : MonoBehaviour
{
    // Velocità di movimento
    public float moveSpeed = 4f;

    // Direzione di movimento
    private Vector3 moveDirection;

    // Raggio massimo per rilevare ostacoli
    public float detectionRadius = 0.5f;

    // Limiti per X e Z
    public float minX = 5f;
    public float maxX = 12f;
    public float minZ = -59f;
    public float maxZ = 55f;

    // Y costante per mantenere l'oggetto al livello corretto
    private float originalY;

    // Timer per variare la direzione del movimento
    private float changeDirectionTime = 3f;
    private float nextChangeTime = 0f;

    void Start()
    {
        // Memorizza l'altezza iniziale
        originalY = transform.position.y;

        // Imposta una direzione casuale iniziale
        SetRandomDirection();
    }

    void Update()
    {
        // Muovi l'ostacolo lungo la direzione corrente
        MoveObstacle();

        // Cambia direzione periodicamente o se rileva ostacoli
        if (Time.time > nextChangeTime || IsMovingTowardsObstacle())
        {
            SetRandomDirection();
            nextChangeTime = Time.time + changeDirectionTime;
        }
    }

    // Funzione che applica il movimento continuo
    private void MoveObstacle()
    {
        // Muovi l'oggetto nella direzione stabilita
        transform.Translate(moveDirection * moveSpeed * Time.deltaTime, Space.World);

        // Controlla i limiti di movimento e correggi la posizione se necessario
        Vector3 pos = transform.position;
        pos.x = Mathf.Clamp(pos.x, minX, maxX);
        pos.z = Mathf.Clamp(pos.z, minZ, maxZ);
        pos.y = originalY; // Mantieni costante l'altezza
        transform.position = pos;
    }

    // Imposta una direzione casuale
    private void SetRandomDirection()
    {
        moveDirection = new Vector3(
            Random.Range(-1f, 1f), // Direzione casuale lungo X
            0f,
            Random.Range(-1f, 1f)  // Direzione casuale lungo Z
        );

        // Normalizza per evitare velocità irregolari
        moveDirection.Normalize();
    }

    // Verifica se l'ostacolo si sta dirigendo verso fuoco, pellet o muro
    private bool IsMovingTowardsObstacle()
    {
        // Lancia un Raycast nella direzione del movimento
        Ray ray = new Ray(transform.position, moveDirection);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, detectionRadius))
        {
            // Controlla se l'oggetto rilevato ha uno dei tag specificati
            if (hit.collider.CompareTag("fire") || 
                hit.collider.CompareTag("Pellet") || 
                hit.collider.CompareTag("Wall"))
            {
                return true; // Evita questi oggetti
            }
        }

        return false;
    }

    // Metodo per visualizzare la sfera di rilevamento nella scena (opzionale)
    private void OnDrawGizmos()
    {
        // Disegna un raggio nella direzione del movimento
        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position, moveDirection * detectionRadius);

        // Disegna una sfera per il raggio di rilevamento
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }
}










