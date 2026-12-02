using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Gamekit2D;

namespace Armanya.UI
{
    /// <summary>
    /// Menú de Pausa (Stop / Pause / Reanudar) para Armanya: Fractured Dimensions.
    /// Se activa con Escape o la tecla P. Detiene el tiempo (Time.timeScale = 0),
    /// pausa el audio y muestra opciones para Reanudar, Reiniciar o Salir al Menú Principal.
    /// </summary>
    public class ArmanyaPauseMenu : MonoBehaviour
    {
        public static ArmanyaPauseMenu Instance { get; private set; }

        public bool IsPaused { get; private set; }

        GUIStyle backdropStyle;
        GUIStyle panelBoxStyle;
        GUIStyle titleStyle;
        GUIStyle subtitleStyle;
        GUIStyle primaryBtnStyle;
        GUIStyle secondaryBtnStyle;
        GUIStyle dangerBtnStyle;
        GUIStyle controlsBoxStyle;
        Texture2D darkTexture;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                if (IsPaused) ResumeGame();
                Instance = null;
            }
        }

        void Update()
        {
            if (ArmanyaCinematicPlayer.ShouldBlockGameplayInput) return;

            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)
            {
                if (IsPaused)
                    ResumeGame();
                else
                    PauseGame();
            }
        }

        public void PauseGame()
        {
            IsPaused = true;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        public void ResumeGame()
        {
            IsPaused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        public void RestartCurrentLevel()
        {
            ResumeGame();
            ClearScreenFader();
            ArmanyaCinematicPlayer.SkipNextLevelIntroOnce = true;
            var scene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(scene.buildIndex);
        }

        public void ReturnToMainMenu()
        {
            ResumeGame();
            ClearScreenFader();
            if (Application.CanStreamedLevelBeLoaded("Menu_Inicio"))
                SceneManager.LoadScene("Menu_Inicio");
            else if (Gameplay.GameManager.Instance != null)
                Gameplay.GameManager.Instance.LoadMenu();
            else
                SceneManager.LoadScene(0);
        }

        void ClearScreenFader()
        {
            var sf = FindAnyObjectByType<ScreenFader>();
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
        }

        void InitStylesIfNeeded()
        {
            if (darkTexture == null)
            {
                darkTexture = new Texture2D(1, 1);
                darkTexture.SetPixel(0, 0, new Color(0.04f, 0.05f, 0.09f, 0.88f));
                darkTexture.Apply();
            }

            if (backdropStyle == null)
            {
                backdropStyle = new GUIStyle();
                backdropStyle.normal.background = darkTexture;
            }

            if (panelBoxStyle == null)
            {
                panelBoxStyle = new GUIStyle(GUI.skin.box)
                {
                    padding = new RectOffset(24, 24, 20, 20)
                };
            }

            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 26,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.35f, 0.95f, 1f, 1f) }
                };

                subtitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Italic,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.75f, 0.8f, 0.88f, 0.9f) }
                };

                primaryBtnStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 17,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(0.2f, 1f, 0.85f, 1f) }
                };

                secondaryBtnStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 16,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = Color.white }
                };

                dangerBtnStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(1f, 0.65f, 0.65f, 1f) }
                };

                controlsBoxStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 12,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.75f, 0.85f, 0.95f, 0.85f) }
                };
            }
        }

        GUIStyle hudPauseBtnStyle;

        void OnGUI()
        {
            if (ArmanyaCinematicPlayer.IsPlaying) return;

            // Botón visible de Pausa en pantalla (esquina superior derecha, debajo del Puntaje)
            if (!IsPaused)
            {
                if (hudPauseBtnStyle == null)
                {
                    hudPauseBtnStyle = new GUIStyle(GUI.skin.button)
                    {
                        fontSize = 13,
                        fontStyle = FontStyle.Bold,
                        alignment = TextAnchor.MiddleCenter,
                        normal = { textColor = new Color(0.85f, 0.95f, 1f, 1f) }
                    };
                }

                if (GUI.Button(new Rect(Screen.width - 145, 126, 130, 28), "⏸ Pausa [P]", hudPauseBtnStyle))
                {
                    PauseGame();
                }
                return;
            }

            InitStylesIfNeeded();
            GUI.depth = -200;

            // 1. Telón oscuro translúcido en toda la pantalla
            GUI.Box(new Rect(0, 0, Screen.width, Screen.height), GUIContent.none, backdropStyle);

            // 2. Ventana de Menú de Pausa centrado
            string activeSceneName = SceneManager.GetActiveScene().name;
            bool hasLevelCinematic = ArmanyaCinematicPlayer.TryGetLevelCinematic(activeSceneName, out var levelCinematicId);

            float panelW = 460f;
            float panelH = hasLevelCinematic ? 506f : 450f;
            float panelX = (Screen.width - panelW) * 0.5f;
            float panelY = (Screen.height - panelH) * 0.5f;

            GUI.Box(new Rect(panelX, panelY, panelW, panelH), GUIContent.none, panelBoxStyle);

            // Título
            GUI.Label(new Rect(panelX, panelY + 18, panelW, 34), "⏸  P A U S A", titleStyle);
            GUI.Label(new Rect(panelX, panelY + 54, panelW, 22), "Armanya: Fractured Dimensions", subtitleStyle);

            // Botones
            float btnW = 360f;
            float btnH = 42f;
            float btnX = panelX + (panelW - btnW) * 0.5f;
            float nextY = panelY + 90f;
            float gap = 11f;

            // Botón 1: Reanudar
            if (GUI.Button(new Rect(btnX, nextY, btnW, btnH), "▶  Reanudar Partida [Esc]", primaryBtnStyle))
            {
                ResumeGame();
            }
            nextY += btnH + gap;

            // Botón opcional: Ver Cinemática del Nivel
            if (hasLevelCinematic)
            {
                if (GUI.Button(new Rect(btnX, nextY, btnW, btnH), "🎬  Ver Cinemática del Nivel", secondaryBtnStyle))
                {
                    ResumeGame();
                    ArmanyaCinematicPlayer.Play(levelCinematicId);
                }
                nextY += btnH + gap;
            }

            // Botón 2: Reiniciar nivel
            if (GUI.Button(new Rect(btnX, nextY, btnW, btnH), "↺  Reiniciar Nivel", secondaryBtnStyle))
            {
                RestartCurrentLevel();
            }
            nextY += btnH + gap;

            // Botón 3: Menú Principal
            if (GUI.Button(new Rect(btnX, nextY, btnW, btnH), "⌂  Menú Principal (Cambiar Héroe)", dangerBtnStyle))
            {
                ReturnToMainMenu();
            }
            nextY += btnH + gap;

            // Recordatorio de objetivos (llaves -> portal y objetos especiales -> pistas)
            var goalStyle = new GUIStyle(controlsBoxStyle)
            {
                wordWrap = true,
                padding = new RectOffset(8, 8, 4, 4),
                normal = { textColor = new Color(1f, 0.94f, 0.65f, 0.95f) }
            };
            string missionHint =
                "💡 Consigue las 3 Llaves para desbloquear el Portal.\n" +
                "Busca objetos especiales (y usa [K]) para descubrir las pistas hacia la respuesta.";
            GUI.Box(new Rect(btnX, nextY + 2f, btnW, 46f), missionHint, goalStyle);

            // Resumen de controles
            float helpY = nextY + 54f;
            string controlsText = "A / D: Moverse  |  Espacio: Doble Salto  |  H: Ayuda\nJ: Ataque  |  K: Poder Secreto  |  S: Portal";
            GUI.Box(new Rect(btnX, helpY, btnW, 44f), controlsText, controlsBoxStyle);
        }
    }
}
