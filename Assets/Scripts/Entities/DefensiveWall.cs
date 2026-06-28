using EggDefense.UI;
using UnityEngine;

namespace EggDefense.Entities
{
    [RequireComponent(typeof(HealthBarWorld))]
    /// <summary>
    /// Pasif savunma duvarı. Canı vardır, hiçbir şeye ateş etmez.
    /// Enemy'ler önünde durup attack eder (BuildingRegistry'de listelenir).
    /// Placement system ile yerleştirilir, baştan available.
    /// </summary>
    public class DefensiveWall : Character
    {
        // Wall enemy hedefi OLABİLİR (Character'ın false'unu override et)
        public override bool IsEnemyTargetable => true;
        // Wall upgrade EDİLEMEZ
        public override bool IsUpgradable => false;

        private void Reset()
        {
            characterId = CharacterId.Wall;
            displayName = "Duvar";
            cost = 30;
            damage = 0;
            range = 0f;
            fireRate = 999f;
            maxHealth = 100;
            currentHealth = 100;
            alwaysAvailable = true;
        }

        protected override void CharacterTick()
        {
            // Tamamen pasif — hiçbir şey yapma
        }
    }
}
