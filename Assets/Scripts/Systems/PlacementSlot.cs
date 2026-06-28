using EggDefense.Entities;
using UnityEngine;

namespace EggDefense.Systems
{
    /// <summary>
    /// Tek bir yerleştirme noktası. Grid tarafından oluşturulur, runtime'da occupy/release.
    /// </summary>
    public class PlacementSlot
    {
        public Vector3 WorldPosition { get; }
        public PlacementGrid Owner { get; }
        public Character Occupant { get; private set; }
        public bool IsOccupied => Occupant != null;

        public PlacementSlot(Vector3 worldPos, PlacementGrid owner)
        {
            WorldPosition = worldPos;
            Owner = owner;
        }

        public void Occupy(Character c)
        {
            Occupant = c;
            if (c != null) c.OccupyingSlot = this;
        }

        public void Release()
        {
            if (Occupant != null) Occupant.OccupyingSlot = null;
            Occupant = null;
        }
    }
}
