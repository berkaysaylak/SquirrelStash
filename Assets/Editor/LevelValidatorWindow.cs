using System.Collections.Generic;
using System.IO;
using System.Linq;
using SquirrelStash.Core.Data;
using UnityEditor;
using UnityEngine;

public sealed class LevelValidatorWindow : EditorWindow
{
    private const string LevelFolder = "Assets/StreamingAssets/Levels";
    private List<string> _report = new List<string>();
    private Vector2 _scroll;

    [MenuItem("Squirrel Stash/Level Validator")]
    private static void Open() => GetWindow<LevelValidatorWindow>("Level Validator");

    private void OnGUI()
    {
        if (GUILayout.Button("Tum levelleri denetle")) _report = ValidateAll();
        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        foreach (var line in _report) EditorGUILayout.LabelField(line, EditorStyles.wordWrappedLabel);
        EditorGUILayout.EndScrollView();
    }

    public static List<string> ValidateAll()
    {
        var report = new List<string>();
        var files = Directory.GetFiles(LevelFolder, "level_*.json").OrderBy(f => f).ToArray();
        if (files.Length == 0) report.Add("HATA: level dosyasi yok");

        for (var i = 0; i < files.Length; i++)
            if (Path.GetFileName(files[i]) != $"level_{i + 1:000}.json")
            {
                report.Add($"HATA: level sirasi {i + 1} numarada kopuk");
                break;
            }

        foreach (var file in files)
        {
            var name = Path.GetFileName(file);
            var errors = Validate(name, File.ReadAllText(file));
            if (errors.Count == 0) report.Add("OK: " + name);
            else report.AddRange(errors.Select(e => "HATA: " + name + " - " + e));
        }
        return report;
    }

    private static List<string> Validate(string fileName, string json)
    {
        var errors = new List<string>();
        LevelData level;
        try { level = JsonUtility.FromJson<LevelData>(json); }
        catch (System.ArgumentException e) { errors.Add("JSON okunamadi: " + e.Message); return errors; }

        if (fileName != $"level_{level.levelId:000}.json") errors.Add("levelId dosya adiyla uyusmuyor");
        if (level.moveLimit <= 0) errors.Add("moveLimit > 0 olmali");
        if (!json.Contains("\"evolutionRules\"")) errors.Add("evolutionRules eksik");
        if (!json.Contains("\"extraMovesConfig\"") || level.extraMovesConfig.amount <= 0) errors.Add("extraMovesConfig eksik veya gecersiz");
        if (json.Contains("\"timer\"") || json.Contains("\"timeLimit\"")) errors.Add("sure alani yasak");
        if (level.boardItems == null || level.boardItems.Count == 0) { errors.Add("boardItems bos"); return errors; }
        if (level.goals == null || level.goals.Count == 0) { errors.Add("goals bos"); return errors; }

        foreach (var item in level.boardItems)
        {
            if (ItemDatabase.IsOverlay(item.itemId) && item.hp <= 0) errors.Add(item.itemId + " icin hp > 0 olmali");
            if (!ItemDatabase.Exists(item.itemId)) errors.Add("bilinmeyen itemId: " + item.itemId);
            if (item.count <= 0) errors.Add(item.itemId + " sayisi > 0 olmali");
            if (ItemDatabase.IsMatchable(item.itemId) && item.count % 3 != 0) errors.Add(item.itemId + " sayisi 3 un kati degil");
            if (ItemDatabase.IsBlocker(item.itemId) && item.hp <= 0) errors.Add(item.itemId + " icin hp > 0 olmali");
        }

        if (level.boardItems.Where(i => ItemDatabase.IsBlocker(i.itemId)).Sum(i => i.count) > 5) errors.Add("en fazla 5 engel yerlestirilebilir");
        if (level.boardItems.Where(i => ItemDatabase.IsStoryDrop(i.itemId)).Sum(i => i.count) > 3) errors.Add("en fazla 3 hikaye objesi yerlestirilebilir");

        foreach (var goal in level.goals)
        {
            if (goal.type == "Boss")
            {
                if (goal.itemId != "Crow" || goal.count <= 0) errors.Add("gecersiz boss hedefi");
                continue;
            }
            var available = level.boardItems.Where(i => i.itemId == goal.itemId).Sum(i => i.count);
            if (goal.count <= 0 || (goal.type == "Match" ? available == 0 : goal.count > available)) errors.Add($"hedef {goal.type}/{goal.itemId} karsilanamiyor");

            var typeMatches =
                (goal.type == "Match" && ItemDatabase.IsMatchable(goal.itemId)) ||
                (goal.type == "BlockerBreak" && (ItemDatabase.IsBlocker(goal.itemId) || ItemDatabase.IsOverlay(goal.itemId))) ||
                (goal.type == "DropToGround" && ItemDatabase.IsStoryDrop(goal.itemId));
            if (!typeMatches) errors.Add($"hedef tipi ve itemId uyumsuz: {goal.type}/{goal.itemId}");
        }
        return errors;
    }
}
