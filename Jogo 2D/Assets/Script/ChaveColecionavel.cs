using UnityEngine;

public class ChaveColecionavel : MonoBehaviour
{
    public string idChave;

    public AudioSource audioSource;
    public AudioClip somRecolher;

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

            AudioSource somPlayer = other.GetComponent<AudioSource>();

            if (somPlayer != null && somRecolher != null)
            {
                somPlayer.PlayOneShot(somRecolher);
            }

            Destroy(gameObject);
        }
    }
}
