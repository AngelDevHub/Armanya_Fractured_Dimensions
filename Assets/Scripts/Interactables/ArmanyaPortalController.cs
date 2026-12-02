using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Armanya.Gameplay;
using Armanya.Player;

namespace Armanya.Interactables
{
    /// <summary>
    /// Portal de transición dimensional con visual de 2DGamekit (Teleporter / TransitionStart)
    /// conectado directamente al GameManager de Armanya:
    ///   - Guarda el progreso de la pista del nivel en GameManager.
    ///   - Si ya están las 3/3 pistas, abre el salto directo a Level4_RuinasFinales.
    ///   - Si faltan pistas, carga la siguiente dimensión o vuelve al selector (Menu_Inicio).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ArmanyaPortalController : MonoBehaviour
    {
        [Header("Conexión con GameManager")]
        [SerializeField] LoreClueId dimensionClue = LoreClueId.BitacoraHidrica;
        [Tooltip("Escena siguiente opcional (si se deja vacío, avanza al siguiente nivel o vuelve a Menu_Inicio).")]
        [SerializeField] string nextSceneName = "";
        [Tooltip("Si es true, requiere recolectar TODAS las llaves del nivel (3/3) para desbloquear el portal.")]
        [SerializeField] bool requireAllKeysToUnlock = true;
        [Tooltip("Si es true, el jugador presiona [S] o [E] frente al portal; si es false, viaja al tocarlo.")]
        [SerializeField] bool requireInteractKey = true;

        [Header("Feedback Visual Bloqueado / Desbloqueado")]
        [SerializeField] Color lockedPortalColor = new Color(0.55f, 0.25f, 0.35f, 0.72f);
        [SerializeField] Color unlockedPortalColor = new Color(0.55f, 0.95f, 1f, 1f);

        bool playerInside;
        SpriteRenderer portalRenderer;
        ParticleSystem portalVfx;
        bool lastVisualUnlocked;

        void Awake()
        {
            var col = GetComponent<Collider2D>();
            col.isTrigger = true;
            portalRenderer = GetComponent<SpriteRenderer>();
            portalVfx = GetComponentInChildren<ParticleSystem>();
            AutoConfigureByScene();
        }

        void Start()
        {
            if (GameSession.Instance != null)
                GameSession.Instance.OnClueCollected += HandleKeysChanged;

            RefreshPortalVisuals(force: true);
        }

        void OnDestroy()
        {
            if (GameSession.Instance != null)
                GameSession.Instance.OnClueCollected -= HandleKeysChanged;
        }

        void HandleKeysChanged(int current, int total)
        {
            RefreshPortalVisuals(force: false);
        }

        bool IsPortalUnlocked()
        {
            if (!requireAllKeysToUnlock) return true;
            if (GameSession.Instance == null) return true;
            return GameSession.Instance.CurrentClues >= GameSession.Instance.TotalClues;
        }

        void RefreshPortalVisuals(bool force)
        {
            bool unlocked = IsPortalUnlocked();
            if (!force && unlocked == lastVisualUnlocked) return;
            lastVisualUnlocked = unlocked;

            if (portalRenderer != null)
                portalRenderer.color = unlocked ? unlockedPortalColor : lockedPortalColor;

            if (portalVfx != null)
            {
                if (unlocked)
                {
                    if (!portalVfx.isPlaying) portalVfx.Play();
                }
                else
                {
                    portalVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }

        void AutoConfigureByScene()
        {
            string sn = SceneManager.GetActiveScene().name.ToLowerInvariant();
            if (sn.Contains("grieta") || sn.Contains("level1"))
            {
                dimensionClue = LoreClueId.BitacoraHidrica;
                if (string.IsNullOrEmpty(nextSceneName)) nextSceneName = "Level2_DistritoCaos";
            }
            else if (sn.Contains("caos") || sn.Contains("level2"))
            {
                dimensionClue = LoreClueId.ManifiestoRoto;
                if (string.IsNullOrEmpty(nextSceneName)) nextSceneName = "Level3_NexoOrbital";
            }
            else if (sn.Contains("nexo") || sn.Contains("level3"))
            {
                dimensionClue = LoreClueId.ConsolaCentral;
                if (string.IsNullOrEmpty(nextSceneName)) nextSceneName = "Level4_RuinasFinales";
            }
        }

        bool IsPlayer(Collider2D other) =>
            other.CompareTag("Player") ||
            other.GetComponent<PlayerController2D>() != null ||
            other.GetComponentInParent<PlayerController2D>() != null;

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsPlayer(other)) return;
            playerInside = true;

            if (!requireInteractKey)
                TryActivatePortal();
        }

        void OnTriggerExit2D(Collider2D other)
        {
            if (IsPlayer(other))
                playerInside = false;
        }

        void Update()
        {
            RefreshPortalVisuals(force: false);

            if (!playerInside || !requireInteractKey || UI.ArmanyaCinematicPlayer.ShouldBlockGameplayInput) return;

            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.sKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)
            {
                TryActivatePortal();
            }
        }

