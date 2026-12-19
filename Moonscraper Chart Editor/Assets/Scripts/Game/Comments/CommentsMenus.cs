// Copyright (c) 2016-2020 Alexander Ong
// See LICENSE in project root for license information.

using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using MoonscraperChartEditor.Song;

/// <summary>
/// Builds the comments' popup, window, Tools menu entry and timeline marks from the editor's own UI, and opens them.
/// </summary>
public static class CommentsMenus
{
    const float c_margin = 12;
    const float c_buttonHeight = 30;
    const float c_buttonWidth = 90;
    const float c_highwayHalfWidth = 2.5f;      // To the highway rails' outer edges, in world units
    const float c_inputTop = 82;                // From the popup's top
    const float c_inputLineHeight = 30;         // The text box's height with one line, as Song Properties' boxes
    const int c_inputLines = 6;                 // Enough for a comment of about 200 characters

    static CommentPopup s_popup;
    static CommentsWindow s_window;

    public static void Setup(ChartEditor editor)
    {
        s_popup = CreatePopup(editor);
        s_window = CreateWindow(editor);
        AddToolsMenuEntry();
        CommentTimelineMarks.Create(editor.timeHandler);
    }

    /// <summary>
    /// Ctrl + M: the add popup, for a comment at the mouse's tick on or beside the highway, or else at the strikeline's
    /// </summary>
    public static void OpenAddPopup(ChartEditor editor)
    {
        uint tick = GetAddTick(editor);
        s_popup.ShowAdd(tick);
        editor.EnableMenu(s_popup);
    }

    public static void OpenEditPopup(Comment comment)
    {
        s_popup.ShowEdit(comment);
        ChartEditor.Instance.EnableMenu(s_popup);
    }

    public static void OpenWindow()
    {
        ChartEditor.Instance.EnableMenu(s_window);
    }

    /// <summary>
    /// The tick under the mouse on the highway, or the red arrow's beside it, snapped to Step. With the mouse past the highway's far
    /// end or over the editor's panels, the strikeline's tick snapped to Step, or paused on a chart note, the note's tick, which may be
    /// off the Step grid.
    /// </summary>
    static uint GetAddTick(ChartEditor editor)
    {
        Song song = editor.currentSong;
        uint maxTick = song.TimeToTick(editor.currentSongLength, song.resolution);

        uint mouseTick;
        if (TryGetMouseTick(editor, out mouseTick))
            return System.Math.Min(mouseTick, maxTick);

        uint strikelineTick = editor.currentTickPos;

        if (editor.currentState != ChartEditor.State.Playing)
        {
            // The strikeline's tick can be a tick off a note it was moved to
            var notes = editor.currentChart.notes;
            int index, length;
            SongObjectHelper.GetRange(notes, strikelineTick > 0 ? strikelineTick - 1 : 0, strikelineTick + 1, out index, out length);
            if (length > 0)
            {
                uint noteTick = notes[index].tick;
                for (int i = index; i < index + length; ++i)
                {
                    if (System.Math.Abs((long)notes[i].tick - strikelineTick) < System.Math.Abs((long)noteTick - strikelineTick))
                        noteTick = notes[i].tick;
                }

                return noteTick;
            }
        }

        uint snappedTick = Snapable.TickToSnappedTick(strikelineTick, Globals.gameSettings.step, song);
        return System.Math.Min(snappedTick, maxTick);
    }

    // The mouse points at a tick when it's below the highway's far end and over no panel or menu
    static bool TryGetMouseTick(ChartEditor editor, out uint tick)
    {
        tick = 0;
        Vector2? world2DPosition = editor.services.mouseMonitorSystem.world2DPosition;
        if (world2DPosition == null || MouseMonitor.IsUIUnderPointer())
            return false;

        // Above the far end, MouseMonitor holds the position at the end
        Vector2 mouse = (Vector2)world2DPosition;
        float farEndScreenY = Camera.main.WorldToScreenPoint(editor.mouseYMaxLimit.position).y;
        if (Input.mousePosition.y > farEndScreenY)
            return false;

        bool betweenRails = Mathf.Abs(mouse.x - SongObjectController.CHART_CENTER_POS) <= c_highwayHalfWidth;
        int step = Globals.gameSettings.step;
        tick = betweenRails ? editor.currentSong.WorldPositionToSnappedTick(mouse.y, step) : Snapable.GetIndicatorPos(editor, step);
        return true;
    }

