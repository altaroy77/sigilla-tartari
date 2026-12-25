using UnityEditor;
using UnityEngine;
namespace Sigilla.EditorTools
{
 public static class AudioImportPass
 {
  public static string Apply(){
   AssetDatabase.Refresh();int count=0;
   foreach(string guid in AssetDatabase.FindAssets("t:AudioClip",new[]{"Assets/Sigilla/Resources/Audio"})){
    string path=AssetDatabase.GUIDToAssetPath(guid);var ai=AssetImporter.GetAtPath(path) as AudioImporter;if(!ai)continue;var settings=ai.defaultSampleSettings;
    bool shortCue=path.Contains("/SFX/");settings.loadType=shortCue?AudioClipLoadType.DecompressOnLoad:AudioClipLoadType.Streaming;
    settings.compressionFormat=shortCue?AudioCompressionFormat.PCM:AudioCompressionFormat.Vorbis;settings.quality=.70f;settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
    settings.preloadAudioData=shortCue;ai.defaultSampleSettings=settings;ai.forceToMono=shortCue;ai.SaveAndReimport();count++;
   }
   return $"{count} CC0 SFX/ambience and original score clips prepared";
  }
 }
}

