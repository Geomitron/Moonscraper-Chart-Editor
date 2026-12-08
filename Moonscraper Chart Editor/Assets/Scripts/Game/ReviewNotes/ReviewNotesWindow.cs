// Copyright (c) 2016-2020 Alexander Ong
// See LICENSE in project root for license information.

using UnityEngine;
using UnityEngine.UI;
using MoonscraperChartEditor.Song;

/// <summary>
/// Tools > Review Notes: every chart's review notes, read-only and exactly as Copy Notes copies them, with Copy Notes and Delete All.
/// </summary>
public class ReviewNotesWindow : DisplayMenu
{
    public Text listText;
    public Button copyButton;
    public Button deleteAllButton;

    protected override void OnEnable()
    {
        base.OnEnable();
        ReviewNotes.changed += Refresh;
        Refresh();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        ReviewNotes.changed -= Refresh;
    }

    void Refresh()
    {
        Song song = editor.currentSong;
        bool hasNotes = ReviewNotes.Count(song) > 0;

        listText.text = hasNotes ? ReviewNotes.GetCopiedList(song) : Localiser.Instance.Localise("No review notes for this song yet. Press |AddReviewNote| to add one at the strikeline.");
        copyButton.interactable = hasNotes;
        deleteAllButton.interactable = hasNotes;
    }

    public void CopyNotes()
    {
        GUIUtility.systemCopyBuffer = ReviewNotes.GetCopiedList(editor.currentSong).Replace("\n", Globals.LINE_ENDING);
        editor.services.notificationBar.PushNotification("NOTES COPIED", 2, true);
    }

    public void DeleteAll()
    {
        Song song = editor.currentSong;
        int count = ReviewNotes.Count(song);
        if (count <= 0)
            return;

        NativeMessageBox.Result result = NativeMessageBox.Show("Delete all " + count + " review notes for this song?", "Warning", NativeMessageBox.Type.YesNo, editor.windowHandleManager.nativeWindow);
        if (result == NativeMessageBox.Result.Yes)
            editor.commandStack.Push(new DeleteAllReviewNotesCommand(song));
    }
}
