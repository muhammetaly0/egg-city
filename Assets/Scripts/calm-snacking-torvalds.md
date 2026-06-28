# YUMURTA SAVUNMASI (EGG DEFENSE) - GAME JAM DESIGN DOCUMENT

## CONTEXT
36 saatlik bir game jam etkinliğinde "Doğuş" temasına uygun bir tower defense oyunu geliştiriyoruz. 4 kişilik bir ekip Unity ile 2D pixel art stili bir oyun yapacak. 

**Oyun Konsepti**: Merkezdeki kuluçkadaki yumurtayı sağ-sol iki lane'den gelen düşmanlardan koruma. Her level bittiğinde (5 wave) yumurta çatılıp yeni karakter doğuyor. 4 level, 4 farklı karakter unlock. Her karakter kendine has saldırı mekanikli (Tavşan: alan saldırısı, Kedi: line dash, vs.). Karakterler **troop değil**, bina gibi position-based, saldırı sonrası sıfırlanıyor. "Doğuş" teması = her level yeni hayat/güç.

---

## CORE GAME DESIGN

### Temel Mekanik
- **Merkez**: Yumurta (kuluçkada, savunulması gereken)
- **İki Lane**: Sağ ve sol yollardan düşmanlar ilerliyor
- **Yapı Sistemi**: Lane'in DIŞINA (sağ taraf + sol taraf) binalar yerleştir
  - Sol dış: Sol lane'i koruyor
  - Sağ dış: Sağ lane'i koruyor
- **Bina Davranışı**: Kendiliğinden yakın düşmanları saldırır (içi NPC savunucular var)
- **Karakter Yerleşimi**: Aynı şekilde lane dışında (para ile seçerek)
- **Meta-Loop**: 
  - Wave 5 → Yumurta çatılıyor → Tavşan doğuyor
  - Wave 10 → Kedi doğuyor
  - Her yeni karakter bina gibi dış alanlara yerleştirilebilir

### Yenilme Koşulu
- Yumurta çevresinde zırh duvarları (5-10 can)
- Duvarlara vuruş sayılabiliyor
- Duvarlar kırılırsa → Game Over

### Harita Layout
```
SOL DIŞARI       SOL LANE        MERKEZ         SAĞ LANE       SAĞ DIŞARI
[BINALAR]     ←─────────────→    [D] [D]    ←─────────────→    [BINALAR]
[KARİ 1]            [Düşman]    [YUMURTA]  [Düşman]             [KARİ 2]
[KARİ 3]            [Düşman]     [D] [D]                        [KARİ 4]
  ...                  ...     [DEF] [DEF]                        ...
                                 [Zırh]
                              [Sabit Kaleler]

Öğeler:
- Düşmanlar: Lane'de soldan sağa akıyor (2 path)
- Binalar/Karakterler: Lane dışında (sağ + sol taraf)
- Sabit Defenslar: Yumurtanın ÇEVRESINDE (daima orada)
  - 4 kule (üst, alt, sağ, sol)
  - Otomatik ateş (cooldown tabanlı)
  - Temel/basic saldırı
- Yumurta: Merkez (sabit, korunması gereken)
```

### Zafer Koşulu (4-Level Progressive)

**Her Leveli Kazanmak:**
- 5 wave bitir
- Yumurta çatlayınca → **Level VICTORY!**
- Yeni karakter unlock
- Next level başla (daha zor düşmanlar)

**Sistem Loop:**
```
LEVEL 1 (Waves 1-5):
  ├─ Başlangıç: Bina yapısı + NPC savunucuları (karakter YOK)
  ├─ Wave 1-5: Sadece savunma
  └─ Wave 5: Yumurta çatlar → TAVŞAN DOĞDU!
     ↓ LEVEL 1 VICTORY
     
LEVEL 2 (Waves 6-10):
  ├─ Başlangıç: Para 200 + Tavşan seçeneği
  ├─ Tavşan kullanıp savun
  └─ Wave 5: Yumurta çatlar → KED İ DOĞDU!
     ↓ LEVEL 2 VICTORY
     
LEVEL 3 (Waves 11-15):
  ├─ Başlangıç: Para 250 + Tavşan + Kedi seçeneği
  ├─ Kombinasyon strateji
  └─ Wave 5: Yumurta çatlar → [KARAKTER 3] DOĞDU!
     ↓ LEVEL 3 VICTORY
     
LEVEL 4 (Waves 16-20):
  ├─ Başlangıç: Para 300 + 3 karakter seçeneği
  ├─ Max combo potansiyel
  └─ Wave 5: Yumurta çatlar → [KARAKTER 4] DOĞDU!
     ↓ GAME COMPLETE!
```

