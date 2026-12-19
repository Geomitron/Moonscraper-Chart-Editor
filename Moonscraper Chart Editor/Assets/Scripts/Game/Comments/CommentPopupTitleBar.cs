// Copyright (c) 2016-2020 Alexander Ong
// See LICENSE in project root for license information.

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The comment popup's title bar: dragging it moves the popup, which opens there from then on, after a restart too. Keeps the popup
/// within the editor at any size of either.
/// </summary>
public class CommentPopupTitleBar : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    const float c_height = 40;

    RectTransform panel;
    RectTransform screen;           // The whole editor, as the canvas's rect
    Vector2 layoutPosition;         // Where CommentsMenus put the panel
    Vector2 grabOffset;             // From the pointer to the panel's top left corner

    /// <summary>
    /// The title bar is a child of the text box, which is below it: a press on anything outside the text box's own objects takes the
    /// keyboard from the text box, and its caret and selection with it.
    /// </summary>
    /// <param name="input">Stretched across the panel, from the panel's top</param>
    public static void Create(RectTransform panel, InputField input, Button closeButton)
    {
        GameObject titleBar = new GameObject("Title Bar", typeof(RectTransform));
        titleBar.transform.SetParent(input.transform, false);
        titleBar.AddComponent<Image>().color = Color.clear;
        titleBar.AddComponent<CommentPopupTitleBar>().panel = panel;

        RectTransform inputRect = (RectTransform)input.transform;
        RectTransform rect = (RectTransform)titleBar.transform;
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(1, 1);
        rect.offsetMin = new Vector2(-inputRect.offsetMin.x, -inputRect.offsetMax.y - c_height);
        rect.offsetMax = -inputRect.offsetMax;

        // Above the title bar, to still take its clicks
        closeButton.transform.SetAsLastSibling();
    }

    void Awake()
    {
        screen = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
        layoutPosition = panel.anchoredPosition;
    }

    void LateUpdate()
    {
        Place();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        Vector2 pointer;
        if (eventData.button == PointerEventData.InputButton.Left && TryGetPointer(eventData, out pointer))
        {
            Rect rect = GetPanelRect();
            grabOffset = new Vector2(rect.xMin, rect.yMax) - pointer;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        Vector2 pointer;
        if (eventData.button != PointerEventData.InputButton.Left || !TryGetPointer(eventData, out pointer))
            return;

        Vector2 topLeft = pointer + grabOffset;
        Vector2 room = screen.rect.size - GetPanelRect().size;
        GameSettings settings = Globals.gameSettings;
        settings.commentPopupLeft.value = GetShare(topLeft.x - screen.rect.xMin, room.x, settings.commentPopupLeft);
        settings.commentPopupTop.value = GetShare(screen.rect.yMax - topLeft.y, room.y, settings.commentPopupTop);
        Place();
    }

    bool TryGetPointer(PointerEventData eventData, out Vector2 pointer)
    {
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(screen, eventData.position, eventData.pressEventCamera, out pointer);
    }

    Rect GetPanelRect()
    {
        Vector2 min = screen.InverseTransformPoint(panel.TransformPoint(panel.rect.min));
        Vector2 max = screen.InverseTransformPoint(panel.TransformPoint(panel.rect.max));
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    void Place()
    {
        Rect rect = GetPanelRect();
        Vector2 room = screen.rect.size - rect.size;
        float left = rect.xMin - screen.rect.xMin;
        float top = screen.rect.yMax - rect.yMax;
        Vector2 toLayout = screen.InverseTransformVector(panel.parent.TransformVector(layoutPosition - panel.anchoredPosition));

        Vector2 move = new Vector2(
            GetGap(Globals.gameSettings.commentPopupLeft, left + toLayout.x, room.x) - left,
            top - GetGap(Globals.gameSettings.commentPopupTop, top - toLayout.y, room.y));
        if (move.sqrMagnitude > 0.0001f)
            panel.anchoredPosition += (Vector2)panel.parent.InverseTransformVector(screen.TransformVector(move));
    }

    /// <summary>
    /// The gap to leave between the editor's left or top edge and the panel's
    /// </summary>
    /// <param name="share">The gap's share of the room, or negative for a panel never dragged</param>
    /// <param name="layoutGap">The gap of a panel never dragged</param>
    /// <param name="room">How much longer the editor is than the panel</param>
    public static float GetGap(float share, float layoutGap, float room)
    {
        // A panel that doesn't fit keeps its left or top edge in the editor
        if (room <= 0)
            return 0;

        return share >= 0 ? Mathf.Min(share, 1) * room : Mathf.Clamp(layoutGap, 0, room);
    }

    /// <summary>
    /// The share of the room that a gap takes, which keeps a panel at an edge there when the editor is resized
    /// </summary>
    public static float GetShare(float gap, float room, float currentShare)
    {
        return room > 0 ? Mathf.Clamp01(gap / room) : currentShare;
    }
}
