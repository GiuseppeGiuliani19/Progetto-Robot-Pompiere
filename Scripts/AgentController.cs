using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using Unity.VisualScripting;
using Unity.VisualScripting.FullSerializer;
using UnityEngine.UI;
using TMPro;
using System.Linq;
using Unity.Mathematics;




public class AgentController : Agent
{ 



    [SerializeField] private GunController gunObject;
    bool can_shoot, has_shot, hit_target = false;
    int time_until_next_bullet = 0;

    int min_time_until_next_bullet = 30;
    // Pellet variables
    [SerializeField] private Transform target; 
    public GameObject food;
    public int pelletCount;
    // Fire variables
    public int FireCount;
    [SerializeField] private Transform target2; 
    public GameObject food2;
    [SerializeField] private List<GameObject> spawnedPelletList = new List<GameObject>();
    [SerializeField] private List<GameObject> spawnedFireList = new List<GameObject>();

    // Agent variables
    [SerializeField] private float moveSpeed = 20f;
    private Rigidbody rb;

    // Environment variables
    [SerializeField] private Transform enviromentLocation;
    Material envMaterial;
    public GameObject env;

    // Time management variables
    private float timeleft;

    // Fire management variables
    [SerializeField] private int maxFireCount = 20; // Numero massimo di fuochi
    [SerializeField] private float fireSpawnInterval = 3f; // Intervallo di tempo tra la generazione di nuovi fuochi

    [SerializeField] private float fireIncreaseInterval = 1f;
    private float nextFireSpawnTime = 0f; // Timer per la generazione dei fuochi

    [SerializeField] private int agentHealth = 100; // Salute iniziale dell'agente
    private const int healthPenalty = 10; // Penalità per ogni collisione con il fuoco
    private const int healthInitial = 100;  


    [SerializeField] private TextMeshProUGUI timerText; // Testo del timer
    [SerializeField] private Slider timeSlider; // Barra del tempo
    [SerializeField] private float timeForEpisode = 70f; // Durata massima del timer
    [SerializeField] public TMP_Text healthText;
    [SerializeField] public TMP_Text FPhealthText;
    [SerializeField] public TMP_Text leftFireText;
    [SerializeField] public TMP_Text FPleftFireText;
    [SerializeField] public TMP_Text leftPeopleText;
    [SerializeField] public TMP_Text FPleftPeopleText;
    private float currentAutonomy; // Autonomia attuale
    private float autonomyDecayRate = 2f; // Percentuale di autonomia persa al secondo
    private float lastUpdateTime;  
    [SerializeField] public TextMeshProUGUI autonomyText; // UI per mostrare l'autonomia
    [SerializeField] public TextMeshProUGUI FPautonomyText;
    [SerializeField] private float maxAutonomy = 100f; // Autonomia massima iniziale
    private Transform originalTarget; // Per conservare il target originale dell'agente
    private bool isRecharging;
    private bool isInvulnerable = false;
    private float invulnerabilityTime = 0.2f;
    private GameObject currentPellet; // Pellet attuale come destinazione


    private AgentPathPlanner pathPlanner; // Riferimento al planner


    public UnityEngine.AI.NavMeshAgent agent;



    public override void Initialize()
    {
        rb = GetComponent<Rigidbody>();
        if (agent == null)
        {
            agent = GetComponent<UnityEngine.AI.NavMeshAgent>(); // Serve già al primo episodio
        }
        envMaterial = env.GetComponent<Renderer>().material;
    }

    private void SetNextPelletAsDestination()
    {
        if (spawnedPelletList.Count > 0)
        {
            currentPellet = FindClosestPellet();
            if (currentPellet != null)
            {
                destination = currentPellet.transform.position;
                agent.SetDestination(destination);
                Debug.Log($"Nuova destinazione impostata: {destination}");
                agent.isStopped = false; // Assicurati che l'agente possa muoversi
            }
            else
            {
                Debug.LogWarning("Nessun pellet valido trovato.");
            }
        }
        else
        {
            Debug.Log("Tutti i pellet sono stati raccolti o non ci sono pellet iniziali!");
            EnterIdleState();
        }
        }

    private void EnterIdleState()
    {
        agent.isStopped = true; // Ferma il movimento del robot
        Debug.Log("Robot in modalità inattiva. Nessun pellet disponibile.");
    }

    private GameObject FindClosestPellet()
    {
        if (spawnedPelletList == null || spawnedPelletList.Count == 0)
        {
            Debug.LogWarning("Nessun pellet disponibile per la ricerca.");
            return null;
        }

        GameObject closestPellet = null;
        float closestDistance = Mathf.Infinity;

        foreach (GameObject pellet in spawnedPelletList)
        {
            if (pellet == null)
            {
                Debug.LogWarning("Pellet nullo trovato nella lista, verrà ignorato.");
                continue;
            }

            float distance = Vector3.Distance(transform.position, pellet.transform.position);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestPellet = pellet;
            }
        }

