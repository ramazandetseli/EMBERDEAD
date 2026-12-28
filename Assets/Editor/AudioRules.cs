using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public class AudioRules : AssetPostprocessor
{
    static AudioRules() => EditorApplication.delayCall += Voices;

    static void Voices()
    {
        var all = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset");
        if (all == null || all.Length == 0) return;
        var o = new SerializedObject(all[0]);
        var p = o.FindProperty("m_RealVoiceCount");
        if (p == null || p.intValue >= 56) return;
        p.intValue = 56;
        o.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(all[0]);
        AssetDatabase.SaveAssets();
    }

    void OnPreprocessTexture()
    {
        if (assetPath.StartsWith("Assets/Resources/Duvar/"))
        {
            var d = (TextureImporter)assetImporter;
            d.alphaIsTransparency = true;
            d.mipmapEnabled = true;
            d.anisoLevel = 8;
            d.wrapMode = TextureWrapMode.Clamp;
            d.npotScale = TextureImporterNPOTScale.None;
            d.textureCompression = TextureImporterCompression.Uncompressed;
            return;
        }
        if (!assetPath.StartsWith("Assets/Resources/Ui/")) return;
        var i = (TextureImporter)assetImporter;
        i.textureType = TextureImporterType.GUI;
        i.mipmapEnabled = true;
        i.wrapMode = TextureWrapMode.Clamp;
        i.alphaIsTransparency = true;
        i.textureCompression = TextureImporterCompression.Uncompressed;
    }

    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/Resources/Ses/")) return;
        var i = (AudioImporter)assetImporter;
        bool music = assetPath.Contains("/Muzik/"), bed = assetPath.Contains("/loop_") || assetPath.Contains("/amb_") || assetPath.Contains("horde_");
        var s = i.defaultSampleSettings;
        s.loadType = music ? AudioClipLoadType.Streaming : bed ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
        s.compressionFormat = assetPath.EndsWith(".wav") && !music ? AudioCompressionFormat.ADPCM : AudioCompressionFormat.Vorbis;
        s.quality = 0.8f;
        s.preloadAudioData = !music;
        i.defaultSampleSettings = s;
    }
}
