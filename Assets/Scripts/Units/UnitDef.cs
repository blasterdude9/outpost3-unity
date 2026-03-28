using UnityEngine;
using System.Collections.Generic;

namespace Outpost3
{
    [System.Serializable]
    public class UnitDef
    {
        public string displayName;
        public UnitType unitType;
        public Faction faction;
        public bool isBuilding;
        public int maxHP;
        public int armor;
        public float speed;
        public int commonOreCost, rareOreCost, buildPoints;
        public int powerOutput, powerRequired;
        public int commonOreOutput, rareOreOutput;
        public int housingCapacity, foodOutput;
        public float attackRange;
        public int attackDamage;
        public float attackCooldown;
        public WeaponType weaponType;
        public Vector2Int footprint = new Vector2Int(2,2);
    }

    public static class UnitDefDB
    {
        static Dictionary<(UnitType,Faction),UnitDef> _d;

        public static UnitDef Get(UnitType t, Faction f)
        {
            if (_d == null) Build();
            if (_d.TryGetValue((t,f), out var d)) return d;
            if (_d.TryGetValue((t,Faction.Eden), out d)) return d;
            return null;
        }

        static void B(UnitType t, Faction f, string name, bool bld, int hp, int bp,
            int cc, int rc, float spd=4f,
            int po=0, int pr=0, int co=0, int ro=0, int hc=0, int fo=0,
            float ar=0, int ad=0, float ac=0, WeaponType wt=WeaponType.None, int fp=2)
        {
            _d[(t,f)] = new UnitDef {
                displayName=name, unitType=t, faction=f, isBuilding=bld,
                maxHP=hp, buildPoints=bp, commonOreCost=cc, rareOreCost=rc,
                speed=spd, powerOutput=po, powerRequired=pr,
                commonOreOutput=co, rareOreOutput=ro,
                housingCapacity=hc, foodOutput=fo,
                attackRange=ar, attackDamage=ad, attackCooldown=ac,
                weaponType=wt, footprint=new Vector2Int(fp,fp)
            };
        }

        static void Build()
        {
            _d = new Dictionary<(UnitType,Faction),UnitDef>();
            // Buildings - all factions share same stats for simplicity
            foreach (var f in new[]{Faction.Eden,Faction.Plymouth,Faction.Gemini,Faction.Microbe}) {
                B(UnitType.CommandCenter,    f,"Command Center",   true,1200,500, 0,  0,  po:75, fp:3);
                B(UnitType.Tokamak,          f,"Tokamak",          true,600, 250, 800,200,po:100,fp:2);
                B(UnitType.CommonOreSmelter, f,"Common Ore Smelter",true,400,150, 900,0,  pr:10, co:40,fp:2);
                B(UnitType.RareOreSmelter,   f,"Rare Ore Smelter", true,400, 200,1000,100,pr:15, ro:20,fp:2);
                B(UnitType.StructureFactory, f,"Structure Factory", true,600,300,2900,450,pr:20,fp:3);
                B(UnitType.VehicleFactory,   f,"Vehicle Factory",   true,600,300,2500,500,pr:20,fp:3);
                B(UnitType.Agridome,         f,"Agridome",          true,400,100, 350,100,pr:5, fo:1,fp:3);
                B(UnitType.Residence,        f,"Residence",         true,300,100, 400,200,pr:6, hc:15,fp:2);
                B(UnitType.ResearchLab,      f,"Research Lab",      true,400,150,1200,800,pr:12,fp:2);
                B(UnitType.GuardPost,        f,"Guard Post",        true,300,100, 500,300,pr:10,
                    ar:8,ad:45,ac:1.5f,wt:WeaponType.Laser,fp:1);
            }
            // Vehicles
            foreach (var f in new[]{Faction.Eden,Faction.Plymouth,Faction.Gemini,Faction.Microbe}) {
                B(UnitType.ConVec,        f,"ConVec",          false,95, 250,600, 300,3.5f,fp:1);
                B(UnitType.Lynx,          f,"Lynx",            false,280,200,700, 200,5f,
                    ar:8,ad:40,ac:1.5f,wt:WeaponType.Laser,fp:1);
                B(UnitType.Panther,       f,"Panther",         false,450,250,1200,400,4f,
                    ar:10,ad:80,ac:3f,wt:WeaponType.RailGun,fp:1);
                B(UnitType.Tiger,         f,"Tiger",           false,700,300,2000,800,3f,
                    ar:7,ad:150,ac:5f,wt:WeaponType.RPG,fp:1);
                B(UnitType.OreTruck,      f,"Ore Truck",       false,200,150,500, 0,  5f,fp:1);
                B(UnitType.EvacTransport, f,"Evac Transport",  false,400,200,800, 200,4.5f,fp:1);
                B(UnitType.RepairVehicle, f,"Repair Vehicle",  false,300,150,700, 150,4f,fp:1);
            }
        }
    }
}
