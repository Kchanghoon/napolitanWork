using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Napolitan.Core.Data
{
    [Serializable]
    public class ThemeBundle
    {
        public string themeID;
        public string generatedAt;
        public string source;
        public ThemeConfig theme;
        public ThemeTables tables;

        // 런타임 O(1) 조회용 인덱스 (JSON 역직렬화 대상 아님)
        [JsonIgnore] public Dictionary<string, RoomRow> RoomMap { get; private set; }
        [JsonIgnore] public Dictionary<string, ActionRow> ActionMap { get; private set; }
        [JsonIgnore] public Dictionary<string, RuleRow> RuleMap { get; private set; }
        [JsonIgnore] public Dictionary<string, ItemRow> ItemMap { get; private set; }
        [JsonIgnore] public Dictionary<string, TagRow> TagMap { get; private set; }
        [JsonIgnore] public Dictionary<string, ScriptRow> ScriptMap { get; private set; }
        [JsonIgnore] public Dictionary<string, ChoiceRow> ChoiceMap { get; private set; }
        [JsonIgnore] public Dictionary<string, EndingRow> EndingMap { get; private set; }

        // 관계형 그룹 인덱스
        [JsonIgnore] public Dictionary<string, List<ActionRow>> RoomActionsMap { get; private set; }
        [JsonIgnore] public Dictionary<string, List<ChoiceRow>> ScriptChoicesMap { get; private set; }
        [JsonIgnore] public Dictionary<string, List<PoolRow>> PoolEntriesMap { get; private set; }
        [JsonIgnore] public Dictionary<string, List<AppendRow>> TargetAppendsMap { get; private set; }

        public void BuildLookups()
        {
            RoomMap = new Dictionary<string, RoomRow>();
            foreach (var r in tables.Rooms) RoomMap[r.roomID] = r;

            ActionMap = new Dictionary<string, ActionRow>();
            RoomActionsMap = new Dictionary<string, List<ActionRow>>();
            foreach (var a in tables.Actions)
            {
                ActionMap[a.actionID] = a;
                if (!RoomActionsMap.ContainsKey(a.roomID))
                    RoomActionsMap[a.roomID] = new List<ActionRow>();
                RoomActionsMap[a.roomID].Add(a);
            }
            foreach (var list in RoomActionsMap.Values)
                list.Sort((x, y) => (x.order ?? 999).CompareTo(y.order ?? 999));

            RuleMap = new Dictionary<string, RuleRow>();
            foreach (var r in tables.Rules) RuleMap[r.ruleID] = r;

            ItemMap = new Dictionary<string, ItemRow>();
            foreach (var i in tables.Items) ItemMap[i.itemID] = i;

            TagMap = new Dictionary<string, TagRow>();
            foreach (var t in tables.Tags) TagMap[t.tagID] = t;

            PoolEntriesMap = new Dictionary<string, List<PoolRow>>();
            foreach (var p in tables.Pools)
            {
                if (!PoolEntriesMap.ContainsKey(p.poolID))
                    PoolEntriesMap[p.poolID] = new List<PoolRow>();
                PoolEntriesMap[p.poolID].Add(p);
            }

            ScriptMap = new Dictionary<string, ScriptRow>();
            foreach (var s in tables.Scripts) ScriptMap[s.scriptID] = s;

            ChoiceMap = new Dictionary<string, ChoiceRow>();
            ScriptChoicesMap = new Dictionary<string, List<ChoiceRow>>();
            foreach (var c in tables.Choices)
            {
                ChoiceMap[c.choiceID] = c;
                if (!ScriptChoicesMap.ContainsKey(c.scriptID))
                    ScriptChoicesMap[c.scriptID] = new List<ChoiceRow>();
                ScriptChoicesMap[c.scriptID].Add(c);
            }

            TargetAppendsMap = new Dictionary<string, List<AppendRow>>();
            foreach (var ap in tables.Appends)
            {
                if (!TargetAppendsMap.ContainsKey(ap.targetID))
                    TargetAppendsMap[ap.targetID] = new List<AppendRow>();
                TargetAppendsMap[ap.targetID].Add(ap);
            }

            EndingMap = new Dictionary<string, EndingRow>();
            foreach (var e in tables.Endings) EndingMap[e.endingID] = e;
        }
    }

    [Serializable]
    public class ThemeConfig
    {
        public string title => !string.IsNullOrEmpty(themeName) ? themeName : themeID;
        public string subtitle;

        public string themeID;
        public string themeName;
        public string version;
        public string startRoom;
        public string startScript;
        public int startTime;
        public int apStart;
        public int apMax;
        public int moveTime;
        public List<int> mistakePenalty;
        public int coreCount;
        public int randomCount;
        public Dictionary<string, int> slotCaps;
        public int minSilentS1;
        public List<int> moveRuleAt;
        public int lenNarrMax;
        public int lenResultMax;
        public int lenChoiceMax;
        public int lenSystemMax;
        public int endingBodyMin;
        public int endingBodyMax;
    }

    [Serializable]
    public class ThemeTables
    {
        public List<RouteRow> Route = new List<RouteRow>();
        public List<RoomRow> Rooms = new List<RoomRow>();
        public List<ActionRow> Actions = new List<ActionRow>();
        public List<RuleRow> Rules = new List<RuleRow>();
        public List<ItemRow> Items = new List<ItemRow>();
        public List<TagRow> Tags = new List<TagRow>();
        public List<PoolRow> Pools = new List<PoolRow>();
        public List<ScriptRow> Scripts = new List<ScriptRow>();
        public List<ChoiceRow> Choices = new List<ChoiceRow>();
        public List<AppendRow> Appends = new List<AppendRow>();
        public List<EndingRow> Endings = new List<EndingRow>();
    }

    [Serializable]
    public class RouteRow
    {
        public int n;
        public int chance;
        public int cost;
        public string poolID;
        public bool? warn;
        public string note;
}

    [Serializable]
    public class RoomRow
    {
        public string roomID;
        public string name;
        public List<string> connections;
        public string layer;       // BASIC, HIDDEN
        public string enterCond;
        public string bg;
        public string shortDesc;
        public string note;
    }

    [Serializable]
    public class ActionRow
    {
        public string actionID;
        public string roomID;
        public int? order;
        public string label;
        public string showCond;
        public string enableCond;
        public string cost;
        public string repeat;      // ONCE, REPEAT
        public List<string> scripts;
        public string note;
    }

    [Serializable]
    public class RuleRow
    {
        public string ruleID;
        public string category;    // FIXED, POOL, FAKE
        public string slot;
        public string text;
        public string mutType;     // NONE, SILENT, VISUAL, BLACKOUT, ADD
        public string mutCond;
        public string mutText;
        public string mutScript;
        public string safeAction;
        public string trapAction;
        public string note;
    }

    [Serializable]
    public class ItemRow
    {

        public string itemID;
        public string name;
        public string type;        // EQUIP, MAP, CONSUMABLE, KEY, TOOL, CLUE, SPECIAL
        public string mapReveal;   // NONE, BASIC, FULL
        public bool? usable;
        public string useEffect;
        public bool? consumeOnUse;
        public string desc;
        public string note;
    }

    [Serializable]
    public class TagRow
    {
        public string tagID;
        public string kind;        // FLAG, STATUS, TRACE
        public string name;
        public string toast;
        public string desc;
    }

    [Serializable]
    public class PoolRow
    {
        public string poolID;
        public string mode;        // WEIGHTED, SHUFFLE
        public string entryID;
        public int weight;
        public string cond;
        public string note;
    }

    [Serializable]
    public class ScriptRow
    {
        public string scriptID;
        public string kind;        // NARR, ENCOUNTER, SYSTEM, LOG, SILENT, CUT
        public string trigger;     // START, ENTER, GLOBAL, HOOK, MOVE_RULE, REF
        public string roomID;
        public string hook;        // MISTAKE, MUTATE_LOUD, ROUTE_WARN, ROUTE_COST, MOVE_END
        public int? priority;
        public string cond;
        public string ruleID;
        public string text;
        public string effect;
        public List<string> next;
        public bool? shuffle;      // null이면 기본값 true로 처리
        public List<string> fx;
        public string src;
        public string note;
    }

    [Serializable]
    public class ChoiceRow
    {
        public string choiceID;
        public string scriptID;
        public string slot;        // A, B, C, D
        public string label;
        public string role;        // SAFE, TRAP, WRONG, NEUTRAL
        public string showCond;
        public string effect;
        public string resultText;
        public List<string> next;
        public string flow;        // NEXT, RETURN (null이면 NEXT)
        public string note;
    }

    [Serializable]
    public class AppendRow
    {
        public string appendID;
        public string targetID;
        public string position;    // PRE, POST
        public string cond;
        public string style;       // NARR, SYSTEM
        public string text;
        public string note;
    }

    [Serializable]
    public class EndingRow
    {
        public string endingID;
        public int order;
        public string grade;       // TRUE, SURVIVE, HIDDEN, BAD
        public string title;
        public string body;
        public string lastLine;
        public string sysText;
        public string dexHint;
        public string resultHint;
        public string autoCond;
        public List<string> next;
        public List<string> fx;
        public string note;
    }
}