        if (closestPellet == null)
        {
            Debug.LogError("Non è stato trovato nessun pellet valido.");
        }

        return closestPellet;
    }


    private bool increasingFires = true; // Controllo per fermare la coroutine se necessario

    public override void OnEpisodeBegin()
    {

        timeleft = Time.time + timeForEpisode;

        // Reset autonomia
        currentAutonomy = maxAutonomy;
        lastUpdateTime = Time.time; // Resetta il timestamp

        // Aggiorna testo e slider dell'autonomia
        if (autonomyText != null)
        {
            autonomyText.color = Color.white;
            autonomyText.fontStyle = FontStyles.Normal;
            autonomyText.text = $"Autonomia: {maxAutonomy}%";
            FPautonomyText.text = $"Autonomia: {maxAutonomy}%";
        }

        // Reset del testo del timer
        if (timerText != null)
        {
            timerText.color = Color.white;
            timerText.fontStyle = FontStyles.Normal; // Usa FontStyles per TextMeshPro
            timerText.text = $"{timeForEpisode:F1}s";
        }

        // Reset dello Slider
        if (timeSlider != null)
        {
            timeSlider.maxValue = timeForEpisode; // Imposta il valore massimo
            timeSlider.value = timeForEpisode;   // Imposta il valore iniziale
        }

        distanceList.Clear();
        BadDistanceList.Clear();

        // Agent
        transform.localPosition = new Vector3(2.5f, -0.27f, -17.9f);

        // Reset salute agente
        agentHealth = healthInitial;
        healthText.text = $"Salute: {agentHealth}";
        FPhealthText.text = $"Salute: {agentHealth}";
        

        // Rimuovi tutti i fuochi e i pellet esistenti
        RemovePellet(spawnedPelletList);
        RemoveFire(spawnedFireList);
        leftFireText.text = $"Fuochi Rimasti: {spawnedFireList.Count}";
        FPleftFireText.text = $"Fuochi Rimasti: {spawnedFireList.Count}";
        leftPeopleText.text = $"Persone Rimaste: {spawnedPelletList.Count}";
        FPleftPeopleText.text = $"Persone Rimaste: {spawnedPelletList.Count}";

        // Crea esattamente 3 fuochi
        FireCount = 3;
        CreateFire();
        leftFireText.text = $"Fuochi Rimasti: {spawnedFireList.Count}";
        FPleftFireText.text = $"Fuochi Rimasti: {spawnedFireList.Count}";

        // Crea i pellet
        CreatePellet();
        leftPeopleText.text = $"Persone Rimaste: {spawnedPelletList.Count}";
        FPleftPeopleText.text = $"Persone Rimaste: {spawnedPelletList.Count}";

        // Dopo aver creato i nuovi pellet, imposta il prossimo pellet come destinazione
        SetNextPelletAsDestination();

        // Imposta il tempo dell'episodio
        EpisodeTimeNew();

        // Aggiorna UI iniziale
        UpdateAutonomyUI();

        // Avvia l'incremento dei fuochi (se necessario)
        // Senza questo stop si accumulerebbe una coroutine per ogni episodio
        if (fireCountCoroutine != null)
        {
            StopCoroutine(fireCountCoroutine);
        }
        fireCountCoroutine = StartCoroutine(IncrementFireCountOverTime());
    }

    private Coroutine fireCountCoroutine;

    private IEnumerator IncrementFireCountOverTime()
    {
        while (increasingFires && FireCount < maxFireCount)
        {
            yield return new WaitForSeconds(fireIncreaseInterval);

            // Aumenta il numero di fuochi
            FireCount++;
            AddNewFire();
            leftFireText.text = $"Fuochi Rimasti: {spawnedFireList.Count}";
            FPleftFireText.text = $"Fuochi Rimasti: {spawnedFireList.Count}";

            Debug.Log($"Numero di fuochi incrementato: {FireCount}");
        }
    }

    private void DecreaseAutonomy()
    {
        // Riduci l'autonomia del 5% del massimo
        currentAutonomy -= maxAutonomy * (autonomyDecayRate / 100f);
        currentAutonomy = Mathf.Clamp(currentAutonomy, 0, maxAutonomy); // Assicurati che non scenda sotto 0

        // Aggiorna la UI
        UpdateAutonomyUI();
    }

    private void UpdateAutonomyUI()
    {
        // Aggiorna il testo e lo slider (se sono collegati)
        if (autonomyText != null)
            autonomyText.text = $"Autonomia: {currentAutonomy:F1}%";
        if (FPautonomyText != null)
            FPautonomyText.text = $"Autonomia: {currentAutonomy:F1}%";
    }
   

    private void Update()
    {
        // Aggiorna il timer rimanente
        CheckRemainingTime();

        if (!isRecharging && agent.isStopped)
        {
            agent.isStopped = false; // Riattiva il movimento
        }

        // Decrementa l'autonomia ogni secondo
        if (!isRecharging && Time.time - lastUpdateTime >= 1f)
        {
            DecreaseAutonomy();
            lastUpdateTime = Time.time;
        }
        CheckAndShootFire();
        if (agent != null)
        {
            Debug.Log($"Agent status: isStopped={agent.isStopped}, hasPath={agent.hasPath}, remainingDistance={agent.remainingDistance}");
        }

        // Controlla l'autonomia per decidere se andare alla stazione di ricarica
        if (currentAutonomy < 40f && !isRecharging && rechargeCoroutine == null)
        {
            GoToRechargeStation(); // Cambia direzione verso la stazione di ricarica più vicina
        }

        // Con autonomia bassa la destinazione resta la stazione di ricarica
        if (!isRecharging && currentAutonomy >= 40f && agent != null && (!agent.hasPath || agent.remainingDistance <= agent.stoppingDistance))
        {
            if (spawnedPelletList.Count > 0)
            {
                SetNextPelletAsDestination();
            }
            else
            {
                EnterIdleState();
            }
        }

        // Calcola il tempo rimanente
        float remainingTime = Mathf.Max(0, timeleft - Time.time);

        if (remainingTime > 0)
        {
            timerText.text = $"{remainingTime:F1}s";
            if (timeSlider != null)
            {
                timeSlider.value = remainingTime;
            }
        }
        else
        {
            timerText.text = "Tempo Scaduto!";
            if (timeSlider != null)
            {
                timeSlider.value = 0;
            }
        }

        // Genera nuovi fuochi se necessario
        if (Time.time >= nextFireSpawnTime && spawnedFireList.Count < maxFireCount)
        {
            AddNewFire();
            leftFireText.text = $"Fuochi Rimasti: {spawnedFireList.Count}"; 
            FPleftFireText.text = $"Fuochi Rimasti: {spawnedFireList.Count}";
            nextFireSpawnTime = Time.time + fireSpawnInterval;
        }
    }

    private void CheckAndShootFire()
    {
        GunController gunController = GetComponentInChildren<GunController>();

        if (gunController == null)
        {
            Debug.LogError("GunController non trovato sull'agente o sui suoi figli!");
            return;
        }

        foreach (GameObject fire in spawnedFireList)
        {
            if (fire != null && Vector3.Distance(transform.position, fire.transform.position) < 5f)
            {
                Debug.Log("Fuoco rilevato vicino! Tentativo di sparo...");
                bool success = gunController.shootGun();

                if (success)
                {
                    Debug.Log($"Fuoco distrutto in posizione: {fire.transform.position}");
                    spawnedFireList.Remove(fire);
                    Destroy(fire);
                    leftFireText.text = $"Fuochi Rimasti: {spawnedFireList.Count}";
                    FPleftFireText.text = $"Fuochi Rimasti: {spawnedFireList.Count}";
                }

                break; // Interrompi il ciclo dopo aver sparato
            }
        }
    }
    private void AddNewFire()
    {
        // Rimuove riferimenti null dalla lista
        spawnedFireList.RemoveAll(fire => fire == null);
        if (spawnedFireList.Count >= maxFireCount)
        {
            return; // La coroutine e Update aggiungono fuochi entrambe: il massimo vale per tutte e due
        }
        string[] excludedTags = { "Untagged", "House Object", "Pellet", "Wall", "Agent" };

        GameObject floor = GameObject.FindGameObjectWithTag("Floor");
        if (floor == null || floor.GetComponent<Renderer>() == null)
        {
            Debug.LogError("Errore: Nessun pavimento trovato o Renderer mancante.");
            return;
        }

        Bounds floorBounds = floor.GetComponent<Renderer>().bounds;
        int maxAttempts = 50;
        bool firePlaced = false;

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            Vector3 randomPosition = new Vector3(
                UnityEngine.Random.Range(floorBounds.min.x, floorBounds.max.x),
                floorBounds.max.y + 5f,
                UnityEngine.Random.Range(floorBounds.min.z, floorBounds.max.z)
            );

            if (Physics.Raycast(randomPosition, Vector3.down, out RaycastHit hit, Mathf.Infinity) &&
                hit.collider.gameObject.CompareTag("Floor"))
            {
                Vector3 fireLocation = hit.point;

                if (IsValidFirePosition(fireLocation, excludedTags))
                {
                    GameObject newFire = Instantiate(food2);
                    newFire.transform.parent = enviromentLocation;
                    fireLocation.y += 1.3f;
                    newFire.transform.position = fireLocation;
                    spawnedFireList.Add(newFire);

                    firePlaced = true;
                    break;
                }
            }
        }

        if (!firePlaced)
        {
            Debug.LogWarning("Impossibile generare fuoco dopo " + maxAttempts + " tentativi.");
        }
    }

    private void CreateFire()
    {
        GameObject floor = GameObject.FindGameObjectWithTag("Floor");
        string[] excludedTags = { "Untagged", "House Object", "Pellet", "Wall", "Agent" };

        if (floor == null || floor.GetComponent<Renderer>() == null)
        {
            Debug.LogError("Errore: Nessun pavimento trovato o Renderer mancante.");
            return;
        }

        Bounds floorBounds = floor.GetComponent<Renderer>().bounds;

        // Rimuovi fuochi esistenti
        spawnedFireList.RemoveAll(fire => fire == null);
        RemoveFire(spawnedFireList);

        for (int i = 0; i < FireCount; i++)
        {
            int maxAttempts = 50;
            bool firePlaced = false;

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                Vector3 randomPosition = new Vector3(
                    UnityEngine.Random.Range(floorBounds.min.x, floorBounds.max.x),
                    floorBounds.max.y + 5f,
                    UnityEngine.Random.Range(floorBounds.min.z, floorBounds.max.z)
                );

                if (Physics.Raycast(randomPosition, Vector3.down, out RaycastHit hit, Mathf.Infinity) &&
                    hit.collider.gameObject.CompareTag("Floor"))
                {
                    Vector3 fireLocation = hit.point;

                    if (IsValidFirePosition(fireLocation, excludedTags))
                    {
                        GameObject newFire = Instantiate(food2);
                        newFire.transform.parent = enviromentLocation;
                        fireLocation.y += 1.3f;
                        newFire.transform.position = fireLocation;
                        spawnedFireList.Add(newFire);

                        firePlaced = true;
                        break;
                    }
                }
            }

            if (!firePlaced)
            {
                Debug.LogWarning($"Impossibile generare fuoco {i + 1} dopo {maxAttempts} tentativi.");
            }
        }
    }

    private bool IsValidFirePosition(Vector3 position, string[] excludedTags)
    {
        Collider[] nearbyColliders = Physics.OverlapSphere(position, 1f);
        foreach (Collider collider in nearbyColliders)
        {
            if (collider != null && excludedTags.Contains(collider.tag))
            {
                return false;
            }
        }

        foreach (GameObject existingFire in spawnedFireList)
        {
            if (existingFire != null && Vector3.Distance(position, existingFire.transform.position) < 2f)
            {
                return false;
            }
        }

        return Vector3.Distance(position, transform.position) >= 2f;
    }



    private void CreatePellet()
    {
        GameObject floor = GameObject.FindGameObjectWithTag("Floor");

        if (floor == null)
        {
            Debug.LogError("Nessun oggetto con tag 'Floor' trovato!");
            return;
        }

        Renderer floorRenderer = floor.GetComponent<Renderer>();

        if (floorRenderer == null)
        {
            Debug.LogError("Impossibile trovare il Renderer del pavimento!");
            return;
        }

        Bounds floorBounds = floorRenderer.bounds;

        if (spawnedPelletList.Count != 0)
        {
            RemovePellet(spawnedPelletList);
        }

        for (int i = 0; i < pelletCount; i++)
        {
            int maxAttempts = 50; // Numero massimo di tentativi
            bool pelletPlaced = false;

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                // Genera una posizione casuale completamente all'interno dei limiti del pavimento
                Vector3 randomPosition = new Vector3(
                    UnityEngine.Random.Range(floorBounds.min.x, floorBounds.max.x),
                    UnityEngine.Random.Range(floorBounds.min.y, floorBounds.max.y), // Generazione libera in altezza
                    UnityEngine.Random.Range(floorBounds.min.z, floorBounds.max.z)
                );

                RaycastHit hit;
                if (Physics.Raycast(randomPosition, Vector3.down, out hit, Mathf.Infinity))
                {
                    // Controlla se il raycast ha colpito un oggetto con tag "Floor"
                    if (hit.collider.gameObject.CompareTag("Floor"))
                    {
                        Vector3 pelletLocation = hit.point;

                        // Controlla che non sia sopra oggetti con tag esclusi
                        string[] excludedTags = { "Untagged", "fire", "Wall", "House Object" };
                        Collider[] nearbyColliders = Physics.OverlapSphere(pelletLocation, 1f);

                        bool isValidPosition = true;

                        foreach (Collider collider in nearbyColliders)
                        {
                            if (collider != null && excludedTags.Contains(collider.tag))
                            {
                                isValidPosition = false;
                                break;
                            }
                        }

                        // Controlla la distanza minima da altri pellet
                        if (isValidPosition)
                        {
                            foreach (GameObject existingPellet in spawnedPelletList)
                            {
                                if (Vector3.Distance(pelletLocation, existingPellet.transform.position) < 2f)
                                {
                                    isValidPosition = false;
                                    break;
                                }
                            }
                        }

                        // Controlla la distanza minima dal punto di origine
                        if (isValidPosition && Vector3.Distance(pelletLocation, transform.position) >= 2f)
                        {
                            // Istanziamo il nuovo pellet
                            GameObject newPellet = Instantiate(food);
                            newPellet.transform.parent = enviromentLocation;

                            // Imposta posizione e piccolo offset
                            pelletLocation.y += 1.3f;
                            newPellet.transform.position = pelletLocation;

                            // Aggiungi il nuovo pellet alla lista
                            spawnedPelletList.Add(newPellet);

                            // Assegna il comportamento di movimento tramite PelletController


                            pelletPlaced = true;
                            break;
                        }
                    }
                }
            }

            if (!pelletPlaced)
            {
                Debug.LogWarning($"Impossibile generare pellet {i + 1} dopo {maxAttempts} tentativi");
            }
        }
    }

    public List<float> distanceList = new List<float>();
    public List<float> BadDistanceList = new List<float>();
    
    private void RemovePellet(List<GameObject> toBeDeletedGameObjectList)
    {
        for (int i = toBeDeletedGameObjectList.Count - 1; i >= 0; i--) 
        {
            if(toBeDeletedGameObjectList[i] != null)
            {
                Destroy(toBeDeletedGameObjectList[i].gameObject);
            }
            toBeDeletedGameObjectList.RemoveAt(i); // Rimuove anche i riferimenti a oggetti già distrutti
        }
    }

    private void RemoveFire(List<GameObject> toBeDeletedGameObjectList2)
    {
        for (int i = toBeDeletedGameObjectList2.Count - 1; i >= 0; i--) 
        {
            if(toBeDeletedGameObjectList2[i] != null)
            {
                Destroy(toBeDeletedGameObjectList2[i].gameObject);
            }
            toBeDeletedGameObjectList2.RemoveAt(i); // Rimuove anche i riferimenti a oggetti già distrutti
        }
    }
    public override void CollectObservations(VectorSensor sensor)
    {
        sensor.AddObservation(transform.localPosition);
        sensor.AddObservation(agentHealth / 100.0f);

    }


    public override void OnActionReceived(ActionBuffers actions)//contiene le azioni ricevute dall'algoritmo di apprendimento.
    {

        can_shoot = false;

        // Dopo uno sparo l'agente può sparare di nuovo trascorsi min_time_until_next_bullet passi
        if (has_shot && --time_until_next_bullet <= 0)
        {
            has_shot = false;
        }

        float moveRotate = actions.ContinuousActions[0];
        float moveForward = actions.ContinuousActions[1];

        bool shoot = actions.DiscreteActions[0] > 0;

        if(shoot && !has_shot)
        {
            can_shoot = true;
        }

        if(can_shoot)
        {
            hit_target = gunObject.shootGun();
            time_until_next_bullet = min_time_until_next_bullet;
            has_shot = true;
            if(hit_target)
            {
                AddReward(20);
            }
            else
            {
                AddReward(-1);
            }
        }
        rb.MovePosition(transform.position + transform.forward * moveForward * moveSpeed * Time.deltaTime);
        transform.Rotate(0f, moveRotate * moveSpeed, 0f, Space.Self);

        

    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        ActionSegment<float> continuousActions = actionsOut.ContinuousActions;
        ActionSegment<int> discreteActions = actionsOut.DiscreteActions;

        continuousActions[0] = Input.GetAxisRaw("Horizontal");
        continuousActions[1] = Input.GetAxisRaw("Vertical");

        discreteActions[0] = Input.GetKey(KeyCode.Space) ? 1 : 0;
    } 
    //il reward cambia la modalità di apprendimento, bisogna creare un equiliribrio più perde meno rischierà

    private void UpdateHealth(int change)
    {
        int previousHealth = agentHealth;
        agentHealth = Mathf.Clamp(agentHealth + change, 0, healthInitial);
        
        healthText.text = $"Salute: {agentHealth}";
        FPhealthText.text = $"Salute: {agentHealth}";
        Debug.Log($"Salute: da {previousHealth} a {agentHealth} (cambio: {change})");

        if (agentHealth <= 40)
        {
            Debug.Log($"Salute bassa ({agentHealth}). Impostando colore rosso.");
            healthText.color = Color.red;
            Debug.Log($"Colore testo attuale: {healthText.color}");
        }
        else
        {
            Debug.Log($"Salute ok ({agentHealth}). Impostando colore bianco.");
            healthText.color = Color.white;
            Debug.Log($"Colore testo attuale: {healthText.color}");
        }

        if (agentHealth <= 0)
        {

            HandleDeath();
        }
    }

    private void Start()
    {

        agent = GetComponent<UnityEngine.AI.NavMeshAgent>();

        // Verifica se l'agente è stato trovato
        if (agent == null)
        {
            Debug.LogError("NavMeshAgent non trovato sull'agente!");
            return;
        }

        agent.radius = 0.8f; // Raggio dell'agente per evitare gli ostacoli
        agent.obstacleAvoidanceType = UnityEngine.AI.ObstacleAvoidanceType.HighQualityObstacleAvoidance; // Tipo di evitamento

        // Avvia il movimento verso il primo pellet
        SetNextPelletAsDestination();

        // Imposta la destinazione
        if (target != null)
        {
            agent.SetDestination(target.position);
        }

        particleFilter = GetComponent<ParticleFilter>();

        pathPlanner = GetComponent<AgentPathPlanner>();

        // Controlla se il filtro particellare è stato trovato
        if (particleFilter == null)
        {
            Debug.LogError("Il filtro particellare (ParticleFilter) non è stato trovato! Assicurati che sia aggiunto come componente all'agente.");
            return; // Termina l'inizializzazione se il filtro non è presente
        }

        // Inizializza il filtro particellare
        particleFilter.InitializeParticles();
        Debug.Log("Filtro particellare inizializzato con successo.");

        previousPosition = transform.position; // Inizializza la posizione precedente


        // Attendere qualche frame affinché gli oggetti "pellet" vengano creati prima di cercarli
        StartCoroutine(WaitForPellets());
    }

    private IEnumerator WaitForPellets()
    {
        // Aspetta finché non vengono generati i pellet
        while (spawnedPelletList == null || spawnedPelletList.Count == 0)
        {
            Debug.Log("Aspettando che i pellet vengano generati...");
            yield return new WaitForSeconds(0.1f); // Aspetta un breve intervallo prima di controllare di nuovo
        }

        // Imposta la destinazione per il primo pellet
        Debug.Log($"Trovati {spawnedPelletList.Count} pellet. Impostando la destinazione...");
        SetNextPelletAsDestination();
    }
    private void HandleDeath()
    {
        healthText.text = "Salute: 0";
        FPhealthText.text = $"Salute: 0";
        Debug.Log("Salute agente esaurita. Episodio terminato.");
        // Trova tutti gli oggetti con il tag "Floor"
            GameObject[] floors = GameObject.FindGameObjectsWithTag("Floor");
                
            foreach (GameObject floor in floors)
            {
                // Ottieni il componente MeshRenderer dell'oggetto
                MeshRenderer renderer = floor.GetComponent<MeshRenderer>();
                    
                if (renderer != null)
                {
                    // Cambia il colore del materiale a nero
                    renderer.material.color = Color.red;
                }
            }
        RemovePellet(spawnedPelletList);
        RemoveFire(spawnedFireList);
        AddReward(-50f);
        EndEpisode();
    }


    public int rechargeAmount = 15; // Quantità di autonomia ricaricata ogni ciclo
    private float rechargeCooldown = 1f; // Tempo in secondi tra una ricarica e l'altra
    [SerializeField] private Transform rechargeStation1;
    [SerializeField] private Transform rechargeStation2;
    private Transform closestRechargeStation; // Stazione di ricarica più vicina
    private float rechargeStartTime; // Tempo di ingresso nella stazione di ricarica
    private Coroutine rechargeCoroutine;
    private void RechargeAutonomy()
    {
        currentAutonomy += rechargeAmount;

        if (currentAutonomy >= 100)
        {
            AddReward(5f);
            currentAutonomy = 100;
            isRecharging = false; // Fine ricarica
            rechargeCoroutine = null;
            autonomyText.text = $"Autonomia: {currentAutonomy}%";
            FPautonomyText.text = $"Autonomia: {currentAutonomy:F1}%";
            SetNextPelletAsDestination(); // Riprendi a cercare i pellet
        }

        autonomyText.text = $"Autonomia: {currentAutonomy}%";
        FPautonomyText.text = $"Autonomia: {currentAutonomy:F1}%";
        Debug.Log("Autonomia ricaricata: " + currentAutonomy);
    }
    private Transform FindNearestRechargeStation()
    {
        float distanceToStation1 = Vector3.Distance(transform.position, rechargeStation1.position);
        float distanceToStation2 = Vector3.Distance(transform.position, rechargeStation2.position);

        // Confronta le distanze e restituisci la stazione più vicina
        if (distanceToStation1 < distanceToStation2)
        {
            return rechargeStation1;
        }
        else
        {
            return rechargeStation2;
        }
    }
    private void GoToRechargeStation()
    {
        if (isRecharging) return; // Evita di richiamare più volte la funzione

        originalTarget = currentPellet != null ? currentPellet.transform : null;
        if (originalTarget == null)
        {
            Debug.LogWarning("Nessun target originale salvato. Cercando un nuovo pellet dopo la ricarica.");
        }

        // Trova la stazione di ricarica più vicina
        closestRechargeStation = FindNearestRechargeStation();
        agent.SetDestination(closestRechargeStation.position); // Imposta la stazione come destinazione

        Debug.Log($"Autonomia bassa! Cambiando target verso la stazione di ricarica più vicina: {closestRechargeStation.name}");
    }
    private void OnTriggerStay(Collider other)
    {
         if (other.CompareTag("RechargeBase") && rechargeCoroutine == null)
        {
            // Se è appena entrato nella zona, registra il tempo di ingresso
            if (rechargeStartTime == 0)
            {
                rechargeStartTime = Time.time;
            }

            // Controlla se sono passati almeno 3 secondi
            if (Time.time - rechargeStartTime >= 3f)
            {
                rechargeCoroutine = StartCoroutine(AutonomyRechargeRoutine());
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("RechargeBase"))
        {
            // Interrompi la ricarica se è in corso
            if (rechargeCoroutine != null)
            {
                StopCoroutine(rechargeCoroutine);
                rechargeCoroutine = null;
            }

            isRecharging = false; // Esci dalla modalità di ricarica
            rechargeStartTime = 0; // Resetta il tempo di ingresso
        }
    }

    // Coroutine per gestire la ricarica con un timer
    private IEnumerator AutonomyRechargeRoutine()
    {
        // Ferma il movimento dell'agente durante la ricarica
        agent.isStopped = true;
        isRecharging = true;

        while (currentAutonomy < 100)
        {
            yield return new WaitForSeconds(rechargeCooldown);
            RechargeAutonomy();
        }

        Debug.Log("Ricarica completata!");
        isRecharging = false;
        rechargeCoroutine = null;

        if (originalTarget != null)
        {
            agent.SetDestination(originalTarget.position); // Riprendi il target originale
        }

        agent.isStopped = false; // Riattiva il movimento

        // Disabilita temporaneamente la stazione di ricarica
        StartCoroutine(DisableRechargeStationTemporarily());
    }

    private IEnumerator DisableRechargeStationTemporarily()
    {
        if (closestRechargeStation != null)
        {
            Collider rechargeStationCollider = closestRechargeStation.GetComponent<Collider>();

            if (rechargeStationCollider != null)
            {
                Debug.Log($"Disabilitando stazione di ricarica: {closestRechargeStation.name}");
                rechargeStationCollider.enabled = false; // Disabilita il collider
                yield return new WaitForSeconds(5f); // Aspetta 5 secondi
                rechargeStationCollider.enabled = true; // Riabilita il collider
                Debug.Log($"Stazione di ricarica riabilitata: {closestRechargeStation.name}");
            }
            else
            {
                Debug.LogWarning($"Collider non trovato per la stazione di ricarica: {closestRechargeStation.name}");
            }
        }
        else
        {
            Debug.LogWarning("Nessuna stazione di ricarica trovata per disabilitare temporaneamente.");
        }
    }



    private void OnTriggerEnter(Collider other)
    {
        string colliderName = other.gameObject.name;
        Debug.Log($"Hai toccato: {colliderName}");

        if (other.CompareTag("RechargeBase"))
        {
            rechargeStartTime = Time.time; // Registra il momento di ingresso
        }

        if (other.gameObject.CompareTag("fire") && !isInvulnerable)
        {
            Debug.Log("Collisione con il fuoco");
            StartCoroutine(InvulnerabilityCoroutine());
            
            if (spawnedFireList.Contains(other.gameObject))
            {
                spawnedFireList.Remove(other.gameObject);
                Destroy(other.gameObject);
            }
            
            AddReward(-25f);
            UpdateHealth(-healthPenalty);
        }

        if (other.gameObject.CompareTag("Wall"))
        {
            Debug.Log("Collisione con il muro - Fine Episodio");
            // Trova tutti gli oggetti con il tag "Floor"
            GameObject[] floors = GameObject.FindGameObjectsWithTag("Floor");
                
            foreach (GameObject floor in floors)
            {
                // Ottieni il componente MeshRenderer dell'oggetto
                MeshRenderer renderer = floor.GetComponent<MeshRenderer>();
                    
                if (renderer != null)
                {
                    // Cambia il colore del materiale a nero
                    renderer.material.color = Color.red;
                }
            }
            RemovePellet(spawnedPelletList);
            RemoveFire(spawnedFireList);
            AddReward(-15f);

            // Reset stato dell'agente
            currentPellet = null;
            destination = Vector3.zero;

            EndEpisode();
        }

        if (other.gameObject.CompareTag("Pellet"))
        {
            Debug.Log("Collisione con il Pellet");
            if (spawnedPelletList.Contains(other.gameObject))
            {
                spawnedPelletList.Remove(other.gameObject);
                Destroy(other.gameObject);
                SetNextPelletAsDestination();
                leftPeopleText.text = $"Persone Rimaste: {spawnedPelletList.Count}";
                FPleftPeopleText.text = $"Persone Rimaste: {spawnedPelletList.Count}";
                AddReward(10f);

                if (spawnedPelletList.Count == 0)
                {
                    // Trova tutti gli oggetti con il tag "Floor"
                    GameObject[] floors = GameObject.FindGameObjectsWithTag("Floor");
                        
                    foreach (GameObject floor in floors)
                    {
                        // Ottieni il componente MeshRenderer dell'oggetto
                        MeshRenderer renderer = floor.GetComponent<MeshRenderer>();
                            
                        if (renderer != null)
                        {
                            // Cambia il colore del materiale a nero
                            renderer.material.color = Color.green;
                        }
                    }
                    AddReward(5f);
                    RemovePellet(spawnedPelletList);
                    RemoveFire(spawnedFireList);
                    EndEpisode();
                }
            }

            if (spawnedFireList.Count == 0)
            {
                AddReward(5f);
                RemoveFire(spawnedFireList);
            }
        }

        if (other.gameObject.CompareTag("kit"))
        {
            Debug.Log("Collisione con il Kit");
            if (agentHealth < healthInitial)
            {
                UpdateHealth(10);
                Destroy(other.gameObject);
                AddReward(10f);
                Debug.Log($"Salute aumentata! Nuova salute: {agentHealth}");
            }
            else
            {
                Debug.Log("La salute è già al massimo, il kit non ha effetto.");
            }
        }
    }
    private IEnumerator InvulnerabilityCoroutine()
    {
        isInvulnerable = true;
        yield return new WaitForSeconds(invulnerabilityTime);
        isInvulnerable = false;
    }
    private void EpisodeTimeNew()
    {
        timeleft = Time.time + timeForEpisode;
    }

    private void CheckRemainingTime()
    {
        // Calcola il tempo rimanente
        float remainingTime = Mathf.Max(0, timeleft - Time.time);

        // Aggiorna il testo UI solo se l'elemento è assegnato
        if (timerText != null)
        {
            timerText.text = $"{remainingTime:F1}s";

            // Cambia il colore e lo stile quando il tempo è basso
            if (remainingTime <= 5 && remainingTime > 0)
            {
                timerText.color = Color.red;
                timerText.fontStyle = FontStyles.Bold; // Corretto uso di TextMeshPro proprietà
            }
            else
            {
                // Ripristina lo stile predefinito
                timerText.color = Color.white;
                timerText.fontStyle = FontStyles.Normal;
            }
        }

        // Penalità graduale per mancanza di tempo
        if (remainingTime <= 5 && remainingTime > 0)
        {
            AddReward(-1f * Time.deltaTime);
        }

        // Fine episodio quando il tempo scade
        if (remainingTime <= 0)
        {
            // Trova tutti gli oggetti con il tag "Floor"
            GameObject[] floors = GameObject.FindGameObjectsWithTag("Floor");
            
            foreach (GameObject floor in floors)
            {
                // Ottieni il componente MeshRenderer dell'oggetto
                MeshRenderer renderer = floor.GetComponent<MeshRenderer>();
                
                if (renderer != null)
                {
                    // Cambia il colore del materiale a nero
                    renderer.material.color = Color.black;
                }
            }

            // Tempo scaduto: senza questo l'episodio non finirebbe mai (MaxStep è 0)
            RemovePellet(spawnedPelletList);
            RemoveFire(spawnedFireList);
            EndEpisode();
        }
    }

// Filtro particellare 

    private ParticleFilter particleFilter; // Filtro particellare

    private Vector3 previousPosition; // Posizione precedente per il calcolo del movimento
    private Vector3 destination; // Destinazione corrente dell'agente

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(transform.position, destination);
    }

}