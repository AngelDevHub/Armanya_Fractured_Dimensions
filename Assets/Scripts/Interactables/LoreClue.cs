using UnityEngine;
using Armanya.Gameplay;

namespace Armanya.Interactables
{
    /// <summary>
    /// Pista de Lore coleccionable. Al tocarla con Trigger 2D, se suma al contador global (1/3, 2/3, 3/3).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class LoreClue : MonoBehaviour
    {
        [Header("Datos de la pista")]
        [SerializeField] string clueName = "Fragmento Dimensional";
        [TextArea(2, 4)]
        [SerializeField] string clueDescription = "Registro de la fractura dimensional de Armanya.";

        [Header("Tipo: Llave del HUD vs Pista Narrativa Principal")]
        [Tooltip("True = cuenta como una de las 3 Llaves del HUD superior derecho. False = Pista Narrativa aparte que abre diálogo.")]
        [SerializeField] bool countsAsHudKey = true;
        [SerializeField] LoreClueId storyClueId = LoreClueId.BitacoraHidrica;
        [SerializeField] string dialogueSpeaker = "Angus";
        [SerializeField] Sprite dialoguePortrait;
        [TextArea(2, 4)]
        [SerializeField] string[] dialogueMessages;

        [Header("Efecto de flotación y visibilidad")]
        [SerializeField] bool floatAnimation = true;
        [SerializeField] float floatSpeed = 2.5f;
        [SerializeField] float floatHeight = 0.20f;
        [Tooltip("Escala objetivo para que las llaves y pistas se vean proporcionadas.")]
        [SerializeField] float minDisplayScale = 1.25f;
        [SerializeField] float pulseAmplitude = 0.08f;

        Vector3 startPos;
        Vector3 baseScale;
        bool collected;

        void Awake()
        {
            startPos = transform.position;

            // Ajustar escala limpia: las llaves un poco más pequeñas y proporcionadas (1.25x)
            float targetScale = countsAsHudKey ? 1.25f : Mathf.Max(minDisplayScale, 1.35f);
            Vector3 s = transform.localScale;
            float sx = Mathf.Sign(s.x == 0f ? 1f : s.x) * targetScale;
            float sy = Mathf.Sign(s.y == 0f ? 1f : s.y) * targetScale;
            transform.localScale = new Vector3(sx, sy, s.z);
            baseScale = transform.localScale;

            var col = GetComponent<Collider2D>();
            col.isTrigger = true;
        }

        void Update()
        {
            if (!floatAnimation) return;
            transform.position = startPos + new Vector3(0f, Mathf.Sin(Time.time * floatSpeed) * floatHeight, 0f);
            float pulse = 1f + Mathf.Sin(Time.time * (floatSpeed * 1.4f)) * pulseAmplitude;
            transform.localScale = new Vector3(baseScale.x * pulse, baseScale.y * pulse, baseScale.z);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (collected) return;

            // Verificar si quien entró es el jugador
            if (other.CompareTag("Player") || other.GetComponent<Player.PlayerController2D>() != null || other.GetComponentInParent<Player.PlayerController2D>() != null)
            {
                collected = true;

                if (countsAsHudKey)
                {
                    if (GameSession.Instance != null)
                        GameSession.Instance.CollectLoreClue(clueName);
                    else
                        Debug.LogWarning("[LoreClue] No se encontró GameSession en la escena para registrar la llave.");
                }
                else
                {
                    // Pista Narrativa Principal (aparte de las 3 llaves): guarda progreso y abre diálogo
                    if (GameManager.Instance != null)
                        GameManager.Instance.CollectClue(storyClueId);

                    GameSession.AddPoints(350, $"Pista Principal: {clueName}");
                    GameSession.ShowPickupNotification($"★ PISTA: {clueName.ToUpper()} ★", new Color(0.45f, 0.95f, 1f, 1f), 3.0f);

                    if (dialogueMessages != null && dialogueMessages.Length > 0)
                    {
                        var lines = new DialogueLine[dialogueMessages.Length];
                        for (int i = 0; i < dialogueMessages.Length; i++)
                        {
                            lines[i] = new DialogueLine
                            {
                                speakerName = string.IsNullOrEmpty(dialogueSpeaker) ? clueName : dialogueSpeaker,
                                speakerPortrait = dialoguePortrait,
                                message = dialogueMessages[i]
                            };
                        }
                        StoryDialogueTrigger.ShowQuickDialogue(lines);
                    }
                    else if (!string.IsNullOrEmpty(clueDescription))
                    {
                        StoryDialogueTrigger.ShowQuickDialogue(new[]
                        {
                            new DialogueLine
                            {
                                speakerName = string.IsNullOrEmpty(dialogueSpeaker) ? clueName : dialogueSpeaker,
                                speakerPortrait = dialoguePortrait,
                                message = clueDescription
                            }
                        });
                    }
                }

                // Ocultar y destruir
                Destroy(gameObject);
            }
        }
    }
}
