using System.Linq;
using UnityEngine;
using Napolitan.Core.Data;
using Napolitan.Core.Engine;

public class EngineBootstrapTest : MonoBehaviour
{
    void Start()
    {
        var repo = new ThemeRepository();
        var aqua = repo.GetTheme("AQUA");

        var engine = new GameEngine(aqua);
        engine.OnTextOutput += line => Debug.Log($"[{line.Style}] {line.Text}");
        engine.OnGameEnded += end => Debug.Log($"=== 엔딩 도달: [{end.grade}] {end.title} ===");

        engine.StartNewGame(42);

        // 최대 30턴 동안 선택지/팝업/행동/이동을 무작위로 자동 진행
        for (int step = 0; step < 30 && engine.Phase != EnginePhase.Ended; step++)
        {
            if (engine.Phase == EnginePhase.AwaitingUi)
            {
                Debug.Log($"[UI 대기 해제] {engine.PendingUiCommand}");
                engine.CompletePendingUi();
            }
            else if (engine.Phase == EnginePhase.AwaitingChoice)
            {
                var pick = engine.CurrentChoices[0];
                Debug.Log($"[선택] {pick.label}");
                engine.SelectChoice(pick.choiceID);
            }
            else if (engine.Phase == EnginePhase.Idle)
            {
                var acts = engine.GetAvailableActions().Where(engine.IsActionEnabled).ToList();
                if (acts.Count > 0 && Random.value < 0.5f)
                {
                    Debug.Log($"[행동] {acts[0].label}");
                    engine.ExecuteAction(acts[0].actionID);
                }
                else
                {
                    var dests = engine.GetAvailableDestinations();
                    var dest = dests[Random.Range(0, dests.Count)];
                    Debug.Log($"[이동] -> {dest.name} ({engine.State.FormatTime()}, AP:{engine.State.ap})");
                    engine.MoveTo(dest.roomID);
                }
            }
        }
    }
}