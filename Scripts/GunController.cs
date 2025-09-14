using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GunController : MonoBehaviour
{
    [SerializeField] Transform spawned_point; // Punto da cui parte il laser
    [SerializeField] LineRenderer laser_line;  // LineRenderer per il laser
    [SerializeField] float laser_duration = 0.05f; // Durata del laser visibile
    [SerializeField] float laser_range = 1000f;   // Distanza del raggio laser
    [SerializeField] float shootCooldown = 1f;    // Tempo di cooldown tra i colpi (in secondi)

    private float lastShootTime = 0f; // Tieni traccia dell'ultimo sparo

    public bool shootGun()
    {
        // Controlla il cooldown
        if (Time.time - lastShootTime < shootCooldown)
        {
            return false;
        }

        lastShootTime = Time.time; // Aggiorna il tempo dell'ultimo sparo

        // Direzione del raycast
        Vector3 rayDirection = spawned_point.forward;

        // Esegui il Raycast
        if (Physics.Raycast(spawned_point.position, rayDirection, out RaycastHit hit, laser_range))
        {
            // Abilita il laser
            laser_line.enabled = true;
            
            // Imposta la posizione iniziale e finale del laser
            laser_line.SetPosition(0, spawned_point.position); // Punto di origine del laser
            laser_line.SetPosition(1, hit.point);             // Punto di impatto del laser

            // Logica per il colpo
            if (hit.transform.gameObject.CompareTag("fire"))
            {
                StartCoroutine(ShootLaser());
                Destroy(hit.transform.gameObject); // Distrugge il fuoco
                return true;
            }

            StartCoroutine(ShootLaser());
            return false;
        }

        // Se non colpisce nulla, disegna il laser fino alla distanza massima
        laser_line.enabled = true;
        laser_line.SetPosition(0, spawned_point.position);
        laser_line.SetPosition(1, spawned_point.position + rayDirection * laser_range);

        StartCoroutine(ShootLaser());
        return false;
    }

    private IEnumerator ShootLaser()
    {
        yield return new WaitForSeconds(laser_duration); // Durata del laser visibile
        laser_line.enabled = false; // Disabilita il laser dopo il tempo specificato
    }
}

