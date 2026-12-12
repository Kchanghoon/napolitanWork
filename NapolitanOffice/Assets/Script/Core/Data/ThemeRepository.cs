using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace Napolitan.Core.Data
{
    public class ThemeRepository
    {
        public IEnumerable<ThemeBundle> GetAllThemes() => _loadedBundles.Values;
        private const string THEME_RESOURCE_ROOT = "Themes";
        private readonly Dictionary<string, ThemeBundle> _loadedBundles = new Dictionary<string, ThemeBundle>();

        public IReadOnlyDictionary<string, ThemeBundle> LoadedBundles => _loadedBundles;

        /// <summary>
        /// Resources/Themes/ 하위의 모든 ThemeBundle_*.json 파일을 일괄 로드합니다.
        /// (신규 테마 추가 시 파일만 배치하면 자동 등록)
        /// </summary>
        public void LoadAllThemes()
        {
            _loadedBundles.Clear();
            TextAsset[] jsonAssets = Resources.LoadAll<TextAsset>(THEME_RESOURCE_ROOT);

            foreach (var asset in jsonAssets)
            {
                if (!asset.name.StartsWith("ThemeBundle_")) continue;

                var bundle = ParseBundle(asset.text);
                if (bundle != null && !string.IsNullOrEmpty(bundle.themeID))
                {
                    _loadedBundles[bundle.themeID] = bundle;
                    Debug.Log($"[ThemeRepository] 테마 로드 완료: {bundle.themeID} ({bundle.theme.themeName}) - 노드 {bundle.tables.Scripts.Count}개");
                }
            }
        }

        public ThemeBundle GetTheme(string themeID)
        {
            if (_loadedBundles.TryGetValue(themeID, out var bundle))
                return bundle;

            // 미로드 상태일 경우 단건 로드 시도
            TextAsset asset = Resources.Load<TextAsset>($"{THEME_RESOURCE_ROOT}/ThemeBundle_{themeID}");
            if (asset == null)
            {
                Debug.LogError($"[ThemeRepository] 테마 파일을 찾을 수 없습니다: ThemeBundle_{themeID}.json");
                return null;
            }

            var parsed = ParseBundle(asset.text);
            if (parsed != null)
                _loadedBundles[themeID] = parsed;
            return parsed;
        }

        private ThemeBundle ParseBundle(string jsonText)
        {
            var settings = new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore,
                MissingMemberHandling = MissingMemberHandling.Ignore
            };

            var bundle = JsonConvert.DeserializeObject<ThemeBundle>(jsonText, settings);
            bundle?.BuildLookups();
            return bundle;
        }
    }
}