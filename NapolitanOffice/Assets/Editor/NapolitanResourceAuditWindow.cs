#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class NapolitanResourceAuditWindow : EditorWindow
{
    private Vector2 _scroll;
    private readonly List<string> _results = new List<string>();

    [MenuItem("Napolitan/Resource Audit Checklist (Patch 02)", false, 50)]
    public static void Open()
    {
        var win = GetWindow<NapolitanResourceAuditWindow>("Patch 02 Resource Audit");
        win.minSize = new Vector2(580, 540);
        win.RunAudit();
    }

    private void RunAudit()
    {
        _results.Clear();
        CheckSprite("UI/bg_title_office", "타이틀 공단 본사 배경");
        CheckSprite("UI/overlay_title_vignette", "타이틀 그라데이션 오버레이");
        CheckSprite("UI/panel_glass_dark", "타이틀 다크 글래스 콘솔");
        CheckSprite("UI/panel_modal_frame", "모달 윈도우 프레임");
        CheckSprite("UI/bg_blueprint_grid", "시설 평면도 2D 청사진 그리드");
        CheckSprite("UI/btn_metal_dark", "9-Slice 기본 버튼");
        CheckSprite("UI/btn_metal_alert", "9-Slice 긴급/경고 버튼");
        CheckSprite("UI/bg_paper_modal", "수칙서 종이 배경");
        CheckSprite("UI/panel_clock_bezel", "디지털 시계 클린 베젤");
        CheckSprite("UI/overlay_crt_scanlines", "바디캠 CRT 스캔라인");
        CheckSprite("UI/overlay_nvg_grain", "야간투시 노이즈 오버레이");
        CheckSprite("UI/gauge_bar_frame", "행동 수치 그래프 프레임");
        CheckSprite("UI/gauge_bar_fill", "행동 수치 그래프 채움");
        CheckSprite("UI/anomaly_capture_default", "공용 인영 녹화 사진");

        CheckSprite("Themes/AQUA/BG/bg_security", "AQUA 경비 관제실 배경");
        CheckSprite("Themes/AQUA/BG/bg_tunnel", "AQUA 수중 터널 배경");
        CheckSprite("Themes/AQUA/BG/bg_lobby", "AQUA 로비 배경");
        CheckSprite("Themes/AQUA/BG/bg_pump", "AQUA 기계/복도 배경");
        CheckSprite("Themes/AQUA/BG/bg_tank", "AQUA 대형 수조홀 배경");
        CheckSprite("Themes/AQUA/ANOMALY/anomaly_capture_default", "AQUA 인영 녹화 사진");

        CheckSprite("Themes/SCHOOL/BG/bg_duty_room", "SCHOOL 야간 당직실 배경");
        CheckSprite("Themes/SCHOOL/BG/bg_hallway", "SCHOOL 본관 복도 배경");
        CheckSprite("Themes/SCHOOL/ANOMALY/anomaly_capture_default", "SCHOOL 인영 녹화 사진");

        string[] sfx = { "sfx_click", "sfx_glitch", "sfx_ink", "sfx_pen", "sfx_alert", "sfx_nvg_on", "sfx_radio_static", "sfx_wrong_choice", "sfx_sudden_event" };
        foreach (var s in sfx)
            CheckAudio($"Common/Audio/{s}", $"공용 효과음 ({s})");

        CheckAudio("Themes/AQUA/Audio/bgm_main", "AQUA 메인 BGM");
        CheckAudio("Themes/SCHOOL/Audio/bgm_main", "SCHOOL 메인 BGM");
        Repaint();
    }

    private void CheckSprite(string path, string label)
    {
        var spr = Resources.Load<Sprite>(path);
        _results.Add(spr != null ? $"[OK] {label}  ({path})" : $"[MISSING] {label}  ({path})");
    }

    private void CheckAudio(string path, string label)
    {
        var clip = Resources.Load<AudioClip>(path);
        _results.Add(clip != null ? $"[OK] {label}  ({path}, {clip.length:F2}s)" : $"[MISSING] {label}  ({path})");
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("Napolitan Office Horror — Patch 02 리소스 자동 검사", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("다시 검사 (Refresh Audit)", GUILayout.Height(28)))
            RunAudit();
        if (GUILayout.Button("이미지 일괄 Sprite 변환", GUILayout.Height(28)))
        {
            NapolitanTextureAutoImporter.ReimportAllGameImages();
            RunAudit();
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(6);
        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        foreach (var r in _results)
        {
            GUI.color = r.StartsWith("[OK]") ? new Color(0.55f, 0.95f, 0.65f) : new Color(1f, 0.45f, 0.45f);
            EditorGUILayout.LabelField(r);
        }
        GUI.color = Color.white;
        EditorGUILayout.EndScrollView();
    }
}
#endif
