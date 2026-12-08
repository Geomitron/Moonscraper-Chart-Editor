// Copyright (c) 2016-2020 Alexander Ong
// See LICENSE in project root for license information.

using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// A review note's mark on the timeline bar. A click jumps to its note, or to the nearest note's where marks overlap.
/// </summary>
public class ReviewNoteTimelineMark : MonoBehaviour, IPointerClickHandler
{
    public uint tick;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        // The click areas of notes close together overlap, and the topmost one gets the click: go to the mark nearest the pointer
        ReviewNoteTimelineMark nearest = this;
        float nearestDistance = float.MaxValue;
        foreach (Transform sibling in transform.parent)
        {
            ReviewNoteTimelineMark mark = sibling.GetComponent<ReviewNoteTimelineMark>();
            Vector2 local;
            if (mark == null || !sibling.gameObject.activeSelf
                || !RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)sibling, eventData.position, eventData.pressEventCamera, out local))
                continue;

            float distance = Mathf.Abs(local.y - ((RectTransform)sibling).rect.center.y);
            if (distance < nearestDistance)
            {
                nearest = mark;
                nearestDistance = distance;
            }
        }

        ChartEditor editor = ChartEditor.Instance;
        editor.Stop();
        editor.movement.SetPosition(nearest.tick);
    }
}
