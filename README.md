# Robot Pompiere (Unity + ML-Agents)

Un robot esplora un ambiente, raggiunge le persone da salvare, spegne gli incendi e torna alla stazione di ricarica quando l'autonomia scende sotto il 40%.

| Script | Ruolo |
|---|---|
| `AgentController` | Comportamento dell'agente: obiettivi, salute, autonomia, ricompense |
| `GunController` | Getto che spegne i fuochi |
| `GridManager`, `Cell`, `Astar` | Griglia e ricerca del percorso A* |
| `AgentPathPlanner`, `NavMeshPathVisualizer` | Percorso su NavMesh e sua visualizzazione |
| `ParticleFilter` | Stima della posizione con filtro particellare |
| `PelletController`, `RandomMovement*` | Movimento delle persone e degli ostacoli |
| `CameraSwitcher` | Tasto `C`: cambia telecamera |

La repository contiene script e scene: vanno copiati nella cartella `Assets` di un progetto Unity con i pacchetti ML-Agents, TextMeshPro, AI Navigation e Visual Scripting. Comandi manuali: frecce per muoversi, spazio per sparare.
