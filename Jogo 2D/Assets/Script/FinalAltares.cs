using UnityEngine;
using System.Collections;

public class FinalAltares : MonoBehaviour
{
    [Header("Animação")]
    public Animator animator;

    [Header("Mensagens")]
    public GameObject mensagemFinal;
    public GameObject mensagemInteracao;
    public CanvasGroup grupoMensagemFinal;

    [Header("Posição da mensagem")]
    public Vector3 offsetCanvas = new Vector3(0, 80, 0);
    public Camera camara;

    [Header("Fade Final")]
    public float tempoEspera = 3f;
    public float duracaoFade = 2f;

    private bool jogadorPerto = false;
    private bool animacaoIniciada = false;

    void Start()
    {
        if (camara == null)
            camara = Camera.main;

        mensagemFinal.SetActive(false);
        mensagemInteracao.SetActive(false);
    }

    void Update()
    {
        if (jogadorPerto && !animacaoIniciada)
        {
            if (mensagemInteracao != null && camara != null)
            {
                Vector3 screenPos =
                    camara.WorldToScreenPoint(transform.position);

                mensagemInteracao.transform.position =
                    screenPos + offsetCanvas;
            }

            if (Input.GetKeyDown(KeyCode.E))
            {
                animacaoIniciada = true;
                mensagemInteracao.SetActive(false);

                animator.Play("fundo_final", 0, 0f);
            }
        }
    }

    public void TerminarAnimacao()
    {
        StartCoroutine(MostrarMensagemFinal());
    }

    IEnumerator MostrarMensagemFinal()
    {
        yield return new WaitForSeconds(tempoEspera);

        mensagemFinal.SetActive(true);
        grupoMensagemFinal.alpha = 0f;

        float tempo = 0f;

        while (tempo < duracaoFade)
        {
            tempo += Time.unscaledDeltaTime;

            grupoMensagemFinal.alpha =
                Mathf.Lerp(0f, 1f, tempo / duracaoFade);

            yield return null;
        }

        grupoMensagemFinal.alpha = 1f;
        grupoMensagemFinal.interactable = true;
        grupoMensagemFinal.blocksRaycasts = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            jogadorPerto = true;

            if (!animacaoIniciada)
                mensagemInteracao.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            jogadorPerto = false;
            mensagemInteracao.SetActive(false);
        }
    }
}