**Karakter Reset Mekanik:**
- Her karakter saldırı yapar
- Saldırı sonrası → **Cooldown** (sıfırlanıyor)
- Cooldown bitince → Yeniden saldırı
- Troop gibi ilerlemiyorlar (statik position)

---

## GAME FLOW (4 LEVEL)

```
MENU
  ↓
LEVEL 1 START
├─ SETUP: Bina yapısı (karaktersiz)
├─ WAVES 1-5: Düşmanlardan savun
├─ WAVE 5 HATCH: Tavşan doğdu! ✓
└─ LEVEL 1 VICTORY SCREEN
  ↓
LEVEL 2 START (Düşmanlar +20% güçlü)
├─ SETUP: Para 200 + Tavşan seçenek
├─ WAVES 6-10: Tavşan + bina
├─ WAVE 5 HATCH: Kedi doğdu! ✓
└─ LEVEL 2 VICTORY SCREEN
  ↓
LEVEL 3 START (Düşmanlar +40% güçlü)
├─ SETUP: Para 250 + Tavşan + Kedi seçenek
├─ WAVES 11-15: Kombinasyon strateji
├─ WAVE 5 HATCH: [Karakter 3] doğdu! ✓
└─ LEVEL 3 VICTORY SCREEN
  ↓
LEVEL 4 START (Düşmanlar +60% güçlü)
├─ SETUP: Para 300 + 3 karakter seçenek
├─ WAVES 16-20: Max combo
├─ WAVE 5 HATCH: [Karakter 4] doğdu! ✓
└─ GAME COMPLETE! 🎉
```

**Level Tamamlama:**
- Her level = 5 wave
- Yumurta çatlarsa → Level pass + karakterı unlock
- Level switch → Düşmanlar daha güçlü, para artıyor
- Toplam: 20 wave (4 level × 5 wave)

**Ekonomi (Per-Level Reset)**:

| Level | Başlangıç Para | Tavşan | Kedi | Karakter 3 | Karakter 4 | Max Birim |
|---|---|---|---|---|---|---|
| 1 | 150 (bina) | - | - | - | - | 12 |
| 2 | 200 | 100 | - | - | - | 12 |
| 3 | 250 | 100 | 120 | 130 | - | 12 |
| 4 | 300 | 100 | 120 | 130 | 150 | 12 |

**Para Sistemi**:
- Her level başında **para sıfırlanıyor** (yeni banka)
- Wave kazanç: 50 base + 10-25 per düşman
- Karakterler para ile seçilir
- **Strateji**: Sınırlı para → bilinçli seçim gerekli

**Zorluk Progression**:
- Level 1 → Level 2: Düşmanlar +20% can, -10% interval, +10% hız
- Level 2 → Level 3: +40% cumulative
- Level 3 → Level 4: +60% cumulative

---

## KARAKTERLER (4 toplam - Her Level 1 Karakter Unlock)

### Level 1 - Tavşan (Rabbit) UNLOCK
- **Tip**: Alan saldırısı (AoE)
- **Mekanik**: Saldırı sonrası reset (cooldown) + yeniden saldırı
- **Damage**: 25 (cone saldırısı, yakındaki tüm düşmanlar)
- **Range**: 100px (fan-shaped)
- **Cooldown**: 1.5s (saldırı → reset → yeniden saldırı)
- **Maliyet**: 100 para
- **Konumu**: Lane DIŞINDA (sol veya sağ taraf) - lane'e bakıyor
- **Animasyon**: Attack → Reset pose
- **Özellik**: Tek lane'i korur, lancenın dışından saldırır