    // A copy of the Validation Report's frame: its panel, title and close button, without the validator's controls
    static GameObject CloneValidationFrame(ChartEditor editor, string name, out RectTransform panel, out Text title, out Button closeButton, out Button buttonTemplate, out RectTransform reportView, out Text reportText)
    {
        ValidationMenu source = editor.uiServices.GetComponentInChildren<ValidationMenu>(true);
        bool wasActive = source.gameObject.activeSelf;
        source.gameObject.SetActive(false);
        GameObject frame = Object.Instantiate(source.gameObject, source.transform.parent, false);
        source.gameObject.SetActive(wasActive);
        frame.name = name;

        ValidationMenu frameMenu = frame.GetComponent<ValidationMenu>();
        reportText = frameMenu.errorText;
        Object.DestroyImmediate(frameMenu);

        panel = (RectTransform)frame.transform.Find("BG Panel");
        title = panel.Find("Title").GetComponent<Text>();
        closeButton = panel.Find("Back Button").GetComponent<Button>();
        closeButton.onClick = new Button.ButtonClickedEvent();

        Transform scrollView = panel.Find("Scroll View");
        Transform content = scrollView.Find("Viewport/Content");
        buttonTemplate = content.Find("Kick Validation Button").GetComponent<Button>();
        reportView = (RectTransform)content.Find("Report scroll view");

        // Keep the report view and a button to copy, then drop the validator's own controls
        reportView.SetParent(panel, false);
        buttonTemplate.transform.SetParent(panel, false);
        buttonTemplate.gameObject.SetActive(false);
        scrollView.gameObject.SetActive(false);

        return frame;
    }

    static Button AddButton(Button template, RectTransform panel, string text, float rightOffset, UnityAction onClick)
    {
        Button button = Object.Instantiate(template, panel, false);
        button.name = text + " Button";
        button.gameObject.SetActive(true);
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(onClick);
        button.GetComponentInChildren<Text>().text = text;

        RectTransform rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(1, 0);
        rect.pivot = new Vector2(1, 0);
        rect.sizeDelta = new Vector2(c_buttonWidth, c_buttonHeight);
        rect.anchoredPosition = new Vector2(-rightOffset, c_margin);

        return button;
    }

    static CommentsWindow CreateWindow(ChartEditor editor)
    {
        RectTransform panel, reportView;
        Text title, reportText;
        Button closeButton, buttonTemplate;
        GameObject frame = CloneValidationFrame(editor, "Comments", out panel, out title, out closeButton, out buttonTemplate, out reportView, out reportText);

        CommentsWindow window = frame.AddComponent<CommentsWindow>();
        window.mouseArea = panel;
        title.text = "Comments";
        closeButton.onClick.AddListener(window.Disable);

        // The list fills the window above its buttons
        reportView.anchorMin = Vector2.zero;
        reportView.anchorMax = Vector2.one;
        reportView.pivot = new Vector2(0.5f, 0.5f);
        reportView.offsetMin = new Vector2(c_margin, c_margin * 2 + c_buttonHeight);
        reportView.offsetMax = new Vector2(-c_margin, -48);
        reportText.supportRichText = false;
        window.listText = reportText;

        window.copyButton = AddButton(buttonTemplate, panel, "Copy All", c_margin, window.CopyAll);
        window.deleteAllButton = AddButton(buttonTemplate, panel, "Delete All", c_margin * 2 + c_buttonWidth, window.DeleteAll);

        return window;
    }

