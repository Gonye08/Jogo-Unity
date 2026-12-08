using UnityEngine;

public class ChaveColecionavel : MonoBehaviour
{
    public string idChave;

    void Awake()
    {
        if (SistemaColecionaveis.instancia != null &&
            SistemaColecionaveis.instancia.ChaveJaRecolhida(idChave))
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            SistemaColecionaveis.instancia.RecolherChave(idChave);

            Destroy(gameObject);
        }
    }
}
