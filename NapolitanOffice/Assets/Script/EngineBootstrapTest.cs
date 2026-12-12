using UnityEngine;
using Napolitan.Core.Data;
using Napolitan.Core.Engine;
using Napolitan.Core.DSL;

public class EngineBootstrapTest : MonoBehaviour
{
    void Start()
    {
        // 1. Step 0 검증: AQUA / SCHOOL 테마 JSON 일괄 로드
        var repo = new ThemeRepository();
        repo.LoadAllThemes();

        // 2. Step 1 검증: RunState 및 조건식·효과식·텍스트 토큰 평가
        var aqua = repo.GetTheme("AQUA");
        if (aqua == null)
        {
            Debug.LogError("[테스트 실패] AQUA 테마를 불러오지 못했습니다. Assets/Resources/Themes/ 경로를 확인하세요.");
            return;
        }

        var state = new RunState(aqua, 12345);
        state.items.Add("AQUA_IT_FLASH");
        state.time = 240; // 04:00
        state.lastSystemValue = 15;

        bool condOk = CondEvaluator.Evaluate("HAS:AQUA_IT_FLASH & (TIME>=04:00 | MISTAKE>=2)", state, aqua);
        var ops = EffectParser.Parse("AP-=25; GIVE:AQUA_IT_KEY; MISTAKE+=1");
        string msg = TextFormatter.Format("현재 {time}, 행동력 -{n}. <red>경고</red>", state, aqua);

        Debug.Log($"[Step1 검증 성공] Cond={condOk}, Ops={ops.Count}개, Msg={msg}");
    }
}