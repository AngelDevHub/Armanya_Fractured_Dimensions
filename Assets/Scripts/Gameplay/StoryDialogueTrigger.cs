using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Armanya.Gameplay
{
    [Serializable]
    public class DialogueLine
    {
        public string speakerName = "Angus";
        public Sprite speakerPortrait;
        [TextArea(2, 5)]
        public string message = "";
    }

    /// <summary>
    /// Cuadro de diálogo narrativo para dar contexto de la historia al iniciar el nivel o al pisar un punto clave.
    /// Presiona Espacio o Enter para avanzar/cerrar.
    /// </summary>
    public class StoryDialogueTrigger : MonoBehaviour
    {
        [Header("Configuración")]
        [SerializeField] bool showAtLevelStart = true;
        [SerializeField] float startDelay = 0.5f;
        [SerializeField] bool pausePlayerMovement = false;

        public bool PausePlayerMovement => pausePlayerMovement;

        [Header("Diálogos")]
        [SerializeField] DialogueLine[] lines;

        /// <summary>
        /// True únicamente mientras se están mostrando los mensajes iniciales del nivel.
        /// Bloquea salto/movimiento/ataque y protege al jugador de daño enemigo hasta terminar la intro.
        /// </summary>
        public static bool IsIntroDialogueActive { get; private set; }

        int currentLineIndex = -1;
        bool isShowing;
        bool currentIsIntro;
        Texture2D cachedPortraitTex;

        void OnDestroy()
        {
            if (currentIsIntro)
            {
                currentIsIntro = false;
                IsIntroDialogueActive = false;
            }
        }

        void Start()
        {
            IsIntroDialogueActive = false;
            if (showAtLevelStart && lines != null && lines.Length > 0)
            {
                AppendMissionHelpLineIfNeeded();
                StartCoroutine(ShowDelayed());
            }
        }

        void AppendMissionHelpLineIfNeeded()
        {
            string sn = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.ToLowerInvariant();
            if (sn.Contains("ruinas") || sn.Contains("level4")) return;

            foreach (var l in lines)
            {
                if (l != null && !string.IsNullOrEmpty(l.message) &&
                    l.message.IndexOf("3 Llaves", StringComparison.OrdinalIgnoreCase) >= 0)
                    return;
            }

            string specialClue = "la Bitácora Hídrica";
            if (sn.Contains("caos") || sn.Contains("level2")) specialClue = "el Manifiesto Roto";
            else if (sn.Contains("nexo") || sn.Contains("level3")) specialClue = "la Consola Central";

            var extended = new DialogueLine[lines.Length + 1];
            Array.Copy(lines, extended, lines.Length);
            extended[lines.Length] = new DialogueLine
            {
                speakerName = "GUÍA DE ARMANYA (AYUDA)",
                speakerPortrait = lines[0] != null ? lines[0].speakerPortrait : null,
                message = $"OBJETIVO: Reúne las 3 Llaves Dimensionales para desbloquear el Portal. Además, busca {specialClue} y activa los objetos especiales con [K] para descubrir las pistas que te llevarán a la respuesta de la Fractura. (Pulsa [H] para ver u ocultar la ayuda)."
            };
            lines = extended;
        }

        IEnumerator ShowDelayed()
        {
            // Esperar un frame para que GameSession arranque la cinemática del nivel si aplica
            yield return null;
            while (UI.ArmanyaCinematicPlayer.IsPlaying)
                yield return null;

            yield return new WaitForSeconds(startDelay);
            StartDialogue(isIntro: true);
        }

        public void StartDialogue() => StartDialogue(isIntro: false);

        public void StartDialogue(bool isIntro)
        {
            if (lines == null || lines.Length == 0) return;
            currentLineIndex = 0;
            isShowing = true;
            currentIsIntro = isIntro;
            if (isIntro) IsIntroDialogueActive = true;
            UpdatePortraitTexture();
        }

        /// <summary>Muestra un diálogo narrativo al instante (usado por las Pistas Principales al recogerlas).</summary>
        public static void ShowQuickDialogue(DialogueLine[] customLines)
        {
            if (customLines == null || customLines.Length == 0) return;

            var existing = FindAnyObjectByType<StoryDialogueTrigger>();
            if (existing == null)
            {
                var go = new GameObject("[Armanya_StoryDialogue_Runtime]");
                existing = go.AddComponent<StoryDialogueTrigger>();
                existing.showAtLevelStart = false;
            }

            existing.lines = customLines;
            existing.StartDialogue(isIntro: false);
        }

        void Update()
        {
            if (!isShowing || UI.ArmanyaCinematicPlayer.ShouldBlockGameplayInput) return;

            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null) return;

            bool advance = kb.spaceKey.wasPressedThisFrame ||
                           kb.enterKey.wasPressedThisFrame ||
                           kb.numpadEnterKey.wasPressedThisFrame ||
                           kb.eKey.wasPressedThisFrame ||
                           kb.escapeKey.wasPressedThisFrame ||
                           (mouse != null && mouse.leftButton.wasPressedThisFrame);

            if (kb.escapeKey.wasPressedThisFrame)
            {
                EndDialogue();
                return;
            }

            if (advance)
            {
                currentLineIndex++;
                if (currentLineIndex >= lines.Length)
                {
                    EndDialogue();
                }
                else
                {
                    UpdatePortraitTexture();
                }
            }
        }

        void EndDialogue()
        {
            isShowing = false;
            if (currentIsIntro)
            {
                currentIsIntro = false;
                IsIntroDialogueActive = false;
            }
        }

        void UpdatePortraitTexture()
        {
            if (currentLineIndex < 0 || currentLineIndex >= lines.Length) return;
            var sprite = lines[currentLineIndex].speakerPortrait;
            cachedPortraitTex = sprite != null ? sprite.texture : null;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (isShowing) return;
            if (other.CompareTag("Player") || other.GetComponent<Player.PlayerController2D>() != null)
            {
                StartDialogue();
            }
        }

        void OnGUI()
        {
            if (!isShowing || UI.ArmanyaCinematicPlayer.IsPlaying || currentLineIndex < 0 || currentLineIndex >= lines.Length) return;

            var line = lines[currentLineIndex];

            // Cuadro inferior estilo 2D Game Kit
            float boxWidth = Mathf.Min(820f, Screen.width - 40f);
            float boxHeight = 160f;
            float boxX = (Screen.width - boxWidth) * 0.5f;
            float boxY = Screen.height - boxHeight - 25f;

            // Fondo gris oscuro translúcido
            var prevColor = GUI.color;
            GUI.color = new Color(0.12f, 0.12f, 0.15f, 0.92f);
            GUI.Box(new Rect(boxX, boxY, boxWidth, boxHeight), GUIContent.none);
            GUI.color = prevColor;

            // Borde superior
            GUI.Box(new Rect(boxX, boxY, boxWidth, 26f), line.speakerName.ToUpper());

            // Retrato del personaje a la izquierda
            float portraitSize = 100f;
            float portraitX = boxX + 18f;
            float portraitY = boxY + 38f;

            if (cachedPortraitTex != null)
            {
                GUI.DrawTexture(new Rect(portraitX, portraitY, portraitSize, portraitSize), cachedPortraitTex, ScaleMode.ScaleToFit);
            }
            else
            {
                GUI.Box(new Rect(portraitX, portraitY, portraitSize, portraitSize), line.speakerName);
            }

            // Texto de historia a la derecha
            float textX = portraitX + portraitSize + 18f;
            float textY = boxY + 36f;
            float textW = boxWidth - (textX - boxX) - 20f;
            float textH = boxHeight - 65f;

            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                wordWrap = true,
                normal = { textColor = Color.white }
            };

            GUI.Label(new Rect(textX, textY, textW, textH), line.message, style);

            // Indicador de avance abajo
            var hintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.LowerRight,
                normal = { textColor = new Color(0.9f, 0.85f, 0.4f, 0.85f) }
            };
            GUI.Label(new Rect(boxX, boxY + boxHeight - 24f, boxWidth - 16f, 20f), "Pulsa [ESPACIO] o [ENTER] para continuar ▶", hintStyle);
        }
    }
}
