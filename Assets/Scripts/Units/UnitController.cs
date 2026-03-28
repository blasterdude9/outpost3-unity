using UnityEngine;
using System.Collections;

namespace Outpost3
{
    public class UnitController : MonoBehaviour
    {
        public UnitDef Def        { get; private set; }
        public Player  Owner      { get; private set; }
        public bool    IsBuilding => Def.isBuilding;
        public int     HP         { get; private set; }
        public bool    IsAlive    => HP > 0;
        public bool    IsActive   { get; private set; } = true;
        public bool    IsSelected { get; private set; }
        public Vector2Int TilePos { get; private set; }
        public float   HPPercent  => (float)HP / Mathf.Max(1, Def.maxHP);

        float          _atkTimer;
        UnitController _target;
        Vector3        _moveDest;
        bool           _moving;
        Vector2Int     _moveTile;
        GameObject     _ring;

        public void Init(UnitDef def, Player owner, Vector2Int tile, bool built=true)
        {
            Def = def; Owner = owner; TilePos = tile;
            HP = def.maxHP; IsActive = built;

            // Set visible scale FIRST
            transform.localScale = Vector3.one;

            // Remove default mesh on root so model shows cleanly
            var mr = GetComponent<MeshRenderer>();
            if (mr) mr.enabled = false;

            // Try to load FBX model from Resources
            string path = def.isBuilding
                ? $"Models/Buildings/{def.unitType}"
                : $"Models/Vehicles/{def.unitType}";

            var modelPrefab = Resources.Load<GameObject>(path);

            if (modelPrefab != null)
            {
                var model = Instantiate(modelPrefab, transform);
                model.name = "Model";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale    = Vector3.one;

                // Scale model to fit tile footprint
                float targetSize = def.isBuilding
                    ? def.footprint.x * GameManager.TileSize * 0.85f
                    : 0.8f;

                var rends = model.GetComponentsInChildren<Renderer>();
                if (rends.Length > 0)
                {
                    var b = rends[0].bounds;
                    foreach (var r in rends) b.Encapsulate(r.bounds);
                    float maxd = Mathf.Max(b.size.x, b.size.z, 0.01f);
                    float scale = targetSize / maxd;
                    model.transform.localScale = Vector3.one * scale;
                }

                // Apply faction color
                Color fc = GameColors.Faction(owner.Faction);
                Color dark = new Color(0.22f, 0.22f, 0.25f);
                foreach (var r in model.GetComponentsInChildren<Renderer>())
                {
                    var mat = new Material(r.sharedMaterial != null
                        ? r.sharedMaterial
                        : new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")));
                    mat.color = Color.Lerp(dark, fc, 0.2f);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", mat.color);
                    r.material = mat;
                }
            }
            else
            {
                // No model - use colored cube/sphere placeholder (visible!)
                var r = GetComponent<MeshRenderer>();
                if (r)
                {
                    r.enabled = true;
                    var mat = new Material(r.sharedMaterial != null
                        ? r.sharedMaterial
                        : new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")));
                    mat.color = GameColors.Faction(owner.Faction);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", mat.color);
                    r.material = mat;
                }

                // Scale placeholder to reasonable size
                float sz = def.isBuilding ? def.footprint.x * GameManager.TileSize * 0.85f : 0.8f;
                transform.localScale = new Vector3(sz, def.isBuilding ? 1.5f : 0.8f, sz);
            }

            // Selection ring
            _ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _ring.name = "Ring";
            _ring.transform.SetParent(transform);
            _ring.transform.localPosition = new Vector3(0, 0.02f, 0);
            float rs = def.isBuilding ? def.footprint.x * GameManager.TileSize * 0.9f : 1f;
            _ring.transform.localScale = new Vector3(rs, 0.02f, rs);
            Destroy(_ring.GetComponent<Collider>());
            var rm = new Material(Shader.Find("Unlit/Color") ?? Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard"));
            rm.color = Color.yellow;
            _ring.GetComponent<Renderer>().material = rm;
            _ring.SetActive(false);

            // Collider for mouse picking
            if (!GetComponent<Collider>())
            {
                var col = gameObject.AddComponent<BoxCollider>();
                float csz = def.isBuilding ? def.footprint.x * GameManager.TileSize : 1f;
                col.size   = new Vector3(csz, 2f, csz);
                col.center = new Vector3(0, 1f, 0);
            }

            name = $"{owner.Name}_{def.displayName}_{tile}";
        }

        void Update()
        {
            if (!IsAlive) return;
            if (!IsBuilding) UpdateMove();
            if (Def.attackRange > 0 && IsActive) UpdateCombat();
        }

        void UpdateMove()
        {
            if (!_moving) return;
            transform.position = Vector3.MoveTowards(transform.position, _moveDest, Def.speed * Time.deltaTime);
            if (Vector3.Distance(transform.position, _moveDest) < 0.05f)
            {
                transform.position = _moveDest;
                TilePos = _moveTile;
                _moving = false;
            }
        }

        void UpdateCombat()
        {
            if (_atkTimer > 0) { _atkTimer -= Time.deltaTime; return; }
            if (_target == null || !_target.IsAlive)
                _target = GameManager.Instance?.FindNearestEnemy(this);
            if (_target == null) return;
            if (Vector3.Distance(transform.position, _target.transform.position) <= Def.attackRange * GameManager.TileSize)
            {
                _target.TakeDamage(Def.attackDamage);
                _atkTimer = Def.attackCooldown;
            }
            else if (!IsBuilding) MoveTo(_target.TilePos);
        }

        public void MoveTo(Vector2Int tile)
        {
            if (IsBuilding) return;
            _moveTile = tile;
            _moveDest = new Vector3(tile.x * GameManager.TileSize, 0.5f, tile.y * GameManager.TileSize);
            _moving = true;
            var dir = _moveDest - transform.position;
            if (dir.magnitude > 0.1f) transform.rotation = Quaternion.LookRotation(dir);
        }

        public void TakeDamage(int dmg)
        {
            HP = Mathf.Max(0, HP - dmg);
            if (HP <= 0) Die();
        }

        public void SetActive(bool on) { IsActive = on; }
        public void SetSelected(bool on) { IsSelected = on; if (_ring) _ring.SetActive(on); }

        void Die()
        {
            Owner?.Units.Remove(this);
            GameManager.Instance?.SpawnExplosion(transform.position);
            StartCoroutine(DelayDestroy());
        }

        IEnumerator DelayDestroy() { yield return new WaitForSeconds(0.5f); Destroy(gameObject); }
    }

    public static class GameColors
    {
        public static Color Faction(Faction f) => f switch {
            global::Outpost3.Faction.Plymouth => new Color(0.9f, 0.3f, 0.15f),
            global::Outpost3.Faction.Gemini   => new Color(0.2f, 0.8f, 0.35f),
            global::Outpost3.Faction.Microbe  => new Color(0.75f, 0.2f, 0.8f),
            _                                  => new Color(0.15f, 0.5f, 0.9f)
        };
    }
}
