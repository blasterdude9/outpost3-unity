using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

namespace Outpost3
{
    // ── RTS Camera ────────────────────────────────────────────────────────────
    public class RTSCamera : MonoBehaviour
    {
        public float PanSpeed = 25f;
        public float ZoomSpeed = 8f;
        public float RotSpeed  = 90f;
        public float MinY = 4f, MaxY = 80f;
        public float MapW = 128f, MapH = 128f;

        void Start()
        {
            // Start looking at player base (tile 8,8)
            float tx = 8 * GameManager.TileSize;
            float tz = 8 * GameManager.TileSize;
            transform.rotation = Quaternion.Euler(60f, 45f, 0f);
            // Position camera behind and above the base
            Vector3 offset = Quaternion.Euler(60f,45f,0f) * new Vector3(0,0,-18f);
            transform.position = new Vector3(tx,0,tz) - offset + Vector3.up * 15f;
        }

        void Update()
        {
            var kb = Keyboard.current;
            var ms = Mouse.current;
            if (kb == null) return;

            Vector3 fwd = transform.forward; fwd.y=0;
            if (fwd.magnitude > 0.01f) fwd.Normalize(); else fwd = Vector3.forward;
            Vector3 rgt = transform.right;   rgt.y=0;
            if (rgt.magnitude > 0.01f) rgt.Normalize(); else rgt = Vector3.right;

            Vector3 move = Vector3.zero;
            if (kb.wKey.isPressed||kb.upArrowKey.isPressed)    move += fwd;
            if (kb.sKey.isPressed||kb.downArrowKey.isPressed)  move -= fwd;
            if (kb.aKey.isPressed||kb.leftArrowKey.isPressed)  move -= rgt;
            if (kb.dKey.isPressed||kb.rightArrowKey.isPressed) move += rgt;

            if (move.magnitude > 0.01f)
                transform.position += move.normalized * PanSpeed * (transform.position.y / 15f) * Time.deltaTime;

            if (ms != null)
            {
                float scroll = ms.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.001f)
                    transform.position += transform.forward * scroll * ZoomSpeed;
            }

            if (kb.qKey.isPressed) transform.RotateAround(LookAt(), Vector3.up, -RotSpeed*Time.deltaTime);
            if (kb.eKey.isPressed) transform.RotateAround(LookAt(), Vector3.up,  RotSpeed*Time.deltaTime);

            var p = transform.position;
            p.x = Mathf.Clamp(p.x, -5, MapW+5);
            p.z = Mathf.Clamp(p.z, -5, MapH+5);
            p.y = Mathf.Clamp(p.y, MinY, MaxY);
            transform.position = p;
        }

