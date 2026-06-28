using UnityEditor;
using UnityEngine;

/// <summary>
/// Unity menüsü: Tools → Egg Defense → Reset PlayerPrefs
/// Tüm kayıtlı verileri (HighScore, ses ayarları) siler.
/// </summary>
public static class GameResetTool
{
    [MenuItem("Tools/Egg Defense/Reset PlayerPrefs (Skor + Ses Ayarları)")]
    private static void ResetAll()
    {
        if (EditorUtility.DisplayDialog(
            "PlayerPrefs Sıfırla",
            "Tüm kayıtlı veriler (HighScore, ses ayarları) silinecek.\nDevam edilsin mi?",
            "Sıfırla", "İptal"))
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            Debug.Log("[GameResetTool] PlayerPrefs tamamen silindi.");
        }
    }

    [MenuItem("Tools/Egg Defense/Reset Sadece HighScore")]
    private static void ResetHighScore()
    {
        PlayerPrefs.DeleteKey("HighScore");
        PlayerPrefs.Save();
        Debug.Log("[GameResetTool] HighScore silindi.");
    }
}
