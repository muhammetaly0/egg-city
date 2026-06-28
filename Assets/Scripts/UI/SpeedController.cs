using EggDefense.Core;
using UnityEngine;
using UnityEngine.UI;

namespace EggDefense.UI
{
    /// <summary>
    /// Tek butonla 1x → 2x → 3x → 1x döngüsü.
    /// Her adımda butonun sprite'ı değişir.
    ///
    /// Inspector kurulumu:
    ///   Button      → sahne butonunu ata, onClick'e Cycle() bağla
    ///   Sprites     → sırasıyla 1x, 2x, 3x sprite'larını ata
    /// </summary>
    public class SpeedController : MonoBehaviour
    {
        [SerializeField] private Image buttonImage;
        [SerializeField] private Sprite[] sprites;        // 0=1x, 1=2x, 2=3x
        [SerializeField] private float[] speeds = { 1f, 2f, 3f };

        private int _index = 0;

        private void Start() => Apply(0);

        private void OnDisable() => Time.timeScale = 1f;

        /// <summary>Butona bağla: onClick → Cycle</summary>
        public void Cycle()
        {
            Apply((_index + 1) % speeds.Length);
        }

        private void Apply(int index)
        {
            _index = index;

            if (GameManager.Instance == null ||
                GameManager.Instance.State != GameState.GameOver)
                Time.timeScale = speeds[index];

            if (buttonImage != null && sprites != null && index < sprites.Length)
                buttonImage.sprite = sprites[index];
        }
    }
}
