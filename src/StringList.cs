using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace Fisherman;

public class StringList
{
    public readonly List<string> list;
    public StringList(List<string> list) => this.list = list;
    public StringList() => list = [];
    public StringList(params string[] lines) => list = lines.ToList();
    public StringList(string cfg) => list = cfg.Split(';').ToList();

    public override string ToString() => string.Join(";", list);

    public static readonly ConfigManager.ConfigurationManagerAttributes attributes =
        new ConfigManager.ConfigurationManagerAttributes { CustomDrawer = DrawConfigTable };
    public static void DrawConfigTable(ConfigEntryBase cfg)
    {
        var locked = cfg.Description.Tags
            .Select(a =>
                a.GetType().Name == "ConfigurationManagerAttributes"
                    ? (bool?)a.GetType().GetField("ReadOnly")?.GetValue(a)
                    : null).FirstOrDefault(v => v != null) ?? false;
        List<string> list = new StringList((string)cfg.BoxedValue).list;
        if (list.Count <= 0) list.Add("");
        List<string> newList = [];
        var wasUpdated = false;

        GUILayout.BeginVertical();
        for (int i = 0; i < list.Count; ++i)
        {
            var line = list[i];
            GUILayout.BeginHorizontal();
            var newLine = GUILayout.TextField(line, new GUIStyle(GUI.skin.textField));
            var str = locked ? line : newLine;
            wasUpdated = wasUpdated || str != line;
            
            bool removeClicked = GUILayout.Button("x", new GUIStyle(GUI.skin.button) { fixedWidth = 21 }) && !locked;
            bool addClicked = GUILayout.Button("+", new GUIStyle(GUI.skin.button) { fixedWidth = 21 }) && !locked;

            if (removeClicked)
            {
                wasUpdated = true;
            }
            else
            {
                newList.Add(str);
            }

            if (addClicked)
            {
                wasUpdated = true;
                newList.Add("");
            }
            
            GUILayout.EndHorizontal();
        }
        
        GUILayout.EndVertical();

        if (wasUpdated)
        {
            cfg.BoxedValue = new StringList(newList).ToString();
        }
    }
}