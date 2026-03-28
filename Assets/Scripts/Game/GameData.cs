using UnityEngine;
namespace Outpost3 {
    public enum Faction { Eden, Plymouth, Gemini, Microbe }
    public enum TileType { Dirt=0,Rock,Lava,Impassable,Tube,Blight,CommonOre,RareOre }
    public enum UnitType {
        CommandCenter,CommonOreSmelter,RareOreSmelter,StructureFactory,
        VehicleFactory,Tokamak,Agridome,Residence,ResearchLab,GuardPost,
        ConVec,Lynx,Panther,Tiger,OreTruck,EvacTransport,RepairVehicle }
    public enum WeaponType { None,Laser,RPG,RailGun,EMP,Microwave,AcidCannon,BlightProjector }
}
