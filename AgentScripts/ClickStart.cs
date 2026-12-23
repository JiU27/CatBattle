using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class ClickStart
{
    public static string All()
    {
        var btn = GameObject.Find("StartButton");
        if (btn == null) return "no button scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        var es = EventSystem.current;
        var data = new PointerEventData(es) { button = PointerEventData.InputButton.Left };
        ExecuteEvents.Execute(btn, data, ExecuteEvents.pointerClickHandler);
        return "clicked scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + " es=" + (es != null);
    }
}
