// Copyright (c) 2016-2020 Alexander Ong
// See LICENSE in project root for license information.

using System.Collections.Generic;
using MoonscraperEngine;
using MoonscraperChartEditor.Song;

/// <summary>
/// Deletes every chart's review notes, and Ctrl+Z brings them back. Like every change to review notes, it leaves the chart saved.
/// </summary>
public class DeleteAllReviewNotesCommand : ICommand
{
    readonly Song song;
    readonly List<KeyValuePair<Chart, ReviewNote[]>> deletedNotes = new List<KeyValuePair<Chart, ReviewNote[]>>();

    public DeleteAllReviewNotesCommand(Song song)
    {
        this.song = song;
        foreach (Chart chart in ReviewNotes.Charts(song))
        {
            if (chart.reviewNotes.Count > 0)
                deletedNotes.Add(new KeyValuePair<Chart, ReviewNote[]>(chart, chart.reviewNotes.ToArray()));
        }
    }

    public void Invoke()
    {
        foreach (var chartNotes in deletedNotes)
        {
            foreach (ReviewNote note in chartNotes.Value)
            {
                chartNotes.Key.Remove(note, false);
            }

            chartNotes.Key.UpdateCache();
        }

        // Deleted notes can't stay selected
        ChartEditor editor = ChartEditor.Instance;
        List<SongObject> selected = new List<SongObject>(editor.selectedObjectsManager.currentSelectedObjects);
        if (selected.RemoveAll(songObject => songObject is ReviewNote) > 0)
            editor.selectedObjectsManager.currentSelectedObjects = selected;

        Changed();
    }

    public void Revoke()
    {
        foreach (var chartNotes in deletedNotes)
        {
            foreach (ReviewNote note in chartNotes.Value)
            {
                chartNotes.Key.Add(note, false);
            }

            chartNotes.Key.UpdateCache();
        }

        Changed();
    }

    void Changed()
    {
        ChartEditor.Instance.songObjectPoolManager.SetAllPoolsDirty();
        ReviewNotes.Record(song);
    }
}
