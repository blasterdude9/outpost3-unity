using UnityEngine;

namespace Outpost3
{
    public class AIController : MonoBehaviour
    {
        Player _p;
        int    _tick;

        public void Init(Player p) { _p=p; }

        public void Tick()
        {
            if (_p == null) return;
            _tick++;
            if (_tick<15)  EconomyPhase();
            else if(_tick<30) MilitaryPhase();
            else AttackPhase();
        }

        void EconomyPhase()
        {
            if(_tick==3)  TryBuild(UnitType.CommonOreSmelter);
            if(_tick==6)  TryBuild(UnitType.Agridome);
            if(_tick==9)  TryBuild(UnitType.Residence);
            if(_tick==12) TryBuild(UnitType.StructureFactory);
            if(_tick%5==0) TryQueue(UnitType.ConVec);
        }

        void MilitaryPhase()
        {
            if(_tick==16) TryBuild(UnitType.VehicleFactory);
            if(_tick==20) TryBuild(UnitType.GuardPost);
            if(_tick%4==0) TryQueue(UnitType.Lynx);
        }

        void AttackPhase()
        {
            if(_tick%3==0) TryQueue(UnitType.Lynx);
            if(_tick%6==0) TryQueue(UnitType.Panther);
            if(_tick%10==0) TryQueue(UnitType.Tiger);
            if(_tick%5==0) SendAttack();
        }

        void SendAttack()
        {
            var human = GameManager.Instance?.HumanPlayer;
            if (human==null) return;
            UnitController cc=null;
            foreach(var u in human.Units) if(u!=null&&u.IsAlive&&u.Def.unitType==UnitType.CommandCenter){cc=u;break;}
            if(cc==null) return;
            int sent=0;
            foreach(var u in _p.Units)
            {
                if(u==null||!u.IsAlive||u.IsBuilding||u.Def.attackRange<=0) continue;
                u.MoveTo(cc.TilePos);
                if(++sent>=6) break;
            }
        }

        bool TryBuild(UnitType type)
        {
            var def=UnitDefDB.Get(type,_p.Faction);
            if(def==null||_p.CommonOre<def.commonOreCost||_p.RareOre<def.rareOreCost) return false;
            _p.SpendOre(def.commonOreCost,def.rareOreCost);
            var tile=GameManager.Instance.FindFreeTile(_p);
            GameManager.Instance.Spawn(type,_p,tile);
            return true;
        }

        bool TryQueue(UnitType type)
        {
            bool hasF=false;
            foreach(var u in _p.Units)
                if(u!=null&&u.IsAlive&&u.IsActive&&u.Def.unitType==UnitType.VehicleFactory){hasF=true;break;}
            if(!hasF) return false;
            var def=UnitDefDB.Get(type,_p.Faction);
            if(def==null||_p.CommonOre<def.commonOreCost) return false;
            GameManager.Instance.QueueBuild(_p,type);
            return true;
        }
    }
}
