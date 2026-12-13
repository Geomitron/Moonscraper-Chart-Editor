// Copyright (c) 2016-2020 Alexander Ong
// See LICENSE in project root for license information.

using UnityEngine;
using TMPro;
using MoonscraperChartEditor.Song;

/// <summary>
/// A comment's orange flag, made from the global event flag and as see-through as it: in both views, on a pole whose foot
/// touches the highway's left edge at the comment's tick, with up to four lines of the comment at an event flag's width, then "…".
/// Flags at one tick stack up from the highway as event flags do, a comment's above the tick's global events in Song view.
/// Releasing a click on the flag without dragging it opens the comment's edit popup.
/// </summary>
public class CommentController : SongObjectController
{
    public Comment comment { get { return (Comment)songObject; } set { Init(value, this); } }
    public const float position = EventController.position;

    const float WIDTH_SCALE = 1.15f;            // Of the event flag's width
    const float FONT_SIZE = 2.4f;
    const float TEXT_MARGIN = 0.1f;             // Left and right, in the text's units
    const float TEXT_VERTICAL_PADDING = 0.08f;  // Above and below the lines, in the text's units
    const int MAX_LINES = 4;
    const float MIN_HEIGHT_SCALE = 0.8f;        // Of the event flag's height

    // The flag is unlit, so no light or glow shows it differently in the two views. Chart view's only light (the Chart Object Light)
    // grazes the flag and the glow pass adds white, which turned the lit material grey there, while Song view's lit material showed
    // as the orange below. The color is the one the lit material showed over the background in Song view; the alpha is the event flag's.
    const string UNLIT_SHADER = "Sprites/Default";
    static readonly Color c_color = new Color(0.55f, 0.38f, 0.2f);

    Transform visual;
    Renderer visualRenderer;
    TextMeshPro text;
    RectTransform textRect;
    BoxCollider box;
    Vector3 baseVisualScale, baseVisualPosition, baseTextPosition;
    Vector2 baseTextSize;
    float alpha;
    bool initialised = false;

    // The space this flag takes in its tick's stack, as EventController.OFFSET_SPACING is an event flag's
    float stackSpacing = EventController.OFFSET_SPACING;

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
        alpha = visualRenderer.sharedMaterial.GetColor("_Color").a;

        Shader unlit = Shader.Find(UNLIT_SHADER);
        if (unlit != null)
            visualRenderer.material.shader = unlit;
        Color color = c_color;
        color.a = alpha;
        visualRenderer.material.SetColor("_Color", color);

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
        if (!initialised || comment.chart == null)
            return;

        if (shownViewMode != Globals.viewMode)
            ShowInView(Globals.viewMode);

        if (shownText != comment.text)
            Layout(comment.text);

        transform.position = new Vector3(CHART_CENTER_POS + position, desiredWorldYPosition, GetOffset(editor, comment));
    }

    // Each view's camera and mouse see only their own layer
    void ShowInView(Globals.ViewMode viewMode)
    {
        int layer = LayerMask.NameToLayer(viewMode == Globals.ViewMode.Chart ? "ChartObject" : "SongObject");
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            child.gameObject.layer = layer;
        }

        shownViewMode = viewMode;
    }

    // Sizes the flag to the comment's lines, up to four, and the click area to the flag
    void Layout(string commentText)
    {
        float width = baseTextSize.x * WIDTH_SCALE;

        text.text = "A";
        textRect.sizeDelta = new Vector2(width, baseTextSize.y * 10);
        text.ForceMeshUpdate();
        float lineHeight = text.textInfo.lineInfo[0].lineHeight;

        // The text area holds four lines, so a longer comment ends its fourth line with "…"
        text.text = commentText;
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

        // A taller flag leaves the same gap above it as an event flag does. The flag stands up from the highway, along -z, h times an event flag's height.
        float flagHeight = flagBounds.size.z;
        stackSpacing = EventController.OFFSET_SPACING - flagHeight * (1 - 1 / h);

        shownText = commentText;
    }

    /// <summary>
    /// The flag's height in its tick's stack. Event flags stack up from the highway with the last at the tick lowest
    /// (EventController.GetOffset); in Song view the comments, on the same side, go on above them in the same order.
    /// </summary>
    public static float GetOffset(ChartEditor editor, Comment comment)
    {
        float offset = EventController.BASE_OFFSET;
        int index, length;

        if (Globals.viewMode == Globals.ViewMode.Song)
        {
            SongObjectHelper.GetRange(editor.currentSong.events, comment.tick, comment.tick, out index, out length);
            offset += length * EventController.OFFSET_SPACING;
        }

        var comments = editor.currentChart.comments;
        SongObjectHelper.GetRange(comments, comment.tick, comment.tick, out index, out length);
        for (int i = index + length - 1; i >= index && comments[i] != comment; --i)
        {
            // A comment without a flag yet takes an event flag's space until its flag is laid out
            CommentController below = comments[i].controller as CommentController;
            offset += below != null && below.shownText != null ? below.stackSpacing : EventController.OFFSET_SPACING;
        }

        return offset;
    }

    public override void OnSelectableMouseDown()
    {
        base.OnSelectableMouseDown();

        // A plain click selects the comment, and releasing it without dragging opens the popup. A drag moves the comment and sends no release.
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
            Comment commentToEdit = comment;
            editor.QueueInterruptTask(() => CommentsMenus.OpenEditPopup(commentToEdit));
        }
    }
}
