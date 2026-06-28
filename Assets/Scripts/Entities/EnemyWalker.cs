using UnityEngine;

namespace EggDefense.Entities
{
    public class EnemyWalker : Enemy
    {
        public override EnemyType Type => EnemyType.Walker;

        [Header("Animation Variants")]
        [Tooltip("Spawn anında rastgele bir animasyon ismi seçilip Animator'da Play edilir. Boşsa default state oynar.")]
        [SerializeField] private string[] animationVariants;

        private Animator anim;

        protected override void Awake()
        {
            base.Awake();
            anim = GetComponent<Animator>();
            if (anim == null) anim = GetComponentInChildren<Animator>();
            ApplyRandomAnimation();
        }

        private void ApplyRandomAnimation()
        {
            if (anim == null) return;
            if (animationVariants == null || animationVariants.Length == 0) return;

            string pick = animationVariants[Random.Range(0, animationVariants.Length)];
            if (!string.IsNullOrEmpty(pick))
                anim.Play(pick);
        }
    }
}
