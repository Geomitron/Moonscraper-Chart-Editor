// Copyright (c) 2016-2020 Alexander Ong
// See LICENSE in project root for license information.

using UnityEngine;
using UnityEngine.UI;
using MoonscraperChartEditor.Song;

/// <summary>
/// The popup that adds a comment at a tick, or edits one: its time, a text box, and Add or Save. Enter does the same as the button.
/// </summary>
public class CommentPopup : DisplayMenu
{
    public Text titleText;
    public Text timeText;
    public InputField input;
    public Button button;
    public Text buttonText;

    uint tick;
    Comment editedComment = null;
    bool caretToEnd = false;

    public void ShowAdd(uint tick)
    {
        editedComment = null;
        this.tick = tick;
        titleText.text = "Add Comment";
        buttonText.text = "Add";
        input.text = string.Empty;
        caretToEnd = true;
        ShowTime();
    }

    public void ShowEdit(Comment comment)
    {
        editedComment = comment;
        tick = comment.tick;
        titleText.text = "Edit Comment";
        buttonText.text = "Save";
        input.text = comment.text;
        caretToEnd = true;
        ShowTime();
    }

    void ShowTime()
    {
        // Runs before the popup is first shown, when DisplayMenu hasn't set editor yet
        Song song = ChartEditor.Instance.currentSong;
        timeText.text = "At " + Utility.timeConvertion(song.TickToTime(tick, song.resolution));
        UpdateButton(input.text);
    }

    protected override void Update()
    {
        base.Update();

        // Once the box has the keyboard, the caret goes after the comment's text
        if (caretToEnd && input.isFocused)
        {
            input.MoveTextEnd(false);
            caretToEnd = false;
        }
    }

    public void UpdateButton(string text)
    {
        button.interactable = Comments.CleanText(text) != string.Empty;
    }

    public void OnEndEdit(string text)
    {
        if (!input.wasCanceled && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
            Submit();
    }

    public void Submit()
    {
        string text = Comments.CleanText(input.text);
        if (text == string.Empty)
        {
            input.ActivateInputField();
            return;
        }

        if (editedComment == null)
        {
            Comment comment = new Comment(tick, text);
            editor.commandStack.Push(new SongEditAdd(comment));
            editor.selectedObjectsManager.SelectSongObject(comment, editor.currentChart.comments);
        }
        else if (text != editedComment.text)
        {
            Comment comment = new Comment(editedComment.tick, text);
            editor.commandStack.Push(new SongEditModify<Comment>(editedComment, comment));
            editor.selectedObjectsManager.SelectSongObject(comment, editor.currentChart.comments);
        }

        Disable();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        editedComment = null;
    }
}
