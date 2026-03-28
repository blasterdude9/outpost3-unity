using UnityEngine;
using System.Collections.Generic;

namespace Outpost3
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public static float TileSize = 2f;

        public Player HumanPlayer  { get; private set; }
        public Player AIPlayer     { get; private set; }
        public List<Player> Players { get; } = new List<Player>();
        public GameMap Map         { get; private set; }
        public int MarksElapsed    { get; private set; }
        public bool GameOver       { get; private set; }
        public bool Paused         { get; set; }

        float _markTimer;
        public float MarkDuration = 2f;

        [Header("Prefabs (auto-assigned)")]
        public GameObject BuildingPrefab;
        public GameObject VehiclePrefab;
        public GameObject ExplosionPrefab;

        public event System.Action<Player> OnMark;
        public event System.Action<Player> OnGameOver;

        void Awake() { if(Instance!=null){Destroy(gameObject);return;} Instance=this; }

        void Start() { StartGame(); }

        void StartGame()
        {
            Map = GameMap.CreateDefault(64,64);

            HumanPlayer = new Player("Commander", Faction.Eden,    true,  GameColors.Faction(Faction.Eden));
            AIPlayer    = new Player("AI",         Faction.Plymouth,false, GameColors.Faction(Faction.Plymouth));
            Players.Add(HumanPlayer);
            Players.Add(AIPlayer);

            SpawnStart(HumanPlayer, new Vector2Int(8,  8));
            SpawnStart(AIPlayer,    new Vector2Int(54, 54));

            GetComponent<MapRenderer>()?.Build(Map);
        }

        void SpawnStart(Player p, Vector2Int origin)
        {
            Spawn(UnitType.CommandCenter,    p, origin);
            Spawn(UnitType.Tokamak,          p, new Vector2Int(origin.x+3, origin.y));
            Spawn(UnitType.CommonOreSmelter, p, new Vector2Int(origin.x,   origin.y+3));
            Spawn(UnitType.ConVec,           p, new Vector2Int(origin.x+1, origin.y-2));
            Spawn(UnitType.Lynx,             p, new Vector2Int(origin.x+2, origin.y-2));
            Spawn(UnitType.Lynx,             p, new Vector2Int(origin.x+3, origin.y-2));
        }

        void Update()
        {
            if (GameOver || Paused) return;
            _markTimer += Time.deltaTime;
            if (_markTimer >= MarkDuration) { _markTimer=0; Tick(); }
        }

        void Tick()
        {
            MarksElapsed++;
            foreach (var p in Players) { ResourceManager.Tick(p, Map); OnMark?.Invoke(p); }
            AdvanceQueues();
            CheckWin();
        }

        void AdvanceQueues()
        {
            foreach (var p in Players)
            {
                if (p.BuildQueue.Count == 0) continue;
                bool hasFactory = false;
                foreach (var u in p.Units)
                    if (u!=null&&u.IsAlive&&u.IsActive&&
                       (u.Def.unitType==UnitType.VehicleFactory||u.Def.unitType==UnitType.StructureFactory))
                    { hasFactory=true; break; }
                if (!hasFactory) continue;

                var entry = p.BuildQueue.Peek();
                entry.PointsDone += 10;
                if (entry.Done)
                {
                    p.BuildQueue.Dequeue();
                    var tile = FindFreeTile(p);
                    Spawn(entry.Type, p, tile);
                }
            }
        }

        void CheckWin()
        {
            int alive=0; Player last=null;
            foreach(var p in Players) if(!p.IsEliminated){alive++;last=p;}
            if(alive<=1) { GameOver=true; OnGameOver?.Invoke(last); }
        }

        // ── Spawning ──────────────────────────────────────────────────────────
        public UnitController Spawn(UnitType type, Player owner, Vector2Int tile, bool built=true)
        {
            var def = UnitDefDB.Get(type, owner.Faction);
            if (def == null) return null;

            // Create base GameObject - UnitController.Init() will load the 3D model
            GameObject prefab;
            if (def.isBuilding)
                prefab = BuildingPrefab ? BuildingPrefab : GameObject.CreatePrimitive(PrimitiveType.Cube);
            else
                prefab = VehiclePrefab  ? VehiclePrefab  : GameObject.CreatePrimitive(PrimitiveType.Sphere);
            
            // If we just created a primitive (not a prefab), use it directly
            bool isPrimitive = !BuildingPrefab && def.isBuilding || !VehiclePrefab && !def.isBuilding;

            Vector3 spawnPos = new Vector3(tile.x*TileSize, def.isBuilding?0f:0.5f, tile.y*TileSize);
            GameObject go;
            if (isPrimitive)
            {
                go = prefab;
                go.transform.position = spawnPos;
                go.transform.rotation = Quaternion.identity;
            }
            else
            {
                go = Instantiate(prefab, spawnPos, Quaternion.identity);
            }

            var ctrl = go.GetComponent<UnitController>() ?? go.AddComponent<UnitController>();
            ctrl.Init(def, owner, tile, built);
            owner.Units.Add(ctrl);
            return ctrl;
        }

        public void QueueBuild(Player p, UnitType type)
        {
            var def = UnitDefDB.Get(type, p.Faction);
            if (def == null) return;
            if (!p.SpendOre(def.commonOreCost, def.rareOreCost)) return;
            p.BuildQueue.Enqueue(new BuildEntry { Type=type, PointsNeeded=def.buildPoints });
        }

        public UnitController FindNearestEnemy(UnitController unit)
        {
            UnitController best = null;
            float bestD = unit.Def.attackRange * TileSize * 2f;
            foreach (var p in Players)
            {
                if (p == unit.Owner) continue;
                foreach (var u in p.Units)
                {
                    if (u==null||!u.IsAlive) continue;
                    float d = Vector3.Distance(unit.transform.position, u.transform.position);
                    if (d < bestD) { bestD=d; best=u; }
                }
            }
            return best;
        }

        public Vector2Int FindFreeTile(Player p)
        {
            foreach (var u in p.Units)
            {
                if (u==null) continue;
                var c = u.TilePos;
                for (int r=1; r<8; r++)
                    for (int dy=-r; dy<=r; dy++)
                        for (int dx=-r; dx<=r; dx++)
                        {
                            var t = new Vector2Int(c.x+dx, c.y+dy);
                            if (Map.IsPassable(t.x,t.y) && !TileOccupied(t)) return t;
                        }
            }
            return new Vector2Int(32,32);
        }

        bool TileOccupied(Vector2Int t)
        {
            foreach(var p in Players) foreach(var u in p.Units) if(u!=null&&u.TilePos==t) return true;
            return false;
        }

        public List<UnitController> AllUnits()
        {
            var all = new List<UnitController>();
            foreach(var p in Players) all.AddRange(p.Units);
            return all;
        }

        public void SpawnExplosion(Vector3 pos)
        {
            if (ExplosionPrefab) { var g=Instantiate(ExplosionPrefab,pos,Quaternion.identity); Destroy(g,2f); }
        }
    }
}
