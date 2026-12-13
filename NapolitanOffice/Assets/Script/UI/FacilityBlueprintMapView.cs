using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Napolitan.Core.Data;
using Napolitan.Core.Engine;
using Napolitan.Core.DSL;
using Napolitan.Core.Upgrade;

namespace Napolitan.UI
{
    public class FacilityBlueprintMapView : MonoBehaviour
    {
        [SerializeField] private RectTransform mapBoardRoot;
        [SerializeField] private TMP_Text txtMapHeaderInfo;
        [SerializeField] private TMP_Text txtMapLegend;

        private readonly List<GameObject> _spawned = new List<GameObject>();

        private static readonly Color ColCorridorActive = new Color(0.24f, 0.80f, 0.98f, 0.90f);
        private static readonly Color ColCorridorIdle   = new Color(0.30f, 0.42f, 0.54f, 0.45f);
        private static readonly Color ColNodeCurrent    = new Color(0.12f, 0.36f, 0.28f, 0.96f);
        private static readonly Color ColNodeReachable  = new Color(0.09f, 0.24f, 0.38f, 0.96f);
        private static readonly Color ColNodeLocked     = new Color(0.06f, 0.09f, 0.14f, 0.84f);
        private static readonly Color ColBorderCurrent  = new Color(0.99f, 0.86f, 0.34f, 1.00f);
        private static readonly Color ColBorderReach    = new Color(0.32f, 0.80f, 0.99f, 0.95f);
        private static readonly Color ColBorderLocked   = new Color(0.30f, 0.40f, 0.52f, 0.55f);

        public void RenderMap(GameEngine engine, Action<string> onSelectRoom)
        {
            ClearBoard();
            if (engine == null || engine.Bundle == null || engine.State == null || mapBoardRoot == null)
                return;

            var bundle = engine.Bundle;
            var state = engine.State;
            var reachableSet = new HashSet<string>(engine.GetAvailableDestinations().Select(r => r.roomID));

            bool hasFullMap = state.items.Any(id =>
                bundle.ItemMap.TryGetValue(id, out var it) && it.mapReveal == "FULL");

            var visibleRooms = new List<RoomRow>();
            foreach (var kv in bundle.RoomMap)
            {
                var room = kv.Value;
                if (room == null) continue;
                bool isHidden = room.layer == "HIDDEN";
                if (isHidden && !hasFullMap && state.GetVisits(room.roomID) == 0 && !reachableSet.Contains(room.roomID))
                {
                    if (!CondEvaluator.Evaluate(room.enterCond, state, bundle))
                        continue;
                }
                visibleRooms.Add(room);
            }

            if (txtMapHeaderInfo != null)
            {
                string curName = bundle.RoomMap.TryGetValue(state.currentRoom, out var cr) ? cr.name : state.currentRoom;
                txtMapHeaderInfo.text = $"현재 위치: <color=#FDE047><b>{curName}</b></color>  |  이동 가능 구역: <color=#38BDF8><b>{reachableSet.Count}곳</b></color>";
            }

            if (txtMapLegend != null)
                txtMapLegend.text = "<color=#FDE047>● 현재 위치</color>   <color=#38BDF8>■ 이동 가능(터치)</color>   <color=#64748B>□ 인접 외</color>   <color=#F87171>▲ 인영 기록</color>";

            if (visibleRooms.Count == 0) return;

            Canvas.ForceUpdateCanvases();
            var positions = ComputeBlueprintLayout(visibleRooms, state.currentRoom, bundle);
            Vector2 boardSize = mapBoardRoot.rect.size;
            if (boardSize.x < 100f || boardSize.y < 100f)
                boardSize = new Vector2(880f, 960f);

            var drawnEdges = new HashSet<string>();
            foreach (var room in visibleRooms)
            {
                if (room.connections == null || !positions.ContainsKey(room.roomID)) continue;
                foreach (var targetId in room.connections)
                {
                    if (!positions.ContainsKey(targetId)) continue;
                    string edgeKey = string.CompareOrdinal(room.roomID, targetId) < 0
                        ? $"{room.roomID}|{targetId}"
                        : $"{targetId}|{room.roomID}";
                    if (!drawnEdges.Add(edgeKey)) continue;

                    bool isActiveEdge =
                        (room.roomID == state.currentRoom && reachableSet.Contains(targetId)) ||
                        (targetId == state.currentRoom && reachableSet.Contains(room.roomID));

                    Vector2 p1 = NormalizedToBoard(positions[room.roomID], boardSize);
                    Vector2 p2 = NormalizedToBoard(positions[targetId], boardSize);
                    CreateCorridorLine(p1, p2, isActiveEdge ? ColCorridorActive : ColCorridorIdle, isActiveEdge ? 6f : 3f);
                }
            }

            foreach (var room in visibleRooms)
            {
                if (!positions.TryGetValue(room.roomID, out var normPos)) continue;
                bool isCurrent = room.roomID == state.currentRoom;
                bool isReachable = reachableSet.Contains(room.roomID);
                int visits = state.GetVisits(room.roomID);
                bool hasAnomaly = OfficeCareerManager.Profile.discoveredAnomalies.Contains($"{bundle.themeID}_{room.roomID}");

                Vector2 anchored = NormalizedToBoard(normPos, boardSize);
                CreateRoomNode(room, anchored, isCurrent, isReachable, visits, hasAnomaly, onSelectRoom);
            }
        }