    static CommentPopup CreatePopup(ChartEditor editor)
    {
        RectTransform panel, reportView;
        Text title, reportText;
        Button closeButton, buttonTemplate;
        GameObject frame = CloneValidationFrame(editor, "Comment", out panel, out title, out closeButton, out buttonTemplate, out reportView, out reportText);
        reportView.gameObject.SetActive(false);

        CommentPopup popup = frame.AddComponent<CommentPopup>();
        popup.mouseArea = panel;
        popup.titleText = title;
        closeButton.onClick.AddListener(popup.Disable);

        // Remove the Validation Report's offset so the left margin is relative to the editor.
        RectTransform frameRect = (RectTransform)frame.transform;
        frameRect.anchoredPosition = Vector2.zero;
        frameRect.sizeDelta = Vector2.zero;
        panel.anchorMin = new Vector2(0.0125f, 0.656f);
        panel.anchorMax = new Vector2(0.3325f, 0.656f);
        panel.pivot = new Vector2(0.5f, 1);

        // The comment's time, in the report's text style
        Text time = Object.Instantiate(reportText, panel, false);
        time.name = "Time";
        foreach (Component sizing in time.GetComponents<ContentSizeFitter>())
            Object.DestroyImmediate(sizing);
        time.supportRichText = false;
        time.alignment = TextAnchor.MiddleLeft;
        time.horizontalOverflow = HorizontalWrapMode.Overflow;
        time.verticalOverflow = VerticalWrapMode.Overflow;
        RectTransform timeRect = (RectTransform)time.transform;
        timeRect.anchorMin = new Vector2(0, 1);
        timeRect.anchorMax = new Vector2(1, 1);
        timeRect.pivot = new Vector2(0.5f, 1);
        timeRect.offsetMin = new Vector2(c_margin + 4, -76);
        timeRect.offsetMax = new Vector2(-c_margin, -52);
        popup.timeText = time;

        // The text box, a copy of Song Properties' boxes, wrapping the comment over its lines. Enter still adds or saves, and a pasted
        // line break becomes a space, since a comment is one line.
        SongPropertiesPanelController songProperties = editor.uiServices.GetComponentInChildren<SongPropertiesPanelController>(true);
        InputField input = Object.Instantiate(songProperties.inputTemplate, panel, false);
        input.name = "Comment Input";
        input.gameObject.SetActive(true);
        input.onValueChanged = new InputField.OnChangeEvent();
        input.onEndEdit = new InputField.SubmitEvent();
        input.lineType = InputField.LineType.MultiLineSubmit;
        input.contentType = InputField.ContentType.Standard;
        input.characterLimit = 0;
        input.onValidateInput = ValidateCommentInput;
        Text inputText = input.textComponent;
        inputText.supportRichText = false;
        inputText.fontSize = 16;
        inputText.alignment = TextAnchor.UpperLeft;
        inputText.horizontalOverflow = HorizontalWrapMode.Wrap;
        Text placeholder = input.placeholder as Text;
        if (placeholder != null)
        {
            placeholder.text = "Type your comment, then press Enter";
            placeholder.fontSize = 16;
            placeholder.alignment = TextAnchor.UpperLeft;
        }

        LayoutElement layout = input.GetComponent<LayoutElement>();
        if (layout)
            Object.DestroyImmediate(layout);

        RectTransform inputRect = (RectTransform)input.transform;
        inputRect.anchorMin = new Vector2(0, 1);
        inputRect.anchorMax = new Vector2(1, 1);
        inputRect.pivot = new Vector2(0.5f, 1);
        // Each line after the first from the font's own line height, as Song Properties sizes its boxes of several lines
        float lineHeight = inputText.font.lineHeight * inputText.fontSize / inputText.font.fontSize * inputText.lineSpacing;
        float inputHeight = c_inputLineHeight + (c_inputLines - 1) * lineHeight;
        inputRect.offsetMin = new Vector2(c_margin, -c_inputTop - inputHeight);
        inputRect.offsetMax = new Vector2(-c_margin, -c_inputTop);
        panel.sizeDelta = new Vector2(0, c_inputTop + inputHeight + c_margin * 2 + c_buttonHeight);

        input.onValueChanged.AddListener(popup.UpdateButton);
        input.onEndEdit.AddListener(popup.OnEndEdit);
        popup.input = input;
        popup.defaultSelectable = input;

        popup.button = AddButton(buttonTemplate, panel, "Add", c_margin, popup.Submit);
        popup.buttonText = popup.button.GetComponentInChildren<Text>();

        CommentPopupTitleBar.Create(panel, input, closeButton);

        return popup;
    }

    static char ValidateCommentInput(string text, int charIndex, char addedChar)
    {
        if (addedChar == '\n' || addedChar == '\r' || addedChar == '\t')
            return ' ';

        return char.IsControl(addedChar) ? '\0' : addedChar;
    }

    // Tools > Comments, after Lyric Editor
    static void AddToolsMenuEntry()
    {
        DropDownMenu tools = System.Array.Find(Object.FindObjectsOfType<DropDownMenu>(), menu => menu.title == "Tools");
        CustomUnityDropdown dropdown = tools.GetComponent<CustomUnityDropdown>();
        dropdown.options.Add(new CustomUnityDropdown.OptionData("Comments") { toggleCheckEvent = new CustomUnityDropdown.ToggleIsOnEvent(), hideOnSelectItem = true });

        // The list's mask is sized in the scene for the scene's options, and an item below it shows but can't be clicked: make room for one more
        RectTransform item = (RectTransform)dropdown.template.GetComponentInChildren<Toggle>(true).transform;
        dropdown.template.sizeDelta += new Vector2(0, item.rect.height);

        UnityEvent openWindow = new UnityEvent();
        openWindow.AddListener(OpenWindow);
        UnityEvent[] menuEvents = tools.menuEvent;
        System.Array.Resize(ref menuEvents, menuEvents.Length + 1);
        menuEvents[menuEvents.Length - 1] = openWindow;
        tools.menuEvent = menuEvents;

        // DropDownMenu keeps the dropdown's value one past the last option, so that picking any option changes it and runs the option's
        // event. The new option took that place: move the value past it again.
        dropdown.options.Add(new CustomUnityDropdown.OptionData() { text = string.Empty });
        dropdown.value = dropdown.options.Count - 1;
        dropdown.options.RemoveAt(dropdown.options.Count - 1);
    }
}
