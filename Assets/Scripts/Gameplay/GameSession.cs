using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Gamekit2D;

namespace Armanya.Gameplay
{
    /// <summary>
    /// Controla el progreso del nivel: pistas de lore (enlazadas al KeyUI superior derecho),
    /// puntaje y notificaciones visibles al recoger vida o pistas.
    /// </summary>
    public class GameSession : MonoBehaviour
    {
        public static GameSession Instance { get; private set; }

        [Header("Pistas de Lore")]
        [SerializeField] int totalCluesInLevel = 3;
        [SerializeField] bool showScoreHud = true;

        public int CurrentClues { get; private set; }
        public int TotalClues => totalCluesInLevel;
        public int CurrentScore => GameManager.Instance != null ? GameManager.Instance.Score : localScore;

        public event Action<int, int> OnClueCollected; // (current, total)
        public event Action<int> OnScoreUpdated;

        Player.PlayerHealth cachedPlayerHealth;
        int localScore;

        // Notificación flotante visible al recoger vida / pistas
        string popupText;
        Color popupColor = Color.white;
        float popupTimer;
        float popupDuration = 2.2f;

        // Panel de ayuda y objetivos en pantalla (alternable con tecla H)
        bool showHelpPanel = true;
        GUIStyle helpBoxStyle;
        GUIStyle helpToggleBtnStyle;

        /// <summary>Suma puntos al marcador global (o local si se prueba la escena directamente).</summary>
        public static void AddPoints(int points, string reason = "")
        {
            if (points <= 0) return;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddScore(points, reason);
            }
            else if (Instance != null)
            {
                Instance.localScore += points;
                string detail = string.IsNullOrEmpty(reason) ? "" : $" ({reason})";
                Debug.Log($"[Puntaje] +{points} pts{detail} -> Total: {Instance.localScore}");
            }

            if (Instance != null)
                Instance.OnScoreUpdated?.Invoke(Instance.CurrentScore);
        }

