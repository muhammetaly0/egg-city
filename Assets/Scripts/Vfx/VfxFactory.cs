using UnityEngine;

namespace EggDefense.Vfx
{
    /// <summary>
    /// Tüm VFX efektlerini Unity ParticleSystem API'si ile tamamen kodla oluşturur.
    /// Inspector'da prefab atamak gerekmez.
    /// </summary>
    public static class VfxFactory
    {
        private const int BaseSortOrder = 150;

        /// <summary>
        /// Tüm efektlere uygulanan global boyut çarpanı.
        /// 1 = değişmez, 0.5 = yarı boyut. Buradan tek yerden ayarlanabilir.
        /// </summary>
        private const float SizeMult = 0.4f;

        // ─────────────────────────────────────────────────────────────────
        //  Public entry point
        // ─────────────────────────────────────────────────────────────────

        /// <summary>
        /// Verilen VfxId için bir ParticleSystem GameObject'i oluşturur,
        /// oynatır ve otomatik olarak yok eder.
        /// </summary>
        public static GameObject Create(VfxId id, Vector3 pos, Transform parent = null)
        {
            if (id == VfxId.None) return null;

            var go = new GameObject($"Vfx_{id}");
            go.transform.position = pos;
            if (parent != null) go.transform.SetParent(parent, true);

            float lifetime = SetupEffect(id, go);
            if (lifetime > 0f) Object.Destroy(go, lifetime);
            return go;
        }

        // ─────────────────────────────────────────────────────────────────
        //  Dispatch
        // ─────────────────────────────────────────────────────────────────

        private static float SetupEffect(VfxId id, GameObject go)
        {
            switch (id)
            {
                // ── Tower / Building ─────────────────────────────────────
                case VfxId.TowerFireMuzzle:        return FireMuzzle(go);
                case VfxId.TowerUpgradeBurst:      return UpgradeBurst(go);
                case VfxId.TowerDestroyDebris:     return DestroyDebris(go, new Color(0.55f, 0.38f, 0.22f));
                case VfxId.TowerHitSpark:          return HitSpark(go, new Color(1f, 0.88f, 0.2f));
                case VfxId.ArrowImpact:            return ArrowImpact(go);

                // ── Enemy ────────────────────────────────────────────────
                case VfxId.EnemyWalkDust:          return WalkDust(go);
                case VfxId.EnemyHitSpark:          return HitSpark(go, new Color(1f, 0.22f, 0.22f));
                case VfxId.EnemyDeathPoof:         return DeathPoof(go, new Color(0.85f, 0.12f, 0.12f));
                case VfxId.EnemySpawnSmoke:        return SpawnSmoke(go);
                case VfxId.EnemyShootMuzzle:       return ShootMuzzle(go);
                case VfxId.EnemyProjectileImpact:  return HitSpark(go, new Color(1f, 0.5f, 0.1f));

                // ── Character / Combat ───────────────────────────────────
                case VfxId.RabbitJumpTrail:        return JumpTrail(go);
                case VfxId.RabbitLandImpact:       return LandImpact(go, Color.white);
                case VfxId.RabbitTickPulse:        return TickPulse(go);
                case VfxId.CatDashTrail:           return CatDashTrail(go);
                case VfxId.CatDashSlash:           return CatDashSlash(go);
                case VfxId.CharacterSpawnPoof:     return GenericPoof(go, new Color(0.75f, 1f, 0.75f), 20, 0.9f);
                case VfxId.CharacterDiePoof:       return GenericPoof(go, new Color(0.65f, 0.65f, 0.65f), 15, 1f);
                case VfxId.WallPlaceDust:          return GenericPoof(go, new Color(0.85f, 0.78f, 0.6f), 10, 0.7f);
                case VfxId.WallDestroyDebris:      return DestroyDebris(go, new Color(0.6f, 0.5f, 0.32f));
                case VfxId.DragonFireStart:        return DragonFireStart(go);
                case VfxId.DragonFireEnd:          return DragonFireEnd(go);
                case VfxId.DragonFireTick:         return DragonFireTick(go);

                // ── Egg ──────────────────────────────────────────────────
                case VfxId.EggHitFlash:            return EggHitFlash(go);
                case VfxId.EggCrackPieces:         return EggCrackPieces(go);
                case VfxId.EggHatchBurst:          return EggHatchBurst(go);
                case VfxId.EggCharacterReveal:     return EggCharacterReveal(go);

                // ── Card / Money / UI ────────────────────────────────────
                case VfxId.CoinGainSparkle:        return CoinGain(go);
                case VfxId.CoinSpendBurst:         return CoinSpend(go);
                case VfxId.CardPlaceDust:          return GenericPoof(go, Color.white, 8, 0.5f);
                case VfxId.HammerSparkle:          return HitSpark(go, new Color(1f, 0.7f, 0.1f));
                case VfxId.InvalidPlacementX:      return InvalidX(go);

                // ── Wave / Level ─────────────────────────────────────────
                case VfxId.WaveStartFlash:         return WaveFlash(go);
                case VfxId.LevelCompleteFireworks: return Fireworks(go);

                default:
                    Object.Destroy(go);
                    return -1f;
            }
        }

