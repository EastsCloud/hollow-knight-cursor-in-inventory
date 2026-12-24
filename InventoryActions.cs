using System.Collections;
using UnityEngine;

namespace InventoryPointer
{
    public sealed partial class Pointer
    {
        // Consumers see a click on release, never a drag. Coordinates have a top-left origin.
        public static event System.Func<Vector2, bool> InventoryClick;
        private bool tracking, dragging, panelAtPress, selecting;
        private Vector2 origin, previous;
        private GameObject pressedPane;
        private GameMap map;
        private Camera hud;
        private float lastWheel;

        private static GameObject Field(PlayMakerFSM f, string name)
        {
            if (!f) return null;
            var v = f.FsmVariables.FindFsmGameObject(name);
            return v == null ? null : v.Value;
        }

        private static bool InPane(PlayMakerFSM inv, GameObject pane, string kind)
        {
            return pane && (pane == Field(inv, kind + " Pane") || pane.name == kind ||
                pane.name == kind + " Pane" || (kind == "Map" && pane.name == "World Map"));
        }

        private static PlayMakerFSM Machine(GameObject root, string requiredState)
        {
            if (!root) return null;
            foreach (var fsm in root.GetComponentsInChildren<PlayMakerFSM>(false))
            {
                if (!fsm.isActiveAndEnabled || fsm.FsmStates == null) continue;
                foreach (var state in fsm.FsmStates)
                    if (state.Name == requiredState) return fsm;
            }
            return null;
        }

        private void HandleInventory()
        {
            var gm = GameManager.instance;
            if (!Visible || !gm || !gm.inventoryFSM || gm.IsInSceneTransition)
            {
                tracking = false;
                return;
            }
            var inv = gm.inventoryFSM;
            if (!extraPanel && inv.ActiveStateName != "Opened") { tracking = false; return; }
            var pane = Field(inv, "Current Pane");
            if (!hud && GameCameras.instance) hud = GameCameras.instance.hudCamera;
            bool onMap = !extraPanel && InPane(inv, pane, "Map");
            if (onMap && gm.gameMap && (!map || !map.isActiveAndEnabled))
                map = gm.gameMap.GetComponentInChildren<GameMap>(true);
            var pos = Position;
            if (LeftPressed)
            {
                tracking = true;
                dragging = false;
                pressedPane = pane;
                panelAtPress = extraPanel;
                previous = origin = pos;
            }
            if (tracking && (pressedPane != pane || panelAtPress != extraPanel)) tracking = false;
            if (tracking)
            {
                float threshold = Mathf.Max(6f, Screen.height * .007f);
                if ((pos - origin).sqrMagnitude > threshold * threshold) dragging = true;
                if (dragging && onMap && hud && map && map.canPan && map.isActiveAndEnabled)
                {
                    Vector3 d = hud.ScreenToWorldPoint(ScreenPoint(pos)) - hud.ScreenToWorldPoint(ScreenPoint(previous));
                    d.z = 0;
                    map.transform.position += d;
                    map.KeepWithinBounds();
                }
                previous = pos;
                if (Input.GetMouseButtonUp(0))
                {
                    tracking = false;
                    if (!dragging) Click(inv, pane, pos, onMap);
                }
                else if (!Input.GetMouseButton(0)) tracking = false;
            }
            if (tracking || extraPanel || !pane) return;
            float wheel = Input.mouseScrollDelta.y;
            bool back = Input.GetMouseButtonDown(1);
            if (!back && (wheel == 0 || Time.unscaledTime - lastWheel < .105f)) return;
            lastWheel = Time.unscaledTime;
            if (onMap)
            {
                var ui = Machine(pane, "Zoomed In") ?? Machine(inv.gameObject, "Zoomed In");
                if (ui && ui.ActiveStateName == "Zoomed In" && (back || wheel < 0))
                {
                    ui.SendEvent("UI CANCEL");
                    return;
                }
                if (wheel > 0 && ui && ui.ActiveStateName != "Zoomed In") Zoom(ui, pos);
            }
            if (back) inv.SendEvent("CLOSE");
            else if (InPane(inv, pane, "Journal"))
            {
                var journal = Machine(pane, "Check Up");
                if (journal) journal.SendEvent(wheel > 0 ? "UI UP" : "UI DOWN");
            }
        }

