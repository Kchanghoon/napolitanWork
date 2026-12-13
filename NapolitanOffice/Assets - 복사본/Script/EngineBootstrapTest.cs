using UnityEngine;
using Napolitan.Core.Data;
using Napolitan.Core.Engine;
using Napolitan.UI;

public class EngineBootstrapTest : MonoBehaviour
{
    [SerializeField] private string startThemeId = "AQUA"; // 또는 "SCHOOL"

    void Start()
    {
        var repo = new ThemeRepository();
        var bundle = repo.GetTheme(startThemeId);

        var engine = new GameEngine(bundle);
        var ui = FindObjectOfType<InGameUIController>();
        ui.BindEngine(engine);

        engine.StartNewGame();
    }
}