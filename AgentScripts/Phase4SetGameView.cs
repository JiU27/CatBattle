using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class Phase4SetGameView
{
    public static string Size1280()
    {
        return Set(1280, 720);
    }

    public static string Size844()
    {
        return Set(844, 390);
    }

    public static string Size390()
    {
        return Set(390, 844);
    }

    public static string Size390x740()
    {
        return Set(390, 740);
    }

    public static string Set(int width, int height)
    {
        var gameViewType = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
        if (gameViewType == null)
            return "GameView type missing";
        var window = EditorWindow.GetWindow(gameViewType);
        window.Show();
        window.Focus();

        var sizesType = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizes");
        var singletonType = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        var instance = singletonType.GetProperty("instance").GetValue(null, null);
        var group = sizesType.GetMethod("GetGroup").Invoke(instance, new object[] { 0 });
        var groupType = group.GetType();
        int builtin = (int)groupType.GetMethod("GetBuiltinCount").Invoke(group, null);
        int custom = (int)groupType.GetMethod("GetCustomCount").Invoke(group, null);
        int index = -1;
        for (int i = 0; i < builtin + custom; i++)
        {
            var size = groupType.GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
            int w = (int)size.GetType().GetProperty("width").GetValue(size, null);
            int h = (int)size.GetType().GetProperty("height").GetValue(size, null);
            if (w == width && h == height)
            {
                index = i;
                break;
            }
        }
        if (index < 0)
        {
            var sizeType = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSize");
            var sizeTypeEnum = typeof(Editor).Assembly.GetType("UnityEditor.GameViewSizeType");
            var ctor = sizeType.GetConstructor(new[] { sizeTypeEnum, typeof(int), typeof(int), typeof(string) });
            var fixedRes = Enum.Parse(sizeTypeEnum, "FixedResolution");
            var newSize = ctor.Invoke(new object[] { fixedRes, width, height, width + "x" + height });
            groupType.GetMethod("AddCustomSize").Invoke(group, new[] { newSize });
            index = builtin + custom;
        }
        var selected = gameViewType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        selected.SetValue(window, index, null);
        window.Repaint();
        return "gameview " + width + "x" + height + " index=" + index;
    }
}
