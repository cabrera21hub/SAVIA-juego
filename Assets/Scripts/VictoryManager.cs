using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class VictoryTrigger : MonoBehaviour
{
    [Header("Siguiente Nivel")]
    public string nextLevelName = "Nivel2";

    [Header("Es el ultimo nivel?")]
    public bool isLastLevel = false;

    [Header("Delay en segundos")]
    public float delay = 2f;

    private bool triggered = false;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (triggered) return;
        if (!other.CompareTag("Player")) return;

        triggered = true;

        if (AudioManager.instance != null)
            AudioManager.instance.PlaySound(AudioManager.instance.victorySound);

        other.GetComponent<Animator>()?.SetTrigger("Victory");

        Invoke("LoadNextLevel", delay);
    }

    void LoadNextLevel()
    {
        if (isLastLevel)
            SceneManager.LoadScene("Creditos");
        else
            SceneManager.LoadScene(nextLevelName);
    }
}
