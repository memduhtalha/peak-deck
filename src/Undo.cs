// Ctrl+Z: the look of the radio as it was before. One key changes a lot, and not always on purpose.
using System;
using System.Collections.Generic;
using System.Linq;

namespace RetroDeck
{
    partial class Deck
    {
        class Looks
        {
            public int Finish, Color, Hue, Rich, Titles;
            public Scene Scene;
            public View View;
            public int[] Styles;
            public bool Glow, Auto;

            public bool Same(Looks o)
            {
                if (Finish != o.Finish || Color != o.Color || Hue != o.Hue || Rich != o.Rich || Titles != o.Titles || View != o.View || Glow != o.Glow || Auto != o.Auto) return false;
                return Auto || Scene == o.Scene && Styles.SequenceEqual(o.Styles);      // by itself the animation changes all the time
            }
        }

        readonly List<Looks> olderLooks = new List<Looks>();
        Looks looks;

        Looks LooksNow()
        {
            return new Looks { Finish = settings.Finish, Color = settings.Color, Hue = settings.Hue, Rich = settings.Rich, Titles = settings.Titles, Scene = settings.Scene, View = settings.View,
                Styles = (int[])settings.Styles.Clone(), Glow = settings.Glow, Auto = settings.Auto };
        }

        // Once per picture: did something change? In the menu only what is taken in the end counts.
        void FollowLooks()
        {
            if (menuOpen || resting || asleep || ringing || settings.View > View.Clock) return;
            var now = LooksNow();
            if (looks != null && !now.Same(looks)) { olderLooks.Add(looks); if (olderLooks.Count > 50) olderLooks.RemoveAt(0); }
            looks = now;
        }

        void Undo()
        {
            if (asleep || ringing) return;
            if (menuOpen) HideMenu();
            FollowLooks();
            if (olderLooks.Count == 0) { Say(T("NOTHING TO UNDO|NICHTS RÜCKGÄNGIG")); return; }
            var old = olderLooks[olderLooks.Count - 1];
            olderLooks.RemoveAt(olderLooks.Count - 1);
            if (settings.View > View.Clock) CloseList();
            settings.Hue = old.Hue; settings.Rich = old.Rich; settings.Titles = old.Titles; settings.Auto = old.Auto;
            Array.Copy(old.Styles, settings.Styles, old.Styles.Length);
            settings.Scene = old.Scene; settings.View = old.View;
            if (settings.Finish != old.Finish) SetFinish(old.Finish, false);
            SetColor(old.Color, false);
            if (settings.Glow != old.Glow) ToggleGlow();
            sceneSince = clock.Elapsed.TotalSeconds;
            oel.Switch();
            looks = LooksNow();
            Say(T("UNDONE|RÜCKGÄNGIG"));
        }
    }
}
