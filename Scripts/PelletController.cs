using System.Collections.Generic;  // Aggiungi questo using per List<GameObject>
using UnityEngine;

public class PelletController : MonoBehaviour
{
    // Velocità di movimento dei pellet
    public float moveSpeed = 6f;

    // Raggio massimo per rilevare fuochi e muri
    public float detectionRadius = 2f;

    // Direzione di movimento (X o Z)
    private Vector3 moveDirection;

    // Timer per variare la direzione del movimento
    private float changeDirectionTime = 3f;
    private float nextChangeTime = 0f;

    // Lista per memorizzare gli agenti toccati
    private List<GameObject> touchedAgents = new List<GameObject>();

    // Flag per evitare che il pellet venga distrutto più di una volta
    private bool hasBeenDestroyed = false;

    void Start()
    {
        // Imposta una direzione casuale iniziale
        SetRandomDirection();

        // Imposta una posizione di spawn valida
        SetSpawnPosition();
    }

    void Update()
    {
        // Movimento continuo lungo la direzione stabilita
        MovePellet();

        // Cambia direzione dopo un certo intervallo o se sta andando verso ostacoli
        if (Time.time > nextChangeTime || IsMovingTowardsFireOrWall())
        {
            SetRandomDirection();
            nextChangeTime = Time.time + changeDirectionTime;
        }
    }

    // Funzione che applica il movimento continuo del pellet
    private void MovePellet()
    {
        // Muovi il pellet lungo la direzione aggiornata
        transform.Translate(moveDirection * moveSpeed * Time.deltaTime, Space.World);
    }

    // Imposta una direzione casuale lungo l'asse X o Z
    private void SetRandomDirection()
    {
        // Scegli una direzione casuale (X o Z)
        if (Random.value > 0.5f)
        {
            // Movimento lungo l'asse X
            moveDirection = new Vector3(Random.Range(-1f, 1f), 0f, 0f); // Solo X
        }
        else
        {
            // Movimento lungo l'asse Z
            moveDirection = new Vector3(0f, 0f, Random.Range(-1f, 1f)); // Solo Z
        }

        // Normalizza per evitare movimenti troppo veloci
        moveDirection.Normalize();
    }

    // Controlla se il pellet si sta dirigendo verso un fuoco, muro, oggetto non taggato, o pellet
    private bool IsMovingTowardsFireOrWall()
    {
        // Lancia un Raycast nella direzione del movimento
        Ray ray = new Ray(transform.position, moveDirection);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, detectionRadius))
        {
            // Controlla se l'oggetto rilevato ha uno dei tag specificati
            if (hit.collider.CompareTag("fire") || 
                hit.collider.CompareTag("Wall") || 
                hit.collider.CompareTag("House Object") ||
                hit.collider.CompareTag("Pellet") ||
                hit.collider.CompareTag("Untagged"))
            {
                return true; // Evita questi oggetti
            }
        }

        return false;
    }

    // Imposta la posizione di spawn assicurandosi che non ci siano oggetti sotto
    private void SetSpawnPosition()
    {
        GameObject floor = GameObject.FindGameObjectWithTag("Floor");

        if (floor == null)
        {
            Debug.LogError("Nessun oggetto con tag 'Floor' trovato! Impossibile generare il pellet.");
            return;
        }

        Renderer floorRenderer = floor.GetComponent<Renderer>();

        if (floorRenderer == null)
        {
            Debug.LogError("Impossibile trovare il Renderer del pavimento! Assicurati che l'oggetto 'Floor' abbia un Renderer.");
            return;
        }

        Bounds floorBounds = floorRenderer.bounds;

        Vector3 spawnPosition = Vector3.zero; // Inizializza come Vector3.zero
        bool validPosition = false;

        // Numero massimo di tentativi: un ciclo infinito bloccherebbe Unity
        for (int attempt = 0; attempt < 200 && !validPosition; attempt++)
        {
            // Genera una posizione casuale all'interno dei limiti del pavimento
            spawnPosition = new Vector3(
                Random.Range(floorBounds.min.x, floorBounds.max.x), // Genera posizione X casuale
                floorBounds.max.y + 1f,                              // Posizione Y sopra il pavimento
                Random.Range(floorBounds.min.z, floorBounds.max.z)  // Genera posizione Z casuale
            );

            RaycastHit hit;

            // Verifica se la posizione è libera da oggetti con i tag specificati
            if (Physics.Raycast(spawnPosition, Vector3.down, out hit, Mathf.Infinity))
            {
                // Se il raycast colpisce qualcosa, controlla il tag
                if (!hit.collider.CompareTag("fire") &&
                    !hit.collider.CompareTag("Wall") &&
                    !hit.collider.CompareTag("House Object") &&
                    !hit.collider.CompareTag("Agent") &&
                    !hit.collider.CompareTag("Untagged"))
                {
                    validPosition = true; // Posizione valida trovata
                    spawnPosition = hit.point + Vector3.up; // Imposta la posizione sopra l'oggetto
                }
            }
        }

        if (!validPosition)
        {
            Debug.LogWarning("Nessuna posizione valida trovata: il pellet resta dove si trova.");
            return;
        }

        // Imposta la posizione del pellet
        transform.position = spawnPosition;
    }

    // Metodo per rilevare la collisione con l'agente
    private void OnTriggerEnter(Collider other)
    {
        // Verifica se l'oggetto con cui ha colliso è un agente
        if (other.CompareTag("Agent"))
        {
            // Controlla se il pellet è già stato distrutto
            if (hasBeenDestroyed) return;

            // Salva l'agente che ha toccato
            if (!touchedAgents.Contains(other.gameObject))
            {
                touchedAgents.Add(other.gameObject);
                Debug.Log("Pellet ha toccato un agente: " + other.gameObject.name);
            }

            // Rimuovi il collider prima di distruggere l'oggetto
            Collider pelletCollider = GetComponent<Collider>();
            if (pelletCollider != null)
            {
                pelletCollider.enabled = false;
            }

            // Impedisce ulteriori interazioni
            hasBeenDestroyed = true;

            // Distruggi il pellet
            Destroy(gameObject);
        }
    }


}
























