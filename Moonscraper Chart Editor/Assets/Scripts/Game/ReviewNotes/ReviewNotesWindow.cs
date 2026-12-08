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

        listText.text = hasNotes ? ReviewNotes.GetCopiedList(song) : EmptyText();
        copyButton.interactable = hasNotes;
        deleteAllButton.interactable = hasNotes;
    }

    // Without a key for Add Review Note, the hint would read "Press  to add one", so it's left out
    static string EmptyText()
    {
        const string noNotes = "No review notes for this song yet.";
        bool hasKey = Globals.gameSettings.controls.GetActionConfig(MSChartEditorInputActions.AddReviewNote).GetFirstActiveInputMap() != null;
        return hasKey ? Localiser.Instance.Localise(noNotes + " Press |AddReviewNote| to add one at the strikeline.") : noNotes;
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

        NativeMessageBox.Result result = NativeMessageBox.Show(count == 1 ? "Delete the 1 review note for this song?" : "Delete all " + count + " review notes for this song?", "Warning", NativeMessageBox.Type.YesNo, editor.windowHandleManager.nativeWindow);
        if (result == NativeMessageBox.Result.Yes)
            editor.commandStack.Push(new DeleteAllReviewNotesCommand(song));
    }
}
