// Copyright (c) 2016-2020 Alexander Ong
// See LICENSE in project root for license information.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MoonscraperChartEditor.Song;

/// <summary>
/// An orange mark on the left half of the timeline bar for each of the open chart's review notes. The marks take no clicks, so a click
/// on one does what a click anywhere on the bar does.
/// </summary>
public class ReviewNoteTimelineMarks : MonoBehaviour
{
    static readonly Color c_markColor = new Color(1, 0.5f, 0, 1);
    const float MARK_HEIGHT = 3;

    ChartEditor editor;
    TimelineHandler timeline;
    RectTransform timelineRect;
    readonly List<RectTransform> marks = new List<RectTransform>();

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

                RectTransform markRect = marks[shown++];
                markRect.sizeDelta = new Vector2(width / 2, MARK_HEIGHT);
                markRect.localPosition = new Vector3(timelineRect.localPosition.x - width / 4, timeline.HandlePosToLocal(time / songLength).y, 0);

                if (!markRect.gameObject.activeSelf)
                    markRect.gameObject.SetActive(true);
            }
        }

        for (int i = shown; i < marks.Count && marks[i].gameObject.activeSelf; ++i)
        {
            marks[i].gameObject.SetActive(false);
        }
    }

    RectTransform CreateMark()
    {
        GameObject markObject = new GameObject("Review Note Mark", typeof(RectTransform));
        markObject.transform.SetParent(transform, false);
        Image line = markObject.AddComponent<Image>();
        line.color = c_markColor;
        line.raycastTarget = false;

        return (RectTransform)markObject.transform;
    }
}