### Level 2 - Kedi (Cat) UNLOCK
- **Tip**: Çizgisel dash (Match 3 Line Power-Up)
- **Mekanik**: Soldan sağa sprint → 2 lane'i temizle → sıfırlan
- **Damage**: 50 (tüm çizgi üzerindeki düşmanlar)
- **Range**: Soldan sağa (~300px)
- **Cooldown**: 2.0s (dash → return → reset)
- **Maliyet**: 120 para
- **Konumu**: Lane DIŞINDA, merkez üstü (her iki lane'i görüyor)
- **Animasyon**: Crouch → Dash → Land
- **Özellik**: Her iki lane aynı anda, stratejik zamanlamaya bağlı

### Level 3 - [Karakter 3] UNLOCK
- **Placeholder**: Tasarlanacak
- **Örnek**: Kuş/Sıçan/Tilki?
- **Mekanik**: [Kendine has saldırı + reset]
- **Maliyet**: 130 para

### Level 4 - [Karakter 4] UNLOCK
- **Placeholder**: Tasarlanacak
- **Örnek**: Köpek/Ayı/vb?
- **Mekanik**: [Kendine has saldırı + reset]
- **Maliyet**: 150 para

---

## SABİT DEFENSE KULELERI (Her Levelde)

**Tüm Levellerde Daima Aktif:**
```
Yumurtanın çevresine 4 tower:
  [D] [D]
  [Y] [Y]    Y = Yumurta
  [D] [D]
```

**Defense Tower Özellikleri:**
- **Tip**: Basic tower (oyuncu seçemiyor, sabit)
- **Damage**: 15 (single-target)
- **Range**: 80px (medium)
- **Fire Rate**: 0.3s (çok hızlı, sürekli)
- **Cooldown**: Yok (basic, loop ateş)
- **Maliyet**: Bedava (baştan)
- **Özellik**: 
  - Minimum guarantee defense
  - Gören her düşmanı atar
  - Oyuncu upgrade edemiyor
  - Harita öğesi (bina değil)

**Strateji Katmanı:**
- Sabit defenslar: Temel koruma (baseline)
- Oyuncu binalar/karakterler: Ekstra güç (combo)
- İkisi beraber: Defense in depth (başarılı savunma)

---

## DÜŞMAN TİPLERİ (3 tip)

| Tip | Can | Hız | Armor | Ödül | Spawn% |
|---|---|---|---|---|---|
| Walker (Yürüyici) | 20 | 1.5 | None | 15 | 60% |
| Flyer (Uçan) | 20 | 2.5 | None | 20 | 30% |
| Armored (Zırhsuz) | 60 | 1.0 | 50% reduce | 35 | 10% |

**Wave Progression (4 LEVEL × 5 WAVE)**:

LEVEL 1 (Waves 1-5) - Öğren:
- Wave 1: 2-3 Walker (çok kolay, tutorial)
- Wave 2: 3-4 Walker (kolay)
- Wave 3: 4-5 Walker + 1 Flyer (normal)
- Wave 4: 5-6 Walker + 2 Flyer (biraz zor)
- Wave 5: 6 Walker + 3 Flyer (final, hatch)

LEVEL 2 (Waves 6-10) - Tavşan Sistemi:
- Wave 1: 7 Walker + 2 Flyer (+20% güçlü)
- Wave 2: 6 Walker + 3 Flyer (ortasında Tavşan yardım ediyor)
- Wave 3: 5 Walker + 4 Flyer + 1 Armored
- Wave 4: 6 Walker + 5 Flyer + 2 Armored
- Wave 5: 7 Walker + 4 Flyer + 3 Armored (hatch)

LEVEL 3 (Waves 11-15) - Kombinasyon:
- Wave 1: 8 Walker + 3 Flyer + 2 Armored (+40% güçlü)
- Wave 2: 7 Walker + 4 Flyer + 2 Armored
- Wave 3: 6 Walker + 5 Flyer + 3 Armored
- Wave 4: 7 Walker + 6 Flyer + 4 Armored
- Wave 5: 8 Walker + 5 Flyer + 5 Armored (hatch)

LEVEL 4 (Waves 16-20) - EKSTREM:
- Wave 1: 10 Walker + 4 Flyer + 3 Armored (+60% güçlü)
- Wave 2: 9 Walker + 5 Flyer + 3 Armored
- Wave 3: 8 Walker + 6 Flyer + 4 Armored
- Wave 4: 9 Walker + 7 Flyer + 5 Armored
- Wave 5: 10 Walker + 6 Flyer + 6 Armored (final hatch!)

---

## TEKNİK MİMAR

### Dosya Yapısı
```
Assets/
├── Scripts/
│   ├── Core/ (GameManager, WaveManager, EconomyManager, HatchSystem)
│   ├── Entities/ (Building, Rabbit, Cat, Troop, TroopWalker/Flyer/Armored, Projectile)
│   ├── UI/ (HUDManager, BuildingPanel, GameOverScreen, MenuManager)
│   ├── Systems/ (CollisionSystem, SpawnManager, ParticleManager, AudioManager)
│   └── Utilities/ (EventBus, ObjectPool, Constants)
├── Scenes/ (Menu, Gameplay, GameOver)
├── Prefabs/ (Buildings/, Troops/, VFX/, Projectiles/)
├── Sprites/ (Egg/, Buildings/, Troops/, UI/, VFX/)
├── Audio/ (Music/, SFX/)
└── Resources/ (Config.json)
```

### Core Managers
**GameManager.cs**:
- Singleton, game state yönetimi
- WaveManager, EconomyManager event binding
- Health (zırh) sistemi
- Game Over tetikleme

**WaveManager.cs**:
- SpawnManager ile düşman spawn
- Wave duration & break phase
- Kalan düşmanlardan zırha hasar

**EconomyManager.cs**:
- Para tracking
- Harcama validation
- Money events

**HatchSystem.cs**:
- Wave 5, 10 triggers
- Character unlock animation
- SaveData update

### Entity Sistemi
- `Building` (abstract): Health, Position, Attack()
  - `Rabbit`: FindNearestEnemy(), FireProjectile() [Player placed]
  - `Cat`: DashAttack(), ClearBothLanes() [Player placed]
  - `DefenseTower`: BasicAttack() [Fixed, auto-spawned] ← YENİ
- `Troop` (abstract): Health, moveSpeed, pathfinding
  - `TroopWalker`, `TroopFlyer`, `TroopArmored`
- `Egg`: Health (zırh), Hatch() trigger

---

## ASSET LİSTESİ

### Pixel Art (32x32px base)
**Yumurta**:
- Idle (1 frame)
- Hatching (4 frame anim, 0.5s)
- Hatched (1 frame)

**Binalar**:
- Rabbit: Idle, Fire, Hit (her 32x32)
- Cat: Crouch (hazırlanma), Dash (saldırı), Land (iniş) (her 32x32)

**Düşmanlar**:
- Walker (4 frame walk anim)
- Flyer (4 frame fly anim)
- Armored (4 frame + zırh overlay)

**UI**:
- Buttons, panels, icons, fonts

**VFX**:
- Impact (4 frame)
- Particle (8x8)
- Dissolve (4 frame)

**Toplam**: ~25-30 sprite (manageable)

### Ses
- Music: 2-3 min loop, 8-bit chiptune
- SFX: Attack, Death, Hatch, GameOver, UIClick (6-8 dosya)

---

## EKIP GÖREV DAĞILIMI

**Programmer 1** (Core + Wave):
- GameManager, WaveManager, EconomyManager, HatchSystem
- CollisionSystem, Damage, Building base class

**Programmer 2** (Entities):
- Rabbit & Cat (Building subclass)
- Troop AI, PathFinding, Projectile
- Armor system

**Artist**:
- Tüm sprites + animations
- VFX

**Audio/UI**:
- UI scenes (Menu, HUD, GameOver)
- EventBus binding
- AudioManager + SFX/Music integration

---

## 36 SAAT SPRINT

### Saat 0-6: Foundation
- [ ] Project setup, GameManager, WaveManager, basic sprites
- [ ] Menu scene, Gameplay canvas
- [ ] SpawnManager, EconomyManager working
- **Gate**: Can we spawn enemies and place buildings?

### Saat 6-18: Core Gameplay
- [ ] Collision + Damage system
- [ ] Building.Attack() + Troop.Move()
- [ ] Money flow (kill → gain)
- [ ] Game Over condition
- [ ] Animations + VFX (basic)
- **Gate**: Can we play 5 waves?

### Saat 18-30: Meta + Polish
- [ ] HatchSystem (Wave 5 Rabbit, Wave 10 Cat)
- [ ] SaveData (character unlocks)
- [ ] Balancing (enemy stats, difficulty curve)
- [ ] Music + SFX integration
- **Gate**: Can we hatch and use Cat?

### Saat 30-36: Testing
- [ ] Bug fixes, performance check
- [ ] Full playthroughs
- [ ] Final balance tweaks
- [ ] Build & deploy

---

## MVP vs Nice-to-Have

**MVP (MUST)**:
- 2-lane TD + yumurta zırh
- Bina yerleştirme & auto-attack
- 1 karakter (Rabbit)
- 2 düşman tipi (Walker, Flyer)
- 5 wave + Game Over
- Menu + HUD

**Nice-to-Have** (zaman kalırsa):
- 2. karakter (Cat) + meta
- Armored düşmanlar
- 10-20 wave
- Music + SFX suite
- Particle effects

---

## BAŞLA KONTROL LİSTESİ (4-LEVEL FULL)

**SAAT 0-6: Foundation (Level 1)**
1. Unity setup, folder structure, GameManager + LevelManager
2. Gameplay scene (2-lane board + merkez egg area)
3. SpawnManager (Wave 1-5 config)
4. DefenseTower placement (4 kuleleri merkez çevresine spawn et)
5. DefenseTower AI (continuous fire, auto-targeting)
6. Bina placement system (left/right zones)
7. Para tracking (150 başlangıç)
8. **Gate**: Level 1 playable, Wave 1-5 testable, defense towers working ✓

**SAAT 6-12: Level 1 Complete**
7. Bina NPC savunucuları AI
8. Zırh mekanik (yumurta damage)
9. Wave 5 hatch trigger
10. Tavşan prefab (cooldown sistemi)
11. Level 1 Victory screen
12. **Gate**: Level 1 fully playable ✓

**SAAT 12-18: Level 2 Complete**
13. LevelManager (level switching)
14. Level 2 setup (Wave 6-10)
15. Tavşan + bina kombinasyon
16. Kedi prefab (dash mekanik)
17. Kedi animation (crouch → dash → land)
18. **Gate**: Level 2 fully playable ✓

**SAAT 18-24: Levels 3-4 Scaffold**
19. Level 3 + Level 4 wave configs
20. Karakter 3 + Karakter 4 placeholder
21. Difficulty scaling per-level
22. Level victory animations
23. **Gate**: All 4 levels playable ✓

**SAAT 24-30: Polish**
24. Hatch animations (yumurta çatlama)
25. Character reset VFX
26. UI polish (level display, para)
27. Sounds (tentative SFX)
28. **Gate**: Game ready to submit

**SAAT 30-36: Testing & Balancing**
29. Full playthrough (Level 1-4)
30. Bug fixes, performance
31. Difficulty balance (zorluk ayarı)
32. Final polish
33. **Gate**: Build test & deploy ✓

---

## GAME LOOP ÖZETİ (FINAL)

```
GAME START
  ↓
LEVEL 1 START
  ├─ Scene: Gameplay (2-lane, DefenseTowers spawn)
  ├─ Para: 150
  ├─ Available: Sadece bina (no character)
  ├─ WAVES 1-5:
  │  ├─ Wave tick: DefenseTower + Bina auto-fire
  │  └─ Difficulty: +20% per wave
  ├─ WAVE 5 END: Yumurta çatlar → TAVŞAN UNLOCK ✓
  └─ LEVEL VICTORY SCREEN
  
LEVEL 2 START
  ├─ Para: 200 (reset)
  ├─ Available: Tavşan (100) + Bina
  ├─ WAVES 6-10:
  │  ├─ DefenseTower + Tavşan (AoE) + Bina
  │  └─ Difficulty: +40% cumulative
  ├─ WAVE 5 END: Yumurta çatlar → KED İ UNLOCK ✓
  └─ LEVEL VICTORY SCREEN

LEVEL 3 START
  ├─ Para: 250 (reset)
  ├─ Available: Tavşan + Kedi + Bina
  ├─ WAVES 11-15:
  │  ├─ DefenseTower + 3-layer defense combo
  │  └─ Difficulty: +60% cumulative
  ├─ WAVE 5 END: Yumurta çatlar → KARİ 3 UNLOCK ✓
  └─ LEVEL VICTORY SCREEN

LEVEL 4 START (FINAL)
  ├─ Para: 300 (reset)
  ├─ Available: Tavşan + Kedi + Karakter 3 + Bina
  ├─ WAVES 16-20:
  │  ├─ Max strategy potential
  │  └─ Difficulty: EKSTREM
  ├─ WAVE 5 END: Yumurta çatlar → KARİ 4 UNLOCK ✓
  └─ GAME COMPLETE! 🎉
```

## KRİTİK DOSYALAR

- `Assets/Scripts/Core/GameManager.cs` (Singleton, level control)
- `Assets/Scripts/Core/WaveManager.cs` (Spawn + completion)
- `Assets/Scripts/Entities/Building.cs` (Abstract base)
- `Assets/Scripts/Entities/DefenseTower.cs` (Fixed towers - YENİ)
- `Assets/Scripts/Entities/Rabbit.cs` (AoE character)
- `Assets/Scripts/Entities/Cat.cs` (Dash character)
- `Assets/Scripts/UI/HUDManager.cs` (UI binding)
- `Assets/Scripts/UI/LevelScreen.cs` (Level victory - YENİ)

---

## DOĞRULAMA CHECKLISTESI

**Per-Level Testler**:
1. DefenseTowers otomatik ateş ediyor mu? ✓
2. Bina placement çalışıyor mu? (left/right zones) ✓
3. Karakterler yer alabiliyorlar mı? ✓
4. Karakterler resetleniyor mu? (cooldown) ✓
5. Para sistemi çalışıyor mu? ✓
6. Düşmanlar level'e göre zorlaşıyor mu? ✓
7. Wave progression normal mi? ✓
8. Yumurta hatching tetikleniyor mu? (W5/L2, W5/L3, vb) ✓
9. Level switch çalışıyor mu? ✓
10. Full playthrough: No crashes? ✓

**Critical Gates**:
- **Saat 6**: Level 1 playable (def towers + enemies)
- **Saat 12**: Level 1 complete (hatch + victory screen)
- **Saat 18**: Level 2 complete (Tavşan + Kedi working)
- **Saat 24**: Levels 3-4 playable
- **Saat 30**: All 4 levels fully playable
- **Saat 36**: Final build, no critical bugs

---

## NOTLAR

- **Scope**: Tight 36 saat → MVP odaklı, nice-to-have'ler bonus
- **Parallelization**: Programmers scaffold yapıyor, artist sprite çiziyor, UI manager layout yapıyor → çok az blocking
- **Risk**: Balancing (geç dönem zor olabilir), ses kaynakları, performance
- **Tema Uyumu**: Yumurta + doğuş + koruma + yeni hayat çok iyi uyuyor 🥚🐰🐱
- **Mekanik Derinliği**: 
  - Fixed Defense Towers: Temel koruma (bedava, otomatik)
  - Oyuncu Binalar: Single-target (para ile seçerek)
  - Oyuncu Karakterler: Özel saldırı (reset-based, stratejik)
  - 3-layer defense = taktik derinliği
- **Lane Outside System**: 
  - Clean UI (left zone / right zone)
  - Karakterler lane'i direkt görebiliyor
  - Grid-based placement (max 12 per side)
