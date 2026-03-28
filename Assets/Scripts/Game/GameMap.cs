using UnityEngine;
using System.Collections.Generic;

namespace Outpost3
{
    public class GameMap
    {
        public int Width  { get; private set; }
        public int Height { get; private set; }
        TileType[] _tiles;
        public List<OreDeposit> OreDeposits { get; } = new List<OreDeposit>();
        HashSet<Vector2Int> _blight = new HashSet<Vector2Int>();
        int _blightTick;

        public GameMap(int w, int h) { Width=w; Height=h; _tiles=new TileType[w*h]; }

        public TileType GetTile(int x,int y) {
            if(x<0||x>=Width||y<0||y>=Height) return TileType.Impassable;
            return _tiles[y*Width+x];
        }
        public void SetTile(int x,int y,TileType t) {
            if(x<0||x>=Width||y<0||y>=Height) return;
            _tiles[y*Width+x]=t;
        }
        public bool IsPassable(int x,int y) {
            var t=GetTile(x,y); return t!=TileType.Lava&&t!=TileType.Impassable;
        }
        public void SeedBlight(int x,int y) { _blight.Add(new Vector2Int(x,y)); SetTile(x,y,TileType.Blight); }
        public void TickBlight() {
            if(++_blightTick<8) return; _blightTick=0;
            var add=new List<Vector2Int>();
            foreach(var c in _blight) {
                Vector2Int[] nb={new(c.x+1,c.y),new(c.x-1,c.y),new(c.x,c.y+1),new(c.x,c.y-1)};
                foreach(var n in nb) if(!_blight.Contains(n)&&IsPassable(n.x,n.y)&&Random.value<0.2f) add.Add(n);
            }
            foreach(var c in add) { _blight.Add(c); SetTile(c.x,c.y,TileType.Blight); }
        }

        public static GameMap CreateDefault(int w=64,int h=64) {
            var m=new GameMap(w,h);
            for(int x=24;x<=40;x++) { m.SetTile(x,h/2-1,TileType.Lava); m.SetTile(x,h/2,TileType.Lava); m.SetTile(x,h/2+1,TileType.Lava); }
            m.OreDeposits.Add(new OreDeposit{position=new(12,12),commonOreRemaining=50000,commonYieldPerMark=15});
            m.OreDeposits.Add(new OreDeposit{position=new(52,52),commonOreRemaining=50000,commonYieldPerMark=15});
            m.OreDeposits.Add(new OreDeposit{position=new(32,32),commonOreRemaining=20000,rareOreRemaining=10000,commonYieldPerMark=8,rareYieldPerMark=4});
            foreach(var d in m.OreDeposits) m.SetTile(d.position.x,d.position.y,d.rareOreRemaining>0?TileType.RareOre:TileType.CommonOre);
            m.SeedBlight(46,18); m.SeedBlight(47,18);
            return m;
        }
    }

    [System.Serializable]
    public class OreDeposit {
        public Vector2Int position;
        public int commonOreRemaining,rareOreRemaining;
        public int commonYieldPerMark,rareYieldPerMark;
        public bool IsBarren=>commonOreRemaining<=0&&rareOreRemaining<=0;
        public (int c,int r) Extract(){
            int c=Mathf.Min(commonYieldPerMark,commonOreRemaining);
            int r=Mathf.Min(rareYieldPerMark,rareOreRemaining);
            commonOreRemaining-=c; rareOreRemaining-=r; return(c,r);
        }
    }
}