        // ─────────────────────────────────────────────────────────────────
        //  Shared helpers
        // ─────────────────────────────────────────────────────────────────

        /// <summary>
        /// Yeni bir ParticleSystem ekler, ortak varsayılanları ayarlar ve döndürür.
        /// </summary>
        private static ParticleSystem AddPS(GameObject go)
        {
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop           = false;
            main.playOnAwake    = true;
            main.stopAction     = ParticleSystemStopAction.None;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            return ps;
        }

        // ─────────────────────────────────────────────────────────────────
        //  Materyal (tek seferlik oluşturulur, tüm efektler paylaşır)
        // ─────────────────────────────────────────────────────────────────

        private static Material  _particleMat;
        private static Texture2D _circleTexture;

        /// <summary>
        /// Merkezi opak, kenarları yumuşak geçişli yuvarlak bir beyaz doku üretir.
        /// Kare partikül yerine bu kullanılınca köşeler kaybolur.
        /// </summary>
        private static Texture2D GetCircleTexture()
        {
            if (_circleTexture != null) return _circleTexture;

            const int res = 64;
            _circleTexture = new Texture2D(res, res, TextureFormat.ARGB32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode   = TextureWrapMode.Clamp,
            };

            float center = res * 0.5f;
            var pixels = new Color[res * res];

            for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++)
            {
                float dx = (x + 0.5f) - center;
                float dy = (y + 0.5f) - center;
                float t  = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / center);

                // Yumuşak kenar: merkez tam opak, dış kenar tam şeffaf
                float alpha = Mathf.Pow(1f - t, 1.6f);
                pixels[y * res + x] = new Color(1f, 1f, 1f, alpha);
            }

