// Copyright (c) 2016-2020 Alexander Ong
// See LICENSE in project root for license information.

using UnityEngine;
using MoonscraperChartEditor.Song;

public class ReviewNotePool : SongObjectPool
{
    public ReviewNotePool(GameObject parent, GameObject prefab, int initialSize) : base(parent, prefab, initialSize)
    {
        if (!prefab.GetComponentInChildren<ReviewNoteController>(true))
            throw new System.Exception("No ReviewNoteController attached to prefab");
    }

    /// <summary>
    /// The review note flag, made from the global event flag: its controller swapped for a ReviewNoteController, and the flag
    /// itself the only click area. The template stays inactive under the parent.
    /// </summary>
    public static GameObject CreateTemplate(GameObject songEventPrefab, GameObject parent)
    {
        bool wasActive = songEventPrefab.activeSelf;
        songEventPrefab.SetActive(false);
        GameObject template = Object.Instantiate(songEventPrefab, parent.transform);
        songEventPrefab.SetActive(wasActive);

        template.name = "3D Review Note";
        Object.DestroyImmediate(template.GetComponent<EventController>());
        foreach (Collider collider in template.GetComponentsInChildren<Collider>(true))
        {
            if (collider.gameObject != template)
                Object.DestroyImmediate(collider);
        }

        template.AddComponent<ReviewNoteController>();

        return template;
    }

    protected override void Assign(SongObjectController sCon, SongObject songObject)
    {
        ReviewNoteController controller = sCon as ReviewNoteController;

        // Assign pooled objects
        controller.reviewNote = (ReviewNote)songObject;
        controller.gameObject.SetActive(true);
    }
}
