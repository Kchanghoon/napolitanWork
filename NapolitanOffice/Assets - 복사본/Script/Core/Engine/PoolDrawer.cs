using System;
using System.Collections.Generic;
using System.Linq;
using Napolitan.Core.Data;
using Napolitan.Core.DSL;

namespace Napolitan.Core.Engine
{
    public class PoolDrawer
    {
        private readonly ThemeBundle _bundle;
        private readonly RunState _state;
        private readonly Random _rng;

        public PoolDrawer(ThemeBundle bundle, RunState state, Random rng)
        {
            _bundle = bundle;
            _state = state;
            _rng = rng;
        }

        /// <summary>
        /// 풀 ID에서 조건(cond)을 만족하는 최종 스크립트 ID 1개를 추첨합니다.
        /// </summary>
        public string Draw(string poolID)
        {
            if (!_bundle.PoolEntriesMap.TryGetValue(poolID, out var rows) || rows.Count == 0)
                return null;

            string mode = rows[0].mode;
            string selectedEntry = mode == "SHUFFLE"
                ? DrawShuffle(poolID, rows)
                : DrawWeighted(rows);

            if (string.IsNullOrEmpty(selectedEntry))
                return null;

            // 하위 풀(PL_)이면 재귀 추첨
            if (_bundle.PoolEntriesMap.ContainsKey(selectedEntry))
                return Draw(selectedEntry);

            return selectedEntry;
        }

        private string DrawWeighted(List<PoolRow> rows)
        {
            var candidates = new List<(string entryID, int weight)>();
            int totalWeight = 0;

            foreach (var r in rows)
            {
                if (!CondEvaluator.Evaluate(r.cond, _state, _bundle)) continue;
                if (_bundle.PoolEntriesMap.ContainsKey(r.entryID) &&
                    CondEvaluator.CountAvailablePoolEntries(r.entryID, _state, _bundle) <= 0)
                    continue;

                int w = Math.Max(1, r.weight);
                candidates.Add((r.entryID, w));
                totalWeight += w;
            }

            if (candidates.Count == 0 || totalWeight <= 0)
                return null;

            int roll = _rng.Next(totalWeight);
            int acc = 0;
            foreach (var c in candidates)
            {
                acc += c.weight;
                if (roll < acc)
                    return c.entryID;
            }
            return candidates[^1].entryID;
        }

        private string DrawShuffle(string poolID, List<PoolRow> rows)
        {
            if (!_state.shuffleBags.TryGetValue(poolID, out var bag))
            {
                bag = new List<string>();
                _state.shuffleBags[poolID] = bag;
            }

            // 현재 조건을 만족하는 유효 풀 항목 집합
            var validSet = new HashSet<string>(
                rows.Where(r => CondEvaluator.Evaluate(r.cond, _state, _bundle))
                    .Select(r => r.entryID)
            );

            // 백에 남아있는 항목 중 현재도 조건이 유효한 것만 필터링
            bag.RemoveAll(id => !validSet.Contains(id));

            if (bag.Count == 0)
            {
                if (validSet.Count == 0) return null;
                bag.AddRange(validSet);
                ShuffleList(bag);

                // 재셔플 시 직전 항목이 첫 칸에 오지 않도록 조정
                if (bag.Count > 1 &&
                    _state.lastDrawn.TryGetValue(poolID, out string last) &&
                    bag[0] == last)
                {
                    int swapIdx = _rng.Next(1, bag.Count);
                    (bag[0], bag[swapIdx]) = (bag[swapIdx], bag[0]);
                }
            }

            string picked = bag[0];
            bag.RemoveAt(0);
            _state.lastDrawn[poolID] = picked;
            return picked;
        }

        private void ShuffleList<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}