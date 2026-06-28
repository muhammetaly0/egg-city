using EggDefense.Audio;
using EggDefense.UI;
using UnityEngine;

namespace EggDefense.Entities
{
    [RequireComponent(typeof(HealthBarWorld))]
    public class EnemyArmored : Enemy
    {
        public override EnemyType Type => EnemyType.Armored;

        private static readonly Color ArmorBarColor = new Color(0.55f, 0.1f, 0.85f);

        private void Reset()
        {
            armorReduction = 0.4f;
            stepInterval = 0.8f;
            stepSfxId = SfxId.ArmoredStep;
        }

        private void Start()
        {
            var bar = GetComponent<HealthBarWorld>();
            if (bar != null) bar.SetSingleColor(ArmorBarColor);
        }
    }
}