        private Vector3 ScreenPoint(Vector2 p)
        {
            return new Vector3(p.x, Screen.height - p.y, hud.nearClipPlane + 1);
        }

        private Vector2 ScreenPos(Vector3 world)
        {
            var p = hud.WorldToScreenPoint(world);
            return new Vector2(p.x, Screen.height - p.y);
        }

        private bool Hit(GameObject obj, Vector2 pos, float radius)
        {
            if (!obj || !obj.activeInHierarchy) return false;
            float r = Screen.height * radius;
            if ((ScreenPos(obj.transform.position) - pos).sqrMagnitude <= r * r) return true;
            foreach (var renderer in obj.GetComponentsInChildren<Renderer>(false))
            {
                if (!renderer.enabled) continue;
                var bounds = renderer.bounds;
                var min = ScreenPos(bounds.min);
                var max = ScreenPos(bounds.max);
                if (Mathf.Abs(max.x - min.x) > Screen.width * .25f) continue;
                if (pos.x >= Mathf.Min(min.x,max.x)-4 && pos.x <= Mathf.Max(min.x,max.x)+4 &&
                    pos.y >= Mathf.Min(min.y,max.y)-4 && pos.y <= Mathf.Max(min.y,max.y)+4) return true;
            }
            return false;
        }

        private void Click(PlayMakerFSM inv, GameObject pane, Vector2 p, bool onMap)
        {
            var callbacks = InventoryClick;
            if (callbacks != null)
                foreach (System.Func<Vector2,bool> callback in callbacks.GetInvocationList())
                    if (callback(p)) return;
            if (extraPanel || !hud || !pane || selecting) return;
            var ui = onMap ? (Machine(pane, "Zoomed In") ?? Machine(inv.gameObject, "Zoomed In")) : null;
            if (ui && ui.ActiveStateName == "Zoomed In") return;
            foreach (string side in new string[]{"L","R"})
            {
                if (!Hit(Field(inv,"Arrow "+side),p,.037f) &&
                    !Hit(Field(inv,"Pane Arrow "+side),p,.037f) &&
                    !Hit(Field(inv,"Pane Name "+side+" Obj"),p,.028f)) continue;
                inv.SendEvent("MOVE PANE "+side);
                return;
            }
            if (onMap) Zoom(ui, p);
            else if (InPane(inv,pane,"Charm") || pane.name == "Charms") Charm(inv,pane,p);
        }

        private void Zoom(PlayMakerFSM ui, Vector2 pos)
        {
            if (!ui || !map || !hud || ui.ActiveStateName == "Zoomed In") return;
            GameObject[] areas = {map.areaCliffs,map.areaGreenpath,map.areaFogCanyon,map.areaFungalWastes,
                map.areaDeepnest,map.areaAncientBasin,map.areaWaterways,map.areaCity,map.areaCrossroads,
                map.areaDirtmouth,map.areaCrystalPeak,map.areaRestingGrounds,map.areaKingdomsEdge,map.areaQueensGardens};
            string[] states = {"Cliffs","Greenpath","Fog Canyon","Fungus","Deepnest","Ancient Basin",
                "Waterways","City","Crossroads","Town","Mines","Resting Grounds","Outskirts","Royal Gardens"};
            if (System.Array.IndexOf(states,ui.ActiveStateName)<0 && ui.ActiveStateName!="Hive" &&
                ui.ActiveStateName!="Arrow L" && ui.ActiveStateName!="Arrow R") return;
            float best = float.MaxValue;
            string target = null;
            for (int i=0;i<areas.Length;i++)
            {
                if (!areas[i] || !areas[i].activeInHierarchy) continue;
                foreach (var sprite in areas[i].GetComponentsInChildren<SpriteRenderer>(false))
                {
                    if (!sprite.enabled || !sprite.sprite || sprite.color.a < .03f) continue;
                    var b = sprite.bounds;
                    var c = ScreenPos(b.center);
                    var extent = ScreenPos(b.max)-c;
                    float dx = Mathf.Max(0,Mathf.Abs(pos.x-c.x)-Mathf.Abs(extent.x));
                    float dy = Mathf.Max(0,Mathf.Abs(pos.y-c.y)-Mathf.Abs(extent.y));
                    if (dx*dx+dy*dy > Screen.height*Screen.height*.0016f) continue;
                    float score = dx*dx+dy*dy + (pos-c).sqrMagnitude*.02f;
                    if (score >= best) continue;
                    best = score;
                    target = sprite.name.StartsWith("Hive_") ? "Hive" : states[i];
                }
            }
            if (target == null) return;
            if (ui.ActiveStateName != target) ui.SetState(target);
            if (ui.ActiveStateName == target) ui.SendEvent("UI CONFIRM");
        }

