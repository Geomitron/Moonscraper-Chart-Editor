// Copyright (c) 2016-2020 Alexander Ong
// See LICENSE in project root for license information.

namespace MoonscraperChartEditor.Song
{
    /// <summary>
    /// A comment on one chart, at a tick. It's selected, moved, copied and deleted as a local event is, and undone with
    /// the chart's edits, but it's never written into the chart's files: Comments keeps it on this computer instead.
    /// </summary>
    [System.Serializable]
    public class Comment : ChartObject
    {
        private readonly ID _classID = ID.Comment;

        public override int classID { get { return (int)_classID; } }

        public string text { get; private set; }

        public Comment(Comment comment) : base(comment.tick)
        {
            text = comment.text;
        }

        public Comment(uint _position, string _text) : base(_position)
        {
            text = _text;
        }

        protected override bool Equals(SongObject b)
        {
            if (b.GetType() == typeof(Comment))
            {
                Comment realB = b as Comment;
                return tick == realB.tick && text == realB.text;
            }
            else
                return base.Equals(b);
        }

        protected override bool LessThan(SongObject b)
        {
            if (b.GetType() == typeof(Comment))
            {
                Comment realB = b as Comment;
                if (tick < b.tick)
                    return true;
                else if (tick == b.tick)
                    return string.CompareOrdinal(text, realB.text) < 0;

                return false;
            }
            else
                return base.LessThan(b);
        }

        public override SongObject Clone()
        {
            return new Comment(this);
        }

        public override bool AllValuesCompare<T>(T songObject)
        {
            return this == songObject && (songObject as Comment).text == text;
        }
    }
}
