using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Armanya.UI
{
    public enum ArmanyaCinematicId
    {
        Introduccion,
        Angus,
        Anya,
        Aleek,
        Climax,
        Final
    }

    /// <summary>
    /// Reproductor de cinemáticas a pantalla completa para Armanya: Fractured Dimensions.
    /// Compatible con Unity Editor, Windows Standalone y WebGL (carga desde StreamingAssets/Videos con fallback a Assets/Videos en Editor).
    /// Pausa la física del nivel (Time.timeScale = 0) y los AudioSources de la escena mientras reproduce el video en UnscaledGameTime.
    /// </summary>
    public class ArmanyaCinematicPlayer : MonoBehaviour
    {
        public static ArmanyaCinematicPlayer Instance { get; private set; }

        /// <summary>True mientras una cinemática está en reproducción o preparándose.</summary>
        public static bool IsPlaying => Instance != null && Instance.isPlaying;

        /// <summary>
        /// True durante la reproducción y durante 0.25s después de cerrar el video,
        /// para evitar que Espacio/Enter/Esc usados para saltar disparen un salto o pausa accidental.
        /// </summary>
        public static bool ShouldBlockGameplayInput =>
            IsPlaying || (Instance != null && Time.unscaledTime < Instance.inputUnlockUnscaledTime);

        /// <summary>Se marca true al reiniciar nivel tras morir para no forzar la intro en reintentos rápidos.</summary>
        public static bool SkipNextLevelIntroOnce { get; set; }

        /// <summary>Evita repetir automáticamente Introduccion.mp4 cada vez que se regresa al Menú Principal.</summary>
        public static bool HasPlayedGlobalIntro { get; private set; }

        Canvas overlayCanvas;
        RawImage videoRawImage;
        AspectRatioFitter aspectFitter;
        VideoPlayer videoPlayer;
        RenderTexture videoRenderTexture;

        bool isPlaying;
        bool isPrepared;
        bool isVideoPaused;
        float playStartedUnscaledTime;
        float prepareElapsedSeconds;
        float inputUnlockUnscaledTime;
        float savedTimeScale = 1f;
        string currentTitle = "";
        Action onCompleteCallback;
        Coroutine prepareCoroutine;

        readonly List<AudioSource> pausedSceneAudio = new List<AudioSource>();

        // Estilos IMGUI para barra mínima de control sobre la cinemática
        GUIStyle titleBadgeStyle;
        GUIStyle controlBtnStyle;
        GUIStyle skipBtnStyle;
        GUIStyle loadingLabelStyle;
        Texture2D barBgTex;
        Texture2D barFillTex;

        const float KeyboardSkipGraceSeconds = 0.45f;
        const float PrepareTimeoutSeconds = 12.0f;

        /// <summary>Reinicia los flags de sesión (ej. al pulsar Reiniciar Progreso).</summary>
        public static void ResetSessionFlags()
        {
            HasPlayedGlobalIntro = false;
            SkipNextLevelIntroOnce = false;
        }

        public static void MarkGlobalIntroPlayed()
        {
            HasPlayedGlobalIntro = true;
        }

        /// <summary>Obtiene o crea la instancia persistente del reproductor de cinemáticas.</summary>
        public static ArmanyaCinematicPlayer EnsureInstance()
        {
            if (Instance != null) return Instance;

            var existing = FindAnyObjectByType<ArmanyaCinematicPlayer>();
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }

            var go = new GameObject("[Armanya_CinematicPlayer]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<ArmanyaCinematicPlayer>();
            return Instance;
        }

        /// <summary>Reproduce una cinemática por ID con callback opcional al terminar o saltar.</summary>
        public static void Play(ArmanyaCinematicId id, Action onComplete = null)
        {
            var player = EnsureInstance();
            player.PlayInternal(id, onComplete);
        }

        /// <summary>Devuelve la cinemática introductoria correspondiente a una escena de nivel.</summary>
        public static bool TryGetLevelCinematic(string sceneName, out ArmanyaCinematicId cinematicId)
        {
            string sn = (sceneName ?? "").ToLowerInvariant();
            if (sn.Contains("grieta") || sn.Contains("level1"))
            {
                cinematicId = ArmanyaCinematicId.Angus;
                return true;
            }
            if (sn.Contains("caos") || sn.Contains("level2"))
            {
                cinematicId = ArmanyaCinematicId.Anya;
                return true;
            }
            if (sn.Contains("nexo") || sn.Contains("level3"))
            {
                cinematicId = ArmanyaCinematicId.Aleek;
                return true;
            }
            if (sn.Contains("ruinas") || sn.Contains("level4"))
            {
                cinematicId = ArmanyaCinematicId.Climax;
                return true;
            }

            cinematicId = ArmanyaCinematicId.Introduccion;
            return false;
        }

        public static string GetFileName(ArmanyaCinematicId id) => id switch
        {
            ArmanyaCinematicId.Introduccion => "Introduccion.mp4",
            ArmanyaCinematicId.Angus => "Angus.mp4",
            ArmanyaCinematicId.Anya => "Anya.mp4",
            ArmanyaCinematicId.Aleek => "Aleek.mp4",
            ArmanyaCinematicId.Climax => "Climax.mp4",
            ArmanyaCinematicId.Final => "Final.mp4",
            _ => "Introduccion.mp4"
        };

        public static string GetDisplayTitle(ArmanyaCinematicId id) => id switch
        {
            ArmanyaCinematicId.Introduccion => "INTRODUCCIÓN  —  ARMANYA: FRACTURED DIMENSIONS",
            ArmanyaCinematicId.Angus => "ANGUS  —  DIMENSIÓN: GRIETA ÁRIDA",
            ArmanyaCinematicId.Anya => "ANYA  —  DIMENSIÓN: DISTRITO CAOS",
            ArmanyaCinematicId.Aleek => "ALEEK  —  DIMENSIÓN: NEXO ORBITAL",
            ArmanyaCinematicId.Climax => "CLÍMAX  —  RUINAS FINALES (CONVERGENCIA)",
            ArmanyaCinematicId.Final => "FINAL  —  BRECHA ESTABILIZADA",
            _ => "CINEMÁTICA"
        };

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildOverlayHierarchy();
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;

            CleanupVideoPlayerEvents();
            ReleaseRenderTexture();
        }

        void BuildOverlayHierarchy()
        {
            // Canvas a pantalla completa por encima de toda la UI de juego y 2DGamekit
            var canvasGo = new GameObject("CinematicCanvas");
            canvasGo.transform.SetParent(transform, false);

            overlayCanvas = canvasGo.AddComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 30000;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Fondo negro sólido para letterboxing limpio
            var bgGo = new GameObject("BlackBackdrop");
            bgGo.transform.SetParent(canvasGo.transform, false);
            var bgRt = bgGo.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = Color.black;
            bgImg.raycastTarget = true;

            // RawImage que recibe el RenderTexture del VideoPlayer respetando relación de aspecto
            var vidGo = new GameObject("VideoDisplay");
            vidGo.transform.SetParent(bgGo.transform, false);
            var vidRt = vidGo.AddComponent<RectTransform>();
            vidRt.anchorMin = Vector2.zero;
            vidRt.anchorMax = Vector2.one;
            vidRt.offsetMin = Vector2.zero;
            vidRt.offsetMax = Vector2.zero;

            videoRawImage = vidGo.AddComponent<RawImage>();
            videoRawImage.color = Color.black; // Se vuelve blanco al preparar el primer frame
            videoRawImage.raycastTarget = false;

            aspectFitter = vidGo.AddComponent<AspectRatioFitter>();
            aspectFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspectFitter.aspectRatio = 16f / 9f;

            // VideoPlayer configurado para UnscaledGameTime y Direct Audio (compatible con WebGL y Desktop)
            videoPlayer = gameObject.AddComponent<VideoPlayer>();
            videoPlayer.playOnAwake = false;
            videoPlayer.isLooping = false;
            videoPlayer.waitForFirstFrame = true;
            videoPlayer.skipOnDrop = true;
            videoPlayer.source = VideoSource.Url;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;

            videoPlayer.prepareCompleted += OnVideoPrepared;
            videoPlayer.loopPointReached += OnVideoFinished;
            videoPlayer.errorReceived += OnVideoError;

            overlayCanvas.gameObject.SetActive(false);
        }

        void CleanupVideoPlayerEvents()
        {
            if (videoPlayer == null) return;
            videoPlayer.prepareCompleted -= OnVideoPrepared;
            videoPlayer.loopPointReached -= OnVideoFinished;
            videoPlayer.errorReceived -= OnVideoError;
        }

        string ResolveVideoUrl(string fileName)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string baseUrl = Application.streamingAssetsPath.TrimEnd('/');
            return $"{baseUrl}/Videos/{fileName}";
#else
            string streamingPath = Path.Combine(Application.streamingAssetsPath, "Videos", fileName);
            if (File.Exists(streamingPath))
                return new Uri(streamingPath).AbsoluteUri;

            // Respaldo en Editor: leer directamente de Assets/Videos si aún no se sincronizó
            string assetsVideoPath = Path.Combine(Application.dataPath, "Videos", fileName);
            if (File.Exists(assetsVideoPath))
                return new Uri(assetsVideoPath).AbsoluteUri;

            return null;
#endif
        }

        void PlayInternal(ArmanyaCinematicId id, Action onComplete)
        {
            if (isPlaying)
                StopAndFinish(invokeCallback: false);

            string fileName = GetFileName(id);
            string url = ResolveVideoUrl(fileName);

            if (string.IsNullOrEmpty(url))
            {
                Debug.LogWarning($"[ArmanyaCinematic] No se encontró el archivo de video '{fileName}' en StreamingAssets/Videos ni en Assets/Videos.");
                onComplete?.Invoke();
                return;
            }

            if (id == ArmanyaCinematicId.Introduccion)
                HasPlayedGlobalIntro = true;

            currentTitle = GetDisplayTitle(id);
            onCompleteCallback = onComplete;
            isPlaying = true;
            isPrepared = false;
            isVideoPaused = false;
            playStartedUnscaledTime = Time.unscaledTime;
            prepareElapsedSeconds = 0f;

            // Congelar juego mientras se reproduce la cinemática
            savedTimeScale = Time.timeScale > 0.001f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;

            PauseSceneAudio();

            if (videoRawImage != null)
            {
                videoRawImage.texture = null;
                videoRawImage.color = Color.black;
            }

            overlayCanvas.gameObject.SetActive(true);

            if (prepareCoroutine != null)
                StopCoroutine(prepareCoroutine);
            prepareCoroutine = StartCoroutine(PrepareAndPlayRoutine(url, fileName));

            Debug.Log($"[ArmanyaCinematic] Reproduciendo '{fileName}' ({currentTitle})");
        }

        IEnumerator PrepareAndPlayRoutine(string url, string fileName)
        {
            // Esperar un frame para asegurar que el VideoPlayer recién instanciado completó su inicialización interna
            yield return null;
            if (!isPlaying || videoPlayer == null) yield break;

            playStartedUnscaledTime = Time.unscaledTime;
            prepareElapsedSeconds = 0f;

            videoPlayer.Stop();
            videoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
            videoPlayer.source = VideoSource.Url;
            videoPlayer.url = url;
            videoPlayer.Prepare();
            prepareCoroutine = null;
        }

        void OnVideoPrepared(VideoPlayer source)
        {
            if (!isPlaying || isPrepared) return;

            isPrepared = true;

            int w = Mathf.Clamp((int)source.width, 256, 1920);
            int h = Mathf.Clamp((int)source.height, 256, 1080);
            if (w <= 0 || h <= 0)
            {
                w = 1280;
                h = 720;
            }

            EnsureRenderTexture(w, h);
            source.targetTexture = videoRenderTexture;

            if (aspectFitter != null)
                aspectFitter.aspectRatio = (float)w / h;

            if (videoRawImage != null)
            {
                videoRawImage.texture = videoRenderTexture;
                videoRawImage.color = Color.white;
            }

            if (source.audioTrackCount > 0)
                source.SetDirectAudioVolume(0, 1f);

            source.Play();
            Debug.Log($"[ArmanyaCinematic] Video listo ({w}x{h}, {source.length:F1}s): {currentTitle}");
        }

        void OnVideoFinished(VideoPlayer source)
        {
            if (!isPlaying) return;
            StopAndFinish(invokeCallback: true);
        }

        void OnVideoError(VideoPlayer source, string message)
        {
            Debug.LogWarning($"[ArmanyaCinematic] Error al reproducir video ({currentTitle}): {message}");
            if (isPlaying)
                StopAndFinish(invokeCallback: true);
        }

        void Update()
        {
            if (!isPlaying) return;

            // Respaldo: si el VideoPlayer ya está preparado, asegurar que arranque aunque el evento se haya disparado antes
            if (!isPrepared && videoPlayer != null && videoPlayer.isPrepared)
            {
                OnVideoPrepared(videoPlayer);
            }

            // Seguridad: acumular delta acotado para que un tirón al iniciar Play Mode en Unity no agote el timeout en un solo frame
            if (!isPrepared)
            {
                prepareElapsedSeconds += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                if (prepareElapsedSeconds > PrepareTimeoutSeconds)
                {
                    Debug.LogWarning($"[ArmanyaCinematic] Tiempo de espera agotado al preparar '{currentTitle}'. Continuando al juego.");
                    StopAndFinish(invokeCallback: true);
                    return;
                }
            }

            // Permitir saltar con teclado tras breve margen para no consumir una tecla presionada antes de abrir el video
            if (Time.unscaledTime - playStartedUnscaledTime >= KeyboardSkipGraceSeconds)
            {
                var kb = Keyboard.current;
                if (kb != null &&
                    (kb.escapeKey.wasPressedThisFrame ||
                     kb.spaceKey.wasPressedThisFrame ||
                     kb.enterKey.wasPressedThisFrame ||
                     kb.numpadEnterKey.wasPressedThisFrame))
                {
                    StopAndFinish(invokeCallback: true);
                }
            }
        }

        public void ToggleVideoPause()
        {
            if (!isPlaying || !isPrepared || videoPlayer == null) return;

            if (isVideoPaused)
            {
                videoPlayer.Play();
                isVideoPaused = false;
            }
            else
            {
                videoPlayer.Pause();
                isVideoPaused = true;
            }
        }

        public void SkipCurrentVideo()
        {
            if (!isPlaying) return;
            StopAndFinish(invokeCallback: true);
        }

        void StopAndFinish(bool invokeCallback)
        {
            if (prepareCoroutine != null)
            {
                StopCoroutine(prepareCoroutine);
                prepareCoroutine = null;
            }

            isPlaying = false;
            isPrepared = false;
            isVideoPaused = false;
            prepareElapsedSeconds = 0f;
            inputUnlockUnscaledTime = Time.unscaledTime + 0.25f;

            if (videoPlayer != null && videoPlayer.isPlaying)
                videoPlayer.Stop();

            if (overlayCanvas != null)
                overlayCanvas.gameObject.SetActive(false);

            ResumeSceneAudio();

            // Restaurar escala de tiempo solo si el menú de pausa no está abierto
            bool pauseMenuOpen = ArmanyaPauseMenu.Instance != null && ArmanyaPauseMenu.Instance.IsPaused;
            if (!pauseMenuOpen)
                Time.timeScale = savedTimeScale > 0.001f ? savedTimeScale : 1f;

            var cb = onCompleteCallback;
            onCompleteCallback = null;

            if (invokeCallback)
                cb?.Invoke();
        }

        void PauseSceneAudio()
        {
            pausedSceneAudio.Clear();
            var sources = FindObjectsByType<AudioSource>();
            foreach (var src in sources)
            {
                if (src != null && src.isPlaying)
                {
                    src.Pause();
                    pausedSceneAudio.Add(src);
                }
            }
        }

        void ResumeSceneAudio()
        {
            foreach (var src in pausedSceneAudio)
            {
                if (src != null)
                    src.UnPause();
            }
            pausedSceneAudio.Clear();
        }

        void EnsureRenderTexture(int width, int height)
        {
            if (videoRenderTexture != null &&
                videoRenderTexture.width == width &&
                videoRenderTexture.height == height)
            {
                return;
            }

            ReleaseRenderTexture();
            videoRenderTexture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
            videoRenderTexture.Create();
        }

        void ReleaseRenderTexture()
        {
            if (videoRenderTexture == null) return;
            if (videoPlayer != null && videoPlayer.targetTexture == videoRenderTexture)
                videoPlayer.targetTexture = null;
            videoRenderTexture.Release();
            Destroy(videoRenderTexture);
            videoRenderTexture = null;
        }

        void InitGuiStylesIfNeeded()
        {
            if (titleBadgeStyle != null) return;

            titleBadgeStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(14, 14, 6, 6),
                normal = { textColor = new Color(0.85f, 0.96f, 1f, 0.95f) }
            };

            controlBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };

            skipBtnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1f, 0.92f, 0.55f, 1f) }
            };

            loadingLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Italic,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(0.85f, 0.9f, 0.95f, 0.85f) }
            };

            barBgTex = new Texture2D(1, 1);
            barBgTex.SetPixel(0, 0, new Color(1f, 1f, 1f, 0.18f));
            barBgTex.Apply();

            barFillTex = new Texture2D(1, 1);
            barFillTex.SetPixel(0, 0, new Color(0.32f, 0.92f, 1f, 0.92f));
            barFillTex.Apply();
        }

        void OnGUI()
        {
            if (!isPlaying) return;

            InitGuiStylesIfNeeded();
            GUI.depth = -500;

            // 1. Etiqueta superior izquierda con el título de la cinemática
            if (!string.IsNullOrEmpty(currentTitle))
            {
                float titleW = Mathf.Min(520f, Screen.width - 40f);
                GUI.Box(new Rect(18f, 16f, titleW, 32f), "🎬  " + currentTitle, titleBadgeStyle);
            }

            // 2. Indicador de carga mientras prepara el video
            if (!isPrepared)
            {
                GUI.Label(new Rect(22f, Screen.height - 48f, 280f, 28f), "Cargando cinemática...", loadingLabelStyle);
            }

            // 3. Botones discretos en esquina inferior derecha (Pausar/Reanudar + Saltar)
            float skipW = 205f;
            float pauseW = 120f;
            float btnH = 36f;
            float marginRight = 20f;
            float btnY = Screen.height - btnH - 20f;

            if (isPrepared)
            {
                string pauseLabel = isVideoPaused ? "▶ Reanudar" : "⏸ Pausar";
                if (GUI.Button(new Rect(Screen.width - marginRight - skipW - pauseW - 10f, btnY, pauseW, btnH), pauseLabel, controlBtnStyle))
                {
                    ToggleVideoPause();
                }
            }

            if (GUI.Button(new Rect(Screen.width - marginRight - skipW, btnY, skipW, btnH), "⏭ Saltar [Espacio / Esc]", skipBtnStyle))
            {
                SkipCurrentVideo();
                return;
            }

            // 4. Barra sutil de progreso en el borde inferior
            if (isPrepared && videoPlayer != null && videoPlayer.length > 0.01)
            {
                float progress = Mathf.Clamp01((float)(videoPlayer.time / videoPlayer.length));
                float barH = 5f;
                float barY = Screen.height - barH;
                GUI.DrawTexture(new Rect(0f, barY, Screen.width, barH), barBgTex);
                GUI.DrawTexture(new Rect(0f, barY, Screen.width * progress, barH), barFillTex);
            }
        }
    }
}
