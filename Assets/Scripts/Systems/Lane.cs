using UnityEngine;

namespace EggDefense.Systems
{
    public enum LaneSide { Left, Right }

    public class Lane : MonoBehaviour
    {
        [SerializeField] private LaneSide side = LaneSide.Left;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Vector2 spawnZoneSize = new Vector2(3f, 1f);
        [SerializeField] private Color gizmoColor = Color.cyan;

        public LaneSide Side => side;

        // Spawn point merkezi — zone bu noktanın etrafında
        public Vector3 SpawnPosition => spawnPoint != null ? spawnPoint.position : transform.position;

        // Lane X sınırları (enemy bu dışına çıkamaz)
        public float XMin => SpawnPosition.x - spawnZoneSize.x * 0.5f;
        public float XMax => SpawnPosition.x + spawnZoneSize.x * 0.5f;

        private void OnEnable() { LaneRegistry.Register(this); }
        private void OnDisable() { LaneRegistry.Unregister(this); }

        public Vector3 GetRandomSpawnPosition()
        {
            Vector3 center = SpawnPosition;
            // X: lane sınırları içinde rastgele dağıl
            float x = Random.Range(XMin, XMax);
            // Y: spawn point hizası (sabit)
            return new Vector3(x, center.y, 0f);
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = gizmoColor;
            Vector3 center = SpawnPosition;

            // Spawn point marker
            Gizmos.DrawWireSphere(center, 0.25f);

            // Zone rectangle
            Vector3 tl = center + new Vector3(-spawnZoneSize.x * 0.5f,  spawnZoneSize.y * 0.5f, 0f);
            Vector3 tr = center + new Vector3( spawnZoneSize.x * 0.5f,  spawnZoneSize.y * 0.5f, 0f);
            Vector3 br = center + new Vector3( spawnZoneSize.x * 0.5f, -spawnZoneSize.y * 0.5f, 0f);
            Vector3 bl = center + new Vector3(-spawnZoneSize.x * 0.5f, -spawnZoneSize.y * 0.5f, 0f);

            Gizmos.DrawLine(tl, tr);
            Gizmos.DrawLine(tr, br);
            Gizmos.DrawLine(br, bl);
            Gizmos.DrawLine(bl, tl);

            // Lane oku (aşağı)
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(center, center + Vector3.down * 1.5f);
            Gizmos.DrawLine(center + Vector3.down * 1.5f, center + Vector3.down * 1.2f + Vector3.left * 0.2f);
            Gizmos.DrawLine(center + Vector3.down * 1.5f, center + Vector3.down * 1.2f + Vector3.right * 0.2f);
        }
#endif
    }
}
