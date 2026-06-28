using System.Collections;
using EggDefense.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EggDefense.UI
{
    /// <summary>
    /// GameOver tetiklenince kısa bir bekleme süresinin ardından Ana Menü'ye geçer.
    ///
    /// Inspector kurulumu:
    ///   Delay        → geçiş öncesi bekleme süresi (saniye) — ör. 2
    ///   Main Menu Index → sahne 0
    /// </summary>
    public class GameOverHandler : MonoBehaviour
    {
        [SerializeField] private float delay = 2f;
        [SerializeField] private int mainMenuSceneIndex = 0;

        private void Start()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged += HandleStateChanged;
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
        }

        private void HandleStateChanged(GameState state)
        {
            if (state == GameState.GameOver)
                StartCoroutine(GoToMainMenu());
        }

        private IEnumerator GoToMainMenu()
        {
            yield return new WaitForSecondsRealtime(delay); // timeScale=0 olsa bile çalışır
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuSceneIndex);
        }
    }
}