        Vector3 LookAt()
        {
            var ray = new Ray(transform.position, transform.forward);
            if (new Plane(Vector3.up, 0).Raycast(ray, out float d)) return ray.GetPoint(d);
            return new Vector3(MapW/2, 0, MapH/2);
        }
    }

    // ── Input Controller ──────────────────────────────────────────────────────
    public class InputController : MonoBehaviour
    {
        public static InputController Instance { get; private set; }
        public List<UnitController> Selected { get; } = new List<UnitController>();

        Camera _cam;
        Vector2 _dragStart;
        bool    _dragging;
        bool    _placing;
        UnitType _placeType;
        GameObject _ghost;

        void Awake() { Instance=this; _cam=Camera.main; }

        void Update()
        {
            var ms = Mouse.current;
            var kb = Keyboard.current;
            if (ms==null||kb==null||_cam==null) return;

            Vector2 mp = ms.position.ReadValue();

            if (_placing) { UpdatePlacement(ms,kb,mp); return; }

            if (ms.leftButton.wasPressedThisFrame)  { _dragStart=mp; _dragging=false; }
            if (ms.leftButton.isPressed && Vector2.Distance(_dragStart,mp)>6f) _dragging=true;
            if (ms.leftButton.wasReleasedThisFrame)
            {
                if (_dragging) BoxSelect(mp); else ClickSelect(mp,kb);
                _dragging=false;
            }

            if (ms.rightButton.wasPressedThisFrame && Selected.Count>0) IssueOrder(mp);
            if (kb.bKey.wasPressedThisFrame) UIManager.Instance?.ToggleBuildMenu();
            if (kb.escapeKey.wasPressedThisFrame) Deselect();
        }

        void ClickSelect(Vector2 mp, Keyboard kb)
        {
            if (!kb.leftShiftKey.isPressed) Deselect();
            var ray = _cam.ScreenPointToRay(mp);
            if (Physics.Raycast(ray, out RaycastHit hit, 500f))
            {
                var u = hit.collider.GetComponentInParent<UnitController>();
                if (u!=null && u.Owner==GameManager.Instance?.HumanPlayer && !Selected.Contains(u))
                { Selected.Add(u); u.SetSelected(true); UIManager.Instance?.ShowSelection(Selected); }
            }
        }

        void BoxSelect(Vector2 mp)
        {
            Deselect();
            var min=Vector2.Min(_dragStart,mp); var max=Vector2.Max(_dragStart,mp);
            if (GameManager.Instance==null) return;
            foreach (var u in GameManager.Instance.HumanPlayer.Units)
            {
                if (u==null||!u.IsAlive||u.IsBuilding) continue;
                var sp=(Vector2)_cam.WorldToScreenPoint(u.transform.position);
                if (sp.x>=min.x&&sp.x<=max.x&&sp.y>=min.y&&sp.y<=max.y)
                { Selected.Add(u); u.SetSelected(true); }
            }
            UIManager.Instance?.ShowSelection(Selected);
        }

        void IssueOrder(Vector2 mp)
        {
            if (_cam==null||GameManager.Instance==null) return;
            var ray = _cam.ScreenPointToRay(mp);
            if (Physics.Raycast(ray,out RaycastHit hitU,500f))
            {
                var tgt=hitU.collider.GetComponentInParent<UnitController>();
                if (tgt!=null&&tgt.Owner!=GameManager.Instance.HumanPlayer)
                { foreach(var u in Selected) if(!u.IsBuilding) u.MoveTo(tgt.TilePos); return; }
            }
            if (Physics.Raycast(ray,out RaycastHit hitT,500f))
            {
                int tx=Mathf.RoundToInt(hitT.point.x/GameManager.TileSize);
                int tz=Mathf.RoundToInt(hitT.point.z/GameManager.TileSize);
                int col=0,row=0,cols=Mathf.Max(1,Mathf.CeilToInt(Mathf.Sqrt(Selected.Count)));
                foreach(var u in Selected)
                {
                    if(u.IsBuilding) continue;
                    u.MoveTo(new Vector2Int(tx+col,tz+row));
                    if(++col>=cols){col=0;row++;}
                }
            }
        }

        public void StartPlacement(UnitType type)
        {
            _placing=true; _placeType=type; Deselect();
            if (_ghost) Destroy(_ghost);
            _ghost=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(_ghost.GetComponent<Collider>());
            var r=_ghost.GetComponent<Renderer>();
            if(r){var m=new Material(r.sharedMaterial);m.color=new Color(0,1,0,0.5f);r.material=m;}
        }

        void UpdatePlacement(Mouse ms, Keyboard kb, Vector2 mp)
        {
            if(_cam==null||GameManager.Instance==null) return;
            var ray=_cam.ScreenPointToRay(mp);
            if (Physics.Raycast(ray,out RaycastHit hit,500f))
            {
                int tx=Mathf.RoundToInt(hit.point.x/GameManager.TileSize);
                int tz=Mathf.RoundToInt(hit.point.z/GameManager.TileSize);
                var tile=new Vector2Int(tx,tz);
                bool ok=GameManager.Instance.Map.IsPassable(tx,tz);
                if(_ghost)
                {
                    _ghost.transform.position=new Vector3(tx*GameManager.TileSize,.5f,tz*GameManager.TileSize);
                    var r=_ghost.GetComponent<Renderer>();
                    if(r){var m=r.material;m.color=ok?new Color(0,1,0,.5f):new Color(1,0,0,.5f);}
                }
                if(ms.leftButton.wasPressedThisFrame&&ok)
                { GameManager.Instance.Spawn(_placeType,GameManager.Instance.HumanPlayer,tile); CancelPlace(); }
            }
            if(ms.rightButton.wasPressedThisFrame||(kb!=null&&kb.escapeKey.wasPressedThisFrame)) CancelPlace();
        }

        void CancelPlace(){_placing=false;if(_ghost)Destroy(_ghost);}

        public void Deselect()
        {
            foreach(var u in Selected) if(u!=null) u.SetSelected(false);
            Selected.Clear();
            UIManager.Instance?.ShowSelection(Selected);
        }
    }
}
