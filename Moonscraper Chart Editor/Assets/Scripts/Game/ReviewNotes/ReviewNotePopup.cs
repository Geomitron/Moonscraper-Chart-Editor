// Copyright (c) 2016-2020 Alexander Ong
// See LICENSE in project root for license information.

using UnityEngine;
using UnityEngine.UI;
using MoonscraperChartEditor.Song;

/// <summary>
/// The popup that adds a review note at a tick, or edits one: its time, a text box, and Add or Save. Enter does the same as the button.
/// </summary>
public class ReviewNotePopup : DisplayMenu
{
    public Text titleText;
    public Text timeText;
    public InputField input;
    public Button button;
    public Text buttonText;

    uint tick;
    ReviewNote editedNote = null;
    bool caretToEnd = false;

    public void ShowAdd(uint tick)
    {
        editedNote = null;
        this.tick = tick;
        titleText.text = "Add Review Note";
        buttonText.text = "Add";
        input.text = string.Empty;
        caretToEnd = true;
        ShowTime();
    }

    public void ShowEdit(ReviewNote note)
    {
        editedNote = note;
        tick = note.tick;
        titleText.text = "Edit Review Note";
        buttonText.text = "Save";
        input.text = note.text;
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

        // Once the box has the keyboard, the caret goes after the note's text
        if (caretToEnd && input.isFocused)
        {
            input.MoveTextEnd(false);
            caretToEnd = false;
        }
    }

    public void UpdateButton(string text)
    {
        button.interactable = ReviewNotes.CleanText(text) != string.Empty;
    }

    public void OnEndEdit(string text)
    {
        if (!input.wasCanceled && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
            Submit();
    }

    public void Submit()
    {
        string text = ReviewNotes.CleanText(input.text);
        if (text == string.Empty)
        {
            input.ActivateInputField();
            return;
        }

        if (editedNote == null)
        {
            ReviewNote note = new ReviewNote(tick, text);
            editor.commandStack.Push(new SongEditAdd(note));
            editor.selectedObjectsManager.SelectSongObject(note, editor.currentChart.reviewNotes);
        }
        else if (text != editedNote.text)
        {
            ReviewNote note = new ReviewNote(editedNote.tick, text);
            editor.commandStack.Push(new SongEditModify<ReviewNote>(editedNote, note));
            editor.selectedObjectsManager.SelectSongObject(note, editor.currentChart.reviewNotes);
        }

        Disable();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        editedNote = null;
    }
}