        void TryActivatePortal()
        {
            if (!IsPortalUnlocked())
            {
                int current = GameSession.Instance != null ? GameSession.Instance.CurrentClues : 0;
                int total = GameSession.Instance != null ? GameSession.Instance.TotalClues : 3;
                int missing = Mathf.Max(1, total - current);
                GameSession.ShowPickupNotification(
                    $"🔒 Portal bloqueado: te {(missing == 1 ? "falta 1 llave" : $"faltan {missing} llaves")} ({current}/{total})",
                    new Color(1f, 0.65f, 0.3f, 1f),
                    2.8f);
                return;
            }

            // Asegurar GameManager persistente
            if (GameManager.Instance == null)
            {
                var gmGo = new GameObject("GameManager");
                gmGo.AddComponent<GameManager>();
            }

            var gm = GameManager.Instance;
            playerInside = false;

            if (gm.AllCluesCollected)
            {
                gm.LoadFinalRuins();
            }
            else if (!string.IsNullOrEmpty(nextSceneName) && Application.CanStreamedLevelBeLoaded(nextSceneName))
            {
                SceneManager.LoadScene(nextSceneName);
            }
            else
            {
                gm.LoadMenu();
            }
        }

        void OnGUI()
        {
            if (!playerInside || !requireInteractKey || UI.ArmanyaCinematicPlayer.IsPlaying) return;

            Vector3 screenPos = Camera.main != null
                ? Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 2.0f)
                : new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);

            if (screenPos.z < 0f) return;

            bool unlocked = IsPortalUnlocked();
            int current = GameSession.Instance != null ? GameSession.Instance.CurrentClues : 0;
            int total = GameSession.Instance != null ? GameSession.Instance.TotalClues : 3;

            bool hasSpecialClue = GameManager.Instance != null && GameManager.Instance.HasClue(dimensionClue);
            string clueHint = hasSpecialClue
                ? ""
                : $"\n💡 Aún puedes buscar {GameManager.GetClueDisplayName(dimensionClue)} para la pista";

            string msg = unlocked
                ? $"🔓 ¡Portal desbloqueado! Presiona [S] para cruzar{clueHint}"
                : $"🔒 Portal bloqueado — Consigue todas las llaves ({current}/{total})\nExplora el nivel y usa [K] en objetos especiales";

            float w = unlocked && hasSpecialClue ? 330f : 420f;
            float h = (unlocked && hasSpecialClue) ? 36f : 54f;
            float x = Mathf.Clamp(screenPos.x - w * 0.5f, 10f, Screen.width - w - 10f);
            float y = Mathf.Clamp(Screen.height - screenPos.y - h, 10f, Screen.height - h - 10f);

            var style = new GUIStyle(GUI.skin.box)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = unlocked ? new Color(0.45f, 1f, 0.85f, 1f) : new Color(1f, 0.65f, 0.45f, 1f) }
            };

            GUI.Box(new Rect(x, y, w, h), msg, style);
        }
    }
}
