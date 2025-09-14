using UnityEngine;

public class CameraSwitcher : MonoBehaviour
{
    [SerializeField] public Camera mainCamera;        // Camera principale
    [SerializeField] public Camera followCamera;      // Camera che segue il robot
    [SerializeField] private GameObject mainStatsPanel;       // Pannello della schermata principale
    [SerializeField] private GameObject secondaryStatsPanel;  // Pannello della schermata secondaria

    void Start()
    {
        // Imposta lo stato iniziale delle telecamere
        mainCamera.enabled = true;
        followCamera.enabled = false;

        // Assicurati che solo il pannello principale sia visibile all'inizio
        if (mainStatsPanel != null) mainStatsPanel.SetActive(true);
        if (secondaryStatsPanel != null) secondaryStatsPanel.SetActive(false);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.C))
        {
            // Cambia lo stato delle videocamere
            bool isMainCameraActive = mainCamera.enabled;

            mainCamera.enabled = !isMainCameraActive;
            followCamera.enabled = isMainCameraActive;

            // Cambia la visibilità dei pannelli
            if (mainStatsPanel != null) mainStatsPanel.SetActive(!isMainCameraActive);
            if (secondaryStatsPanel != null) secondaryStatsPanel.SetActive(isMainCameraActive);
        }
    }
}
