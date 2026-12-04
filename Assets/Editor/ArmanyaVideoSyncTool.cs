#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Armanya.EditorTools
{
    /// <summary>
    /// Sincroniza los archivos .mp4 de Assets/Videos hacia Assets/StreamingAssets/Videos
    /// para garantizar compatibilidad total en Unity Editor, Standalone y WebGL.
    /// </summary>
    public static class ArmanyaVideoSyncTool
    {
        const string SourceDir = "Assets/Videos";
        const string TargetDir = "Assets/StreamingAssets/Videos";

        // [MenuItem("Armanya/4. Sincronizar Videos a StreamingAssets (WebGL y Builds)")]
        public static void SyncVideosToStreamingAssets()
        {
            if (!Directory.Exists(SourceDir))
            {
                Debug.LogWarning($"[Armanya] No existe la carpeta '{SourceDir}'.");
                return;
            }

            Directory.CreateDirectory(TargetDir);

            string[] mp4Files = Directory.GetFiles(SourceDir, "*.mp4", SearchOption.TopDirectoryOnly);
            int copied = 0;

            foreach (string src in mp4Files)
            {
                string fileName = Path.GetFileName(src);
                string dst = Path.Combine(TargetDir, fileName);
                File.Copy(src, dst, overwrite: true);
                copied++;
            }

            AssetDatabase.Refresh();
            Debug.Log($"[Armanya] Se sincronizaron {copied} video(s) .mp4 hacia '{TargetDir}'.");
        }
    }
}
#endif
