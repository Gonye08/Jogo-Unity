using UnityEngine;

public class cura : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            Player jogador = collision.GetComponent<Player>();

            if (jogador != null)
            {
                if (jogador.vida < jogador.vidaMax)
                {
                    jogador.vida = jogador.vidaMax;

                    Debug.Log("Vida restaurada!");
                }
            }
        }
    }
}