            _circleTexture.SetPixels(pixels);
            _circleTexture.Apply();
            return _circleTexture;
        }

        /// <summary>
        /// Mevcut render pipeline'a göre uygun particle materyali döndürür.
        /// Üzerine yuvarlak circle texture atanır — kare görünümü ortadan kalkar.
        /// Built-in RP, URP ve HDRP sırasıyla denenir.
        /// </summary>
        private static Material GetParticleMaterial()
        {
            if (_particleMat != null) return _particleMat;

            // Sırayla dene: Built-in → URP → HDRP → fallback Sprites/Default
            string[] candidates =
            {
                "Particles/Standard Unlit",
                "Universal Render Pipeline/Particles/Unlit",
                "HDRP/Unlit",
                "Sprites/Default",
                "Unlit/Transparent",
            };

            foreach (var name in candidates)
            {
                var shader = Shader.Find(name);
                if (shader != null)
                {
                    _particleMat = new Material(shader);
                    _particleMat.mainTexture = GetCircleTexture();
                    return _particleMat;
                }
            }

            // Son çare: Unity'nin gömülü Default-Particle materyali
            _particleMat = Resources.GetBuiltinResource<Material>("Default-Particle.mat");
            if (_particleMat != null)
            {
                // Built-in materyal kopyalanır ki texture değişikliği diğer materyalleri etkilemesin
                _particleMat = new Material(_particleMat)
                {
                    mainTexture = GetCircleTexture()
                };
            }
            return _particleMat;
        }

        private static void ConfigureRenderer(GameObject go, int sortOrder = BaseSortOrder)
        {
            // Global boyut çarpanı — tüm efektlere tek yerden uygulanır
            var ps = go.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                var main = ps.main;
                main.startSizeMultiplier = SizeMult;
            }

            var r = go.GetComponent<ParticleSystemRenderer>();
            if (r == null) return;

            // Shader atanmazsa Unity hata materyali (mor) gösterir — mutlaka ata
            var mat = GetParticleMaterial();
            if (mat != null) r.sharedMaterial = mat;

            r.sortingOrder    = sortOrder;
            r.minParticleSize = 0f;
            r.maxParticleSize = 2f;
        }

        /// <summary>Renk → şeffaf Gradient.</summary>
        private static Gradient FadingGradient(Color from, Color to)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(from, 0f), new GradientColorKey(to, 1f) },
                new[] { new GradientAlphaKey(from.a, 0f), new GradientAlphaKey(0f, 1f) }
            );
            return g;
        }

        private static Gradient FadingGradient(Color color)
            => FadingGradient(color, color);

        /// <summary>1 → 0 eğrisi (boyut/solma için).</summary>
        private static AnimationCurve CurveDown()
            => new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));

        /// <summary>0 → 1 → 0 çan eğrisi.</summary>
        private static AnimationCurve CurveBell()
            => new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0f));

        // ─────────────────────────────────────────────────────────────────
        //  Tower / Building
        // ─────────────────────────────────────────────────────────────────

        // Kule ateş ağzı — küçük turuncu/sarı burst
        private static float FireMuzzle(GameObject go)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
            main.startSpeed    = new ParticleSystem.MinMaxCurve(2.5f, 6f);
            main.startSize     = new ParticleSystem.MinMaxCurve(0.04f, 0.14f);
            main.startColor    = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.85f, 0.15f), new Color(1f, 0.35f, 0.05f));
            main.maxParticles  = 20;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)12) });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle     = 22f;
            sh.radius    = 0.04f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(new Color(1f, 0.9f, 0.3f));

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go);
            return 0.45f;
        }

        // Kule yükseltme — altın sparkle patlaması
        private static float UpgradeBurst(GameObject go)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime  = new ParticleSystem.MinMaxCurve(0.5f, 1.3f);
            main.startSpeed     = new ParticleSystem.MinMaxCurve(1.5f, 5f);
            main.startSize      = new ParticleSystem.MinMaxCurve(0.08f, 0.24f);
            main.startColor     = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.95f, 0.2f), new Color(1f, 0.55f, 0f));
            main.maxParticles   = 55;
            main.gravityModifier = -0.25f;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)40) });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius    = 0.3f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(new Color(1f, 1f, 0.5f), new Color(1f, 0.5f, 0f));

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go);
            return 1.6f;
        }

        // Enkaz debris — yerçekimli parçalar
        private static float DestroyDebris(GameObject go, Color color)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime   = new ParticleSystem.MinMaxCurve(0.6f, 1.5f);
            main.startSpeed      = new ParticleSystem.MinMaxCurve(1f, 4.5f);
            main.startSize       = new ParticleSystem.MinMaxCurve(0.1f, 0.32f);
            main.startColor      = new ParticleSystem.MinMaxGradient(color, color * 0.55f);
            main.maxParticles    = 30;
            main.gravityModifier = 1.6f;
            main.startRotation   = new ParticleSystem.MinMaxCurve(0f, 360f * Mathf.Deg2Rad);

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)20) });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius    = 0.22f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(color, color * 0.4f);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go);
            return 2f;
        }

        // Çarpma kıvılcımı — hızlı, küçük
        private static float HitSpark(GameObject go, Color color)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.1f, 0.28f);
            main.startSpeed    = new ParticleSystem.MinMaxCurve(3f, 9f);
            main.startSize     = new ParticleSystem.MinMaxCurve(0.03f, 0.1f);
            main.startColor    = color;
            main.maxParticles  = 15;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)10) });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius    = 0.05f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(color);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go);
            return 0.4f;
        }

        // Ok çarpışma — küçük beyaz puf
        private static float ArrowImpact(GameObject go)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
            main.startSpeed    = new ParticleSystem.MinMaxCurve(1f, 3.5f);
            main.startSize     = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
            main.startColor    = new ParticleSystem.MinMaxGradient(
                Color.white, new Color(0.95f, 0.95f, 0.75f));
            main.maxParticles  = 15;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)12) });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius    = 0.1f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(Color.white);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go);
            return 0.65f;
        }

        // ─────────────────────────────────────────────────────────────────
        //  Enemy
        // ─────────────────────────────────────────────────────────────────

        // Yürüyüş tozu — küçük bej, düz yayılım (sortOrder=2 → enemy (3) arkasında kalır)
        private static float WalkDust(GameObject go)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            main.startSpeed    = new ParticleSystem.MinMaxCurve(0.2f, 0.9f);
            main.startSize     = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
            main.startColor    = new ParticleSystem.MinMaxGradient(
                new Color(0.8f, 0.75f, 0.6f, 0.7f),
                new Color(0.62f, 0.57f, 0.45f, 0.4f));
            main.maxParticles  = 6;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)4) });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius    = 0.1f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(new Color(0.8f, 0.75f, 0.6f, 0.7f));

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveBell());

            ConfigureRenderer(go, 2);   // enemy sortOrder=3 → toz arkada kalır
            return 0.65f;
        }

        // Ölüm bulutu — büyük renkli patlama
        private static float DeathPoof(GameObject go, Color color)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime   = new ParticleSystem.MinMaxCurve(0.4f, 0.95f);
            main.startSpeed      = new ParticleSystem.MinMaxCurve(1f, 4.5f);
            main.startSize       = new ParticleSystem.MinMaxCurve(0.1f, 0.38f);
            main.startColor      = new ParticleSystem.MinMaxGradient(color, color * 0.45f);
            main.maxParticles    = 35;
            main.gravityModifier = 0.4f;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)28) });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius    = 0.18f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(color);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go);
            return 1.3f;
        }

        // Spawn dumanı — mor, yükselen
        private static float SpawnSmoke(GameObject go)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime   = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startSpeed      = new ParticleSystem.MinMaxCurve(0.5f, 2f);
            main.startSize       = new ParticleSystem.MinMaxCurve(0.15f, 0.42f);
            main.startColor      = new ParticleSystem.MinMaxGradient(
                new Color(0.62f, 0.22f, 0.85f, 0.9f),
                new Color(0.38f, 0.1f, 0.62f, 0.7f));
            main.maxParticles    = 22;
            main.gravityModifier = -0.6f;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)16) });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius    = 0.2f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(new Color(0.62f, 0.22f, 0.85f), new Color(0.28f, 0.08f, 0.4f, 0f));

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveBell());

            ConfigureRenderer(go);
            return 1.3f;
        }

        // Düşman ateş namlusu — küçük turuncu flash
        private static float ShootMuzzle(GameObject go)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.startSpeed    = new ParticleSystem.MinMaxCurve(3f, 8f);
            main.startSize     = new ParticleSystem.MinMaxCurve(0.03f, 0.1f);
            main.startColor    = new Color(1f, 0.52f, 0.1f);
            main.maxParticles  = 12;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)8) });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle     = 14f;
            sh.radius    = 0.02f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(new Color(1f, 0.8f, 0.3f));

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go);
            return 0.35f;
        }

        // ─────────────────────────────────────────────────────────────────
        //  Character / Combat
        // ─────────────────────────────────────────────────────────────────

        // Tavşan zıplama izi — beyaz/cyan sparkle
        private static float JumpTrail(GameObject go)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime   = new ParticleSystem.MinMaxCurve(0.2f, 0.55f);
            main.startSpeed      = new ParticleSystem.MinMaxCurve(0.4f, 2f);
            main.startSize       = new ParticleSystem.MinMaxCurve(0.05f, 0.15f);
            main.startColor      = new ParticleSystem.MinMaxGradient(Color.white, new Color(0.4f, 0.85f, 1f));
            main.maxParticles    = 18;
            main.gravityModifier = -0.18f;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)12) });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius    = 0.12f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(new Color(0.8f, 1f, 1f));

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go);
            return 0.75f;
        }

        // İniş darbesi — dışa yayılan halka
        private static float LandImpact(GameObject go, Color color)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.48f);
            main.startSpeed    = new ParticleSystem.MinMaxCurve(2.5f, 6f);
            main.startSize     = new ParticleSystem.MinMaxCurve(0.07f, 0.22f);
            main.startColor    = color;
            main.maxParticles  = 22;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)20) });

            var sh = ps.shape;
            sh.enabled          = true;
            sh.shapeType        = ParticleSystemShapeType.Circle;
            sh.radius           = 0.05f;
            sh.radiusThickness  = 0f;      // sadece dış kenar

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(color);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go);
            return 0.6f;
        }

        // Tavşan hasar darbesi — sarı/yeşil nabız halkası
        private static float TickPulse(GameObject go)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.65f);
            main.startSpeed    = new ParticleSystem.MinMaxCurve(1f, 3.5f);
            main.startSize     = new ParticleSystem.MinMaxCurve(0.07f, 0.2f);
            main.startColor    = new ParticleSystem.MinMaxGradient(
                new Color(0.8f, 1f, 0.2f), new Color(1f, 0.82f, 0f));
            main.maxParticles  = 25;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)18) });

            var sh = ps.shape;
            sh.enabled          = true;
            sh.shapeType        = ParticleSystemShapeType.Circle;
            sh.radius           = 0.32f;
            sh.radiusThickness  = 0.1f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(new Color(0.9f, 1f, 0.4f));

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go);
            return 0.85f;
        }

        // Kedi dash izi — mor/mavi şerit
        private static float CatDashTrail(GameObject go)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
            main.startSpeed    = new ParticleSystem.MinMaxCurve(0.3f, 1.8f);
            main.startSize     = new ParticleSystem.MinMaxCurve(0.06f, 0.22f);
            main.startColor    = new ParticleSystem.MinMaxGradient(
                new Color(0.72f, 0.3f, 1f), new Color(0.38f, 0.1f, 0.9f));
            main.maxParticles  = 22;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)16) });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale     = new Vector3(0.55f, 0.18f, 0.01f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(new Color(0.8f, 0.4f, 1f));

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go);
            return 0.55f;
        }

        // Kedi dash kesiği — mor kıvılcımlar
        private static float CatDashSlash(GameObject go)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
            main.startSpeed    = new ParticleSystem.MinMaxCurve(3f, 9f);
            main.startSize     = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
            main.startColor    = new ParticleSystem.MinMaxGradient(
                new Color(0.95f, 0.55f, 1f), new Color(0.5f, 0.1f, 1f));
            main.maxParticles  = 22;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)18) });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius    = 0.12f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(new Color(1f, 0.6f, 1f));

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go);
            return 0.65f;
        }

        // Genel puf (spawn, die, wall, card)
        private static float GenericPoof(GameObject go, Color color, int count, float lifetime)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.85f);
            main.startSpeed    = new ParticleSystem.MinMaxCurve(0.5f, 3f);
            main.startSize     = new ParticleSystem.MinMaxCurve(0.07f, 0.26f);
            main.startColor    = color;
            main.maxParticles  = count + 5;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius    = 0.2f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(color);

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go);
            return lifetime;
        }

        // ─────────────────────────────────────────────────────────────────
        //  Dragon
        // ─────────────────────────────────────────────────────────────────

        // Alev tutuşması — büyük turuncu/sarı burst
        private static float DragonFireStart(GameObject go)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime   = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
            main.startSpeed      = new ParticleSystem.MinMaxCurve(2f, 6f);
            main.startSize       = new ParticleSystem.MinMaxCurve(0.18f, 0.55f);
            main.startColor      = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.9f, 0.1f), new Color(1f, 0.3f, 0f));
            main.gravityModifier = -0.4f;
            main.maxParticles    = 55;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)40) });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius    = 0.3f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(new Color(1f, 0.85f, 0.15f), new Color(1f, 0.1f, 0f, 0f));

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go, BaseSortOrder + 5);
            return 1.0f;
        }

        // Alev sönerken duman — gri/koyu, yukarı yükselen
        private static float DragonFireEnd(GameObject go)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime   = new ParticleSystem.MinMaxCurve(0.5f, 1.2f);
            main.startSpeed      = new ParticleSystem.MinMaxCurve(0.4f, 1.8f);
            main.startSize       = new ParticleSystem.MinMaxCurve(0.2f, 0.55f);
            main.startColor      = new ParticleSystem.MinMaxGradient(
                new Color(0.55f, 0.55f, 0.55f, 0.9f),
                new Color(0.25f, 0.25f, 0.25f, 0.7f));
            main.gravityModifier = -0.5f;
            main.maxParticles    = 35;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)25) });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius    = 0.4f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(new Color(0.5f, 0.5f, 0.5f, 0.8f));

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveBell());

            ConfigureRenderer(go);
            return 1.4f;
        }

        // Hasar tick kıvılcımı — küçük kor kıvılcımları
        private static float DragonFireTick(GameObject go)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
            main.startSpeed    = new ParticleSystem.MinMaxCurve(1.5f, 5f);
            main.startSize     = new ParticleSystem.MinMaxCurve(0.04f, 0.14f);
            main.startColor    = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.85f, 0.1f), new Color(1f, 0.25f, 0f));
            main.gravityModifier = -0.15f;
            main.maxParticles  = 18;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)12) });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius    = 0.2f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(new Color(1f, 0.7f, 0.1f));

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go, BaseSortOrder + 3);
            return 0.55f;
        }

        // ─────────────────────────────────────────────────────────────────
        //  Egg
        // ─────────────────────────────────────────────────────────────────

        // Yumurtaya çarpma — beyaz flash kıvılcımları
        private static float EggHitFlash(GameObject go)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.38f);
            main.startSpeed    = new ParticleSystem.MinMaxCurve(1.5f, 5f);
            main.startSize     = new ParticleSystem.MinMaxCurve(0.06f, 0.2f);
            main.startColor    = Color.white;
            main.maxParticles  = 22;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)16) });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius    = 0.22f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(Color.white, new Color(1f, 0.8f, 0.8f, 0f));

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go, BaseSortOrder + 5);
            return 0.55f;
        }

        // Yumurta çatlak parçaları — beyaz/gri kabuk kırıkları
        private static float EggCrackPieces(GameObject go)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime   = new ParticleSystem.MinMaxCurve(0.4f, 1f);
            main.startSpeed      = new ParticleSystem.MinMaxCurve(1.5f, 5.5f);
            main.startSize       = new ParticleSystem.MinMaxCurve(0.08f, 0.28f);
            main.startColor      = new ParticleSystem.MinMaxGradient(Color.white, new Color(0.82f, 0.82f, 0.82f));
            main.maxParticles    = 22;
            main.gravityModifier = 1.2f;
            main.startRotation   = new ParticleSystem.MinMaxCurve(0f, 360f * Mathf.Deg2Rad);

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)14) });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius    = 0.22f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(Color.white, new Color(0.88f, 0.88f, 0.88f, 0f));

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go, BaseSortOrder + 8);
            return 1.4f;
        }

        // Yumurta çatlama patlaması — büyük renkli
        private static float EggHatchBurst(GameObject go)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime   = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
            main.startSpeed      = new ParticleSystem.MinMaxCurve(2f, 8f);
            main.startSize       = new ParticleSystem.MinMaxCurve(0.1f, 0.42f);
            main.startColor      = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.92f, 0.2f), new Color(0.45f, 0.75f, 1f));
            main.maxParticles    = 65;
            main.gravityModifier = -0.18f;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)50) });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius    = 0.35f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            // Alpha-only fade: startColor'u koruyarak sadece saydamlaştır
            var alphaGrad = new Gradient();
            alphaGrad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.65f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = alphaGrad;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go, BaseSortOrder + 15);
            return 2.2f;
        }

        // Yumurta karakter reveal — altın sparkle yağmuru
        private static float EggCharacterReveal(GameObject go)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.loop            = false;
            main.duration        = 1.6f;
            main.startLifetime   = new ParticleSystem.MinMaxCurve(0.5f, 1.6f);
            main.startSpeed      = new ParticleSystem.MinMaxCurve(0.5f, 3.5f);
            main.startSize       = new ParticleSystem.MinMaxCurve(0.06f, 0.22f);
            main.startColor      = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.95f, 0.3f), new Color(1f, 0.68f, 0f));
            main.maxParticles    = 70;
            main.gravityModifier = -0.28f;

            var em = ps.emission;
            em.rateOverTime = 18f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)25) });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius    = 0.45f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(new Color(1f, 1f, 0.5f), new Color(1f, 0.78f, 0f, 0f));

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go, BaseSortOrder + 15);
            return 2.8f;
        }

        // ─────────────────────────────────────────────────────────────────
        //  Card / Money / UI
        // ─────────────────────────────────────────────────────────────────

        // Para kazanma — altın sparkle yukarı
        private static float CoinGain(GameObject go)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime   = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startSpeed      = new ParticleSystem.MinMaxCurve(0.5f, 2.8f);
            main.startSize       = new ParticleSystem.MinMaxCurve(0.06f, 0.2f);
            main.startColor      = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.92f, 0.1f), new Color(1f, 0.58f, 0f));
            main.maxParticles    = 22;
            main.gravityModifier = -0.5f;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)16) });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius    = 0.12f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(new Color(1f, 1f, 0.35f));

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go);
            return 1.3f;
        }

        // Para harcama — dışa yayılan altın burst
        private static float CoinSpend(GameObject go)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.7f);
            main.startSpeed    = new ParticleSystem.MinMaxCurve(1.5f, 5f);
            main.startSize     = new ParticleSystem.MinMaxCurve(0.06f, 0.18f);
            main.startColor    = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.88f, 0.1f), new Color(1f, 0.55f, 0f));
            main.maxParticles  = 25;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)20) });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius    = 0.08f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(new Color(1f, 1f, 0.3f));

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go);
            return 0.9f;
        }

        // Geçersiz yerleşim — kırmızı patlama
        private static float InvalidX(GameObject go)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
            main.startSpeed    = new ParticleSystem.MinMaxCurve(2.5f, 6.5f);
            main.startSize     = new ParticleSystem.MinMaxCurve(0.06f, 0.2f);
            main.startColor    = new Color(1f, 0.1f, 0.1f);
            main.maxParticles  = 22;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)16) });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius    = 0.1f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(new Color(1f, 0.22f, 0.22f));

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go);
            return 0.65f;
        }

        // ─────────────────────────────────────────────────────────────────
        //  Wave / Level
        // ─────────────────────────────────────────────────────────────────

        // Wave başlangıç flash — mavi/beyaz dışa yayılma
        private static float WaveFlash(GameObject go)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.75f);
            main.startSpeed    = new ParticleSystem.MinMaxCurve(4f, 9f);
            main.startSize     = new ParticleSystem.MinMaxCurve(0.1f, 0.32f);
            main.startColor    = new ParticleSystem.MinMaxGradient(Color.white, new Color(0.4f, 0.72f, 1f));
            main.maxParticles  = 45;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)38) });

            var sh = ps.shape;
            sh.enabled          = true;
            sh.shapeType        = ParticleSystemShapeType.Circle;
            sh.radius           = 0.6f;
            sh.radiusThickness  = 0.1f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color   = FadingGradient(new Color(0.8f, 0.92f, 1f));

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go, BaseSortOrder + 10);
            return 1.1f;
        }

        // Level tamamlama havai fişek — çok renkli
        private static float Fireworks(GameObject go)
        {
            var ps   = AddPS(go);
            var main = ps.main;
            main.loop            = false;
            main.duration        = 2.2f;
            main.startLifetime   = new ParticleSystem.MinMaxCurve(0.6f, 2f);
            main.startSpeed      = new ParticleSystem.MinMaxCurve(2f, 9f);
            main.startSize       = new ParticleSystem.MinMaxCurve(0.09f, 0.35f);
            main.maxParticles    = 120;
            main.gravityModifier = 0.25f;

            // Her partiküle gökkuşağı renklerinden rastgele bir renk ver
            var rainbow = new Gradient();
            rainbow.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(new Color(1f, 0.2f, 0.2f), 0f),
                    new GradientColorKey(new Color(1f, 0.85f, 0.1f), 0.18f),
                    new GradientColorKey(new Color(0.2f, 1f, 0.35f), 0.36f),
                    new GradientColorKey(new Color(0.2f, 0.75f, 1f), 0.54f),
                    new GradientColorKey(new Color(0.65f, 0.2f, 1f), 0.72f),
                    new GradientColorKey(new Color(1f, 0.3f, 0.85f), 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 1f)
                }
            );
            var mg = new ParticleSystem.MinMaxGradient(rainbow);
            mg.mode      = ParticleSystemGradientMode.RandomColor;
            main.startColor = mg;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[]
            {
                new ParticleSystem.Burst(0f,   (short)35),
                new ParticleSystem.Burst(0.55f, (short)25),
                new ParticleSystem.Burst(1.1f,  (short)30),
                new ParticleSystem.Burst(1.7f,  (short)20),
            });

            var sh = ps.shape;
            sh.enabled   = true;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius    = 0.6f;

            // Alpha-only fade: renkleri koruyarak yalnızca saydamlaştır
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var alphaOnly = new Gradient();
            alphaOnly.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.65f), new GradientAlphaKey(0f, 1f) }
            );
            col.color = alphaOnly;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size    = new ParticleSystem.MinMaxCurve(1f, CurveDown());

            ConfigureRenderer(go, BaseSortOrder + 25);
            return 4f;
        }
    }
}
