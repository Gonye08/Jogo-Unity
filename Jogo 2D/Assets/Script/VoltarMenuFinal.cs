using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class VoltarMenuFinal : MonoBehaviour
{
    public void VoltarAoMenu()
    {
        Time.timeScale = 1f;
        StartCoroutine(EliminarPlayerECarregar());
    }

    private IEnumerator EliminarPlayerECarregar()
    {
        SceneTransitionData.spawnID = "";

        PlayerPersistence player =
            FindAnyObjectByType<PlayerPersistence>();

        if (player != null)
        {
            Destroy(player.gameObject);
        }

        yield return null;

        SceneManager.LoadScene("Menu");
    }
}