        private Dictionary<string, Vector2> ComputeBlueprintLayout(List<RoomRow> rooms, string startRoomId, ThemeBundle bundle)
        {
            var result = new Dictionary<string, Vector2>();
            var roomSet = new HashSet<string>(rooms.Select(r => r.roomID));
            var depth = new Dictionary<string, int>();
            var q = new Queue<string>();

            string root = roomSet.Contains(startRoomId) ? startRoomId : rooms[0].roomID;
            depth[root] = 0;
            q.Enqueue(root);

            while (q.Count > 0)
            {
                string cur = q.Dequeue();
                if (!bundle.RoomMap.TryGetValue(cur, out var r) || r.connections == null) continue;
                foreach (var nxt in r.connections)
                {
                    if (!roomSet.Contains(nxt) || depth.ContainsKey(nxt)) continue;
                    depth[nxt] = depth[cur] + 1;
                    q.Enqueue(nxt);
                }
            }

            int maxD = depth.Count > 0 ? depth.Values.Max() : 0;
            foreach (var r in rooms)
            {
                if (!depth.ContainsKey(r.roomID))
                    depth[r.roomID] = maxD + 1;
            }

            var layers = rooms.GroupBy(r => depth[r.roomID]).OrderBy(g => g.Key).ToList();
            int layerCount = Mathf.Max(1, layers.Count);

            for (int li = 0; li < layers.Count; li++)
            {
                var group = layers[li].OrderBy(r => r.roomID).ToList();
                float y = layerCount == 1 ? 0.5f : Mathf.Lerp(0.16f, 0.84f, (float)li / (layerCount - 1));

                for (int ci = 0; ci < group.Count; ci++)
                {
                    float x = group.Count == 1
                        ? 0.5f
                        : Mathf.Lerp(0.18f, 0.82f, (float)ci / (group.Count - 1));
                    if (group.Count > 1 && li % 2 == 1)
                        x = Mathf.Clamp(x + 0.03f, 0.16f, 0.84f);

                    result[group[ci].roomID] = new Vector2(x, y);
                }
            }
            return result;
        }

        private Vector2 NormalizedToBoard(Vector2 norm, Vector2 boardSize)
        {
            float px = (norm.x - 0.5f) * boardSize.x;
            float py = (norm.y - 0.5f) * boardSize.y;
            return new Vector2(px, py);
        }

        private void CreateCorridorLine(Vector2 p1, Vector2 p2, Color col, float thickness)
        {
            var go = new GameObject("BlueprintCorridor", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(mapBoardRoot, false);
            _spawned.Add(go);

            var img = go.GetComponent<Image>();
            img.color = col;
            img.raycastTarget = false;

            Vector2 diff = p2 - p1;
            float len = diff.magnitude;
            float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(len, thickness);
            rt.anchoredPosition = (p1 + p2) * 0.5f;
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void CreateRoomNode(RoomRow room, Vector2 pos, bool isCurrent, bool isReachable, int visits, bool hasAnomaly, Action<string> onSelectRoom)
        {
            var go = new GameObject($"MapNode_{room.roomID}", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(mapBoardRoot, false);
            _spawned.Add(go);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(226f, 118f);
            rt.anchoredPosition = pos;

            var img = go.GetComponent<Image>();
            img.color = isCurrent ? ColNodeCurrent : (isReachable ? ColNodeReachable : ColNodeLocked);

            var outline = go.AddComponent<Outline>();
            outline.effectColor = isCurrent ? ColBorderCurrent : (isReachable ? ColBorderReach : ColBorderLocked);
            outline.effectDistance = isCurrent ? new Vector2(3f, -3f) : new Vector2(2f, -2f);

            var btn = go.GetComponent<Button>();
            btn.interactable = isReachable;
            if (isReachable && onSelectRoom != null)
            {
                string capturedId = room.roomID;
                btn.onClick.AddListener(() => onSelectRoom(capturedId));
            }

            var txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(go.transform, false);
            var trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(10, 8); trt.offsetMax = new Vector2(-10, -8);

            var tmp = txtGo.GetComponent<TextMeshProUGUI>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;

            string statusLine;
            if (isCurrent)
                statusLine = "<color=#FDE047>● 현재 위치</color>";
            else if (isReachable)
                statusLine = visits == 0 ? "<color=#38BDF8>▸ 이동 [미탐색]</color>" : $"<color=#38BDF8>▸ 이동 [방문 {visits}]</color>";
            else
                statusLine = visits == 0 ? "<color=#64748B>미방문 구역</color>" : $"<color=#94A3B8>방문 {visits}회</color>";

            string anomBadge = hasAnomaly ? " <color=#F87171>▲</color>" : "";
            tmp.fontSize = 22f * Mathf.Clamp(OfficeCareerManager.FontScale, 0.85f, 1.15f);
            tmp.text = $"<b>{room.name}</b>{anomBadge}\n<size=19>{statusLine}</size>";
            tmp.color = Color.white;
        }

        private void ClearBoard()
        {
            for (int i = 0; i < _spawned.Count; i++)
            {
                if (_spawned[i] != null) Destroy(_spawned[i]);
            }
            _spawned.Clear();
        }
    }
}
