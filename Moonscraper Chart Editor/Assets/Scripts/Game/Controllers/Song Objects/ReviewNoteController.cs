// Copyright (c) 2016-2020 Alexander Ong
// See LICENSE in project root for license information.

using UnityEngine;
using TMPro;
using MoonscraperChartEditor.Song;

/// <summary>
/// A review note's orange flag, made from the global event flag: in both views, on a pole whose foot touches the highway's left
/// edge at the note's tick, with up to four lines of the note at an event flag's width, then "…". Releasing a click on the flag
/// without dragging it opens the note's edit popup.
/// </summary>
public class ReviewNoteController : SongObjectController
{
    public ReviewNote reviewNote { get { return (ReviewNote)songObject; } set { Init(value, this); } }
    public const float position = EventController.position;
    const float OFFSET_SPACING = -0.7f;
    const float BASE_OFFSET = -0.5f;

    const float WIDTH_SCALE = 1.15f;            // Of the event flag's width
    const float FONT_SIZE = 3.0f;
    const float TEXT_MARGIN = 0.25f;            // Left and right, in the text's units
    const float TEXT_VERTICAL_PADDING = 0.15f;  // Above and below the lines, in the text's units
    const int MAX_LINES = 4;
    const float MIN_HEIGHT_SCALE = 0.8f;        // Of the event flag's height

    // Chart view's lighting dulls the flag's material, so its color goes above full strength to stay orange
    static readonly Color c_chartViewColor = new Color(2.2f, 0.9f, 0, 1);
    static readonly Color c_songViewColor = new Color(1, 0.5f, 0, 1);

    Transform visual;
    Renderer visualRenderer;
    TextMeshPro text;
    RectTransform textRect;
    BoxCollider box;
    Vector3 baseVisualScale, baseVisualPosition, baseTextPosition;
    Vector2 baseTextSize;
    bool initialised = false;

    string shownText = null;
    Globals.ViewMode? shownViewMode = null;
    bool releaseOpensPopup = false;

    protected override void Awake()
    {
        base.Awake();

        Transform transformation = transform.Find("Transformation");
        visual = transformation.Find("Visual");
        visualRenderer = visual.GetComponent<Renderer>();
        text = GetComponentInChildren<TextMeshPro>(true);
        textRect = text.GetComponent<RectTransform>();
        box = GetComponent<BoxCollider>();

        baseVisualScale = visual.localScale;
        baseVisualPosition = visual.localPosition;
        baseTextPosition = text.transform.localPosition;
        baseTextSize = textRect.sizeDelta;

        text.enableAutoSizing = false;
        text.fontSize = FONT_SIZE;
        text.enableWordWrapping = true;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.alignment = TextAlignmentOptions.Left;
        text.margin = new Vector4(TEXT_MARGIN, 0, TEXT_MARGIN, 0);

        initialised = true;
    }

    public override void UpdateSongObject()
    {
        if (!initialised || reviewNote.chart == null)
            return;

        transform.position = new Vector3(CHART_CENTER_POS + position, desiredWorldYPosition, GetOffset(editor, reviewNote));

        if (shownViewMode != Globals.viewMode)
            ShowInView(Globals.viewMode);

        if (shownText != reviewNote.text)
            Layout(reviewNote.text);
    }

    // Each view's camera and mouse see only their own layer
    void ShowInView(Globals.ViewMode viewMode)
    {
        int layer = LayerMask.NameToLayer(viewMode == Globals.ViewMode.Chart ? "ChartObject" : "SongObject");
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            child.gameObject.layer = layer;
        }

        visualRenderer.material.SetColor("_Color", viewMode == Globals.ViewMode.Chart ? c_chartViewColor : c_songViewColor);
        shownViewMode = viewMode;
    }

    // Sizes the flag to the note's lines, up to four, and the click area to the flag
    void Layout(string noteText)
    {
        float width = baseTextSize.x * WIDTH_SCALE;

        text.text = "A";
        textRect.sizeDelta = new Vector2(width, baseTextSize.y * 10);
        text.ForceMeshUpdate();
        float lineHeight = text.textInfo.lineInfo[0].lineHeight;

        // The text area holds four lines, so a longer note ends its fourth line with "…"
        text.text = noteText;
        textRect.sizeDelta = new Vector2(width, lineHeight * MAX_LINES + TEXT_VERTICAL_PADDING);
        text.ForceMeshUpdate();
        int lines = Mathf.Clamp(text.textInfo.lineCount, 1, MAX_LINES);

        float height = lineHeight * lines + TEXT_VERTICAL_PADDING * 2;
        float h = Mathf.Max(MIN_HEIGHT_SCALE, height / baseTextSize.y);
        float w = WIDTH_SCALE;

        // The flag grows away from the corner its pole holds
        Vector3 shift = new Vector3((h - 1) * baseVisualScale.x / 2, (w - 1) * baseVisualScale.y / 2, 0);
        visual.localScale = new Vector3(baseVisualScale.x * h, baseVisualScale.y * w, baseVisualScale.z);
        visual.localPosition = baseVisualPosition + shift;
        text.transform.localPosition = baseTextPosition + shift;
        textRect.sizeDelta = new Vector2(width, baseTextSize.y * h);
        text.ForceMeshUpdate();

        Bounds flagBounds = visualRenderer.bounds;
        box.center = transform.InverseTransformPoint(flagBounds.center);
        box.size = new Vector3(flagBounds.size.x, flagBounds.size.y, box.size.z);

        shownText = noteText;
    }

    public static float GetOffset(ChartEditor editor, ReviewNote reviewNote)
    {
        var reviewNotes = editor.currentChart.reviewNotes;

        int index, length;
        SongObjectHelper.GetRange(reviewNotes, reviewNote.tick, reviewNote.tick, out index, out length);

        for (int i = index; i < index + length; ++i)
        {
            if (reviewNotes[i] == reviewNote)
            {
                return BASE_OFFSET + (length - (i - index) - 1) * OFFSET_SPACING;
            }
        }

        return BASE_OFFSET;
    }

    public override void OnSelectableMouseDown()
    {
        base.OnSelectableMouseDown();

        // A plain click selects the note, and releasing it without dragging opens the popup. A drag moves the note and sends no release.
        releaseOpensPopup = editor.toolManager.currentToolId == EditorObjectToolManager.ToolID.Cursor && editor.currentState == ChartEditor.State.Editor
            && Input.GetMouseButtonDown(0) && !Input.GetMouseButton(1) && !Globals.clickModifierInputActive && !Globals.secondaryInputActive;
    }

    public override void OnSelectableMouseUp()
    {
        bool openPopup = releaseOpensPopup && Input.GetMouseButtonUp(0) && songObject != null && editor.currentState == ChartEditor.State.Editor;
        releaseOpensPopup = false;

        if (openPopup)
        {
            editor.selectedObjectsManager.currentSelectedObject = songObject;

            // Opening a menu changes the editor's state, which can't happen while MouseMonitor runs among the state's systems
            ReviewNote note = reviewNote;
            editor.QueueInterruptTask(() => ReviewNotesMenus.OpenEditPopup(note));
        }
    }
}
