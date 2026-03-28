using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace Outpost3
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("Auto-created HUD")] // All built in Awake - no manual setup needed
        Text _oreText, _rareText, _powerText, _popText, _markText, _selText, _msgText;
        Slider _hpBar;
        RawImage _minimap;
        Texture2D _mmTex;
        GameObject _buildMenu;
        float _msgTimer;

        void Awake()
        {
            Instance=this;
        }

        void Start()
        {
            BuildHUD();
        }

        void BuildHUD()
        {
            // Must add Canvas component first before setting any properties
            var cvs = gameObject.GetComponent<Canvas>();
            if (cvs == null) cvs = gameObject.AddComponent<Canvas>();
            cvs.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = gameObject.GetComponent<CanvasScaler>() ?? gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);
            gameObject.GetComponent<GraphicRaycaster>()?.GetType(); // ensure present
            if(!gameObject.GetComponent<GraphicRaycaster>()) gameObject.AddComponent<GraphicRaycaster>();

            // ── Top bar ───────────────────────────────────────────────────────
            var topBar = MakePanel("TopBar",new Vector2(0,1),new Vector2(1,1),new Vector2(0,-20),new Vector2(0,0),40,new Color(0,0,0,0.8f));
            _oreText   = MakeLabel(topBar,"OreText",  "Ore: 2000", new Vector2(10,0),   Color.yellow,14);
            _rareText  = MakeLabel(topBar,"RareText", "Rare: 0",   new Vector2(180,0),  new Color(0.4f,0.8f,1f),14);
            _powerText = MakeLabel(topBar,"PowerText","Power: 0/0",new Vector2(340,0),  new Color(1f,0.8f,0.2f),14);
            _popText   = MakeLabel(topBar,"PopText",  "Pop: 4W 1S",new Vector2(510,0),  Color.white,14);
            _markText  = MakeLabel(topBar,"MarkText", "Mark: 0",   new Vector2(700,0),  Color.white,14);

            // ── Selection panel ───────────────────────────────────────────────
            var selPan = MakePanel("SelPanel",new Vector2(0,0),new Vector2(0,0),new Vector2(5,40),new Vector2(0,0),110,new Color(0,0,0,0.85f));
            selPan.GetComponent<RectTransform>().sizeDelta=new Vector2(280,110);
            selPan.SetActive(false);

            _selText = MakeLabel(selPan,"SelName","",new Vector2(8,-16),Color.white,15);
            var hpLbl= MakeLabel(selPan,"HPLbl","HP:",new Vector2(8,-36),Color.green,12);

            var hpGO=new GameObject("HPBar"); hpGO.transform.SetParent(selPan.transform,false);
            _hpBar=hpGO.AddComponent<Slider>(); _hpBar.value=1f;
            var hpRT=hpGO.GetComponent<RectTransform>();
            hpRT.anchorMin=new Vector2(0,0); hpRT.anchorMax=new Vector2(0,0);
            hpRT.anchoredPosition=new Vector2(8,-58); hpRT.sizeDelta=new Vector2(260,14);

            // ── Message ───────────────────────────────────────────────────────
            var msgGO=new GameObject("MsgText"); msgGO.transform.SetParent(transform,false);
            _msgText=msgGO.AddComponent<Text>();
            _msgText.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _msgText.fontSize=22; _msgText.color=Color.white; _msgText.alignment=TextAnchor.MiddleCenter;
            var msgRT=msgGO.GetComponent<RectTransform>();
            msgRT.anchorMin=new Vector2(0.25f,0.5f); msgRT.anchorMax=new Vector2(0.75f,0.6f); msgRT.sizeDelta=Vector2.zero;

            // ── Minimap ───────────────────────────────────────────────────────
            var mmGO=new GameObject("Minimap"); mmGO.transform.SetParent(transform,false);
            _minimap=mmGO.AddComponent<RawImage>();
            _mmTex=new Texture2D(128,128,TextureFormat.RGB24,false); _mmTex.filterMode=FilterMode.Point;
            _minimap.texture=_mmTex;
            var mmRT=mmGO.GetComponent<RectTransform>();
            mmRT.anchorMin=new Vector2(1,0); mmRT.anchorMax=new Vector2(1,0);
            mmRT.anchoredPosition=new Vector2(-78,78); mmRT.sizeDelta=new Vector2(148,148);

            // ── Build menu ────────────────────────────────────────────────────
            _buildMenu=MakePanel("BuildMenu",new Vector2(0,0),new Vector2(0,0.7f),new Vector2(5,0),new Vector2(0,0),0,new Color(0.08f,0.08f,0.12f,0.95f));
            _buildMenu.GetComponent<RectTransform>().sizeDelta=new Vector2(260,450);
            _buildMenu.SetActive(false);

            var vlg=_buildMenu.AddComponent<VerticalLayoutGroup>();
            vlg.padding=new RectOffset(8,8,8,8); vlg.spacing=4; vlg.childForceExpandWidth=true; vlg.childControlHeight=false;

            var hdr=MakeLabel(_buildMenu,"BuildTitle","── BUILD MENU [B] ──",Vector2.zero,Color.yellow,13);
            hdr.GetComponent<RectTransform>().sizeDelta=new Vector2(0,22);

            UnitType[] bld={UnitType.CommonOreSmelter,UnitType.RareOreSmelter,UnitType.Tokamak,
                UnitType.Agridome,UnitType.Residence,UnitType.StructureFactory,UnitType.VehicleFactory,UnitType.GuardPost};
            UnitType[] veh={UnitType.ConVec,UnitType.Lynx,UnitType.Panther,UnitType.Tiger,UnitType.OreTruck};

            foreach(var t in bld) AddBuildButton(t,false);
            AddSeparator();
            foreach(var t in veh) AddBuildButton(t,true);

            // ── Controls hint ─────────────────────────────────────────────────
            var hint=new GameObject("Hint"); hint.transform.SetParent(transform,false);
            var ht=hint.AddComponent<Text>();
            ht.text="WASD=Pan  Scroll=Zoom  Q/E=Rotate  LClick=Select  RClick=Move  B=Build";
            ht.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            ht.fontSize=11; ht.color=new Color(1,1,1,0.5f); ht.alignment=TextAnchor.LowerCenter;
            var hRT=hint.GetComponent<RectTransform>();
            hRT.anchorMin=new Vector2(0,0); hRT.anchorMax=new Vector2(1,0);
            hRT.anchoredPosition=new Vector2(0,8); hRT.sizeDelta=new Vector2(0,20);
        }

        void AddBuildButton(UnitType type, bool isVehicle)
        {
            var def = UnitDefDB.Get(type, Faction.Eden); // use Eden as default for labels
            string label = def!=null ? $"{def.displayName}  {def.commonOreCost}ore" : type.ToString();

            var btnGO=new GameObject($"Btn_{type}"); btnGO.transform.SetParent(_buildMenu.transform,false);
            var img=btnGO.AddComponent<Image>(); img.color=new Color(0.18f,0.22f,0.28f);
            var btn=btnGO.AddComponent<Button>();
            var colors=btn.colors; colors.highlightedColor=new Color(0.3f,0.4f,0.55f); btn.colors=colors;
            var rt=btnGO.GetComponent<RectTransform>(); rt.sizeDelta=new Vector2(0,36);

            var lblGO=new GameObject("Lbl"); lblGO.transform.SetParent(btnGO.transform,false);
            var txt=lblGO.AddComponent<Text>();
            txt.text=(isVehicle?"[V] ":"")+label;
            txt.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize=12; txt.color=Color.white; txt.alignment=TextAnchor.MiddleLeft;
            var lRT=lblGO.GetComponent<RectTransform>();
            lRT.anchorMin=Vector2.zero; lRT.anchorMax=Vector2.one; lRT.offsetMin=new Vector2(8,0); lRT.offsetMax=new Vector2(-8,0);

            var t2=type;
            btn.onClick.AddListener(()=>{
                _buildMenu.SetActive(false);
                if(isVehicle) GameManager.Instance?.QueueBuild(GameManager.Instance.HumanPlayer,t2);
                else InputController.Instance?.StartPlacement(t2);
                ShowMsg($"Queued: {t2}");
            });
        }

        void AddSeparator()
        {
            var s=new GameObject("Sep"); s.transform.SetParent(_buildMenu.transform,false);
            var img=s.AddComponent<Image>(); img.color=new Color(0.3f,0.3f,0.4f);
            s.GetComponent<RectTransform>().sizeDelta=new Vector2(0,2);
        }

        // ── Update ────────────────────────────────────────────────────────────
        void Update()
        {
            var gm=GameManager.Instance;
            if(gm==null) return;
            var p=gm.HumanPlayer;
            if(_oreText)   _oreText.text   = $"Ore: {p.CommonOre:N0}";
            if(_rareText)  _rareText.text  = $"Rare: {p.RareOre:N0}";
            if(_powerText) _powerText.text = $"Power: {p.Power}/{p.PowerDemand}";
            if(_popText)   _popText.text   = $"Pop: {p.Workers}W {p.Scientists}S";
            if(_markText)  _markText.text  = $"Mark: {gm.MarksElapsed}";

            if(_msgTimer>0) { _msgTimer-=Time.deltaTime; if(_msgTimer<=0&&_msgText) _msgText.text=""; }

            UpdateMinimap(gm);
        }

        void UpdateMinimap(GameManager gm)
        {
            if(_mmTex==null) return;
            int sz=_mmTex.width;
            float sx=(float)sz/gm.Map.Width, sy=(float)sz/gm.Map.Height;
            for(int y=0;y<sz;y++) for(int x=0;x<sz;x++)
                _mmTex.SetPixel(x,y,MMColor(gm.Map.GetTile(Mathf.FloorToInt(x/sx),Mathf.FloorToInt(y/sy))));
            foreach(var u in gm.AllUnits())
            {
                if(u==null||!u.IsAlive) continue;
                int px=Mathf.RoundToInt(u.TilePos.x*sx), py=Mathf.RoundToInt(u.TilePos.y*sy);
                if(px>=0&&px<sz&&py>=0&&py<sz) _mmTex.SetPixel(px,py,u.Owner.PlayerColor);
            }
            _mmTex.Apply();
        }

        static Color MMColor(TileType t) => t switch {
            TileType.Lava      => new Color(0.9f,0.3f,0.05f),
            TileType.Blight    => new Color(0.4f,0.1f,0.5f),
            TileType.CommonOre => new Color(0.7f,0.6f,0.1f),
            TileType.RareOre   => new Color(0.2f,0.6f,0.9f),
            _                  => new Color(0.18f,0.14f,0.1f)
        };

        // ── Public API ────────────────────────────────────────────────────────
        public void ShowSelection(List<UnitController> sel)
        {
            var pan=transform.Find("SelPanel")?.gameObject;
            if(pan==null) return;
            if(sel.Count==0){pan.SetActive(false);return;}
            pan.SetActive(true);
            var u=sel[0];
            if(_selText) _selText.text=sel.Count==1?u.Def.displayName:$"{sel.Count} units";
            if(_hpBar)   _hpBar.value=u.HPPercent;
        }

        public void ToggleBuildMenu()
        {
            if(_buildMenu) _buildMenu.SetActive(!_buildMenu.activeSelf);
        }

        public void ShowMsg(string msg,float dur=3f) {
            if(_msgText){_msgText.text=msg;_msgTimer=dur;}
        }

        // ── Helpers ───────────────────────────────────────────────────────────
        GameObject MakePanel(string name,Vector2 aMin,Vector2 aMax,Vector2 aPos,Vector2 sDelta,float h,Color col)
        {
            var go=new GameObject(name); go.transform.SetParent(transform,false);
            var img=go.AddComponent<Image>(); img.color=col;
            var rt=go.GetComponent<RectTransform>();
            rt.anchorMin=aMin; rt.anchorMax=aMax; rt.anchoredPosition=aPos;
            rt.sizeDelta=h>0?new Vector2(sDelta.x,h):sDelta;
            return go;
        }

        Text MakeLabel(GameObject parent,string name,string text,Vector2 pos,Color col,int size)
        {
            var go=new GameObject(name); go.transform.SetParent(parent.transform,false);
            var t=go.AddComponent<Text>();
            t.text=text; t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize=size; t.color=col; t.alignment=TextAnchor.MiddleLeft;
            var rt=go.GetComponent<RectTransform>();
            rt.anchorMin=new Vector2(0,.5f); rt.anchorMax=new Vector2(0,.5f);
            rt.anchoredPosition=pos; rt.sizeDelta=new Vector2(165,28);
            return t;
        }
    }
}
