// Copyright (c) 2016-2020 Alexander Ong
// See LICENSE in project root for license information.

using UnityEngine;
using UnityEngine.UI;
using MoonscraperChartEditor.Song;

/// <summary>
/// Tools > Comments: every chart's comments, read-only and exactly as Copy All copies them, with Copy All and Delete All.
/// </summary>
public class CommentsWindow : DisplayMenu
{
    public Text listText;
    public Button copyButton;
    public Button deleteAllButton;

    protected override void OnEnable()
    {
        base.OnEnable();
        Comments.changed += Refresh;
        Refresh();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        Comments.changed -= Refresh;
    }

    void Refresh()
    {
        Song song = editor.currentSong;
        bool hasComments = Comments.Count(song) > 0;

        listText.text = hasComments ? Comments.GetCopiedList(song) : EmptyText();
        copyButton.interactable = hasComments;
        deleteAllButton.interactable = hasComments;
    }

    // Without a key for Add Comment, the hint would read "Press  to add one", so it's left out
    static string EmptyText()
    {
        const string noComments = "No comments for this song yet.";
        bool hasKey = Globals.gameSettings.controls.GetActionConfig(MSChartEditorInputActions.AddComment).GetFirstActiveInputMap() != null;
        return hasKey ? Localiser.Instance.Localise(noComments + " Press |AddComment| to add one.") : noComments;
    }

    public void CopyAll()
    {
        GUIUtility.systemCopyBuffer = Comments.GetCopiedList(editor.currentSong).Replace("\n", Globals.LINE_ENDING);
        editor.services.notificationBar.PushNotification("COMMENTS COPIED", 2, true);
    }

    public void DeleteAll()
    {
        Song song = editor.currentSong;
        int count = Comments.Count(song);
        if (count <= 0)
            return;

        NativeMessageBox.Result result = NativeMessageBox.Show(count == 1 ? "Delete the 1 comment for this song?" : "Delete all " + count + " comments for this song?", "Warning", NativeMessageBox.Type.YesNo, editor.windowHandleManager.nativeWindow);
        if (result == NativeMessageBox.Result.Yes)
            editor.commandStack.Push(new DeleteAllCommentsCommand(song));
    }
}
