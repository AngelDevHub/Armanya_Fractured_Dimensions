using UnityEngine;
using UnityEngine.UI;
using Armanya.Gameplay;

namespace Armanya.UI
{
    /// <summary>
    /// Controla la escena Menu_Inicio:
    /// - 3 botones de héroe (Angus -> Grieta Árida, Anya -> Distrito Caos, Aleek -> Nexo Orbital)
    /// - Botón Portal de Convergencia (Ruinas Finales), desbloqueado automáticamente al llegar a 3/3 pistas
    /// - Indicador global de pistas (0/3 a 3/3)
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Botones de Selección de Personaje")]
        [SerializeField] Button angusButton;
        [SerializeField] Button anyaButton;
        [SerializeField] Button aleekButton;

        [Header("Portal de Convergencia (Ruinas Finales)")]
        [SerializeField] Button convergencePortalButton;
        [SerializeField] Text convergenceButtonLabel;

        [Header("Textos de Progreso de Lore")]
        [SerializeField] Text loreProgressText;
        [SerializeField] Text angusClueStatusText;
        [SerializeField] Text anyaClueStatusText;
        [SerializeField] Text aleekClueStatusText;

        [Header("Opcional: Reiniciar progreso")]
        [SerializeField] Button resetProgressButton;

        Canvas menuCanvas;
        bool isMenuVisible = true;

        void Awake()
        {
            menuCanvas = GetComponent<Canvas>();
            if (menuCanvas == null && angusButton != null)
                menuCanvas = angusButton.GetComponentInParent<Canvas>();

            // Ocultar el panel de selección de personajes ANTES del primer frame si toca reproducir la Introducción
            if (!ArmanyaCinematicPlayer.HasPlayedGlobalIntro)
            {
                SetMenuVisible(false);
            }
        }

        void Start()
        {
            Time.timeScale = 1f;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            // Asegurar que ScreenFader persistente de 2DGamekit no tape el menú de selección de personajes
            ClearScreenFaderOverlay();

            EnsureGameManagerExists();

            if (angusButton != null) angusButton.onClick.AddListener(OnSelectAngus);
            if (anyaButton != null) anyaButton.onClick.AddListener(OnSelectAnya);
            if (aleekButton != null) aleekButton.onClick.AddListener(OnSelectAleek);
            if (convergencePortalButton != null) convergencePortalButton.onClick.AddListener(OnEnterConvergencePortal);
            if (resetProgressButton != null) resetProgressButton.onClick.AddListener(OnResetProgress);

            if (GameManager.Instance != null)
                GameManager.Instance.OnProgressChanged += RefreshUI;

            RefreshUI();

            // Reproducir la cinemática de introducción ANTES de entrar al panel de selección de personajes
            if (!ArmanyaCinematicPlayer.HasPlayedGlobalIntro)
            {
                PlayIntroBeforeMenu();
            }
            else
            {
                SetMenuVisible(true);
            }
        }

        void PlayIntroBeforeMenu()
        {
            SetMenuVisible(false);
            ArmanyaCinematicPlayer.Play(ArmanyaCinematicId.Introduccion, () =>
            {
                SetMenuVisible(true);
                RefreshUI();
            });
        }

        void SetMenuVisible(bool visible)
        {
            isMenuVisible = visible;
            if (menuCanvas != null)
                menuCanvas.enabled = visible;
        }

        void ClearScreenFaderOverlay()
        {
            var sf = FindAnyObjectByType<Gamekit2D.ScreenFader>();
            if (sf == null) return;

            if (sf.gameOverCanvasGroup != null)
            {
                sf.gameOverCanvasGroup.alpha = 0f;
                sf.gameOverCanvasGroup.blocksRaycasts = false;
                sf.gameOverCanvasGroup.gameObject.SetActive(false);
            }
            if (sf.faderCanvasGroup != null)
            {
                sf.faderCanvasGroup.alpha = 0f;
                sf.faderCanvasGroup.blocksRaycasts = false;
                sf.faderCanvasGroup.gameObject.SetActive(false);
            }
            if (sf.loadingCanvasGroup != null)
            {
                sf.loadingCanvasGroup.alpha = 0f;
                sf.loadingCanvasGroup.blocksRaycasts = false;
                sf.loadingCanvasGroup.gameObject.SetActive(false);
            }
        }

