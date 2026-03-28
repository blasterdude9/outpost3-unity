using UnityEngine;
using System.Collections.Generic;

namespace Outpost3
{
    public class Player
    {
        public string Name { get; }
        public Faction Faction { get; }
        public bool IsHuman { get; }
        public Color PlayerColor { get; }
        public int CommonOre { get; private set; } = 2000;
        public int RareOre   { get; private set; } = 0;
        public int Power     { get; set; } = 0;
        public int PowerDemand { get; set; } = 0;
        public int Workers   { get; set; } = 4;
        public int Scientists{ get; set; } = 1;
        public int Morale    { get; set; } = 50;
        public List<UnitController> Units { get; } = new List<UnitController>();
        public Queue<BuildEntry> BuildQueue { get; } = new Queue<BuildEntry>();

        public Player(string name, Faction faction, bool human, Color color) {
            Name=name; Faction=faction; IsHuman=human; PlayerColor=color;
        }

        public bool HasCommandCenter() {
            foreach(var u in Units) if(u!=null&&u.IsAlive&&u.Def.unitType==UnitType.CommandCenter) return true;
            return false;
        }
        public bool IsEliminated => !HasCommandCenter();
        public void AddOre(int c,int r=0) { CommonOre+=c; RareOre+=r; }
        public bool SpendOre(int c,int r) {
            if(CommonOre<c||RareOre<r) return false;
            CommonOre-=c; RareOre-=r; return true;
        }
    }

    public class BuildEntry {
        public UnitType Type;
        public int PointsNeeded, PointsDone;
        public bool Done => PointsDone>=PointsNeeded;
        public float Progress => PointsNeeded>0?(float)PointsDone/PointsNeeded:1f;
    }

    public static class ResourceManager
    {
        public static void Tick(Player p, GameMap map)
        {
            // Power
            int supply=0, demand=0;
            foreach(var u in p.Units) {
                if(u==null||!u.IsAlive) continue;
                if(u.IsActive) supply+=u.Def.powerOutput;
                demand+=u.Def.powerRequired;
            }
            p.Power=supply; p.PowerDemand=demand;

            // Enable/disable by power
            int left=supply;
            foreach(var u in p.Units) {
                if(u==null||!u.IsAlive||u.Def.powerRequired==0) continue;
                bool on=left>=u.Def.powerRequired;
                if(on) left-=u.Def.powerRequired;
                u.SetActive(on);
            }

            // Ore production
            foreach(var u in p.Units) {
                if(u==null||!u.IsAlive||!u.IsActive) continue;
                p.AddOre(u.Def.commonOreOutput, u.Def.rareOreOutput);
            }

            // Blight spread
            map.TickBlight();
        }
    }
}
