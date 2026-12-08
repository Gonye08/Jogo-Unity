using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class SistemaColecionaveis : MonoBehaviour
{
    public static SistemaColecionaveis instancia;

    public int totalChaves = 7;
    public int chavesRecolhidas = 0;

    public TMP_Text textoContador;

    private HashSet<string> chavesGuardadas = new HashSet<string>();

    void Awake()
    {
        if (instancia != null && instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        instancia = this;
        AtualizarTexto();
    }

    public bool ChaveJaRecolhida(string id)
    {
        return chavesGuardadas.Contains(id);
    }

    public void RecolherChave(string id)
    {
        if (chavesGuardadas.Contains(id))
            return;

        chavesGuardadas.Add(id);
        chavesRecolhidas++;

        AtualizarTexto();
    }

    void AtualizarTexto()
    {
        textoContador.text = chavesRecolhidas + " / " + totalChaves;
    }
}