        void OnDestroy()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnProgressChanged -= RefreshUI;
        }

        void EnsureGameManagerExists()
        {
            if (GameManager.Instance == null)
            {
                var go = new GameObject("GameManager");
                go.AddComponent<GameManager>();
            }
        }

        public void RefreshUI()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            int count = gm.CollectedCluesCount;
            bool unlocked = gm.AllCluesCollected;

            if (loreProgressText != null)
            {
                loreProgressText.text = unlocked
                    ? $"Pistas de Lore: {count} / 3  —  ¡PORTAL DE CONVERGENCIA DESBLOQUEADO!"
                    : $"Pistas de Lore: {count} / 3";
            }

            if (angusClueStatusText != null)
                angusClueStatusText.text = gm.HasBitacoraHidrica ? "[✓] Bitácora Hídrica" : "[ ] Bitácora Hídrica";

            if (anyaClueStatusText != null)
                anyaClueStatusText.text = gm.HasManifiestoRoto ? "[✓] Manifiesto Roto" : "[ ] Manifiesto Roto";

            if (aleekClueStatusText != null)
                aleekClueStatusText.text = gm.HasConsolaCentral ? "[✓] Consola Central" : "[ ] Consola Central";

            if (convergencePortalButton != null)
                convergencePortalButton.interactable = unlocked;

            if (convergenceButtonLabel != null)
            {
                convergenceButtonLabel.text = unlocked
                    ? "ENTRAR AL PORTAL DE CONVERGENCIA\n(Nivel 4: Ruinas Finales)"
                    : $"PORTAL DE CONVERGENCIA BLOQUEADO\n(Recolecta las 3 Pistas: {count}/3)";
            }
        }

        public void OnSelectAngus() => GameManager.Instance?.SelectHeroAndPlay(HeroId.Angus);
        public void OnSelectAnya() => GameManager.Instance?.SelectHeroAndPlay(HeroId.Anya);
        public void OnSelectAleek() => GameManager.Instance?.SelectHeroAndPlay(HeroId.Aleek);
        public void OnEnterConvergencePortal() => GameManager.Instance?.LoadFinalRuins();
        public void OnResetProgress()
        {
            ArmanyaCinematicPlayer.ResetSessionFlags();
            GameManager.Instance?.ResetProgress();
        }

        GUIStyle replayIntroBtnStyle;
        GUIStyle menuHelpBoxStyle;

        void OnGUI()
        {
            if (!isMenuVisible || ArmanyaCinematicPlayer.IsPlaying) return;

            if (replayIntroBtnStyle == null)
            {
                replayIntroBtnStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.85f, 0.96f, 1f, 1f) }
                };

                menuHelpBoxStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 12,
                    wordWrap = true,
                    alignment = TextAnchor.MiddleLeft,
                    padding = new RectOffset(12, 12, 6, 6),
                    normal = { textColor = new Color(0.95f, 0.96f, 0.85f, 0.96f) }
                };
            }

            if (GUI.Button(new Rect(Screen.width - 175f, 16f, 158f, 32f), "🎬 Ver Intro", replayIntroBtnStyle))
            {
                PlayIntroBeforeMenu();
            }

            // Texto de ayuda inferior en el Menú Principal (sin estorbar el botón de Reiniciar Progreso a la derecha)
            float helpW = Mathf.Min(760f, Screen.width - 250f);
            float helpH = 44f;
            if (helpW > 260f)
            {
                GUI.Box(
                    new Rect(16f, Screen.height - helpH - 12f, helpW, helpH),
                    "💡 AYUDA: En cada dimensión reúne las 3 Llaves para desbloquear el Portal, y busca los objetos especiales (y usa [K]) para descubrir las 3 pistas que llevan a la respuesta y abren las Ruinas Finales.",
                    menuHelpBoxStyle);
            }
        }
    }
}
