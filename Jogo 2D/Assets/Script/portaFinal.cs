using UnityEngine;
using UnityEngine.SceneManagement;

public class portaFinal : MonoBehaviour
{
    [Header("Destino")]
    [SerializeField] private string nomeDaProximaCena;
    [SerializeField] private string spawnPointDestino;

    [Header("Interação")]
    public GameObject textoInteracao;

    private bool playerPerto;
    private bool jaTransicionou;

    public Vector3 offsetCanvas = new Vector3(0, 80, 0);
    public Camera camara;

    private void Start()
    {
        if (camara == null)
            camara = Camera.main;

        if (textoInteracao != null)
            textoInteracao.SetActive(false);
    }

    private void Update()
    {
        if (playerPerto && !jaTransicionou)
        {
            if (textoInteracao != null && camara != null)
            {
                Vector3 screenPos = camara.WorldToScreenPoint(transform.position);
                textoInteracao.transform.position = screenPos + offsetCanvas;
            }

            if (Input.GetKeyDown(KeyCode.E))
            {
                EntrarNaPorta();
            }
        }
    }

    private void EntrarNaPorta()
    {
        if (string.IsNullOrEmpty(nomeDaProximaCena) ||
            string.IsNullOrEmpty(spawnPointDestino))
        {
            Debug.LogWarning("Define a cena e o Spawn Point no Inspector!");
            return;
        }

        jaTransicionou = true;

        SceneTransitionData.spawnID = spawnPointDestino;
        SceneTransitionData.proximaCena = nomeDaProximaCena;

        if (textoInteracao != null)
            textoInteracao.SetActive(false);

        SceneManager.LoadScene(nomeDaProximaCena);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerPerto = true;

            if (textoInteracao != null)
                textoInteracao.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerPerto = false;

            if (textoInteracao != null)
                textoInteracao.SetActive(false);
        }
    }

}