        private void Charm(PlayMakerFSM inv, GameObject pane, Vector2 pos)
        {
            var ui = Machine(pane,"Idle Collection") ?? Machine(inv.gameObject,"Idle Collection");
            if (!ui || (ui.ActiveStateName!="Idle Collection" && ui.ActiveStateName!="Idle Equipped" &&
                ui.ActiveStateName!="Arrow L" && ui.ActiveStateName!="Arrow R")) return;
            float best = Screen.height*.034f;
            int index = -1;
            bool equipped = false;
            var boards = Field(ui, "Backboards") ?? pane;
            foreach (var board in boards.GetComponentsInChildren<InvCharmBackboard>(false))
            {
                int slot;
                if (!board.name.StartsWith("BB ") || !int.TryParse(board.name.Substring(3),out slot)) continue;
                float dist = (ScreenPos(board.transform.position)-pos).magnitude;
                if (dist >= best) continue;
                best = dist;
                index = slot;
            }
            var equippedRoot = Field(ui, "Equipped Charms") ?? pane;
            var row = equippedRoot.GetComponentInChildren<BuildEquippedCharms>();
            if (row && row.instanceList!=null)
                for (int i=0;i<row.instanceList.Count;i++)
                {
                    var item=row.instanceList[i];
                    if (!item || !item.activeInHierarchy || item==row.nextDot) continue;
                    float dist=(ScreenPos(item.transform.position)-pos).magnitude;
                    if (dist>=best) continue;
                    best=dist;
                    equipped=true;
                    index=i+1;
                }
            if (index<0) return;
            Debug.Log("[CursorInInventory] charm slot="+index+" equipped="+equipped);
            var slotVar=ui.FsmVariables.FindFsmInt(equipped?"Current Item Number":"Collection Pos");
            if (slotVar==null) return;
            slotVar.Value=index;
            // Select through the vanilla FSM. Its confirm path enforces bench, costs
            // and special charm restrictions, including the overcharm sequence.
            ui.SetState(equipped?"Get Selected":"Charm Collected?");
            StartCoroutine(ConfirmCharm(inv,pane,ui,equipped,index));
        }

        private IEnumerator ConfirmCharm(PlayMakerFSM inv, GameObject pane, PlayMakerFSM ui, bool equipped, int index)
        {
            selecting=true;
            try
            {
                float limit=Time.unscaledTime+.35f;
                do
                {
                    yield return null;
                    if (!inv || !ui || !pane || !Visible || inv.ActiveStateName!="Opened" ||
                        Field(inv,"Current Pane")!=pane || !ui.isActiveAndEnabled) yield break;
                    if (ui.ActiveStateName!=(equipped?"Idle Equipped":"Idle Collection")) continue;
                    var selected=ui.FsmVariables.FindFsmInt(equipped?"Current Item Number":"Collection Pos");
                    if (selected!=null && selected.Value==index) ui.SendEvent("UI CONFIRM");
                    yield break;
                } while (Time.unscaledTime<limit);
            }
            finally { selecting=false; }
        }
    }
}