        /// <summary>Muestra un aviso visual llamativo en pantalla al recoger vida, orbes o pistas.</summary>
        public static void ShowPickupNotification(string message, Color color, float duration = 2.2f)
        {
            if (Instance == null) return;
            Instance.popupText = message;
            Instance.popupColor = color;
            Instance.popupDuration = duration;
            Instance.popupTimer = duration;
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        void Start()
        {
            cachedPlayerHealth = FindAnyObjectByType<Player.PlayerHealth>();
            EnsureCameraFollowsPlayer();
            EnsurePauseMenuExists();
            DisableLegacyEllenDialogues();
            SyncKeyUI();
            TryPlayLevelIntroCinematic();
        }

        void TryPlayLevelIntroCinematic()
        {
            if (UI.ArmanyaCinematicPlayer.SkipNextLevelIntroOnce)
            {
                UI.ArmanyaCinematicPlayer.SkipNextLevelIntroOnce = false;
                return;
            }

            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (UI.ArmanyaCinematicPlayer.TryGetLevelCinematic(sceneName, out var cinematicId))
            {
                UI.ArmanyaCinematicPlayer.Play(cinematicId);
            }
        }

        void EnsurePauseMenuExists()
        {
            if (FindAnyObjectByType<UI.ArmanyaPauseMenu>() == null)
            {
                gameObject.AddComponent<UI.ArmanyaPauseMenu>();
            }
        }

        void EnsureCameraFollowsPlayer()
        {
            Camera cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
            if (cam == null) return;

            var follow = cam.GetComponent<CameraSystem.CameraFollow2D>();
            if (follow == null)
            {
                follow = cam.gameObject.AddComponent<CameraSystem.CameraFollow2D>();
            }

            var player = FindAnyObjectByType<Player.PlayerController2D>();
            if (player != null)
            {
                follow.SetTarget(player.transform);
            }

            // Garantizar que siempre exista exactamente 1 AudioListener activo en la escena
            var listeners = FindObjectsByType<AudioListener>();
            AudioListener activeListener = null;
            foreach (var l in listeners)
            {
                if (l == null) continue;
                if (activeListener == null && l.enabled && l.gameObject.activeInHierarchy)
                {
                    activeListener = l;
                }
                else if (l != activeListener)
                {
                    l.enabled = false;
                }
            }

            if (activeListener == null)
            {
                var camListener = cam.GetComponent<AudioListener>();
                if (camListener == null) camListener = cam.gameObject.AddComponent<AudioListener>();
                camListener.enabled = true;
            }
        }

        void DisableLegacyEllenDialogues()
        {
            // Apagar definitivamente todos los cuadros de diálogo viejos de Ellen (2DGamekit)
            var oldDialogs = FindObjectsByType<DialogueCanvasController>(FindObjectsInactive.Include);
            foreach (var d in oldDialogs)
            {
                if (d != null) d.gameObject.SetActive(false);
            }

            // Apagar todos los InfoPost heredados de 2DGamekit para que no vuelvan a abrir mensajes de Ellen al pasar
            var interactables = FindObjectsByType<InteractOnTrigger2D>(FindObjectsInactive.Include);
            foreach (var trigger in interactables)
            {
                if (trigger == null) continue;
                if (trigger.gameObject.name.IndexOf("InfoPost", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    trigger.gameObject.SetActive(false);
                }
            }
        }

        void Update()
        {
            if (popupTimer > 0f)
                popupTimer -= Time.unscaledDeltaTime;

            if (!UI.ArmanyaCinematicPlayer.ShouldBlockGameplayInput)
            {
                var kb = Keyboard.current;
                if (kb != null && kb.hKey.wasPressedThisFrame)
                    showHelpPanel = !showHelpPanel;
            }
        }

        /// <summary>Cambia qué héroe está activo (lo llama el TagTeamManager al alternar).</summary>
        public void SetPlayerHealth(Player.PlayerHealth health) => cachedPlayerHealth = health;

        /// <summary>Añade una llave dimensional al contador del nivel, marca el icono superior derecho y otorga puntos.</summary>
        public void CollectLoreClue(string clueTitle = "")
        {
            CurrentClues = Mathf.Min(totalCluesInLevel, CurrentClues + 1);
            AddPoints(250, string.IsNullOrEmpty(clueTitle) ? "Llave Dimensional" : clueTitle);
            SyncKeyUI();

            string label = string.IsNullOrEmpty(clueTitle) ? "Llave Dimensional" : clueTitle;
            bool allKeysCollected = CurrentClues >= totalCluesInLevel;

            if (allKeysCollected)
            {
                ShowPickupNotification(
                    $"🔓 ¡{CurrentClues}/{totalCluesInLevel} LLAVES! Portal Dimensional DESBLOQUEADO",
                    new Color(0.35f, 1f, 0.78f, 1f),
                    3.6f);
            }
            else
            {
                int remaining = totalCluesInLevel - CurrentClues;
                ShowPickupNotification(
                    $"🔑 {label} ({CurrentClues}/{totalCluesInLevel}) — Falta{(remaining == 1 ? "" : "n")} {remaining} para abrir el Portal",
                    new Color(1f, 0.9f, 0.25f, 1f),
                    2.8f);
            }

            string info = string.IsNullOrEmpty(clueTitle) ? "" : $" (\"{clueTitle}\")";
            Debug.Log($"[Llaves] ¡Llave recogida!{info} -> Progreso: {CurrentClues}/{totalCluesInLevel}");

            OnClueCollected?.Invoke(CurrentClues, totalCluesInLevel);

            if (allKeysCollected)
            {
                Debug.Log("[Llaves] 🔓 ¡Todas las llaves del nivel reunidas! El Portal Dimensional ha sido desbloqueado.");
            }
        }

        void SyncKeyUI()
        {
            if (KeyUI.Instance != null)
            {
                KeyUI.Instance.SetCollectedCount(CurrentClues);
            }
        }

        // ---------- HUD limpio en esquina superior derecha + aviso de recolección ----------
        void OnGUI()
        {
            if (UI.ArmanyaCinematicPlayer.IsPlaying) return;

            // 1. Puntaje discreto en la esquina superior derecha (justo debajo de los iconos de pistas)
            if (showScoreHud)
            {
                var scoreStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleRight,
                    normal = { textColor = new Color(1f, 0.95f, 0.65f, 1f) }
                };
                GUI.Box(new Rect(Screen.width - 195, 92, 180, 28), $"Puntaje: {CurrentScore} pts  ", scoreStyle);
            }

            // 2. Panel de Ayuda y Objetivos en esquina superior izquierda (debajo de los corazones)
            bool pauseOpen = UI.ArmanyaPauseMenu.Instance != null && UI.ArmanyaPauseMenu.Instance.IsPaused;
            if (!pauseOpen)
            {
                DrawMissionHelpHud();
            }

            // 3. Aviso visual llamativo al recoger vida, orbes, llaves o pistas
            if (popupTimer > 0f && !string.IsNullOrEmpty(popupText))
            {
                float alpha = Mathf.Clamp01(popupTimer / Mathf.Min(0.6f, popupDuration));
                float rise = (1f - Mathf.Clamp01(popupTimer / popupDuration)) * 28f;

                var prevColor = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, alpha);

                var boxStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 18,
                    fontStyle = FontStyle.Bold,
                    wordWrap = true,
                    alignment = TextAnchor.MiddleCenter,
                    padding = new RectOffset(14, 14, 6, 6),
                    normal = { textColor = popupColor }
                };

                float w = Mathf.Min(560f, Screen.width - 40f);
                float h = 50f;
                float x = (Screen.width - w) * 0.5f;
                float y = 95f - rise;
                GUI.Box(new Rect(x, y, w, h), popupText, boxStyle);

                GUI.color = prevColor;
            }
        }

        void DrawMissionHelpHud()
        {
            if (helpToggleBtnStyle == null)
            {
                helpToggleBtnStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft,
                    padding = new RectOffset(10, 8, 2, 2),
                    normal = { textColor = new Color(0.85f, 0.96f, 1f, 1f) }
                };

                helpBoxStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 12,
                    wordWrap = true,
                    alignment = TextAnchor.UpperLeft,
                    padding = new RectOffset(10, 10, 8, 8),
                    normal = { textColor = new Color(0.94f, 0.97f, 1f, 0.95f) }
                };
            }

            float x = 14f;
            float y = 76f;

            string toggleLabel = showHelpPanel ? "▼ Ayuda de Misión [H]" : "▶ Mostrar Ayuda [H]";
            if (GUI.Button(new Rect(x, y, 178f, 24f), toggleLabel, helpToggleBtnStyle))
            {
                showHelpPanel = !showHelpPanel;
            }

            if (!showHelpPanel) return;

            string sn = SceneManager.GetActiveScene().name.ToLowerInvariant();
            bool isFinalLevel = sn.Contains("ruinas") || sn.Contains("level4");

            string helpText;
            float boxW = Mathf.Min(360f, Screen.width * 0.42f);
            float boxH;

            if (isFinalLevel)
            {
                helpText =
                    "• Alterna héroes con [1] Angus, [2] Anya y [3] Aleek.\n" +
                    "• Usa tu Poder Secreto [K] en los 3 Generadores de Fractura para neutralizar a Ankea y restaurar Armanya.";
                boxH = 56f;
            }
            else
            {
                bool allKeys = CurrentClues >= totalCluesInLevel;
                string keyLine = allKeys
                    ? $"🔓 Llaves ({CurrentClues}/{totalCluesInLevel}): ¡Portal desbloqueado! Pulsa [S] frente al Portal."
                    : $"🔑 Llaves ({CurrentClues}/{totalCluesInLevel}): Consigue todas las llaves para desbloquear el Portal.";

                LoreClueId levelClueId = LoreClueId.BitacoraHidrica;
                string specialObjName = "Bitácora Hídrica";
                if (sn.Contains("caos") || sn.Contains("level2"))
                {
                    levelClueId = LoreClueId.ManifiestoRoto;
                    specialObjName = "Manifiesto Roto";
                }
                else if (sn.Contains("nexo") || sn.Contains("level3"))
                {
                    levelClueId = LoreClueId.ConsolaCentral;
                    specialObjName = "Consola Central";
                }

                bool hasClue = GameManager.Instance != null && GameManager.Instance.HasClue(levelClueId);
                int totalGlobalClues = GameManager.Instance != null ? GameManager.Instance.CollectedCluesCount : 0;

                string clueLine = hasClue
                    ? $"✓ Pista descubierta: {specialObjName} ({totalGlobalClues}/3 hacia la respuesta)."
                    : $"📜 Objeto especial: Busca {specialObjName} para descubrir la pista que lleva a la respuesta.";

                string powerLine = "⚡ Usa [K] en objetos especiales dañados para abrir caminos y encontrar llaves y pistas.";

                helpText = $"{keyLine}\n{clueLine}\n{powerLine}";
                boxH = 98f;
            }

            GUI.Box(new Rect(x, y + 26f, boxW, boxH), helpText, helpBoxStyle);
        }
    }
}
