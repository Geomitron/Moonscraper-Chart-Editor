// Copyright (c) 2016-2020 Alexander Ong
// See LICENSE in project root for license information.

using System.Collections.Generic;
using MoonscraperEngine;
using MoonscraperChartEditor.Song;

/// <summary>
/// Deletes every chart's comments, and Ctrl+Z brings them back. Like every change to comments, it leaves the chart saved.
/// </summary>
public class DeleteAllCommentsCommand : ICommand
{
    readonly Song song;
    readonly List<KeyValuePair<Chart, Comment[]>> deletedComments = new List<KeyValuePair<Chart, Comment[]>>();

    public DeleteAllCommentsCommand(Song song)
    {
        this.song = song;
        foreach (Chart chart in Comments.Charts(song))
        {
            if (chart.comments.Count > 0)
                deletedComments.Add(new KeyValuePair<Chart, Comment[]>(chart, chart.comments.ToArray()));
        }
    }

    public void Invoke()
    {
        foreach (var chartComments in deletedComments)
        {
            foreach (Comment comment in chartComments.Value)
            {
                chartComments.Key.Remove(comment, false);
            }

            chartComments.Key.UpdateCache();
        }

        // Deleted comments can't stay selected
        ChartEditor editor = ChartEditor.Instance;
        List<SongObject> selected = new List<SongObject>(editor.selectedObjectsManager.currentSelectedObjects);
        if (selected.RemoveAll(songObject => songObject is Comment) > 0)
            editor.selectedObjectsManager.currentSelectedObjects = selected;

        Changed();
    }

    public void Revoke()
    {
        foreach (var chartComments in deletedComments)
        {
            foreach (Comment comment in chartComments.Value)
            {
                chartComments.Key.Add(comment, false);
            }

            chartComments.Key.UpdateCache();
        }

        Changed();
    }

    void Changed()
    {
        ChartEditor.Instance.songObjectPoolManager.SetAllPoolsDirty();
        Comments.Record(song);
    }
}
