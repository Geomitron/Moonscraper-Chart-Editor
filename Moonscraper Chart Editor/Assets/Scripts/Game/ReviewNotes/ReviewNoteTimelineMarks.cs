// Copyright (c) 2016-2020 Alexander Ong
// See LICENSE in project root for license information.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MoonscraperChartEditor.Song;

/// <summary>
/// An orange mark on the left half of the timeline bar for each of the open chart's review notes. Clicking one jumps to its note.
/// </summary>
public class ReviewNoteTimelineMarks : MonoBehaviour
{
    static readonly Color c_markColor = new Color(1, 0.5f, 0, 1);
    const float MARK_HEIGHT = 3;
    const float CLICK_HEIGHT = 9;

    ChartEditor editor;
    TimelineHandler timeline;
    RectTransform timelineRect;
    readonly List<ReviewNoteTimelineMark> marks = new List<ReviewNoteTimelineMark>();

    public static ReviewNoteTimelineMarks Create(TimelineHandler timeline)
    {
        GameObject marksObject = new GameObject("Review Note Indicators", typeof(RectTransform));
        marksObject.transform.SetParent(timeline.transform.parent, false);
        marksObject.transform.localPosition = Vector3.zero;

        ReviewNoteTimelineMarks marks = marksObject.AddComponent<ReviewNoteTimelineMarks>();
        marks.editor = ChartEditor.Instance;
        marks.timeline = timeline;
        marks.timelineRect = timeline.GetComponent<RectTransform>();

        return marks;
    }

    void Start()
    {
        // Above the bar, its section and starpower marks, and below the position handle
        int index = timeline.transform.GetSiblingIndex();
        foreach (Transform sibling in transform.parent)
        {
            if (sibling.name == "Section Indicators" || sibling.name == "Starpower Indicators")
                index = Mathf.Max(index, sibling.GetSiblingIndex());
        }

        transform.SetSiblingIndex(index + 1);
    }

    void LateUpdate()
    {
        Song song = editor.currentSong;
        float songLength = editor.currentSongLength;
        float width = timelineRect.rect.width;
        int shown = 0;

        if (songLength > 0)
        {
            foreach (ReviewNote note in editor.currentChart.reviewNotes)
            {
                float time = song.TickToTime(note.tick, song.resolution);
                if (time > songLength)
                    break;

                if (shown >= marks.Count)
                    marks.Add(CreateMark());

                ReviewNoteTimelineMark mark = marks[shown++];
                mark.tick = note.tick;

                RectTransform markRect = (RectTransform)mark.transform;
                markRect.sizeDelta = new Vector2(width / 2, CLICK_HEIGHT);
                markRect.localPosition = new Vector3(timelineRect.localPosition.x - width / 4, timeline.HandlePosToLocal(time / songLength).y, 0);

                if (!mark.gameObject.activeSelf)
                    mark.gameObject.SetActive(true);
            }
        }

        for (int i = shown; i < marks.Count && marks[i].gameObject.activeSelf; ++i)
        {
            marks[i].gameObject.SetActive(false);
        }
    }

    // A transparent click area with the visible mark across its middle
    ReviewNoteTimelineMark CreateMark()
    {
        GameObject markObject = new GameObject("Review Note Mark", typeof(RectTransform));
        markObject.transform.SetParent(transform, false);
        Image clickArea = markObject.AddComponent<Image>();
        clickArea.color = Color.clear;

        GameObject line = new GameObject("Mark", typeof(RectTransform));
        line.transform.SetParent(markObject.transform, false);
        RectTransform lineRect = (RectTransform)line.transform;
        lineRect.anchorMin = new Vector2(0, 0.5f);
        lineRect.anchorMax = new Vector2(1, 0.5f);
        lineRect.sizeDelta = new Vector2(0, MARK_HEIGHT);
        Image lineImage = line.AddComponent<Image>();
        lineImage.color = c_markColor;
        lineImage.raycastTarget = false;

        return markObject.AddComponent<ReviewNoteTimelineMark>();
    }
}
