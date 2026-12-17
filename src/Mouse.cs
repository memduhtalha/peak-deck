// The mouse on the display. The wheel scrolls what lies under it, everywhere else and on the knob it is the
// volume. A row lights up under the pointer, the bar at the right can be pulled, and one always gets back:
// with the key below the display, the right button or the back button of the mouse.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace RetroDeck
{
    partial class Deck
    {
        int wheelRest;
        bool barDrag;

        // Touchpads and fine wheels send many small turns; 120 is one notch.
        int Notches(MouseWheelEventArgs e)
        {
            if (Math.Sign(wheelRest) != Math.Sign(e.Delta)) wheelRest = 0;
            wheelRest += e.Delta;
            int steps = wheelRest / 120;
            wheelRest -= steps * 120;
            return steps;
        }

        void WheelVolume(MouseWheelEventArgs e) { Turn(e.Delta / 120f * 0.02f); }

        bool CanBack { get { return menuOpen || InList() || InEq() || InAlarm() || OnPage; } }

        void GoBack()
        {
            if (ringing || !CanBack) return;
            if (menuOpen) MenuBack();
            else if (InLib() && (searching || ListQuery != null)) { searching = false; search = ""; if (ListQuery != null) Find(null); SearchChanged(); }
            else if (InList()) { searching = false; search = ""; CloseList(); }
            else if (InEq()) ToggleEq();
            else if (InAlarm()) ToggleAlarmScreen();
            else if (InReview() && reviewOf != null) { reviewOf = null; reviewPage = 2; TurnReview(0); }
            else if (InWelcome()) EndWelcome();
            else if (InTrip()) { LeaveReview(); BackToMusic(); }
            else LeaveReview();
            Hurry();
        }

        // ---------- the wheel ----------
        void ScreenWheel(Point at, MouseWheelEventArgs e)
        {
            if (!CanBack) return;                       // the window makes it the volume
            e.Handled = true;
            int steps = Notches(e), way = -Math.Sign(steps);
            for (int i = 0; i < Math.Abs(steps); i++) ScreenNotch(at.X / Dot, at.Y / Dot, way);
        }

        // way: 1 = down
        void ScreenNotch(double x, double y, int way)
        {
            int row = (int)Math.Floor((y - Oel.ListTop) / Oel.ListRow);
            if (menuOpen)
            {
                int count = menuPath.Count == 0 ? 0 : MenuPage().Count, first = Math.Max(0, Math.Min(count - 4, menuFirst + way));
                if (menuEditing || menuPath.Count == 0) { MenuMove(way); return; }
                if (count <= 4 || row < 0 || row > 3 || first == menuFirst) { int old = menuAt; MenuMark(menuAt + way); if (menuAt != old) Clicks.Tick(); return; }
                menuFirst = first;
                Clicks.Tick();
                MenuMark(first + row);
            }
            else if (InList())
            {
                int count = ActiveList().Entries.Count, first = Math.Max(0, Math.Min(count - 4, firstRow + way)), old = selected;
                if (count > 4 && row >= 0 && row <= 3 && first != firstRow) { firstRow = first; MarkRow(first + row); }
                else Select(way);
                if (selected != old) Clicks.Tick();
            }
            else if (InLyrics()) MoveLyric(way);
            else if (InReview()) { if (reviewPage == 4) TurnReview(0); else MarkReview(reviewAt + way); }
            else if (InAlarm()) { int field = Oel.AlarmField(x, y); ChangeAlarm(field, -way * (field == 1 ? 5 : 1)); }
            else if (InTrip()) NextTripStation(way);
            else if (InWelcome()) { welcomeAt = (welcomeAt + way + 3) % 3; Clicks.Tick(); }
            else if (InHelp()) TurnHelp(way);
            else if (InWeather()) WeatherWheel(way);
            else if (InEq() && tonePage) toneAt = (toneAt + (way < 0 ? 3 : 1)) % 4;
            else if (InEq()) { int band = Oel.EqBand(x); SetBand(band, Curve()[band] - way); }
        }

        void MarkRow(int to)
        {
            int count = ActiveList().Entries.Count;
            to = Math.Max(0, Math.Min(count - 1, to));
            if (count == 0 || to == selected) return;
            selected = to;
            selectedSince = clock.Elapsed.TotalSeconds;
        }

        // ---------- pointing ----------
        void ScreenMove(Point spot)
        {
            if (spot == menuSpot) return;               // Windows also tells it when only the picture moved
            menuSpot = spot;
            double x = spot.X / Dot, y = spot.Y / Dot;
            if (barDrag) { PullBar(y); return; }
            if (tripDrag) { TripPull(x); return; }
            screenPicture.Cursor = Clickable(x, y) ? Cursors.Hand : null;
            int row = (int)Math.Floor((y - Oel.ListTop) / Oel.ListRow);
            bool onRow = row >= 0 && row <= 3 && x < BarLeft;
            if (menuOpen) { if (menuPath.Count == 0 || onRow || BarRows() <= 4) MenuMouse(x, y, false); }
            else if (InList()) { if (onRow && firstRow + row < ActiveList().Entries.Count) MarkRow(firstRow + row); }
            else if (InReview()) { if (onRow && reviewPage != 4 && reviewFirst + row < reviewItems.Count) MarkReview(reviewFirst + row); }
            else if (InWelcome()) WelcomeMouse(x, false);
            else if (eqDrag && InEq()) EqMouse(0, y, false);
        }

        bool Clickable(double x, double y)
        {
            if (ringing || menuOpen && menuPath.Count == 0) return true;
            int row = (int)Math.Floor((y - Oel.ListTop) / Oel.ListRow);
            if (menuOpen) return row < 0 || menuFirst + row < MenuPage().Count;
            if (InList()) return row >= 0 && firstRow + row < ActiveList().Entries.Count;
            if (InEq() || InAlarm() || OnPage) return true;
            var track = Source_;
            if (settings.View != View.Info || track == null) return false;
            return y >= 53 && (radio.On || track.Length > 0) || !radio.On && y < 9 && x > 174 && x < 212;
        }

        // ---------- the bar at the right of a list ----------
        const double BarLeft = 248;

        int BarRows() { return menuOpen ? menuPath.Count == 0 ? 0 : MenuPage().Count : InList() ? ActiveList().Entries.Count : InReview() && reviewPage != 4 ? reviewItems.Count : 0; }

        bool TakeBar(Point spot)
        {
            if (spot.X / Dot < BarLeft || spot.Y / Dot < Oel.ListTop || BarRows() <= 4) return false;
            barDrag = true;
            screenPicture.CaptureMouse();
            PullBar(spot.Y / Dot);
            return true;
        }

        void PullBar(double y)
        {
            int count = BarRows();
            if (count <= 4) { barDrag = false; return; }
            double part = (y - Oel.ListTop) / (Oel.H - Oel.ListTop);
            int first = Math.Max(0, Math.Min(count - 4, (int)Math.Round(part * count - 2)));
            if (menuOpen) { menuFirst = first; MenuMark(Math.Max(first, Math.Min(first + 3, menuAt))); }
            else if (InList()) { firstRow = first; MarkRow(Math.Max(first, Math.Min(first + 3, selected))); }
            else { int to = Math.Max(first, Math.Min(first + 3, reviewAt)); reviewFirst = first; MarkReview(to); }
        }
    }
}
